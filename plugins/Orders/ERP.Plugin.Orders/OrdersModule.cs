using ERP.Plugin.Orders.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using ERP.Plugin.Orders.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.Orders;

/// <summary>
/// Orders module plugin that provides order management capabilities.
/// DMR wave 1 (TDS v2.0 §5, milestone M7) adds EF Core persistence for the
/// order hierarchy (SalesOrder/PurchaseOrder), order items, quotes and
/// agreements, exposed as JSON Schema via <see cref="OrdersSchemaProvider"/>.
/// </summary>
public class OrdersModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "Orders";
    public string DisplayName => "Orders Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "OrdersModule";
    public NamespaceString Module => "Orders";
    public string Description => "Orders Module - Provides order management capabilities including sales orders, purchase orders, order fulfillment, and order history";
    public SemanticVersionNumber Version => "1.2.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup. Plugin migrations land with the
    // persistence hardening pass (M8); EnsureCreated is the interim.
    public string Schema => "orders";
    public Type DbContextType => typeof(OrdersDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Register order-specific services
        services.AddScoped<IOrderService, OrderService>();

        // Persistence (M7): registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<OrdersDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7): per-module JSON Schema for
        // the M9 plugin API surface and the M10 Postmaster schema gateway.
        services.AddSingleton<OrdersSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<OrdersSchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure order-specific middleware or routes here
        // For now, this is a basic implementation
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's services and persistence
    // schema, mapped by the host into the /api/{module} group which already
    // requires the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => OrdersApi.Map(endpoints);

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
        // Orders module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Orders",
                Href = "/orders",
                Icon = "bi bi-clipboard-check",
                Order = 40,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Sales Orders",
                        Href = "/orders/sales",
                        Icon = "bi bi-cart-check",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Purchase Orders",
                        Href = "/orders/purchase",
                        Icon = "bi bi-bag-check",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Order History",
                        Href = "/orders/history",
                        Icon = "bi bi-clock-history",
                        Order = 3
                    },
                    new NavigationItem
                    {
                        Text = "Fulfillment",
                        Href = "/orders/fulfillment",
                        Icon = "bi bi-truck",
                        Order = 4
                    }
                }
            }
        };
    }
}
