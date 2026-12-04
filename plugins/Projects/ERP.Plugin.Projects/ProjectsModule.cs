using ERP.Plugin.Projects.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.Projects;

/// <summary>
/// Projects module plugin (new in DMR wave 2, TDS v2.0 §5, milestone M8):
/// work-effort management over the DMR 6-x subject areas - projects,
/// phases, activities and time entries - persisted in the plugin's own
/// PostgreSQL schema and exposed as JSON Schema via
/// <see cref="ProjectsSchemaProvider"/>.
/// </summary>
public class ProjectsModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "Projects";
    public string DisplayName => "Projects Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "ProjectsModule";
    public NamespaceString Module => "Projects";
    public string Description => "Projects Module - Provides work-effort capabilities including projects, phases, activities and time entries";
    public SemanticVersionNumber Version => "1.2.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup. Plugin migrations land with the
    // persistence hardening pass; EnsureCreated is the interim.
    public string Schema => "projects";
    public Type DbContextType => typeof(ProjectsDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence (M8): registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<ProjectsDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<ProjectsSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<ProjectsSchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure project-specific middleware or routes here
        // For now, this is a basic implementation
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's services and persistence
    // schema, mapped by the host into the /api/{module} group which already
    // requires the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => ProjectsApi.Map(endpoints);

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
        // Projects module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Projects",
                Href = "/projects",
                Icon = "bi bi-kanban",
                Order = 50,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Projects",
                        Href = "/projects/list",
                        Icon = "bi bi-folder",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Phases",
                        Href = "/projects/phases",
                        Icon = "bi bi-list-task",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Time Entries",
                        Href = "/projects/time",
                        Icon = "bi bi-clock-history",
                        Order = 3
                    }
                }
            }
        };
    }
}
