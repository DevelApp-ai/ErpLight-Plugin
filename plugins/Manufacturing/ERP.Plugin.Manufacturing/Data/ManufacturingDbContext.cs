using ERP.Plugin.Manufacturing.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Manufacturing.Data;

/// <summary>
/// Persistence context of the Manufacturing plugin (TDS v3.0 section 7,
/// milestone M19): one PostgreSQL schema (<c>manufacturing</c>) owned by
/// the plugin, covering the equipment, material-definition,
/// production-schedule and production-performance entities of the ISA-95
/// levels 3-4 production model. Cross-plugin references (Projects work
/// efforts) are logical Guids, never FKs across schemas; the
/// schema-internal FKs are the schedule to its equipment and material
/// and the performance to its schedule, all with Restrict delete
/// behavior so nothing deletes out from under a live plan.
/// </summary>
public class ManufacturingDbContext : DbContext
{
    public ManufacturingDbContext(DbContextOptions<ManufacturingDbContext> options)
        : base(options)
    {
    }

    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<MaterialDefinition> MaterialDefinitions => Set<MaterialDefinition>();
    public DbSet<ProductionSchedule> ProductionSchedules => Set<ProductionSchedule>();
    public DbSet<ProductionPerformance> ProductionPerformances => Set<ProductionPerformance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("manufacturing");

        modelBuilder.Entity<Equipment>(entity =>
        {
            entity.ToTable("Equipment");
            entity.Property(equipment => equipment.EquipmentNumber).HasMaxLength(32);
            entity.HasIndex(equipment => equipment.EquipmentNumber).IsUnique();
            entity.Property(equipment => equipment.EquipmentClassCode).HasMaxLength(64);
        });

        modelBuilder.Entity<MaterialDefinition>(entity =>
        {
            entity.ToTable("MaterialDefinition");
            entity.Property(material => material.MaterialNumber).HasMaxLength(32);
            entity.HasIndex(material => material.MaterialNumber).IsUnique();
            entity.Property(material => material.UnitOfMeasure).HasMaxLength(8);
            entity.Property(material => material.Description).HasMaxLength(2000);
        });

        modelBuilder.Entity<ProductionSchedule>(entity =>
        {
            entity.ToTable("ProductionSchedule");
            entity.Property(schedule => schedule.ScheduleNumber).HasMaxLength(32);
            entity.HasIndex(schedule => schedule.ScheduleNumber).IsUnique();
            entity.HasIndex(schedule => schedule.EquipmentId);
            entity.HasIndex(schedule => schedule.MaterialDefinitionId);
            entity.HasOne<Equipment>()
                .WithMany()
                .HasForeignKey(schedule => schedule.EquipmentId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<MaterialDefinition>()
                .WithMany()
                .HasForeignKey(schedule => schedule.MaterialDefinitionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductionPerformance>(entity =>
        {
            entity.ToTable("ProductionPerformance");
            entity.Property(performance => performance.PerformanceNumber).HasMaxLength(32);
            entity.HasIndex(performance => performance.PerformanceNumber).IsUnique();
            entity.HasIndex(performance => performance.ProductionScheduleId);
            entity.HasOne<ProductionSchedule>()
                .WithMany()
                .HasForeignKey(performance => performance.ProductionScheduleId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
