using ERP.Plugin.HR.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.HR;

/// <summary>
/// HR module plugin (new in DMR wave 2, TDS v2.0 §5, milestone M8): human
/// resources over the DMR 9-x subject areas - employees, positions,
/// employments, pay checks and party skills - persisted in the plugin's own
/// PostgreSQL schema and exposed as JSON Schema via
/// <see cref="HrSchemaProvider"/>.
/// </summary>
public class HRModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "HR";
    public string DisplayName => "HR Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "HRModule";
    public NamespaceString Module => "HR";
    public string Description => "HR Module - Provides human resources capabilities including employees, positions, employments and pay checks";
    public SemanticVersionNumber Version => "1.2.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup. Plugin migrations land with the
    // persistence hardening pass; EnsureCreated is the interim.
    public string Schema => "hr";
    public Type DbContextType => typeof(HrDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence (M8): registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<HrDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<HrSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<HrSchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure HR-specific middleware or routes here
        // For now, this is a basic implementation
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's services and persistence
    // schema, mapped by the host into the /api/{module} group which already
    // requires the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => HrApi.Map(endpoints);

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
        // HR module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "HR",
                Href = "/hr",
                Icon = "bi bi-people",
                Order = 40,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Employees",
                        Href = "/hr/employees",
                        Icon = "bi bi-person-badge",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Positions",
                        Href = "/hr/positions",
                        Icon = "bi bi-briefcase",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Pay Checks",
                        Href = "/hr/paychecks",
                        Icon = "bi bi-cash-coin",
                        Order = 3
                    }
                }
            }
        };
    }
}
