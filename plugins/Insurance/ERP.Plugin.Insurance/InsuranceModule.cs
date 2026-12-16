using ERP.Plugin.Insurance.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.Insurance;

/// <summary>
/// Insurance module plugin (TDS v3.0 sections 7.2 and 10.3, milestone
/// M20): the second of the two financial-vertical modules. The policy
/// and claims model uses the ISO 20022 business-model vocabulary as
/// design guidance only (public shapes and names, no licensed
/// material copied; licensing deferred, Lars 2026-12-08). Persisted
/// in the plugin's own PostgreSQL schema and exposed as JSON Schema
/// via <see cref="InsuranceSchemaProvider"/>.
/// </summary>
public class InsuranceModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "Insurance";
    public string DisplayName => "Insurance Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "InsuranceModule";
    public NamespaceString Module => "Insurance";
    public string Description => "Insurance Module - Provides insurance policy and claim capabilities with their items, anchored on the Party module";
    public SemanticVersionNumber Version => "1.0.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup.
    public string Schema => "insurance";
    public Type DbContextType => typeof(InsuranceDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence: registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<InsuranceDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<InsuranceSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<InsuranceSchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's persistence schema, mapped
    // by the host into the /api/{module} group which already requires
    // the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => InsuranceApi.Map(endpoints);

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
        // Insurance module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Insurance",
                Href = "/insurance",
                Icon = "bi bi-shield-check",
                Order = 90,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Policies",
                        Href = "/insurance/policies",
                        Icon = "bi bi-journal-text",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Claims",
                        Href = "/insurance/claims",
                        Icon = "bi bi-clipboard-check",
                        Order = 2
                    }
                }
            }
        };
    }
}
