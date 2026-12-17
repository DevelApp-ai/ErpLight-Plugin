using ERP.Plugin.Telecommunications.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Telecommunications.Data;

/// <summary>
/// Persistence context of the Telecommunications plugin (TDS v3.0
/// section 7, milestone M22): one PostgreSQL schema
/// (<c>telecommunications</c>) owned by the plugin, covering the
/// TMF-shaped product catalog and ordering entities. Cross-plugin
/// references (the customer Party) are logical Guids, never FKs across
/// schemas; the schema-internal FKs are the offering to its
/// specification and the order item to its order and offering, all
/// with Restrict delete behavior so no parent row ever deletes out
/// from under its children.
/// </summary>
public class TelecommunicationsDbContext : DbContext
{
    public TelecommunicationsDbContext(DbContextOptions<TelecommunicationsDbContext> options)
        : base(options)
    {
    }

    public DbSet<ProductSpecification> ProductSpecifications => Set<ProductSpecification>();
    public DbSet<ProductOffering> ProductOfferings => Set<ProductOffering>();
    public DbSet<ProductOrder> ProductOrders => Set<ProductOrder>();
    public DbSet<ProductOrderItem> ProductOrderItems => Set<ProductOrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("telecommunications");

        modelBuilder.Entity<ProductSpecification>(entity =>
        {
            entity.ToTable("ProductSpecification");
            entity.Property(specification => specification.SpecificationNumber).HasMaxLength(32);
            entity.HasIndex(specification => specification.SpecificationNumber).IsUnique();
            entity.Property(specification => specification.Name).HasMaxLength(200);
            entity.Property(specification => specification.Description).HasMaxLength(1000);
        });

        modelBuilder.Entity<ProductOffering>(entity =>
        {
            entity.ToTable("ProductOffering");
            entity.Property(offering => offering.OfferingNumber).HasMaxLength(32);
            entity.HasIndex(offering => offering.OfferingNumber).IsUnique();
            entity.Property(offering => offering.Name).HasMaxLength(200);
            entity.HasIndex(offering => offering.SpecificationId);
            entity.HasOne<ProductSpecification>()
                .WithMany()
                .HasForeignKey(offering => offering.SpecificationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ProductOrder>(entity =>
        {
            entity.ToTable("ProductOrder");
            entity.Property(order => order.OrderNumber).HasMaxLength(32);
            entity.HasIndex(order => order.OrderNumber).IsUnique();
            entity.HasIndex(order => order.CustomerPartyId);
        });

        modelBuilder.Entity<ProductOrderItem>(entity =>
        {
            entity.ToTable("ProductOrderItem");
            entity.HasIndex(item => item.OrderId);
            entity.HasIndex(item => item.OfferingId);
            entity.HasOne<ProductOrder>()
                .WithMany()
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<ProductOffering>()
                .WithMany()
                .HasForeignKey(item => item.OfferingId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
