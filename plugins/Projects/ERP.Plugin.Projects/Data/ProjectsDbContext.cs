using ERP.Plugin.Projects.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Projects.Data;

/// <summary>
/// Persistence context of the Projects plugin (TDS v2.0 §4.3, milestone M8):
/// one PostgreSQL schema (<c>projects</c>) owned by the plugin, covering the
/// work-effort (DMR 6-x) entities, with table-per-hierarchy for the
/// WorkEffort base type and Restrict delete behavior so efforts and logged
/// time never fan out cascades. Cross-plugin references (party) are logical
/// Guids, never FKs across schemas.
/// </summary>
public class ProjectsDbContext : DbContext
{
    public ProjectsDbContext(DbContextOptions<ProjectsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Phase> Phases => Set<Phase>();
    public DbSet<Activity> Activities => Set<Activity>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("projects");

        // TPH: Project/Phase/Activity share the WorkEffort table.
        modelBuilder.Entity<WorkEffort>(entity =>
        {
            entity.ToTable("WorkEffort");
            entity.Property(effort => effort.WorkEffortNumber).HasMaxLength(32);
            entity.HasIndex(effort => effort.WorkEffortNumber).IsUnique();
            entity.Property(effort => effort.WorkEffortName).HasMaxLength(200);
            entity.Property(effort => effort.Description).HasMaxLength(2000);
            entity.HasOne<WorkEffort>()
                .WithMany()
                .HasForeignKey(effort => effort.ParentWorkEffortId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TimeEntry>(entity =>
        {
            entity.Property(entry => entry.Notes).HasMaxLength(2000);
            entity.HasOne<WorkEffort>()
                .WithMany()
                .HasForeignKey(entry => entry.WorkEffortId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
