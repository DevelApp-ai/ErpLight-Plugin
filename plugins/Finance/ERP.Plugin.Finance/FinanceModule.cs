using ERP.Plugin.Finance.Data;
using ERP.Plugin.Finance.Jobs;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Jobs;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using ERP.Plugin.Finance.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.Finance;

/// <summary>
/// Finance module plugin that provides financial management capabilities.
/// DMR wave 2 (TDS v2.0 §5, milestone M8) adds EF Core persistence for the
/// invoicing (DMR 7-x) and accounting (DMR 8-x) entities, exposed as JSON
/// Schema via <see cref="FinanceSchemaProvider"/>.
/// </summary>
public class FinanceModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "Finance";
    public string DisplayName => "Finance Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "FinanceModule";
    public NamespaceString Module => "Finance";
    public string Description => "Finance Module - Provides financial management capabilities including invoices, payments, and reports";
    public SemanticVersionNumber Version => "1.3.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup. Plugin migrations land with the
    // persistence hardening pass; EnsureCreated is the interim.
    public string Schema => "finance";
    public Type DbContextType => typeof(FinanceDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Register finance-specific services
        services.AddScoped<IInvoiceService, InvoiceService>();

        // Timed-job executors (TDS v2.0 §4.7, milestone M12; org decision
        // #89): the host's Quartz scheduler emits pending job rows and the
        // SharedKernel JobDispatcher executes them through these
        // PJR-contract executors.
        services.AddScoped<IJobExecutor, DunningJobExecutor>();
        services.AddScoped<IJobExecutor, ReportGenerationJobExecutor>();

        // Persistence (M8): registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<FinanceDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<FinanceSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<FinanceSchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure finance-specific middleware or routes here
        // For now, this is a basic implementation
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's services and persistence
    // schema, mapped by the host into the /api/{module} group which already
    // requires the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => FinanceApi.Map(endpoints);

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
        // Finance module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Finance",
                Href = "/finance",
                Icon = "bi bi-cash-stack",
                Order = 10,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Invoices",
                        Href = "/finance/invoices",
                        Icon = "bi bi-receipt",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Payments",
                        Href = "/finance/payments",
                        Icon = "bi bi-credit-card",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Reports",
                        Href = "/finance/reports",
                        Icon = "bi bi-graph-up",
                        Order = 3
                    }
                }
            }
        };
    }
}
