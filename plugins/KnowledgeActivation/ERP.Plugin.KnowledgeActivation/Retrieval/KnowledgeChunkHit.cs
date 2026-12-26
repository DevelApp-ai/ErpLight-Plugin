using ERP.Plugin.KnowledgeActivation.Data;
using ERP.Plugin.KnowledgeActivation.Entities;

namespace ERP.Plugin.KnowledgeActivation.Retrieval;

/// <summary>
/// One retrieval hit of the knowledge corpus (TDS v3.0 section 9.3,
/// milestone M24 part 3): one chunk of the current corpus with its
/// citation label and its similarity to the query. Cosine hits
/// carry their similarity; graph-joined hits (the one-hop chunk
/// link traversal) carry zero, because the edge, not the vector,
/// picked them.
/// </summary>
/// <param name="ChunkId">The chunk row id.</param>
/// <param name="SourceId">The source row id.</param>
/// <param name="SourceKey">The stable business identifier of the source.</param>
/// <param name="SourceTitle">The display title of the source.</param>
/// <param name="Kind">The kind of corpus the source belongs to.</param>
/// <param name="SourceVersion">The current version of the source the chunk belongs to.</param>
/// <param name="Ordinal">The position of the chunk in its source version.</param>
/// <param name="Level">The outline level of the chunk.</param>
/// <param name="CleanTitle">The cleaned section title of the chunk.</param>
/// <param name="Citation">The citation label of the chunk (for example "Contract ACME, 2. Liability").</param>
/// <param name="Content">The chunk text.</param>
/// <param name="Similarity">The cosine similarity to the query, zero for graph-joined hits.</param>
/// <param name="GraphJoined">True when the chunk link traversal, not the vector search, picked the chunk.</param>
public sealed record KnowledgeChunkHit(
    Guid ChunkId,
    Guid SourceId,
    string SourceKey,
    string SourceTitle,
    KnowledgeSourceKind Kind,
    int SourceVersion,
    int Ordinal,
    int Level,
    string CleanTitle,
    string Citation,
    string Content,
    float Similarity,
    bool GraphJoined);
