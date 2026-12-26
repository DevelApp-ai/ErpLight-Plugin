using ERP.Plugin.KnowledgeActivation.Retrieval;

namespace ERP.Plugin.KnowledgeActivation.Answers;

/// <summary>
/// One grounded answer of the knowledge corpus (TDS v3.0 section
/// 9.3, milestone M24 part 3): the answer text with its citations
/// and supporting chunks. The answer-integrity rule (9.3.4) is
/// structural: an ungrounded answer carries no citations and no
/// supporting chunks, so nothing can masquerade as sourced.
/// </summary>
/// <param name="Answer">The answer text.</param>
/// <param name="Grounded">True when the answer is grounded in retrieved context.</param>
/// <param name="TopSimilarity">The cosine similarity of the top supporting chunk.</param>
/// <param name="Citations">The numbered citations, in context order.</param>
/// <param name="SupportingChunks">The retrieved context chunks, cosine hits first, graph-joined neighbours after.</param>
public sealed record KnowledgeAnswer(
    string Answer,
    bool Grounded,
    float TopSimilarity,
    IReadOnlyList<ChunkCitation> Citations,
    IReadOnlyList<KnowledgeChunkHit> SupportingChunks);

/// <summary>
/// The answer service of the Knowledge Activation module (TDS v3.0
/// section 9.3, milestone M24 part 3): the Legaldesk query flow,
/// inside the plugin. One question embeds and searches the current
/// corpus (cosine over the float[] vectors), the one-hop chunk link
/// traversal pulls the outline neighbours and citing clauses into
/// the context, the citation assembler numbers the sources, and the
/// synthesis provider composes the answer text. The answer-integrity
/// rule (9.3.4) holds structurally: an empty corpus or a top hit
/// below the configured grounding threshold answers "not grounded"
/// instead of guessing, with no citations. The default threshold is
/// zero (any hit grounds; the deterministic CI embeddings are
/// content-hash based, not semantic), and the host configures the
/// real threshold together with the semantic providers (part 4).
/// The service is exposed to the host workflows and the MCP tool
/// surface (part 4), never as a raw endpoint.
/// </summary>
public sealed class KnowledgeAnswerService
{
    private readonly KnowledgeRetrievalService _retrieval;
    private readonly CitationAssembler _citationAssembler;
    private readonly IAnswerSynthesisProvider _synthesisProvider;
    private readonly float _groundingThreshold;

    public KnowledgeAnswerService(
        KnowledgeRetrievalService retrieval,
        CitationAssembler citationAssembler,
        IAnswerSynthesisProvider synthesisProvider,
        float groundingThreshold = 0f)
    {
        _retrieval = retrieval ?? throw new ArgumentNullException(nameof(retrieval));
        _citationAssembler = citationAssembler ?? throw new ArgumentNullException(nameof(citationAssembler));
        _synthesisProvider = synthesisProvider ?? throw new ArgumentNullException(nameof(synthesisProvider));
        _groundingThreshold = groundingThreshold;
    }

    /// <summary>
    /// Answers one question from the current corpus, with citations.
    /// </summary>
    /// <param name="question">The question asked.</param>
    /// <param name="maxChunks">The maximum number of cosine hits, one to <see cref="KnowledgeRetrievalService.MaxResultLimit"/>.</param>
    /// <exception cref="ArgumentException">The question is blank, or the chunk limit is out of range.</exception>
    public async Task<KnowledgeAnswer> AnswerAsync(
        string question,
        int maxChunks = 5,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            throw new ArgumentException("The question is required.", nameof(question));
        }

        var hits = await _retrieval.SearchAsync(question, maxChunks, cancellationToken);
        if (hits.Count == 0)
        {
            return Ungrounded;
        }

        // The one-hop chunk link traversal widens the context: outline
        // neighbours and citing clauses join the cosine hits, capped at
        // twice the hit budget so the context stays bounded.
        var context = new List<KnowledgeChunkHit>(hits);
        var seen = hits.Select(hit => hit.ChunkId).ToHashSet();
        foreach (var hit in hits)
        {
            var neighbors = await _retrieval.GetNeighborsAsync(hit.ChunkId, cancellationToken);
            foreach (var neighbor in neighbors)
            {
                if (context.Count >= maxChunks * 2)
                {
                    break;
                }

                if (seen.Add(neighbor.ChunkId))
                {
                    context.Add(neighbor);
                }
            }
        }

        // The answer-integrity rule (9.3.4): below the grounding
        // threshold the assistant says so instead of guessing.
        if (context[0].Similarity < _groundingThreshold)
        {
            return Ungrounded;
        }

        var citations = _citationAssembler.Assemble(context);
        var answer = await _synthesisProvider.SynthesizeAsync(
            new KnowledgeAnswerRequest(
                question.Trim(),
                context.Select(chunk => chunk.Content).ToList(),
                citations.Select(citation => citation.Citation).ToList()),
            cancellationToken);

        return new KnowledgeAnswer(answer, Grounded: true, context[0].Similarity, citations, context);
    }

    private static KnowledgeAnswer Ungrounded { get; } = new(
        "No grounded sources were found for this question in the knowledge corpus, so no answer is synthesized.",
        Grounded: false,
        TopSimilarity: 0f,
        Citations: Array.Empty<ChunkCitation>(),
        SupportingChunks: Array.Empty<KnowledgeChunkHit>());
}
