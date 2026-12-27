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
/// The M24 exit-criterion demo (TDS v3.0 section 9.3, milestone M24
/// part 5): a contract question is answered with clause citations.
/// The demo runs the real ingestion pipeline (the structure-aware
/// chunker and the versioned ingest service), the real cosine
/// retrieval with the one-hop chunk link traversal, the real
/// citation assembler and the deterministic synthesis provider (the
/// standalone default with no LLM, so CI stays deterministic): the
/// answer is the top retrieved clause verbatim and the citations
/// name the clause, never the whole document.
/// </summary>
public class ContractQuestionDemoTests
{
    private const string SupplyAgreement = """
        # Supply Agreement ACME

        ## 1. Scope

        The agreement covers the widget product line.

        ## 2. Liability

        The supplier is liable for defects up to the purchase price.

        ## 3. Termination

        The agreement may be terminated with 30 days notice in writing.
        """;

    [Fact]
    public async Task ContractQuestion_Demo_AnswersWithClauseCitations()
    {
        // Arrange: the pilot corpus: one registered supply agreement
        // with its clause structure, ingested through the real
        // chunker; the deterministic provider stands in for the LLM
        // (the host's Mistral and local presets arrive with the host
        // wiring of part 4).
        await using var harness = new Harness();
        await harness.IngestAsync("legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, SupplyAgreement);
        var answerer = new KnowledgeAnswerService(
            harness.Retrieval,
            new CitationAssembler(),
            new DeterministicAnswerSynthesisProvider());

        // Act: the exit-criterion question.
        var answer = await answerer.AnswerAsync("What is the notice period?");

        // Assert: the answer is grounded, drawn from the termination
        // clause, and cited at clause level: the citation names the
        // clause of the agreement, numbered from one, never the bare
        // document.
        Assert.True(answer.Grounded);
        Assert.Contains("30 days notice", answer.Answer);
        Assert.NotEmpty(answer.Citations);
        Assert.Equal(1, answer.Citations[0].Index);
        Assert.Equal("legal.contract:acme", answer.Citations[0].SourceKey);
        Assert.Contains("3. Termination", answer.Citations[0].Citation);
        Assert.Contains(answer.SupportingChunks, chunk => chunk.Citation.Contains("3. Termination"));
    }

    /// <summary>
    /// One InMemory context with the real chunker and the retrieval
    /// service, mirroring the answer service test harness; the
    /// embedding provider keeps the demo deterministic: notice text
    /// (the termination clause and the question) shares one basis
    /// vector, everything else the other.
    /// </summary>
    private sealed class Harness : IAsyncDisposable
    {
        public KnowledgeActivationDbContext Context { get; } = new(
            new DbContextOptionsBuilder<KnowledgeActivationDbContext>()
                .UseInMemoryDatabase("knowledgeactivation-demo-" + Guid.NewGuid().ToString("N"))
                .Options);

        public KnowledgeIngestService Ingest { get; }

        public KnowledgeRetrievalService Retrieval { get; }

        public Harness()
        {
            var embedding = new NoticeVectorEmbeddingProvider();
            Ingest = new KnowledgeIngestService(Context, new KnowledgeDocumentChunker(), embedding);
            Retrieval = new KnowledgeRetrievalService(Context, embedding);
        }

        public Task<IngestRun> IngestAsync(string key, string title, KnowledgeSourceKind kind, string content)
            => Ingest.IngestAsync(key, title, kind, null, content);

        public ValueTask DisposeAsync()
        {
            Context.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// The demo embedding provider: content that mentions a notice
    /// embeds to one orthogonal basis vector, everything else to the
    /// other, so the notice-period question retrieves the
    /// termination clause deterministically.
    /// </summary>
    private sealed class NoticeVectorEmbeddingProvider : IEmbeddingProvider
    {
        public int Dimensions => 2;

        public Task<float[]> EmbedAsync(string content, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new ArgumentException("The content to embed is required.", nameof(content));
            }

            var vector = new float[2];
            vector[content.Contains("notice", StringComparison.OrdinalIgnoreCase) ? 0 : 1] = 1f;
            return Task.FromResult(vector);
        }
    }
}
