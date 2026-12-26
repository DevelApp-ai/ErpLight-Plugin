using ERP.Plugin.KnowledgeActivation.Answers;
using ERP.Plugin.KnowledgeActivation.Chunking;
using ERP.Plugin.KnowledgeActivation.Data;
using ERP.Plugin.KnowledgeActivation.Embedding;
using ERP.Plugin.KnowledgeActivation.Entities;
using ERP.Plugin.KnowledgeActivation.Ingestion;
using ERP.Plugin.KnowledgeActivation.Retrieval;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.KnowledgeActivation.Tests;

/// <summary>
/// Retrieval tests for the Knowledge Activation module (TDS v3.0
/// section 9.3, milestone M24 part 3): the cosine search over the
/// ACTIVE sources' current versions, the one-hop chunk link
/// traversal, and the superseded/deleted exclusions (the old
/// corpus never answers). The keyword-vector embedding provider
/// makes the ranking deterministic for tests: liability clauses
/// embed to one orthogonal vector, everything else to the other.
/// </summary>
public class KnowledgeRetrievalServiceTests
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

    private const string DeliverySop = """
        # Warehouse SOP 42

        ## 1. Delivery

        Goods ship within thirty days of the order.
        """;

    [Fact]
    public async Task SearchAsync_RanksTheMatchingClauseFirst()
    {
        // Arrange
        await using var harness = new Harness();
        await harness.IngestContractAsync(ContractV1);

        // Act
        var hits = await harness.Retrieval.SearchAsync("What is the liability cap?", 5);

        // Assert: the liability clause ranks first (the keyword-vector
        // provider makes the ranking deterministic), every hit carries its
        // citation, and the similarities descend.
        Assert.NotEmpty(hits);
        Assert.Contains("Liability", hits[0].CleanTitle);
        Assert.Contains("Liability", hits[0].Citation);
        Assert.All(hits, hit => Assert.False(string.IsNullOrWhiteSpace(hit.Citation)));
        for (var i = 1; i < hits.Count; i++)
        {
            Assert.True(hits[i - 1].Similarity >= hits[i].Similarity, "the hits must descend by similarity");
        }
    }

    [Fact]
    public async Task SearchAsync_SearchesOnlyTheCurrentVersions()
    {
        // Arrange: v1 superseded by v2.
        await using var harness = new Harness();
        await harness.IngestContractAsync(ContractV1);
        await harness.IngestContractAsync(ContractV2);

        // Act
        var hits = await harness.Retrieval.SearchAsync("What is the liability cap?", 50);

        // Assert: every hit comes from the current version 2 (the old
        // corpus never answers), and no hit carries the v1 liability cap.
        Assert.NotEmpty(hits);
        Assert.All(hits, hit => Assert.Equal(2, hit.SourceVersion));
        Assert.DoesNotContain(hits, hit => hit.Content.Contains("up to the purchase price."));
        Assert.Contains(hits, hit => hit.Content.Contains("twice the purchase price"));
    }

    [Fact]
    public async Task SearchAsync_ExcludesDeletedSources()
    {
        // Arrange
        await using var harness = new Harness();
        await harness.IngestAsync("legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, ContractV1);
        await harness.IngestAsync("docs/sop-42.md", "Warehouse SOP 42", KnowledgeSourceKind.Sop, DeliverySop);

        // The live set carries the contract only: the deletion sync marks
        // every source whose key left the live set (the SOP) Deleted.
        await harness.Ingest.SynchronizeDeletedAsync(new[] { "legal.contract:acme" });

        // Act
        var hits = await harness.Retrieval.SearchAsync("liability and delivery terms", 50);

        // Assert: the deleted SOP never answers; every hit belongs to the
        // surviving contract.
        Assert.NotEmpty(hits);
        Assert.All(hits, hit => Assert.Equal("legal.contract:acme", hit.SourceKey));
    }

    [Fact]
    public async Task SearchAsync_ReturnsNoHitsForAnEmptyCorpus()
    {
        // Arrange
        await using var harness = new Harness();

        // Act
        var hits = await harness.Retrieval.SearchAsync("anything", 5);

        // Assert
        Assert.Empty(hits);
    }

    [Fact]
    public async Task SearchAsync_RespectsTheResultLimitAndRefusesInvalidInput()
    {
        // Arrange
        await using var harness = new Harness();
        await harness.IngestContractAsync(ContractV2);

        // Act + Assert
        var limited = await harness.Retrieval.SearchAsync("liability", 1);
        Assert.Single(limited);

        await Assert.ThrowsAsync<ArgumentException>(() => harness.Retrieval.SearchAsync("  ", 5));
        await Assert.ThrowsAsync<ArgumentException>(() => harness.Retrieval.SearchAsync("liability", 0));
        await Assert.ThrowsAsync<ArgumentException>(() => harness.Retrieval.SearchAsync("liability", KnowledgeRetrievalService.MaxResultLimit + 1));
    }

    [Fact]
    public async Task GetNeighborsAsync_WalksOneHopOfTheChunkLinks()
    {
        // Arrange
        await using var harness = new Harness();
        await harness.IngestContractAsync(ContractV1);
        var liability = await harness.Context.KnowledgeChunks
            .SingleAsync(chunk => chunk.CleanTitle.Contains("Liability"));

        // Act
        var neighbors = await harness.Retrieval.GetNeighborsAsync(liability.Id);

        // Assert: the structural edges of the ingest (part 2) connect the
        // clause to its outline neighbours, and the neighbours arrive
        // graph-joined.
        Assert.NotEmpty(neighbors);
        Assert.All(neighbors, neighbor => Assert.True(neighbor.GraphJoined));
        Assert.Contains(neighbors, neighbor => neighbor.ChunkId != liability.Id);
        Assert.DoesNotContain(neighbors, neighbor => neighbor.ChunkId == liability.Id);
    }

    /// <summary>
    /// One InMemory context with the real chunker and the keyword-vector
    /// embedding provider shared by ingest and retrieval, so the stored
    /// vectors and the query vector live in the same deterministic space.
    /// </summary>
    private sealed class Harness : IAsyncDisposable
    {
        public KnowledgeActivationDbContext Context { get; } = new(
            new DbContextOptionsBuilder<KnowledgeActivationDbContext>()
                .UseInMemoryDatabase("knowledgeactivation-retrieval-" + Guid.NewGuid().ToString("N"))
                .Options);

        public KnowledgeIngestService Ingest { get; }

        public KnowledgeRetrievalService Retrieval { get; }

        public Harness()
        {
            var embedding = new KeywordVectorEmbeddingProvider();
            Ingest = new KnowledgeIngestService(Context, new KnowledgeDocumentChunker(), embedding);
            Retrieval = new KnowledgeRetrievalService(Context, embedding);
        }

        public Task<IngestRun> IngestAsync(string key, string title, KnowledgeSourceKind kind, string content)
            => Ingest.IngestAsync(key, title, kind, null, content);

        public Task<IngestRun> IngestContractAsync(string content)
            => IngestAsync("legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, content);

        public ValueTask DisposeAsync()
        {
            Context.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// The deterministic keyword-vector embedding provider: text mentioning
    /// liability embeds to one orthogonal basis vector, everything else to
    /// the other, so retrieval ranking is exact in tests.
    /// </summary>
    private sealed class KeywordVectorEmbeddingProvider : IEmbeddingProvider
    {
        public int Dimensions => 2;

        public Task<float[]> EmbedAsync(string content, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new ArgumentException("The content to embed is required.", nameof(content));
            }

            var vector = new float[2];
            vector[content.Contains("liab", StringComparison.OrdinalIgnoreCase) ? 0 : 1] = 1f;
            return Task.FromResult(vector);
        }
    }
}
