using ERP.Plugin.ProfessionalServices.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.ProfessionalServices;

/// <summary>
/// Professional Services module plugin (first industry module, TDS v3.0
/// section 7, milestone M19): the professional-services time/expense/
/// billing model anchored on the Projects work efforts, persisted in
/// the plugin's own PostgreSQL schema and exposed as JSON Schema via
/// <see cref="ProfessionalServicesSchemaProvider"/>. Per the section
/// 7.2 design note it ships first: it exercises the industry module
/// template end to end with minimal standards risk.
/// </summary>
public class ProfessionalServicesModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "ProfessionalServices";
    public string DisplayName => "Professional Services Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "ProfessionalServicesModule";
    public NamespaceString Module => "ProfessionalServices";
    public string Description => "ProfessionalServices Module - Provides professional-services expense, billing-rate and engagement-invoice capabilities anchored on the Projects work efforts";
    public SemanticVersionNumber Version => "1.0.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup.
    public string Schema => "professionalservices";
    public Type DbContextType => typeof(ProfessionalServicesDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence: registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<ProfessionalServicesDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<ProfessionalServicesSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<ProfessionalServicesSchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's persistence schema, mapped
    // by the host into the /api/{module} group which already requires
    // the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => ProfessionalServicesApi.Map(endpoints);

    public async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        // Perform any one-time initialization here
        await Task.CompletedTask;
    }

    public async Task ShutdownAsync(IServiceProvider serviceProvider)
    {
        // Perform any cleanup here
        await Task.CompletedTask;
    }

    public Task<HealthStatus> CheckHealthAsync()
    {
        // Professional Services module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Professional Services",
                Href = "/professional-services",
                Icon = "bi bi-briefcase",
                Order = 60,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Expenses",
                        Href = "/professional-services/expenses",
                        Icon = "bi bi-receipt",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Billing Rates",
                        Href = "/professional-services/billing-rates",
                        Icon = "bi bi-tag",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Engagement Invoices",
                        Href = "/professional-services/invoices",
                        Icon = "bi bi-file-earmark-text",
                        Order = 3
                    }
                }
            }
        };
    }
}
