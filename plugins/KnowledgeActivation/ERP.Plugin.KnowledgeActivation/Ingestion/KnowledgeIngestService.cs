using System.Security.Cryptography;
using System.Text;
using ERP.Plugin.KnowledgeActivation.Chunking;
using ERP.Plugin.KnowledgeActivation.Data;
using ERP.Plugin.KnowledgeActivation.Embedding;
using ERP.Plugin.KnowledgeActivation.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.KnowledgeActivation.Ingestion;

/// <summary>
/// The versioned ingestion service of the Knowledge Activation
/// module (TDS v3.0 section 9.3, milestone M24 part 2): ingests one
/// knowledge source through the structure-aware chunker and the
/// embedding provider, mirroring the proven Legaldesk ingestion
/// semantics. The content hash skips re-ingesting an unchanged
/// current version; a changed document ingests as the next version
/// and supersedes the previous version's chunks and links (the old
/// corpus never answers); the deletion sync marks sources whose key
/// left the live set Deleted and removes their corpus the same way,
/// so retrieval never cites a dead document. Every ingest writes its
/// audit row (IngestRun) with the superseded version and the chunk
/// count, and one SaveChanges persists the whole run, so a failed
/// ingest leaves the previous version intact. Refusals throw
/// <see cref="InvalidOperationException"/> naming the violated
/// rule; a blank or invalid value is an
/// <see cref="ArgumentException"/>. The service is pure domain
/// logic over the plugin's own schema: no file system, no HTTP, no
/// workflow coupling (the host drives it in part 4).
/// </summary>
public sealed class KnowledgeIngestService
{
    private readonly KnowledgeActivationDbContext _database;
    private readonly KnowledgeDocumentChunker _chunker;
    private readonly IEmbeddingProvider _embeddingProvider;

    public KnowledgeIngestService(
        KnowledgeActivationDbContext database,
        KnowledgeDocumentChunker chunker,
        IEmbeddingProvider embeddingProvider)
    {
        _database = database ?? throw new ArgumentNullException(nameof(database));
        _chunker = chunker ?? throw new ArgumentNullException(nameof(chunker));
        _embeddingProvider = embeddingProvider ?? throw new ArgumentNullException(nameof(embeddingProvider));
    }

    /// <summary>
    /// Ingests one knowledge source: unchanged content returns the
    /// current version's completed run; changed content ingests as
    /// the next version and supersedes the previous version's
    /// chunks and structural links; a deleted source reactivates on
    /// its next ingest.
    /// </summary>
    /// <param name="sourceKey">The stable business identifier of the source (for example legal.contract:{id}).</param>
    /// <param name="title">The display title of the source.</param>
    /// <param name="kind">The kind of corpus the source belongs to.</param>
    /// <param name="externalRef">The logical reference to the host's LegalContract row (milestone M16), when the source is a registered contract.</param>
    /// <param name="content">The document text to ingest.</param>
    /// <returns>The completed ingest run of the current version.</returns>
    /// <exception cref="ArgumentException">The source key, the title or the content is blank.</exception>
    /// <exception cref="InvalidOperationException">The document produced no chunks.</exception>
    public async Task<IngestRun> IngestAsync(
        string sourceKey,
        string title,
        KnowledgeSourceKind kind,
        Guid? externalRef,
        string content,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceKey))
        {
            throw new ArgumentException("The source key is required.", nameof(sourceKey));
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("The title is required.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException("The document content is required.", nameof(content));
        }

        var key = sourceKey.Trim();
        var contentHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)));

        var source = await _database.KnowledgeSources
            .FirstOrDefaultAsync(candidate => candidate.SourceKey == key, cancellationToken);

        // The Legaldesk fingerprint skip: an unchanged current version
        // does not re-ingest.
        if (source is not null
            && source.Status != KnowledgeSourceStatus.Deleted
            && string.Equals(source.ContentHash, contentHash, StringComparison.Ordinal))
        {
            var currentRun = await _database.IngestRuns
                .FirstOrDefaultAsync(run => run.SourceId == source.Id && run.SourceVersion == source.Version, cancellationToken);
            if (currentRun is not null)
            {
                return currentRun;
            }

            throw new InvalidOperationException(
                "The unchanged current version carries no ingest run; re-ingest with changed content.");
        }

        // Chunk first: an unchunkable document must not leave a run row
        // behind, and the previous version stays intact.
        var plans = await _chunker.ChunkAsync(content, key);
        if (plans.Count == 0)
        {
            throw new InvalidOperationException("The document produced no chunks.");
        }

        var now = DateTime.UtcNow;
        var supersededVersion = source is null ? (int?)null : source.Version;
        var version = (source?.Version ?? 0) + 1;

        if (source is null)
        {
            source = new KnowledgeSource
            {
                Id = Guid.NewGuid(),
                SourceKey = key,
                Title = title.Trim(),
                Kind = kind,
                ExternalRef = externalRef,
                Version = 0,
                Status = KnowledgeSourceStatus.Active,
            };
            _database.KnowledgeSources.Add(source);
        }
        else
        {
            // A re-ingested deleted source reactivates (the deletion sync
            // may have raced a re-added document).
            source.Status = KnowledgeSourceStatus.Active;
            source.Title = title.Trim();
            source.Kind = kind;
            source.ExternalRef = externalRef;
        }

        var run = new IngestRun
        {
            Id = Guid.NewGuid(),
            SourceId = source.Id,
            SourceVersion = version,
            StartedAt = now,
            CompletedAt = now,
            Status = IngestRunStatus.Completed,
            SupersededVersion = supersededVersion,
            ChunkCount = plans.Count,
            Message = string.Empty,
        };
        _database.IngestRuns.Add(run);

        // Persist the new corpus: chunks with embeddings, then the
        // structural edges of the chunker's outline (parent to child).
        var chunks = new Dictionary<Guid, KnowledgeChunk>(plans.Count);
        foreach (var plan in plans)
        {
            var heading = FirstNonBlank(plan.CleanTitle, plan.RawTitle, $"section {plan.Ordinal + 1}");
            var chunk = new KnowledgeChunk
            {
                Id = Guid.NewGuid(),
                SourceId = source.Id,
                SourceVersion = version,
                Ordinal = plan.Ordinal,
                Level = plan.Level,
                CleanTitle = Truncate(heading, 300),
                Keywords = Truncate(string.Join(";", plan.Keywords), 1000),
                Citation = Truncate($"{source.Title}, {heading}", 400),
                Content = plan.Content,
                // Heading-only chunks carry no body text (the outline lives
                // in the structural edges), so the embedding falls back to
                // the heading label; the heading chain of FirstNonBlank is
                // never blank.
                Embedding = await _embeddingProvider.EmbedAsync(
                    FirstNonBlank(plan.Content, heading),
                    cancellationToken),
            };
            chunks[plan.NodeId] = chunk;
            _database.KnowledgeChunks.Add(chunk);
        }

        foreach (var plan in plans)
        {
            if (plan.ParentNodeId is Guid parentId
                && plan.ParentNodeId != plan.NodeId
                && chunks.TryGetValue(parentId, out var parent))
            {
                _database.ChunkLinks.Add(new ChunkLink
                {
                    Id = Guid.NewGuid(),
                    FromChunkId = parent.Id,
                    ToChunkId = chunks[plan.NodeId].Id,
                    LinkKind = ChunkLinkKind.Structural,
                });
            }
        }

        // Supersede the previous version's corpus (the old chunks never
        // answer) and advance the source.
        if (supersededVersion is int oldVersion)
        {
            await RemoveCorpusAsync(source.Id, oldVersion, cancellationToken);
        }

        source.Version = version;
        source.ContentHash = contentHash;
        source.IngestedAt = now;

        await _database.SaveChangesAsync(cancellationToken);
        return run;
    }

    /// <summary>
    /// Synchronizes deletions against the live source key set, the
    /// Legaldesk deletion sync adapted to the module's versioned
    /// model: every active source whose key left the live set is
    /// marked Deleted and its whole corpus (all versions) is
    /// removed, chunks and links first so no edge dangles. Sources
    /// already Deleted stay untouched; the ingest runs remain as the
    /// audit trail. Returns the number of sources the sync deleted.
    /// </summary>
    /// <param name="liveSourceKeys">The source keys that still exist upstream.</param>
    public async Task<int> SynchronizeDeletedAsync(
        IReadOnlyCollection<string> liveSourceKeys,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(liveSourceKeys);

        var live = liveSourceKeys
            .Where(key => !string.IsNullOrWhiteSpace(key))
            .Select(key => key.Trim())
            .ToHashSet();

        var staleSources = await _database.KnowledgeSources
            .Where(candidate => candidate.Status != KnowledgeSourceStatus.Deleted && !live.Contains(candidate.SourceKey))
            .ToListAsync(cancellationToken);

        foreach (var stale in staleSources)
        {
            for (var version = 1; version <= stale.Version; version++)
            {
                await RemoveCorpusAsync(stale.Id, version, cancellationToken);
            }

            stale.Status = KnowledgeSourceStatus.Deleted;
        }

        if (staleSources.Count > 0)
        {
            await _database.SaveChangesAsync(cancellationToken);
        }

        return staleSources.Count;
    }

    /// <summary>
    /// Removes one version's corpus of one source: the chunk links
    /// that touch the version's chunks first, then the chunks
    /// themselves (the schema's Restrict FKs make the order
    /// mandatory).
    /// </summary>
    private async Task RemoveCorpusAsync(Guid sourceId, int version, CancellationToken cancellationToken)
    {
        var chunkIds = await _database.KnowledgeChunks
            .Where(chunk => chunk.SourceId == sourceId && chunk.SourceVersion == version)
            .Select(chunk => chunk.Id)
            .ToListAsync(cancellationToken);
        if (chunkIds.Count == 0)
        {
            return;
        }

        var touchingLinks = await _database.ChunkLinks
            .Where(link => chunkIds.Contains(link.FromChunkId) || chunkIds.Contains(link.ToChunkId))
            .ToListAsync(cancellationToken);
        _database.ChunkLinks.RemoveRange(touchingLinks);

        var chunks = await _database.KnowledgeChunks
            .Where(chunk => chunk.SourceId == sourceId && chunk.SourceVersion == version)
            .ToListAsync(cancellationToken);
        _database.KnowledgeChunks.RemoveRange(chunks);
    }

    private static string FirstNonBlank(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value.Trim();
            }
        }

        return string.Empty;
    }

    private static string Truncate(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];
}
