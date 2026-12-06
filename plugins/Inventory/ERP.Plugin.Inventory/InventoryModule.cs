using ERP.Plugin.Inventory.Data;
using ERP.Plugin.Inventory.Jobs;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Jobs;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using ERP.Plugin.Inventory.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.Inventory;

/// <summary>
/// Inventory module plugin that provides inventory management capabilities.
/// DMR wave 2 (TDS v2.0 §5, milestone M8) adds EF Core persistence for the
/// shipment (DMR 5-x) entities, exposed as JSON Schema via
/// <see cref="InventorySchemaProvider"/>.
/// </summary>
public class InventoryModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "Inventory";
    public string DisplayName => "Inventory Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "InventoryModule";
    public NamespaceString Module => "Inventory";
    public string Description => "Inventory Module - Provides inventory management capabilities including products, stock levels, and alerts";
    public SemanticVersionNumber Version => "1.3.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup. Plugin migrations land with the
    // persistence hardening pass; EnsureCreated is the interim.
    public string Schema => "inventory";
    public Type DbContextType => typeof(InventoryDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Register inventory-specific services
        services.AddScoped<IInventoryService, InventoryService>();

        // Timed-job executors (TDS v2.0 §4.7, milestone M12; org decision
        // #89): the host's Quartz scheduler emits pending job rows and the
        // SharedKernel JobDispatcher executes them through these
        // PJR-contract executors.
        services.AddScoped<IJobExecutor, ReorderPointJobExecutor>();

        // Persistence (M8): registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<InventoryDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<InventorySchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<InventorySchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure inventory-specific middleware or routes here
        // For now, this is a basic implementation
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's services and persistence
    // schema, mapped by the host into the /api/{module} group which already
    // requires the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => InventoryApi.Map(endpoints);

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
        // Inventory module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Inventory",
                Href = "/inventory",
                Icon = "bi bi-box-seam",
                Order = 20,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Products",
                        Href = "/inventory/products",
                        Icon = "bi bi-box",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Stock Levels",
                        Href = "/inventory/stock",
                        Icon = "bi bi-graph-up-arrow",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Categories",
                        Href = "/inventory/categories",
                        Icon = "bi bi-tags",
                        Order = 3
                    },
                    new NavigationItem
                    {
                        Text = "Alerts",
                        Href = "/inventory/alerts",
                        Icon = "bi bi-exclamation-triangle",
                        Order = 4
                    }
                }
            }
        };
    }
}
