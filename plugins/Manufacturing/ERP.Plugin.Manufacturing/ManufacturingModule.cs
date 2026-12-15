using ERP.Plugin.Manufacturing.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.Manufacturing;

/// <summary>
/// Manufacturing module plugin (second industry module, TDS v3.0
/// section 7.2, milestone M19): the ISA-95 levels 3-4 production
/// model with public shapes only, persisted in the plugin's own
/// PostgreSQL schema and exposed as JSON Schema via
/// <see cref="ManufacturingSchemaProvider"/>. Per the section 7.2
/// design note, licensing and MES integration are deferred: the
/// boundary is the public shapes (equipment, material definitions,
/// production schedules anchored on the Projects work efforts, and
/// production performances).
/// </summary>
public class ManufacturingModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "Manufacturing";
    public string DisplayName => "Manufacturing Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "ManufacturingModule";
    public NamespaceString Module => "Manufacturing";
    public string Description => "Manufacturing Module - Provides the ISA-95 levels 3-4 production model (equipment, material definitions, production schedules anchored on the Projects work efforts and production performances)";
    public SemanticVersionNumber Version => "1.0.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup.
    public string Schema => "manufacturing";
    public Type DbContextType => typeof(ManufacturingDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence: registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<ManufacturingDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<ManufacturingSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<ManufacturingSchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's persistence schema, mapped
    // by the host into the /api/{module} group which already requires
    // the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => ManufacturingApi.Map(endpoints);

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
        // Manufacturing module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Manufacturing",
                Href = "/manufacturing",
                Icon = "bi bi-gear",
                Order = 70,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Equipment",
                        Href = "/manufacturing/equipment",
                        Icon = "bi bi-tools",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Materials",
                        Href = "/manufacturing/materials",
                        Icon = "bi bi-boxes",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Production Schedules",
                        Href = "/manufacturing/production-schedules",
                        Icon = "bi bi-calendar-week",
                        Order = 3
                    }
                }
            }
        };
    }
}
