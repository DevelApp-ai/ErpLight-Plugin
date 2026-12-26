using MarkdownStructureChunker.Core;
using MarkdownStructureChunker.Core.Extractors;
using MarkdownStructureChunker.Core.Strategies;

namespace ERP.Plugin.KnowledgeActivation.Chunking;

/// <summary>
/// The structure-aware document chunker of the Knowledge Activation
/// module (TDS v3.0 section 9.3, milestone M24 part 2): the domain
/// wrapper over DevelApp.ai's own MarkdownStructureChunker
/// (Apache-2.0, org decision #70), the same chunking the Legaldesk
/// ingestion pipeline uses in production shape. The default
/// pattern-based rules recognize markdown headings, numeric
/// outlines, legal sections (the clause grammar of the
/// contracts-first corpus), appendices and letter outlines; the
/// simple keyword extractor keeps the dependency surface of the
/// plugin small (the ML.NET extractor stays available on the Z-13
/// rig). The chunker is a stateless pure domain service: the same
/// document always projects the same plans, in the chunker's
/// document order, and the ingest service alone persists.
/// </summary>
public sealed class KnowledgeDocumentChunker
{
    private readonly StructureChunker _chunker;

    public KnowledgeDocumentChunker()
    {
        var strategy = new PatternBasedStrategy(PatternBasedStrategy.CreateDefaultRules());
        _chunker = new StructureChunker(strategy, new SimpleKeywordExtractor());
    }

    /// <summary>
    /// Chunks one document into structure-aware chunk plans, in the
    /// chunker's document order.
    /// </summary>
    /// <param name="content">The document text (markdown, numeric outline or legal section grammar).</param>
    /// <param name="sourceKey">The stable source identifier passed to the chunker as the document id.</param>
    /// <exception cref="ArgumentException">The content or the source key is blank.</exception>
    public async Task<IReadOnlyList<KnowledgeChunkPlan>> ChunkAsync(string content, string sourceKey)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("The document content is required.", nameof(content));
        }

        if (string.IsNullOrWhiteSpace(sourceKey))
        {
            throw new ArgumentException("The source key is required.", nameof(sourceKey));
        }

        var graph = await _chunker.ProcessAsync(content, sourceKey.Trim());

        var plans = new List<KnowledgeChunkPlan>();
        var ordinal = 0;
        foreach (var node in graph.Chunks)
        {
            plans.Add(new KnowledgeChunkPlan(
                node.Id,
                node.ParentId,
                ordinal++,
                node.Level,
                node.RawTitle,
                node.CleanTitle,
                node.Keywords.ToList(),
                node.Content));
        }

        return plans;
    }
}
