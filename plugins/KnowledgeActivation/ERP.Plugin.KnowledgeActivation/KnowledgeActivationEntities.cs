using ERP.SharedKernel.Entities;

namespace ERP.Plugin.KnowledgeActivation.Entities;

/// <summary>
/// One ingested knowledge source (TDS v3.0 sections 6.9 and 9.3,
/// milestone M24): one contract, policy, SOP or schema document of
/// the company corpus, ingested through the Legaldesk-derived
/// pipeline into structure-aware chunks. Contracts come first: the
/// contract register itself stays in the host's legal schema
/// (milestone M16), and this row carries a logical
/// <see cref="KnowledgeSource.ExternalRef"/> Guid to that register,
/// never an FK across schemas, so the host stays the source of
/// truth. Versioned ingest supersedes the previous version's chunks
/// and the deletion sync marks removed sources
/// <see cref="KnowledgeSourceStatus.Deleted"/> so retrieval never
/// cites a dead document.
/// </summary>
public class KnowledgeSource : Entity
{
    /// <summary>Stable business identifier of the source (for example legal.contract:{id} or docs/sop-42.md).</summary>
    public string SourceKey { get; set; } = string.Empty;

    /// <summary>The display title of the source.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>The kind of corpus the source belongs to.</summary>
    public KnowledgeSourceKind Kind { get; set; } = KnowledgeSourceKind.Contract;

    /// <summary>Logical reference to the host's LegalContract row (milestone M16), when the source is a registered contract.</summary>
    public Guid? ExternalRef { get; set; }

    /// <summary>SHA-256 content hash of the last ingested revision, for change detection.</summary>
    public string ContentHash { get; set; } = string.Empty;

    /// <summary>The active version of the source, one or more, incremented by each re-ingest.</summary>
    public int Version { get; set; }

    /// <summary>The lifecycle state of the source.</summary>
    public KnowledgeSourceStatus Status { get; set; } = KnowledgeSourceStatus.Active;

    /// <summary>The UTC time of the last completed ingest.</summary>
    public DateTime IngestedAt { get; set; }
}

/// <summary>
/// Kinds of corpus a knowledge source can belong to (TDS v3.0
/// section 9.3: contracts first, then policies, SOPs and the
/// schema-aware chunks of entity data).
/// </summary>
public enum KnowledgeSourceKind
{
    Contract,
    Policy,
    Sop,
    Schema,
    Manual
}

/// <summary>Lifecycle states of a knowledge source.</summary>
public enum KnowledgeSourceStatus
{
    Active,
    Superseded,
    Deleted
}

/// <summary>
/// One structure-aware chunk of one knowledge source version (TDS
/// v3.0 section 9.3, milestone M24): produced by the
/// MarkdownStructureChunker-derived domain chunker, carrying its
/// position in the document outline, its citation label and its
/// embedding vector. The embedding stays on the provider-native
/// real[] storage (InMemory-safe; the pgvector vector(1024) upgrade
/// with its HNSW index is recorded as the column comment and lands
/// on the Z-13 rig, the milestone M16 annotation pattern).
/// </summary>
public class KnowledgeChunk : Entity
{
    /// <summary>The source this chunk belongs to (knowledgeactivation schema FK).</summary>
    public Guid SourceId { get; set; }

    /// <summary>The source version this chunk belongs to, one or more.</summary>
    public int SourceVersion { get; set; }

    /// <summary>The position of the chunk in its source version, zero or more, strictly increasing.</summary>
    public int Ordinal { get; set; }

    /// <summary>The outline depth of the chunk (one for top-level sections, deeper for subsections).</summary>
    public int Level { get; set; }

    /// <summary>The cleaned section title of the chunk (for example "Liability").</summary>
    public string CleanTitle { get; set; } = string.Empty;

    /// <summary>The semicolon-joined keywords of the chunk.</summary>
    public string Keywords { get; set; } = string.Empty;

    /// <summary>The citation label of the chunk (for example "Contract ACME-2026-001, section 5").</summary>
    public string Citation { get; set; } = string.Empty;

    /// <summary>The chunk text.</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// The embedding vector of the chunk content, stored as the
    /// provider-native real[] array (works on any PostgreSQL, InMemory
    /// and CI included); the pgvector vector(1024) upgrade with its HNSW
    /// index is recorded as the column comment and lands on the Z-13 rig.
    /// </summary>
    public float[] Embedding { get; set; } = Array.Empty<float>();
}

/// <summary>
/// One clause-level graph edge between two chunks (TDS v3.0
/// section 9.3, milestone M24): the relational mirror of the Apache
/// AGE edge, kept in plain rows so the plugin schema stays
/// testable everywhere; the AGE property graph mirrors these rows
/// on the Z-13 rig. Structural edges carry the document outline,
/// reference edges connect citing text, and the obligation and
/// party edges jump-link a clause into the host's obligation
/// register and Party schema through the logical
/// <see cref="ChunkLink.ExternalRef"/>.
/// </summary>
public class ChunkLink : Entity
{
    /// <summary>The chunk the edge departs from (knowledgeactivation schema FK).</summary>
    public Guid FromChunkId { get; set; }

    /// <summary>The chunk the edge arrives at (knowledgeactivation schema FK).</summary>
    public Guid ToChunkId { get; set; }

    /// <summary>The kind of edge.</summary>
    public ChunkLinkKind LinkKind { get; set; } = ChunkLinkKind.Structural;

    /// <summary>Logical reference into the host (an obligation or party row), for the jump links; never an FK across schemas.</summary>
    public Guid? ExternalRef { get; set; }
}

/// <summary>Kinds of edge between two chunks.</summary>
public enum ChunkLinkKind
{
    /// <summary>Outline edge: the to-chunk is a subsection of the from-chunk.</summary>
    Structural,

    /// <summary>Reference edge: the from-chunk cites the to-chunk.</summary>
    Reference,

    /// <summary>Obligation edge: the clause feeds a host obligation (ExternalRef).</summary>
    Obligation,

    /// <summary>Party edge: the clause names a host party (ExternalRef).</summary>
    Party
}

/// <summary>
/// One ingestion run of one knowledge source version (TDS v3.0
/// section 9.3, milestone M24): the audit row the versioned ingest
/// writes before and after superseding the previous version,
/// mirroring the Legaldesk ingest bookkeeping. A run that
/// supersedes a previous version records it; the deletion sync
/// marks the source Deleted and completes the run.
/// </summary>
public class IngestRun : Entity
{
    /// <summary>The source this run ingested (knowledgeactivation schema FK).</summary>
    public Guid SourceId { get; set; }

    /// <summary>The source version this run produced, one or more.</summary>
    public int SourceVersion { get; set; }

    /// <summary>The UTC time the run started.</summary>
    public DateTime StartedAt { get; set; }

    /// <summary>The UTC time the run completed, when it did.</summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>The outcome of the run.</summary>
    public IngestRunStatus Status { get; set; } = IngestRunStatus.Running;

    /// <summary>The version this run superseded, when it did.</summary>
    public int? SupersededVersion { get; set; }

    /// <summary>The number of chunks the run wrote.</summary>
    public int ChunkCount { get; set; }

    /// <summary>The human-readable note of the run (an error message when the run failed).</summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>Outcomes of one ingestion run.</summary>
public enum IngestRunStatus
{
    Running,
    Completed,
    Failed
}
