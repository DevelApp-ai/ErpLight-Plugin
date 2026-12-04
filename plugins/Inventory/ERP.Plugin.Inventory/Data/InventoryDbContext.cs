using ERP.Plugin.Inventory.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Inventory.Data;

/// <summary>
/// Persistence context of the Inventory plugin (TDS v2.0 §4.3, milestone M8):
/// one PostgreSQL schema (<c>inventory</c>) owned by the plugin, covering the
/// shipment (DMR 5-x) entities. Restrict delete behavior on shared
/// principals; Cascade only for shipment line items. Cross-plugin references
/// (party, products) are logical Guids, never FKs across schemas.
/// </summary>
public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
        : base(options)
    {
    }

    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentItem> ShipmentItems => Set<ShipmentItem>();
    public DbSet<BillOfLading> BillsOfLading => Set<BillOfLading>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<ItemIssuance> ItemIssuances => Set<ItemIssuance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("inventory");

        modelBuilder.Entity<Shipment>(entity =>
        {
            entity.Property(shipment => shipment.ShipmentNumber).HasMaxLength(32);
            entity.HasIndex(shipment => shipment.ShipmentNumber).IsUnique();
            entity.Property(shipment => shipment.Carrier).HasMaxLength(100);
            entity.Property(shipment => shipment.TrackingNumber).HasMaxLength(64);
        });

        // Shipment lines cascade with their shipment.
        modelBuilder.Entity<ShipmentItem>(entity =>
        {
            entity.HasOne<Shipment>()
                .WithMany()
                .HasForeignKey(item => item.ShipmentId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.Property(item => item.Description).HasMaxLength(2000);
        });

        modelBuilder.Entity<BillOfLading>(entity =>
        {
            entity.Property(bill => bill.BillOfLadingNumber).HasMaxLength(32);
            entity.HasIndex(bill => bill.BillOfLadingNumber).IsUnique();
            entity.Property(bill => bill.CarrierName).HasMaxLength(100);
            entity.HasOne<Shipment>()
                .WithMany()
                .HasForeignKey(bill => bill.ShipmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.Property(item => item.SerialNumber).HasMaxLength(64);
            entity.Property(item => item.BinLocation).HasMaxLength(32);
        });

        modelBuilder.Entity<ItemIssuance>(entity =>
        {
            entity.HasOne<InventoryItem>()
                .WithMany()
                .HasForeignKey(issuance => issuance.InventoryItemId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Shipment>()
                .WithMany()
                .HasForeignKey(issuance => issuance.ShipmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
