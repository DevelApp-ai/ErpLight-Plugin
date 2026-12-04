using ERP.Plugin.HR.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.HR.Data;

/// <summary>
/// Persistence context of the HR plugin (TDS v2.0 §4.3, milestone M8): one
/// PostgreSQL schema (<c>hr</c>) owned by the plugin, covering the DMR 9-x
/// HR entities. Restrict delete behavior so employments, pay checks and
/// positions never cascade unexpectedly. Cross-plugin references (party) are
/// logical Guids, never FKs across schemas.
/// </summary>
public class HrDbContext : DbContext
{
    public HrDbContext(DbContextOptions<HrDbContext> options)
        : base(options)
    {
    }

    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Employment> Employments => Set<Employment>();
    public DbSet<PayCheck> PayChecks => Set<PayCheck>();
    public DbSet<PartySkill> PartySkills => Set<PartySkill>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("hr");

        modelBuilder.Entity<Employee>(entity =>
        {
            entity.Property(employee => employee.EmployeeNumber).HasMaxLength(32);
            entity.HasIndex(employee => employee.EmployeeNumber).IsUnique();
        });

        modelBuilder.Entity<Position>(entity =>
        {
            entity.Property(position => position.PositionTitle).HasMaxLength(100);
            entity.Property(position => position.Description).HasMaxLength(2000);
        });

        modelBuilder.Entity<Employment>(entity =>
        {
            entity.HasOne<Employee>()
                .WithMany()
                .HasForeignKey(employment => employment.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Position>()
                .WithMany()
                .HasForeignKey(employment => employment.PositionId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PayCheck>(entity =>
        {
            entity.Property(check => check.CheckNumber).HasMaxLength(32);
            entity.HasIndex(check => check.CheckNumber).IsUnique();
            entity.HasOne<Employee>()
                .WithMany()
                .HasForeignKey(check => check.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<PartySkill>(entity =>
        {
            entity.Property(skill => skill.SkillName).HasMaxLength(100);
            entity.Property(skill => skill.Description).HasMaxLength(2000);
        });
    }
}
