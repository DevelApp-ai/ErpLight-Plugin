using ERP.Plugin.Products.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using ERP.Plugin.Products.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.Products;

/// <summary>
/// Products module plugin that provides product catalog management capabilities.
/// DMR wave 1 (TDS v2.0 §5, milestone M7) adds EF Core persistence for the
/// product hierarchy (Good/Service), categories, brands, features, components
/// and base prices, exposed as JSON Schema via <see cref="ProductsSchemaProvider"/>.
/// </summary>
public class ProductsModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "Products";
    public string DisplayName => "Products Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "ProductsModule";
    public NamespaceString Module => "Products";
    public string Description => "Products Module - Provides product catalog management capabilities including product information, brands, categories, and specifications";
    public SemanticVersionNumber Version => "1.2.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup. Plugin migrations land with the
    // persistence hardening pass (M8); EnsureCreated is the interim.
    public string Schema => "products";
    public Type DbContextType => typeof(ProductsDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Register product-specific services
        services.AddScoped<IProductCatalogService, ProductCatalogService>();

        // Persistence (M7): registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<ProductsDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7): per-module JSON Schema for
        // the M9 plugin API surface and the M10 Postmaster schema gateway.
        services.AddSingleton<ProductsSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<ProductsSchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure product-specific middleware or routes here
        // For now, this is a basic implementation
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's services and persistence
    // schema, mapped by the host into the /api/{module} group which already
    // requires the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => ProductsApi.Map(endpoints);

    public async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        // Perform any one-time initialization here
        await Task.CompletedTask;
    }

    public async Task ShutdownAsync()
    {
        // Perform any cleanup here
        await Task.CompletedTask;
    }

    public Task<HealthStatus> CheckHealthAsync()
    {
        // Products module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Products",
                Href = "/products",
                Icon = "bi bi-collection",
                Order = 30,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Product Catalog",
                        Href = "/products/catalog",
                        Icon = "bi bi-book",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Categories",
                        Href = "/products/categories",
                        Icon = "bi bi-grid-3x3-gap",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Brands",
                        Href = "/products/brands",
                        Icon = "bi bi-award",
                        Order = 3
                    },
                    new NavigationItem
                    {
                        Text = "Specifications",
                        Href = "/products/specifications",
                        Icon = "bi bi-list-check",
                        Order = 4
                    }
                }
            }
        };
    }
}
