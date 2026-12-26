namespace ERP.Plugin.KnowledgeActivation.Chunking;

/// <summary>
/// One structure-aware chunk plan of one document (TDS v3.0 section
/// 9.3, milestone M24 part 2): the pure projection of one
/// MarkdownStructureChunker chunk node, before persistence. The
/// plan carries the chunker's node identity (for the structural
/// parent edges), its position in the document order, its outline
/// level, its raw and cleaned titles, its keywords and its text.
/// The record is deterministic: the same document always projects
/// the same plans, so ingestion tests stay reproducible.
/// </summary>
/// <param name="NodeId">The chunker's node identity (structural edges reference it).</param>
/// <param name="ParentNodeId">The chunker's parent node identity, when the chunk is a subsection.</param>
/// <param name="Ordinal">The position of the chunk in the document order, zero or more.</param>
/// <param name="Level">The outline level of the chunk, one or deeper.</param>
/// <param name="RawTitle">The original, unprocessed heading text (for example "## Liability" or "§ 5. Liability").</param>
/// <param name="CleanTitle">The cleaned-up title of the chunk, when one was recognized.</param>
/// <param name="Keywords">The extracted keywords of the chunk.</param>
/// <param name="Content">The text content of the chunk.</param>
public sealed record KnowledgeChunkPlan(
    Guid NodeId,
    Guid? ParentNodeId,
    int Ordinal,
    int Level,
    string RawTitle,
    string? CleanTitle,
    IReadOnlyList<string> Keywords,
    string Content);
