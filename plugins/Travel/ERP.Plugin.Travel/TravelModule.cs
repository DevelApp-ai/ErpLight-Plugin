using ERP.Plugin.Travel.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.Travel;

/// <summary>
/// Travel module plugin (TDS v3.0 section 7.2, milestone M23): the
/// travel vertical module, anchored on the SCRDM touchpoint
/// vocabulary for bookings and supply chain itineraries (public
/// vocabulary as design guidance only: no licensed material copied
/// and no conformance claimed, the same posture as ISO 20022 in
/// M20, FHIR in M21, TMF in M22 and the GS1 code lists of this
/// milestone). The travel surface carries bookings of customer
/// organizations anchored on the Party schema, touchpoints (station,
/// airport, port or warehouse) and the legs that connect the
/// touchpoints into itineraries, validated by the itinerary domain
/// service. The industry models arrive later with the specific
/// industries; this module ships the ways of working first.
/// Persisting in the plugin's own PostgreSQL schema and exposed as
/// JSON Schema via <see cref="TravelSchemaProvider"/>.
/// </summary>
public class TravelModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "Travel";
    public string DisplayName => "Travel Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "TravelModule";
    public NamespaceString Module => "Travel";
    public string Description => "Travel Module - Provides the SCRDM-shaped touchpoints for bookings and supply chain itineraries, anchored on the Party module";
    public SemanticVersionNumber Version => "1.0.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup.
    public string Schema => "travel";
    public Type DbContextType => typeof(TravelDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence: registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<TravelDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<TravelSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<TravelSchemaProvider>());

        // Itinerary domain service (milestone M23): the pure domain booking,
        // touchpoint and leg anchor mapping plus the itinerary validation
        // rules (leg continuity, strictly increasing sequences). Stateless
        // singleton: the read-only API surface and the later write services
        // share one itinerary contract.
        services.AddSingleton<ItineraryService>();
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's persistence schema, mapped
    // by the host into the /api/{module} group which already requires
    // the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => TravelApi.Map(endpoints);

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
        // Travel module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Travel",
                Href = "/travel",
                Icon = "bi bi-signpost-2",
                Order = 103,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Travel Bookings",
                        Href = "/travel/travel-bookings",
                        Icon = "bi bi-journal-text",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Touchpoints",
                        Href = "/travel/touchpoints",
                        Icon = "bi bi-geo-alt",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Booking Legs",
                        Href = "/travel/booking-legs",
                        Icon = "bi bi-diagram-3",
                        Order = 3
                    }
                }
            }
        };
    }
}
