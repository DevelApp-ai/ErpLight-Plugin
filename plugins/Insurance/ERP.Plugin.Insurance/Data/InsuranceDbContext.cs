using ERP.Plugin.Insurance.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Insurance.Data;

/// <summary>
/// Persistence context of the Insurance plugin (TDS v3.0 section 7,
/// milestone M20): one PostgreSQL schema (<c>insurance</c>) owned by
/// the plugin, covering the policy, claim and claim-item entities of
/// the insurance model. Cross-plugin references (Party parties) are
/// logical Guids, never FKs across schemas; the schema-internal FKs
/// are the claim to its policy and the claim item to its claim, both
/// with Restrict delete behavior so no parent row ever deletes out
/// from under its children.
/// </summary>
public class InsuranceDbContext : DbContext
{
    public InsuranceDbContext(DbContextOptions<InsuranceDbContext> options)
        : base(options)
    {
    }

    public DbSet<InsurancePolicy> Policies => Set<InsurancePolicy>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<ClaimItem> ClaimItems => Set<ClaimItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("insurance");

        modelBuilder.Entity<InsurancePolicy>(entity =>
        {
            entity.ToTable("InsurancePolicy");
            entity.Property(policy => policy.PolicyNumber).HasMaxLength(32);
            entity.HasIndex(policy => policy.PolicyNumber).IsUnique();
            entity.Property(policy => policy.ProductLine).HasMaxLength(64);
        });

        modelBuilder.Entity<Claim>(entity =>
        {
            entity.ToTable("Claim");
            entity.Property(claim => claim.ClaimNumber).HasMaxLength(32);
            entity.HasIndex(claim => claim.ClaimNumber).IsUnique();
            entity.HasIndex(claim => claim.InsurancePolicyId);
            entity.HasOne<InsurancePolicy>()
                .WithMany()
                .HasForeignKey(claim => claim.InsurancePolicyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ClaimItem>(entity =>
        {
            entity.ToTable("ClaimItem");
            entity.Property(item => item.Description).HasMaxLength(2000);
            entity.HasIndex(item => item.ClaimId);
            entity.HasOne<Claim>()
                .WithMany()
                .HasForeignKey(item => item.ClaimId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
