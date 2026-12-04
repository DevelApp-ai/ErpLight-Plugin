using ERP.Plugin.Orders.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Orders.Data;

/// <summary>
/// Persistence context of the Orders plugin (TDS v2.0 §4.3, milestone M7):
/// one PostgreSQL schema (<c>orders</c>) owned by the plugin, table-per-
/// hierarchy for the Order base type. Cross-plugin references (customer,
/// supplier, product) stay logical Guids by design - plugins never share
/// foreign keys across schemas.
/// </summary>
public class OrdersDbContext : DbContext
{
    public OrdersDbContext(DbContextOptions<OrdersDbContext> options)
        : base(options)
    {
    }

    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<Agreement> Agreements => Set<Agreement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("orders");

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Order");
            entity.Property(order => order.OrderNumber).HasMaxLength(32);
            entity.HasIndex(order => order.OrderNumber).IsUnique();
        });

        modelBuilder.Entity<SalesOrder>(entity =>
            entity.Property(salesOrder => salesOrder.SalesChannel).HasMaxLength(50));

        // Single foreign key in the table: cascade is safe here.
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasOne<Order>()
                .WithMany()
                .HasForeignKey(item => item.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Quote>(entity =>
        {
            entity.Property(quote => quote.QuoteNumber).HasMaxLength(32);
            entity.HasIndex(quote => quote.QuoteNumber).IsUnique();
        });

        modelBuilder.Entity<Agreement>(entity =>
        {
            entity.Property(agreement => agreement.AgreementNumber).HasMaxLength(32);
            entity.HasIndex(agreement => agreement.AgreementNumber).IsUnique();
            entity.Property(agreement => agreement.Subject).HasMaxLength(200);
        });
    }
}
