using ERP.Plugin.Telecommunications.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.Telecommunications;

/// <summary>
/// Telecommunications module plugin (TDS v3.0 section 7.2, milestone
/// M22): the telecommunications vertical module, anchored on the TM
/// Forum Open API vocabulary as public shapes (product catalog and
/// product ordering; the TMF specifications are licensed, so no
/// licensed material is copied and licensing is deferred, the same
/// posture as ISO 20022 in M20 and FHIR in M21). The catalog carries
/// product specifications and offerings, the ordering surface carries
/// product orders with their items over the catalog, and the customer
/// is a logical reference to the Party schema. The TMF-shaped catalog
/// and ordering interchange is served by the pure TmfInterchangeService
/// domain singleton (part 2 of this milestone); persisting in the
/// plugin's own PostgreSQL schema and exposed as
/// JSON Schema via <see cref="TelecommunicationsSchemaProvider"/>.
/// </summary>
public class TelecommunicationsModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "Telecommunications";
    public string DisplayName => "Telecommunications Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "TelecommunicationsModule";
    public NamespaceString Module => "Telecommunications";
    public string Description => "Telecommunications Module - Provides the TMF-shaped product catalog and product ordering model (public vocabulary as design guidance), anchored on the Party module";
    public SemanticVersionNumber Version => "1.0.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup.
    public string Schema => "telecommunications";
    public Type DbContextType => typeof(TelecommunicationsDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence: registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<TelecommunicationsDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<TelecommunicationsSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<TelecommunicationsSchemaProvider>());

        // TMF-shaped interchange (milestone M22 part 2): the pure
        // domain mapping service for the catalog and ordering
        // interchange over public shapes. Stateless singleton: the
        // read-only API surface and the later write services share
        // one interchange contract.
        services.AddSingleton<TmfInterchangeService>();
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's persistence schema, mapped
    // by the host into the /api/{module} group which already requires
    // the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => TelecommunicationsApi.Map(endpoints);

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
        // Telecommunications module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Telecommunications",
                Href = "/telecommunications",
                Icon = "bi bi-telephone",
                Order = 100,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Product Specifications",
                        Href = "/telecommunications/product-specifications",
                        Icon = "bi bi-journal-text",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Product Offerings",
                        Href = "/telecommunications/product-offerings",
                        Icon = "bi bi-box-seam",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Product Orders",
                        Href = "/telecommunications/product-orders",
                        Icon = "bi bi-cart-check",
                        Order = 3
                    }
                }
            }
        };
    }
}
