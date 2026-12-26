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
/// Answer service tests for the Knowledge Activation module (TDS
/// v3.0 section 9.3, milestone M24 part 3): the cited-answer
/// query flow. A recording synthesis provider stands in for the
/// LLM (the host's Mistral and local OpenAI-compatible providers
/// arrive in part 4), so the tests pin the flow: retrieval, the
/// one-hop graph context, the numbered citations, the answer
/// text, and the answer-integrity rule (an empty corpus answers
/// "not grounded" with no citations, and the synthesis provider
/// is never called).
/// </summary>
public class KnowledgeAnswerServiceTests
{
    private const string ContractV1 = """
        # Supply Agreement ACME

        ## 1. Scope

        The agreement covers the widget product line.

        ## 2. Liability

        The supplier is liable for defects up to the purchase price.
        """;

    [Fact]
    public async Task AnswerAsync_AnswersWithCitationsAndGraphContext()
    {
        // Arrange
        await using var harness = new Harness();
        await harness.IngestAsync("legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, ContractV1);
        var synthesis = new RecordingSynthesisProvider();
        var answerer = new KnowledgeAnswerService(harness.Retrieval, new CitationAssembler(), synthesis);

        // Act: one cosine hit, so the one-hop graph traversal must join
        // the clause's outline neighbour into the context.
        var answer = await answerer.AnswerAsync("What is the liability cap?", maxChunks: 1);

        // Assert: grounded answer with numbered citations; the synthesis
        // provider saw the retrieved context; the one-hop graph traversal
        // joined the outline neighbour as a graph-joined supporting chunk.
        Assert.True(answer.Grounded);
        Assert.Equal("SYNTHESIZED ANSWER", answer.Answer);
        Assert.Contains("Liability", answer.SupportingChunks[0].Citation);
        Assert.Equal(2, answer.SupportingChunks.Count);
        Assert.Single(answer.SupportingChunks, chunk => chunk.GraphJoined);
        Assert.Equal(2, answer.Citations.Count);
        Assert.Equal(1, answer.Citations[0].Index);
        Assert.All(answer.Citations, citation => Assert.False(string.IsNullOrWhiteSpace(citation.Citation)));

        Assert.NotNull(synthesis.LastRequest);
        Assert.Equal("What is the liability cap?", synthesis.LastRequest!.Question);
        Assert.Equal(2, synthesis.LastRequest!.ContextChunks.Count);
        Assert.Contains(synthesis.LastRequest!.ContextChunks,
            content => content.Contains("liable for defects"));
        Assert.Equal(2, synthesis.LastRequest!.Citations.Count);
    }

    [Fact]
    public async Task AnswerAsync_AnswersNotGroundedForAnEmptyCorpus()
    {
        // Arrange
        await using var harness = new Harness();
        var synthesis = new RecordingSynthesisProvider();
        var answerer = new KnowledgeAnswerService(harness.Retrieval, new CitationAssembler(), synthesis);

        // Act
        var answer = await answerer.AnswerAsync("What is the liability cap?");

        // Assert: the answer-integrity rule (9.3.4): no corpus, no
        // citations, no synthesis.
        Assert.False(answer.Grounded);
        Assert.Contains("No grounded sources", answer.Answer);
        Assert.Empty(answer.Citations);
        Assert.Empty(answer.SupportingChunks);
        Assert.Null(synthesis.LastRequest);
    }

    [Fact]
    public async Task AnswerAsync_HonoursTheGroundingThreshold()
    {
        // Arrange: a corpus plus a threshold no deterministic hit reaches.
        await using var harness = new Harness();
        await harness.IngestAsync("legal.contract:acme", "Supply Agreement ACME", KnowledgeSourceKind.Contract, ContractV1);
        var synthesis = new RecordingSynthesisProvider();
        var answerer = new KnowledgeAnswerService(harness.Retrieval, new CitationAssembler(), synthesis, groundingThreshold: 1.01f);

        // Act
        var answer = await answerer.AnswerAsync("What is the liability cap?");

        // Assert: below the threshold the assistant says so instead of
        // guessing; the host configures the real threshold with the
        // semantic providers (part 4).
        Assert.False(answer.Grounded);
        Assert.Contains("No grounded sources", answer.Answer);
        Assert.Null(synthesis.LastRequest);
    }

    [Fact]
    public async Task AnswerAsync_RefusesBlankQuestions()
    {
        // Arrange
        await using var harness = new Harness();
        var answerer = new KnowledgeAnswerService(harness.Retrieval, new CitationAssembler(), new RecordingSynthesisProvider());

        // Act + Assert
        await Assert.ThrowsAsync<ArgumentException>(() => answerer.AnswerAsync("  "));
    }

    [Fact]
    public async Task DeterministicAnswerSynthesisProvider_ExtractsTheTopContextChunk()
    {
        // Arrange: the standalone default has no LLM: the answer is the
        // top context chunk verbatim, deterministic everywhere.
        var provider = new DeterministicAnswerSynthesisProvider();
        var request = new KnowledgeAnswerRequest(
            "What is the liability cap?",
            new[] { "The supplier is liable for defects up to the purchase price.", "The agreement covers widgets." },
            new[] { "Supply Agreement ACME, 2. Liability", "Supply Agreement ACME, 1. Scope" });

        // Act
        var answer = await provider.SynthesizeAsync(request);

        // Assert
        Assert.Equal("The supplier is liable for defects up to the purchase price.", answer);

        await Assert.ThrowsAsync<ArgumentException>(() => provider.SynthesizeAsync(
            new KnowledgeAnswerRequest("  ", new[] { "context" }, new[] { "citation" })));
        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.SynthesizeAsync(
            new KnowledgeAnswerRequest("question", Array.Empty<string>(), Array.Empty<string>())));
    }

    [Fact]
    public void CitationAssembler_NumbersAndDeduplicatesTheCitations()
    {
        // Arrange
        var assembler = new CitationAssembler();
        var source = new KnowledgeChunkHit(
            Guid.NewGuid(), Guid.NewGuid(), "legal.contract:acme", "Supply Agreement ACME",
            KnowledgeSourceKind.Contract, 1, 3, 2,
            "2. Liability", "Supply Agreement ACME, 2. Liability", "The supplier is liable.", 0.9f, false);
        var duplicate = source with { ChunkId = Guid.NewGuid() };

        // Act
        var citations = assembler.Assemble(new[] { source, duplicate });

        // Assert: numbered from one, deduplicated by label.
        var citation = Assert.Single(citations);
        Assert.Equal(1, citation.Index);
        Assert.Equal("legal.contract:acme", citation.SourceKey);
        Assert.Equal("Supply Agreement ACME, 2. Liability", citation.Citation);

        // A blank citation falls back to the source title and position.
        var blank = source with { Citation = "  " };
        var fallback = assembler.Assemble(new[] { blank });
        Assert.Equal("Supply Agreement ACME, section 4", fallback[0].Citation);
    }

    /// <summary>
    /// One InMemory context with the real chunker, the shared
    /// keyword-vector embedding provider (same space as the retrieval
    /// tests) and the retrieval service.
    /// </summary>
    private sealed class Harness : IAsyncDisposable
    {
        public KnowledgeActivationDbContext Context { get; } = new(
            new DbContextOptionsBuilder<KnowledgeActivationDbContext>()
                .UseInMemoryDatabase("knowledgeactivation-answers-" + Guid.NewGuid().ToString("N"))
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

        public ValueTask DisposeAsync()
        {
            Context.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// The keyword-vector embedding provider shared with the retrieval
    /// tests: liability text embeds to one orthogonal basis vector,
    /// everything else to the other.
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

    /// <summary>
    /// The recording synthesis provider: stands in for the LLM, returns a
    /// fixed answer and keeps the last request for the flow assertions.
    /// </summary>
    private sealed class RecordingSynthesisProvider : IAnswerSynthesisProvider
    {
        public KnowledgeAnswerRequest? LastRequest { get; private set; }

        public Task<string> SynthesizeAsync(KnowledgeAnswerRequest request, CancellationToken cancellationToken = default)
        {
            LastRequest = request;
            return Task.FromResult("SYNTHESIZED ANSWER");
        }
    }
}
