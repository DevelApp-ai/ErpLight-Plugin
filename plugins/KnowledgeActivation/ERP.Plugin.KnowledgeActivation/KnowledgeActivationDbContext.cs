using ERP.Plugin.KnowledgeActivation.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.KnowledgeActivation.Data;

/// <summary>
/// Persistence context of the Knowledge Activation plugin (TDS
/// v3.0 sections 6.9 and 9.3, milestone M24): one PostgreSQL schema
/// (<c>knowledgeactivation</c>) owned by the plugin, covering the
/// versioned knowledge sources, their structure-aware chunks with
/// pgvector-annotated embeddings, the clause-level chunk links (the
/// relational mirror of the Apache AGE edges) and the ingest runs.
/// Cross-plugin references (the host's LegalContract and obligation
/// registers, the Party schema) are logical Guids, never FKs across
/// schemas; the schema-internal FKs are the chunk to its source, the
/// link to its two chunks and the run to its source, all with
/// Restrict delete behavior so no parent row ever deletes out from
/// under its children.
/// </summary>
public class KnowledgeActivationDbContext : DbContext
{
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

            // pgvector annotation (the milestone M16 InMemory-safe
            // pattern): the column carries the pgvector vector type of
            // the multilingual-e5-large width; the InMemory provider
            // ignores the column-type annotation, so model inspection and
            // CI stay green, and the real extension and its HNSW index
            // are exercised on the Z-13 rig.
            entity.Property(chunk => chunk.Embedding).HasColumnType("vector(1024)");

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
