using ERP.Plugin.KnowledgeActivation.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.KnowledgeActivation.Data;

/// <summary>
/// Persistence context of the Knowledge Activation plugin (TDS
/// v3.0 sections 6.9 and 9.3, milestone M24): one PostgreSQL schema
/// (<c>knowledgeactivation</c>) owned by the plugin, covering the
/// versioned knowledge sources, their structure-aware chunks with
/// embeddings (provider-native real[] storage, the pgvector upgrade
/// recorded as the column comment for the Z-13 rig), the
/// clause-level chunk links (the relational mirror of the Apache
/// AGE edges) and the ingest runs.
/// Cross-plugin references (the host's LegalContract and obligation
/// registers, the Party schema) are logical Guids, never FKs across
/// schemas; the schema-internal FKs are the chunk to its source, the
/// link to its two chunks and the run to its source, all with
/// Restrict delete behavior so no parent row ever deletes out from
/// under its children.
/// </summary>
public class KnowledgeActivationDbContext : DbContext
{
    /// <summary>
    /// The pgvector upgrade recorded as the Embedding column comment: the
    /// Z-13 rig ALTERs the column to vector(1024) with an HNSW
    /// vector_cosine_ops index once the extension is live; the
    /// provider-native real[] storage serves every PostgreSQL meanwhile
    /// (the milestone M16 InMemory-safe annotation pattern).
    /// </summary>
    public const string PgvectorUpgradeComment =
        "pgvector upgrade (Z-13 rig backlog): ALTER COLUMN \"Embedding\" TYPE vector(1024), HNSW index (vector_cosine_ops); provider-native real[] meanwhile (M24).";

    public KnowledgeActivationDbContext(DbContextOptions<KnowledgeActivationDbContext> options)
        : base(options)
    {
    }

    public DbSet<KnowledgeSource> KnowledgeSources => Set<KnowledgeSource>();
    public DbSet<KnowledgeChunk> KnowledgeChunks => Set<KnowledgeChunk>();
    public DbSet<ChunkLink> ChunkLinks => Set<ChunkLink>();
    public DbSet<IngestRun> IngestRuns => Set<IngestRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("knowledgeactivation");

        modelBuilder.Entity<KnowledgeSource>(entity =>
        {
            entity.ToTable("KnowledgeSource");
            entity.Property(source => source.SourceKey).HasMaxLength(200);
            entity.HasIndex(source => source.SourceKey).IsUnique();
            entity.Property(source => source.Title).HasMaxLength(300);
            entity.HasIndex(source => source.ExternalRef);
            entity.Property(source => source.ContentHash).HasMaxLength(64);
            entity.HasIndex(source => source.ContentHash);
            entity.HasIndex(source => source.Status);
        });

        modelBuilder.Entity<KnowledgeChunk>(entity =>
        {
            entity.ToTable("KnowledgeChunk");

            // Embedding storage (the milestone M16 InMemory-safe annotation
            // pattern): the chunk embedding stays on the provider-native
            // real[] array, which works on any PostgreSQL, InMemory and CI
            // included; the pgvector upgrade (ALTER COLUMN to vector(1024)
            // with an HNSW vector_cosine_ops index) is recorded as the
            // column comment (see <see cref="PgvectorUpgradeComment"/>) and
            // lands on the Z-13 rig, where Apache AGE mirrors the ChunkLink
            // rows too. Retrieval (part 3) computes cosine similarity over
            // the float[] in memory meanwhile.
            entity.Property(chunk => chunk.Embedding).HasComment(PgvectorUpgradeComment);

            entity.Property(chunk => chunk.CleanTitle).HasMaxLength(300);
            entity.Property(chunk => chunk.Keywords).HasMaxLength(1000);
            entity.Property(chunk => chunk.Citation).HasMaxLength(400);
            entity.HasIndex(chunk => new { chunk.SourceId, chunk.SourceVersion, chunk.Ordinal }).IsUnique();
            entity.HasOne<KnowledgeSource>()
                .WithMany()
                .HasForeignKey(chunk => chunk.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ChunkLink>(entity =>
        {
            entity.ToTable("ChunkLink");
            entity.HasIndex(link => new { link.FromChunkId, link.ToChunkId, link.LinkKind }).IsUnique();
            entity.HasIndex(link => link.ToChunkId);
            entity.HasIndex(link => link.ExternalRef);
            entity.HasOne<KnowledgeChunk>()
                .WithMany()
                .HasForeignKey(link => link.FromChunkId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<KnowledgeChunk>()
                .WithMany()
                .HasForeignKey(link => link.ToChunkId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<IngestRun>(entity =>
        {
            entity.ToTable("IngestRun");
            entity.HasIndex(run => new { run.SourceId, run.SourceVersion }).IsUnique();
            entity.Property(run => run.Message).HasMaxLength(1000);
            entity.HasOne<KnowledgeSource>()
                .WithMany()
                .HasForeignKey(run => run.SourceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
