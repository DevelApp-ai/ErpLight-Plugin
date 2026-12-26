namespace ERP.Plugin.KnowledgeActivation.Retrieval;

/// <summary>
/// One numbered citation of an answer (TDS v3.0 section 9.3,
/// milestone M24 part 3): the answer-integrity rule is that
/// retrieval answers always list their sources.
/// </summary>
/// <param name="Index">The one-based citation number.</param>
/// <param name="SourceKey">The stable business identifier of the cited source.</param>
/// <param name="Citation">The citation label (for example "Supply Agreement ACME, 2. Liability").</param>
public sealed record ChunkCitation(int Index, string SourceKey, string Citation);

/// <summary>
/// The citation assembler of the Knowledge Activation module (TDS
/// v3.0 section 9.3, milestone M24 part 3): numbers the citations
/// of the answer's supporting chunks in order, deduplicating the
/// labels (two hits of the same clause cite once), so the answer
/// synthesis and the UI can mark every claim with its source.
/// </summary>
public sealed class CitationAssembler
{
    /// <summary>
    /// Assembles the numbered citations of the supporting chunks, in
    /// order, deduplicated by citation label.
    /// </summary>
    /// <param name="hits">The supporting chunks of one answer, in context order.</param>
    /// <exception cref="ArgumentNullException">The hits collection is null.</exception>
    public IReadOnlyList<ChunkCitation> Assemble(IReadOnlyList<KnowledgeChunkHit> hits)
    {
        ArgumentNullException.ThrowIfNull(hits);

        var citations = new List<ChunkCitation>();
        var seenLabels = new HashSet<string>(StringComparer.Ordinal);

        foreach (var hit in hits)
        {
            var label = string.IsNullOrWhiteSpace(hit.Citation)
                ? $"{hit.SourceTitle}, section {hit.Ordinal + 1}"
                : hit.Citation.Trim();

            if (seenLabels.Add(label))
            {
                citations.Add(new ChunkCitation(citations.Count + 1, hit.SourceKey, label));
            }
        }

        return citations;
    }
}
