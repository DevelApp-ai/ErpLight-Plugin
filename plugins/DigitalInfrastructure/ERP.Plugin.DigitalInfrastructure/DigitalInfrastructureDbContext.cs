using ERP.Plugin.DigitalInfrastructure.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.DigitalInfrastructure.Data;

/// <summary>
/// Persistence context of the Digital Infrastructure plugin (TDS
/// v3.0 section 7, milestone M22): one PostgreSQL schema
/// (<c>digitalinfrastructure</c>) owned by the plugin, covering the
/// hosted tenant, subscription, resource pool, service level
/// agreement and FinOps cost-allocation entities. Cross-plugin
/// references (the hosted organization Party) are logical Guids,
/// never FKs across schemas; the schema-internal FKs are the
/// subscription to its tenant and the cost-allocation rule to its
/// pool and tenant, all with Restrict delete behavior so no parent
/// row ever deletes out from under its children.
/// </summary>
public class DigitalInfrastructureDbContext : DbContext
{
    public DigitalInfrastructureDbContext(DbContextOptions<DigitalInfrastructureDbContext> options)
        : base(options)
    {
    }

    public DbSet<HostedTenant> HostedTenants => Set<HostedTenant>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<ResourcePool> ResourcePools => Set<ResourcePool>();
    public DbSet<ServiceLevelAgreement> ServiceLevelAgreements => Set<ServiceLevelAgreement>();
    public DbSet<CostAllocationRule> CostAllocationRules => Set<CostAllocationRule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("digitalinfrastructure");

        modelBuilder.Entity<HostedTenant>(entity =>
        {
            entity.ToTable("HostedTenant");
            entity.Property(tenant => tenant.TenantNumber).HasMaxLength(32);
            entity.HasIndex(tenant => tenant.TenantNumber).IsUnique();
            entity.Property(tenant => tenant.Name).HasMaxLength(200);
            entity.HasIndex(tenant => tenant.PartyId);
        });

        modelBuilder.Entity<Subscription>(entity =>
        {
            entity.ToTable("Subscription");
            entity.Property(subscription => subscription.SubscriptionNumber).HasMaxLength(32);
            entity.HasIndex(subscription => subscription.SubscriptionNumber).IsUnique();
            entity.Property(subscription => subscription.PlanName).HasMaxLength(200);
            entity.HasIndex(subscription => subscription.TenantId);
            entity.HasOne<HostedTenant>()
                .WithMany()
                .HasForeignKey(subscription => subscription.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ResourcePool>(entity =>
        {
            entity.ToTable("ResourcePool");
            entity.Property(pool => pool.PoolNumber).HasMaxLength(32);
            entity.HasIndex(pool => pool.PoolNumber).IsUnique();
            entity.Property(pool => pool.Name).HasMaxLength(200);
            entity.Property(pool => pool.Unit).HasMaxLength(32);
        });

        modelBuilder.Entity<ServiceLevelAgreement>(entity =>
        {
            entity.ToTable("ServiceLevelAgreement");
            entity.Property(agreement => agreement.SlaNumber).HasMaxLength(32);
            entity.HasIndex(agreement => agreement.SlaNumber).IsUnique();
            entity.Property(agreement => agreement.Name).HasMaxLength(200);
            entity.Property(agreement => agreement.MetricName).HasMaxLength(100);
            entity.Property(agreement => agreement.MeasurementWindow).HasMaxLength(32);
        });

        modelBuilder.Entity<CostAllocationRule>(entity =>
        {
            entity.ToTable("CostAllocationRule");
            entity.Property(rule => rule.RuleNumber).HasMaxLength(32);
            entity.HasIndex(rule => rule.RuleNumber).IsUnique();
            entity.HasIndex(rule => rule.PoolId);
            entity.HasIndex(rule => rule.TenantId);
            entity.HasOne<ResourcePool>()
                .WithMany()
                .HasForeignKey(rule => rule.PoolId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<HostedTenant>()
                .WithMany()
                .HasForeignKey(rule => rule.TenantId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
