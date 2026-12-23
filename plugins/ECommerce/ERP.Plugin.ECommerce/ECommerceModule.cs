using ERP.Plugin.ECommerce.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.ECommerce;

/// <summary>
/// E-Commerce module plugin (TDS v3.0 section 7.2, milestone M23):
/// the e-commerce vertical module, anchored on the GS1 GTIN/GLN code
/// sets as built-in code lists and the UN/CEFACT cross-industry
/// profiles as design guidance for the catalog/order interchange
/// (public key structures and freely available material only: no
/// licensed material copied and no conformance claimed, the same
/// posture as ISO 20022 in M20, FHIR in M21 and TMF in M22). The
/// catalog carries GTIN-identified items, the trading surface
/// carries GLN-identified trading parties anchored on the Party
/// schema, and the ordering surface carries commerce orders with
/// their lines over the catalog. The UN/CEFACT catalog/order
/// interchange service (part 2 of this milestone) maps those
/// anchors to the public cross-industry profile shapes both ways,
/// with every GTIN and GLN validated through the built-in code
/// lists; persisting in the plugin's own PostgreSQL schema and exposed as
/// JSON Schema via <see cref="ECommerceSchemaProvider"/>.
/// </summary>
public class ECommerceModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "ECommerce";
    public string DisplayName => "E-Commerce Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "ECommerceModule";
    public NamespaceString Module => "ECommerce";
    public string Description => "E-Commerce Module - Provides the GS1 GTIN/GLN code sets as built-in code lists and the UN/CEFACT cross-industry profile-shaped catalog and order anchors, anchored on the Party module";
    public SemanticVersionNumber Version => "1.0.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup.
    public string Schema => "ecommerce";
    public Type DbContextType => typeof(ECommerceDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence: registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<ECommerceDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<ECommerceSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<ECommerceSchemaProvider>());

        // Built-in GS1 code lists (milestone M23): the pure domain GTIN/GLN
        // validation service. Stateless singleton: the read-only API
        // surface, the interchange service and the later write services
        // share one code-list contract.
        services.AddSingleton<Gs1CodeListService>();

        // UN/CEFACT catalog/order interchange (milestone M23 part 2): the
        // pure domain mapping service over the public cross-industry
        // profile shapes, with every GTIN and GLN validated through the
        // built-in code lists. Stateless singleton: the read-only API
        // surface and the later write services share one interchange
        // contract.
        services.AddSingleton<UcefactInterchangeService>();
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's persistence schema, mapped
    // by the host into the /api/{module} group which already requires
    // the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => ECommerceApi.Map(endpoints);

    public async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        // Perform one-time initialization here
        await Task.CompletedTask;
    }

    public async Task ShutdownAsync()
    {
        // Perform any cleanup here
        await Task.CompletedTask;
    }

    public Task<HealthStatus> CheckHealthAsync()
    {
        // E-Commerce module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "E-Commerce",
                Href = "/ecommerce",
                Icon = "bi bi-shop",
                Order = 102,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Catalog Items",
                        Href = "/ecommerce/catalog-items",
                        Icon = "bi bi-journal-text",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Trading Parties",
                        Href = "/ecommerce/trading-parties",
                        Icon = "bi bi-people",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Commerce Orders",
                        Href = "/ecommerce/commerce-orders",
                        Icon = "bi bi-cart-check",
                        Order = 3
                    }
                }
            }
        };
    }
}
