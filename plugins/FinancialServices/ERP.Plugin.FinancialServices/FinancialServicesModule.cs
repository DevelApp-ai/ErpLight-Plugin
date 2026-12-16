using ERP.Plugin.FinancialServices.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.FinancialServices;

/// <summary>
/// Financial Services module plugin (TDS v3.0 sections 7.2 and 10.3,
/// milestone M20): the payment model of the financial-services
/// industry vertical, with ISO 20022 business-concept vocabulary as
/// design guidance only (public shapes and names, no licensed
/// material copied; licensing deferred, Lars 2026-12-08). Persisted
/// in the plugin's own PostgreSQL schema and exposed as JSON Schema
/// via <see cref="FinancialServicesSchemaProvider"/>. The payment
/// flow rules live in <see cref="PaymentFlowService"/>, the domain
/// service the M20 exit-criteria payment flow demo exercises.
/// </summary>
public class FinancialServicesModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "FinancialServices";
    public string DisplayName => "Financial Services Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "FinancialServicesModule";
    public NamespaceString Module => "FinancialServices";
    public string Description => "FinancialServices Module - Provides payment instruction, credit transfer and payment return capabilities with ISO 20022 business-concept vocabulary, anchored on the Party module";
    public SemanticVersionNumber Version => "1.0.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup.
    public string Schema => "financialservices";
    public Type DbContextType => typeof(FinancialServicesDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence: registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<FinancialServicesDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<FinancialServicesSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<FinancialServicesSchemaProvider>());

        // The payment-flow domain service (M20): pure rules, no
        // persistence, so the read-only API surface and the later write
        // services share one flow contract.
        services.AddSingleton<PaymentFlowService>();
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's persistence schema, mapped
    // by the host into the /api/{module} group which already requires
    // the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => FinancialServicesApi.Map(endpoints);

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
        // Financial Services module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Financial Services",
                Href = "/financial-services",
                Icon = "bi bi-bank",
                Order = 80,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Payment Instructions",
                        Href = "/financial-services/payment-instructions",
                        Icon = "bi bi-send",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Payment Returns",
                        Href = "/financial-services/returns",
                        Icon = "bi bi-arrow-counterclockwise",
                        Order = 2
                    }
                }
            }
        };
    }
}
