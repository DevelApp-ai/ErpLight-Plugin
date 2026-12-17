using ERP.Plugin.HealthCare.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.HealthCare;

/// <summary>
/// Health Care module plugin (TDS v3.0 sections 7.2 and 10.4, milestone
/// M21): the health care vertical module, anchored on the public HL7
/// FHIR resource shapes (Patient, Practitioner, Organization,
/// Observation, Encounter) for interoperability. FHIR is open, but the
/// resource model is deliberately not imported whole (TDS v3.0
/// section 7 guidance): the module keeps anchor-level public shapes,
/// maps Party/Person deliberately (the interchange lands with part 2
/// of the milestone), and the industry complexity handling follows
/// later when the specific industry models arrive (Lars 2026-12-17).
/// Persisted in the plugin's own PostgreSQL schema and exposed as JSON
/// Schema via <see cref="HealthCareSchemaProvider"/>.
/// </summary>
public class HealthCareModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "HealthCare";
    public string DisplayName => "Health Care Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "HealthCareModule";
    public NamespaceString Module => "HealthCare";
    public string Description => "Health Care Module - Provides the FHIR-anchored patient, practitioner, organization, observation and encounter capabilities, anchored on the Party module";
    public SemanticVersionNumber Version => "1.0.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup.
    public string Schema => "healthcare";
    public Type DbContextType => typeof(HealthCareDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence: registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<HealthCareDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<HealthCareSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<HealthCareSchemaProvider>());

        // FHIR interchange (TDS v3.0 sections 7.2 and 10.4, M21 part 2):
        // the deliberate Party/Person to Patient/Practitioner mapping in
        // both directions plus the FHIR-shaped resource projection. Pure
        // domain with no persistence, so the read-only API surface and the
        // later write services share one interchange contract.
        services.AddSingleton<FhirInterchangeService>();

        // Strict AI tiers (TDS v3.0 sections 9.2 and 10.4, M21 part 3):
        // the deployment-mode flag (clinical-safe default, full) resolves
        // the capability manifest; clinical-safe disables the autonomous
        // tier where assistant outputs could feed clinical decision
        // support. Read from the host configuration at first use.
        services.AddSingleton<AiTierPolicyService>();
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's persistence schema, mapped
    // by the host into the /api/{module} group which already requires
    // the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => HealthCareApi.Map(endpoints);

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
        // Health Care module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Health Care",
                Href = "/healthcare",
                Icon = "bi bi-heart-pulse",
                Order = 100,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Patients",
                        Href = "/healthcare/patients",
                        Icon = "bi bi-person-lines-fill",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Practitioners",
                        Href = "/healthcare/practitioners",
                        Icon = "bi bi-person-badge",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Encounters",
                        Href = "/healthcare/encounters",
                        Icon = "bi bi-calendar2-event",
                        Order = 3
                    }
                }
            }
        };
    }
}
