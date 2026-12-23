using ERP.Plugin.ECommerce.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.ECommerce.Data;

/// <summary>
/// Persistence context of the E-Commerce plugin (TDS v3.0 section 7,
/// milestone M23): one PostgreSQL schema (<c>ecommerce</c>) owned by
/// the plugin, covering the GS1-anchored catalog, trading party and
/// commerce order entities. Cross-plugin references (the trading
/// organization Party) are logical Guids, never FKs across schemas;
/// the schema-internal FKs are the order to its buyer and seller
/// trading parties and the order line to its order and catalog item,
/// all with Restrict delete behavior so no parent row ever deletes
/// out from under its children.
/// </summary>
public class ECommerceDbContext : DbContext
{
    public ECommerceDbContext(DbContextOptions<ECommerceDbContext> options)
        : base(options)
    {
    }

    public DbSet<CatalogItem> CatalogItems => Set<CatalogItem>();
    public DbSet<TradingParty> TradingParties => Set<TradingParty>();
    public DbSet<CommerceOrder> CommerceOrders => Set<CommerceOrder>();
    public DbSet<CommerceOrderItem> CommerceOrderItems => Set<CommerceOrderItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("ecommerce");

        modelBuilder.Entity<CatalogItem>(entity =>
        {
            entity.ToTable("CatalogItem");
            entity.Property(item => item.ItemNumber).HasMaxLength(32);
            entity.HasIndex(item => item.ItemNumber).IsUnique();
            entity.Property(item => item.Gtin).HasMaxLength(14);
            entity.HasIndex(item => item.Gtin);
            entity.Property(item => item.Name).HasMaxLength(200);
            entity.Property(item => item.Description).HasMaxLength(1000);
        });

        modelBuilder.Entity<TradingParty>(entity =>
        {
            entity.ToTable("TradingParty");
            entity.Property(party => party.PartyGln).HasMaxLength(13);
            entity.HasIndex(party => party.PartyGln).IsUnique();
            entity.Property(party => party.Name).HasMaxLength(200);
            entity.HasIndex(party => party.PartyId);
        });

        modelBuilder.Entity<CommerceOrder>(entity =>
        {
            entity.ToTable("CommerceOrder");
            entity.Property(order => order.OrderNumber).HasMaxLength(32);
            entity.HasIndex(order => order.OrderNumber).IsUnique();
            entity.HasIndex(order => order.BuyerTradingPartyId);
            entity.HasIndex(order => order.SellerTradingPartyId);
            entity.HasOne<TradingParty>()
                .WithMany()
                .HasForeignKey(order => order.BuyerTradingPartyId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<TradingParty>()
                .WithMany()
                .HasForeignKey(order => order.SellerTradingPartyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<CommerceOrderItem>(entity =>
        {
            entity.ToTable("CommerceOrderItem");
            entity.HasIndex(line => line.OrderId);
            entity.HasIndex(line => line.CatalogItemId);
            entity.HasOne<CommerceOrder>()
                .WithMany()
                .HasForeignKey(line => line.OrderId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<CatalogItem>()
                .WithMany()
                .HasForeignKey(line => line.CatalogItemId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
