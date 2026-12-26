using ERP.Plugin.KnowledgeActivation.Chunking;
using ERP.Plugin.KnowledgeActivation.Data;
using ERP.Plugin.KnowledgeActivation.Embedding;
using ERP.Plugin.KnowledgeActivation.Entities;
using ERP.Plugin.KnowledgeActivation.Ingestion;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.KnowledgeActivation.Tests;

/// <summary>
/// Tests for the versioned ingestion service (TDS v3.0 section 9.3,
/// milestone M24 part 2): the Legaldesk ingestion semantics inside
/// the plugin: the content-hash skip, the version increment with
/// supersede (the old corpus never answers), the structural chunk
/// links of the chunker outline, the embeddings, and the deletion
/// sync that marks sources whose key left the live set Deleted.
/// InMemory serves the persistence (the M16 pattern: relational
/// annotations are ignored, the domain logic is what the tests
/// pin).
/// </summary>
public class KnowledgeIngestServiceTests
{
    private const string ContractV1 = """
        # Supply Agreement ACME

        ## 1. Scope

        The agreement covers the widget product line.

        ## 2. Liability

        The supplier is liable for defects up to the purchase price.
        """;

    private const string ContractV2 = """
        # Supply Agreement ACME

        ## 1. Scope

        The agreement covers the widget and gadget product lines.

        ## 2. Liability

        The supplier is liable for defects up to twice the purchase price.

        ## 3. Term

        The agreement runs for twenty-four months.
        """;

    [Fact]
    public async Task IngestAsync_FirstIngestCreatesActiveSourceWithCorpusAndRun()
    {
        // Arrange
        await using var harness = new Harness();

        // Act
        var run = await harness.Service.IngestAsync(
            "legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, Guid.NewGuid(), ContractV1);

        // Assert
        Assert.Equal(IngestRunStatus.Completed, run.Status);
        Assert.Equal(1, run.SourceVersion);
        Assert.Null(run.SupersededVersion);
        Assert.True(run.ChunkCount >= 3);

        var source = await harness.Context.KnowledgeSources.SingleAsync();
        Assert.Equal("legal.contract:acme", source.SourceKey);
        Assert.Equal(1, source.Version);
        Assert.Equal(KnowledgeSourceStatus.Active, source.Status);
        Assert.Equal(64, source.ContentHash.Length);

        var chunks = await harness.Context.KnowledgeChunks.ToListAsync();
        Assert.Equal(run.ChunkCount, chunks.Count);
        Assert.All(chunks, chunk =>
        {
            Assert.Equal(source.Id, chunk.SourceId);
            Assert.Equal(1, chunk.SourceVersion);
            Assert.Equal(DeterministicEmbeddingProvider.VectorDimensions, chunk.Embedding.Length);
            Assert.False(string.IsNullOrWhiteSpace(chunk.Citation));
        });

        // The chunker outline becomes structural chunk links.
        var links = await harness.Context.ChunkLinks.ToListAsync();
        Assert.Contains(links, link => link.LinkKind == ChunkLinkKind.Structural);
    }

    [Fact]
    public async Task IngestAsync_UnchangedContentSkipsReIngest()
    {
        // Arrange
        await using var harness = new Harness();
        var first = await harness.Service.IngestAsync(
            "legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, null, ContractV1);

        // Act
        var second = await harness.Service.IngestAsync(
            "legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, null, ContractV1);

        // Assert: the Legaldesk fingerprint skip; no new version, no new
        // run, no new chunks.
        Assert.Equal(first.Id, second.Id);
        var source = await harness.Context.KnowledgeSources.SingleAsync();
        Assert.Equal(1, source.Version);
        Assert.Equal(1, await harness.Context.IngestRuns.CountAsync());
        Assert.Equal(first.ChunkCount, await harness.Context.KnowledgeChunks.CountAsync());
    }

    [Fact]
    public async Task IngestAsync_ChangedContentSupersedesThePreviousVersion()
    {
        // Arrange
        await using var harness = new Harness();
        await harness.Service.IngestAsync(
            "legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, null, ContractV1);
        var oldChunks = await harness.Context.KnowledgeChunks.Select(chunk => chunk.Id).ToListAsync();

        // Act
        var run = await harness.Service.IngestAsync(
            "legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, null, ContractV2);

        // Assert: version 2, the run records the superseded version, the
        // old corpus is gone (the old chunks never answer), the new corpus
        // carries the new version.
        Assert.Equal(2, run.SourceVersion);
        Assert.Equal(1, run.SupersededVersion);

        var source = await harness.Context.KnowledgeSources.SingleAsync();
        Assert.Equal(2, source.Version);
        Assert.Equal(KnowledgeSourceStatus.Active, source.Status);

        var chunks = await harness.Context.KnowledgeChunks.ToListAsync();
        Assert.All(chunks, chunk => Assert.Equal(2, chunk.SourceVersion));
        Assert.All(chunks, chunk => Assert.DoesNotContain(chunk.Id, oldChunks));

        // The runs stay as the audit trail: one per version.
        Assert.Equal(2, await harness.Context.IngestRuns.CountAsync());
        Assert.Contains(await harness.Context.IngestRuns.ToListAsync(),
            audit => audit.SourceVersion == 1 && audit.SupersededVersion == null);
    }

    [Fact]
    public async Task IngestAsync_ReactivatesADeletedSource()
    {
        // Arrange
        await using var harness = new Harness();
        await harness.Service.IngestAsync(
            "legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, null, ContractV1);
        await harness.Service.SynchronizeDeletedAsync(new[] { "docs/sop-42.md" });

        // Act
        var run = await harness.Service.IngestAsync(
            "legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, null, ContractV1);

        // Assert: the deleted source reactivates on re-ingest; the content
        // hash changed state (deleted) makes the version advance even for
        // identical content.
        var source = await harness.Context.KnowledgeSources.SingleAsync();
        Assert.Equal(KnowledgeSourceStatus.Active, source.Status);
        Assert.Equal(2, run.SourceVersion);
        Assert.Equal(1, run.SupersededVersion);
        Assert.True(await harness.Context.KnowledgeChunks.AnyAsync(
            chunk => chunk.SourceId == source.Id && chunk.SourceVersion == 2));
    }

    [Fact]
    public async Task SynchronizeDeletedAsync_MarksStaleSourcesDeletedAndRemovesTheirCorpus()
    {
        // Arrange
        await using var harness = new Harness();
        await harness.Service.IngestAsync(
            "legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, null, ContractV1);
        await harness.Service.IngestAsync(
            "docs/sop-42.md", "Warehouse SOP 42", KnowledgeSourceKind.Sop, null, ContractV1);

        // Act
        var deleted = await harness.Service.SynchronizeDeletedAsync(new[] { "docs/sop-42.md" });

        // Assert: the contract source left the live set; its corpus is
        // removed and it is marked Deleted, while the live SOP stays
        // untouched.
        Assert.Equal(1, deleted);

        var contract = await harness.Context.KnowledgeSources.SingleAsync(source => source.SourceKey == "legal.contract:acme");
        var sop = await harness.Context.KnowledgeSources.SingleAsync(source => source.SourceKey == "docs/sop-42.md");
        Assert.Equal(KnowledgeSourceStatus.Deleted, contract.Status);
        Assert.Equal(KnowledgeSourceStatus.Active, sop.Status);

        Assert.Empty(await harness.Context.KnowledgeChunks
            .Where(chunk => chunk.SourceId == contract.Id).ToListAsync());
        var remainingChunkIds = await harness.Context.KnowledgeChunks.Select(chunk => chunk.Id).ToListAsync();
        Assert.All(await harness.Context.ChunkLinks.ToListAsync(), link =>
        {
            Assert.Contains(link.FromChunkId, remainingChunkIds);
            Assert.Contains(link.ToChunkId, remainingChunkIds);
        });
        Assert.True(await harness.Context.KnowledgeChunks
            .AnyAsync(chunk => chunk.SourceId == sop.Id));

        // A second sync over the same live set is a no-op.
        Assert.Equal(0, await harness.Service.SynchronizeDeletedAsync(new[] { "docs/sop-42.md" }));
    }

    [Fact]
    public async Task IngestAsync_RefusesBlankValues()
    {
        // Arrange
        await using var harness = new Harness();

        // Act + Assert
        await Assert.ThrowsAsync<ArgumentException>(() =>
            harness.Service.IngestAsync("  ", "Title", KnowledgeSourceKind.Contract, null, ContractV1));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            harness.Service.IngestAsync("legal.contract:acme", "  ", KnowledgeSourceKind.Contract, null, ContractV1));
        await Assert.ThrowsAsync<ArgumentException>(() =>
            harness.Service.IngestAsync("legal.contract:acme", "Title", KnowledgeSourceKind.Contract, null, "  "));
    }

    /// <summary>
    /// One InMemory context with the real chunker and the deterministic
    /// embedding provider: the service under test with its production
    /// collaborators, per the M16 harness convention.
    /// </summary>
    private sealed class Harness : IAsyncDisposable
    {
        public KnowledgeActivationDbContext Context { get; } = new(
            new DbContextOptionsBuilder<KnowledgeActivationDbContext>()
                .UseInMemoryDatabase("knowledgeactivation-ingest-" + Guid.NewGuid().ToString("N"))
                .Options);

        public KnowledgeIngestService Service { get; }

        public Harness()
        {
            Service = new KnowledgeIngestService(
                Context,
                new KnowledgeDocumentChunker(),
                new DeterministicEmbeddingProvider());
        }

        public ValueTask DisposeAsync()
        {
            Context.Dispose();
            return ValueTask.CompletedTask;
        }
    }
}
