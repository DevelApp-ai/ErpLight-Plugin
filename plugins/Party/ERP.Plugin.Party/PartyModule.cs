using DevelApp.Utility.Model;
using ERP.Plugin.Party.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ERP.Plugin.Party;

/// <summary>
/// Party module plugin (DMR wave 1, TDS v2.0 §5, milestone M7): CRM core with
/// the party hierarchy, party roles, customers, postal addresses, contact
/// mechanisms and communication events. First module implementing
/// <see cref="IDataModule"/>; the JSON Schema is served by
/// <see cref="PartySchemaProvider"/> (registered in
/// <see cref="ConfigureServices"/>), kept off the module class because the
/// RPCF <c>IPluginClass.Module</c> property already uses the Module name.
/// </summary>
public class PartyModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
{
    // IPluginModule properties
    public string ModuleId => "Party";
    public string DisplayName => "Party Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "PartyModule";
    public NamespaceString Module => "Party";
    public string Description => "Party Module - CRM core with parties, persons, organizations, party roles, customers, postal addresses, contact mechanisms and communication events";
    public SemanticVersionNumber Version => "1.2.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup. Plugin migrations land with the
    // persistence hardening pass (M8); EnsureCreated is the interim.
    public string Schema => "party";
    public Type DbContextType => typeof(PartyDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Registered with the service-provider overload so the connection
        // string is resolved from the host's IConfiguration at first use
        // (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<PartyDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7): per-module JSON Schema for
        // the M9 plugin API surface and the M10 Postmaster schema gateway.
        services.AddSingleton<PartySchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<PartySchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's services and persistence
    // schema, mapped by the host into the /api/{module} group which already
    // requires the per-plugin authorization policy.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => PartyApi.Map(endpoints);

    public async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        await Task.CompletedTask;
    }

    public async Task ShutdownAsync()
    {
        await Task.CompletedTask;
    }

    public Task<HealthStatus> CheckHealthAsync()
    {
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Party",
                Href = "/party",
                Icon = "bi bi-people",
                Order = 20,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Parties",
                        Href = "/party/parties",
                        Icon = "bi bi-person-vcard",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Customers",
                        Href = "/party/customers",
                        Icon = "bi bi-person-badge",
                        Order = 2
                    },
                    new NavigationItem
                    {
                        Text = "Addresses & Contacts",
                        Href = "/party/contacts",
                        Icon = "bi bi-envelope",
                        Order = 3
                    },
                    new NavigationItem
                    {
                        Text = "Communication",
                        Href = "/party/communication",
                        Icon = "bi bi-chat-dots",
                        Order = 4
                    }
                }
            }
        };
    }
}
