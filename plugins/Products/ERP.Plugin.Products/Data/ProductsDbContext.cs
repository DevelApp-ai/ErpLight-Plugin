using ERP.Plugin.Products.Entities;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Products.Data;

/// <summary>
/// Persistence context of the Products plugin (TDS v2.0 §4.3, milestone M7):
/// one PostgreSQL schema (<c>products</c>) owned by the plugin, table-per-
/// hierarchy for the Product base type, and Restrict delete behavior so the
/// shared Product/Category principals never fan out cascades.
/// </summary>
public class ProductsDbContext : DbContext
{
    public ProductsDbContext(DbContextOptions<ProductsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Good> Goods => Set<Good>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<ProductFeature> ProductFeatures => Set<ProductFeature>();
    public DbSet<ProductComponent> ProductComponents => Set<ProductComponent>();
    public DbSet<BasePrice> BasePrices => Set<BasePrice>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("products");

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Product");
            entity.Property(product => product.ProductNumber).HasMaxLength(32);
            entity.HasIndex(product => product.ProductNumber).IsUnique();
            entity.Property(product => product.ProductName).HasMaxLength(200);
            entity.Property(product => product.Description).HasMaxLength(2000);
        });

        modelBuilder.Entity<Good>(entity =>
            entity.Property(good => good.DimensionsCm).HasMaxLength(50));

        modelBuilder.Entity<Service>(entity =>
            entity.Property(service => service.DeliveryTerms).HasMaxLength(200));

        modelBuilder.Entity<ProductCategory>(entity =>
        {
            entity.Property(category => category.Name).HasMaxLength(100);
            entity.Property(category => category.Description).HasMaxLength(2000);
            entity.HasOne<ProductCategory>()
                .WithMany()
                .HasForeignKey(category => category.ParentCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Brand>(entity =>
        {
            entity.Property(brand => brand.Name).HasMaxLength(100);
            entity.Property(brand => brand.Description).HasMaxLength(2000);
        });

        modelBuilder.Entity<ProductFeature>(entity =>
        {
            entity.Property(feature => feature.Name).HasMaxLength(100);
            entity.Property(feature => feature.Description).HasMaxLength(2000);
        });

        // Two foreign keys into the same table: Restrict avoids conflicting
        // cascade paths (multiple FKs to Product).
        modelBuilder.Entity<ProductComponent>(entity =>
        {
            entity.HasOne<Product>()
                .WithMany()
                .HasForeignKey(component => component.AssemblyProductId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Product>()
                .WithMany()
                .HasForeignKey(component => component.ComponentProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BasePrice>(entity =>
        {
            entity.Property(price => price.CurrencyCode).HasMaxLength(3);
            entity.HasOne<Product>()
                .WithMany()
                .HasForeignKey(price => price.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasOne<ProductCategory>()
                .WithMany()
                .HasForeignKey(product => product.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne<Brand>()
                .WithMany()
                .HasForeignKey(product => product.BrandId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
