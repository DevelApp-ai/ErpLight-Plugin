using ERP.Plugin.DigitalInfrastructure.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.DigitalInfrastructure;

/// <summary>
/// Digital Infrastructure module plugin (TDS v3.0 section 7.2,
/// milestone M22): the digital infrastructure/software hosting
/// vertical module: hosted tenants anchored on the Party schema,
/// subscriptions over plan windows, resource pools, service level
/// agreements and the FinOps cost-allocation hooks
/// (CostAllocationRule + FinOpsCostAllocationService) splitting a
/// pool's period cost across the subscribed tenants. Industry models
/// arrive later with the specific industries: this module ships the
/// legislation posture and the ways of working first, and will be
/// amended for the industry complexity handling later. Persisting in
/// the plugin's own PostgreSQL schema and exposed as JSON Schema via
/// <see cref="DigitalInfrastructureSchemaProvider"/>.
/// </summary>
public class DigitalInfrastructureModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "DigitalInfrastructure";
    public string DisplayName => "Digital Infrastructure Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "DigitalInfrastructureModule";
    public NamespaceString Module => "DigitalInfrastructure";
    public string Description => "Digital Infrastructure Module - Provides hosted tenants, subscriptions, resource pools, service level agreements and the FinOps cost-allocation hooks, anchored on the Party module";
    public SemanticVersionNumber Version => "1.0.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup.
    public string Schema => "digitalinfrastructure";
    public Type DbContextType => typeof(DigitalInfrastructureDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence: registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<DigitalInfrastructureDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<DigitalInfrastructureSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<DigitalInfrastructureSchemaProvider>());

        // FinOps cost allocation (milestone M22): the pure domain service
        // splitting a resource pool's period cost across the subscribed
        // tenants. Stateless singleton: the read-only API surface and the
        // later billing services share one allocation contract.
        services.AddSingleton<FinOpsCostAllocationService>();
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's persistence schema, mapped
    // by the host into the /api/{module} group which already requires
    // the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => DigitalInfrastructureApi.Map(endpoints);

    public async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        // Perform one-time initialization here
        await Task.CompletedTask;
    }

    public async Task ShutdownAsync(IServiceProvider serviceProvider)
    {
        // Perform any cleanup here
        await Task.CompletedTask;
    }

    public Task<HealthStatus> CheckHealthAsync()
    {
        // Digital Infrastructure module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Digital Infrastructure",
                Href = "/digitalinfrastructure",
                Icon = "bi bi-hdd-network",
                Order = 101,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Hosted Tenants",
                        Href = "/digitalinfrastructure/hosted-tenants",
                        Icon = "bi bi-building",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Subscriptions",
                        Href = "/digitalinfrastructure/subscriptions",
                        Icon = "bi bi-calendar-range",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Resource Pools",
                        Href = "/digitalinfrastructure/resource-pools",
                        Icon = "bi bi-diagram-3",
                        Order = 3
                    },
                    new NavigationItem
                    {
                        Text = "Service Level Agreements",
                        Href = "/digitalinfrastructure/service-level-agreements",
                        Icon = "bi bi-speedometer2",
                        Order = 4
                    }
                }
            }
        };
    }
}
