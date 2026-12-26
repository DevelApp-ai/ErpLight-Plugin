using ERP.Plugin.KnowledgeActivation.Data;
using ERP.Plugin.KnowledgeActivation.Embedding;
using ERP.Plugin.KnowledgeActivation.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.KnowledgeActivation.Retrieval;

/// <summary>
/// The retrieval service of the Knowledge Activation module (TDS
/// v3.0 section 9.3, milestone M24 part 3): the Legaldesk query
/// flow's database half. The query embeds through the module's
/// embedding provider, every ACTIVE source's current version is
/// searched by cosine similarity over the stored float[] vectors
/// (the pgvector index accelerates exactly this scan on the Z-13
/// rig), and the clause-level chunk links serve the one-hop graph
/// traversal that pulls citing context and the outline neighbours
/// into the answer context. Superseded versions and deleted
/// sources are never in the search space: the old corpus never
/// answers. The service is pure domain logic over the plugin's own
/// schema; the answer composition and the synthesis providers
/// (part 3 answers service, part 4 host providers) build on it.
/// </summary>
public sealed class KnowledgeRetrievalService
{
    /// <summary>The maximum number of hits one search may return.</summary>
    public const int MaxResultLimit = 50;

    private readonly KnowledgeActivationDbContext _database;
    private readonly IEmbeddingProvider _embeddingProvider;

    public KnowledgeRetrievalService(
        KnowledgeActivationDbContext database,
        IEmbeddingProvider embeddingProvider)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _embeddingProvider = embeddingProvider ?? throw new ArgumentNullException(nameof(embeddingProvider));
    }

    /// <summary>
    /// Searches the current corpus for one question, cosine-ranked.
    /// Only ACTIVE sources' current versions are in the search space.
    /// </summary>
    /// <param name="query">The question text.</param>
    /// <param name="maxResults">The maximum number of hits, one to <see cref="MaxResultLimit"/>.</param>
    /// <exception cref="ArgumentException">The query is blank, or the result limit is out of range.</exception>
    public async Task<IReadOnlyList<KnowledgeChunkHit>> SearchAsync(
        string query,
        int maxResults = 5,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new ArgumentException("The query is required.", nameof(query));
        }

        if (maxResults < 1 || maxResults > MaxResultLimit)
        {
            throw new ArgumentException($"The result limit must be between 1 and {MaxResultLimit}.", nameof(maxResults));
        }

        var sources = await _database.KnowledgeSources
            .Where(source => source.Status == KnowledgeSourceStatus.Active)
            .ToListAsync(cancellationToken);
        if (sources.Count == 0)
        {
            return Array.Empty<KnowledgeChunkHit>();
        }

        var sourceById = sources.ToDictionary(source => source.Id);
        var sourceIds = sourceById.Keys.ToList();

        var candidates = (await _database.KnowledgeChunks
                .Where(chunk => sourceIds.Contains(chunk.SourceId))
                .ToListAsync(cancellationToken))
            .Where(chunk =>
                sourceById.TryGetValue(chunk.SourceId, out var source)
                && chunk.SourceVersion == source.Version)
            .ToList();
        if (candidates.Count == 0)
        {
            return Array.Empty<KnowledgeChunkHit>();
        }

        var queryVector = await _embeddingProvider.EmbedAsync(query, cancellationToken);

        return candidates
            .Select(chunk => (chunk, Similarity: Cosine(queryVector, chunk.Embedding)))
            .Where(scored => !float.IsNaN(scored.Similarity))
            .OrderByDescending(scored => scored.Similarity)
            .ThenBy(scored => scored.chunk.Ordinal)
            .Take(maxResults)
            .Select(scored => ToHit(scored.chunk, sourceById[scored.chunk.SourceId], scored.Similarity, graphJoined: false))
            .ToList();
    }

    /// <summary>
    /// Traverses one hop of the chunk link graph around one chunk,
    /// both directions: the citing and cited clauses (Reference
    /// edges), the outline neighbours (Structural edges) and the
    /// obligation/party jump-link targets (the AGE mirror runs the
    /// same traversal as Cypher on the Z-13 rig). Neighbours of a
    /// superseded chunk are gone with its version, so the graph
    /// never answers from the old corpus either.
    /// </summary>
    /// <param name="chunkId">The chunk to walk one hop from.</param>
    public async Task<IReadOnlyList<KnowledgeChunkHit>> GetNeighborsAsync(
        Guid chunkId,
        CancellationToken cancellationToken = default)
    {
        var linkRows = await _database.ChunkLinks
            .Where(link => link.FromChunkId == chunkId || link.ToChunkId == chunkId)
            .ToListAsync(cancellationToken);

        var neighborIds = linkRows
            .Select(link => link.FromChunkId == chunkId ? link.ToChunkId : link.FromChunkId)
            .Where(id => id != chunkId)
            .Distinct()
            .ToList();
        if (neighborIds.Count == 0)
        {
            return Array.Empty<KnowledgeChunkHit>();
        }

        var neighbors = await _database.KnowledgeChunks
            .Where(chunk => neighborIds.Contains(chunk.Id))
            .ToListAsync(cancellationToken);
        if (neighbors.Count == 0)
        {
            return Array.Empty<KnowledgeChunkHit>();
        }

        var sourceIds = neighbors.Select(chunk => chunk.SourceId).Distinct().ToList();
        var sources = await _database.KnowledgeSources
            .Where(source => sourceIds.Contains(source.Id))
            .ToListAsync(cancellationToken);
        var sourceById = sources.ToDictionary(source => source.Id);

        var hits = new List<KnowledgeChunkHit>();
        foreach (var chunk in neighbors.OrderBy(chunk => chunk.Ordinal))
        {
            if (sourceById.TryGetValue(chunk.SourceId, out var source))
            {
                hits.Add(ToHit(chunk, source, similarity: 0f, graphJoined: true));
            }
        }

        return hits;
    }

    private static KnowledgeChunkHit ToHit(
        KnowledgeChunk chunk,
        KnowledgeSource source,
        float similarity,
        bool graphJoined)
        => new(
            chunk.Id,
            source.Id,
            source.SourceKey,
            source.Title,
            source.Kind,
            chunk.SourceVersion,
            chunk.Ordinal,
            chunk.Level,
            chunk.CleanTitle,
            chunk.Citation,
            chunk.Content,
            similarity,
            graphJoined);

    /// <summary>
    /// The cosine similarity of two vectors; a length mismatch or a
    /// zero vector scores zero (the pgvector cosine operator computes
    /// the same measure on the rig).
    /// </summary>
    private static float Cosine(float[] left, float[] right)
    {
        if (left.Length == 0 || right.Length == 0 || left.Length != right.Length)
        {
            return 0f;
        }

        var dot = 0f;
        var leftNorm = 0f;
        var rightNorm = 0f;
        for (var i = 0; i < left.Length; i++)
        {
            dot += left[i] * right[i];
            leftNorm += left[i] * left[i];
            rightNorm += right[i] * right[i];
        }

        if (leftNorm == 0f || rightNorm == 0f)
        {
            return 0f;
        }

        return dot / (MathF.Sqrt(leftNorm) * MathF.Sqrt(rightNorm));
    }
}
