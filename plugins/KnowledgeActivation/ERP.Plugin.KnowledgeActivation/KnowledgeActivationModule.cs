using ERP.Plugin.KnowledgeActivation.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using DevelApp.Utility.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ERP.Plugin.KnowledgeActivation;

/// <summary>
/// Knowledge Activation module plugin (TDS v3.0 sections 6.9 and
/// 9.3, milestone M24): the "activating knowledge" module that
/// productizes the internal Legaldesk GraphRAG substrate inside the
/// ErpLight PostgreSQL (pgvector + Apache AGE alongside EF Core).
/// The module ships the data layer first (this part 1 of 5): the
/// versioned knowledge sources, structure-aware chunks with
/// pgvector-annotated embeddings, clause-level chunk links and
/// ingest runs of its own PostgreSQL schema; the ingestion pipeline,
/// retrieval, the cited-answer query service and the MCP tool
/// surface arrive in the later parts of the milestone. Contracts
/// come first: a contract source anchors to the host's LegalContract
/// register (milestone M16) through a logical Guid reference, never
/// an FK across schemas. Persisting in the plugin's own PostgreSQL
/// schema and exposed as JSON Schema via
/// <see cref="KnowledgeActivationSchemaProvider"/>.
/// </summary>
public class KnowledgeActivationModule : IPluginModule, INavigationProvider, IDataModule
{
    // IPluginModule properties (for backward compatibility)
    public string ModuleId => "KnowledgeActivation";
    public string DisplayName => "Knowledge Activation Module";

    // IPluginClass properties (required by RuntimePluggableClassFactory)
    public IdentifierString Name => "KnowledgeActivationModule";
    public NamespaceString Module => "KnowledgeActivation";
    public string Description => "Knowledge Activation Module - productizes the Legaldesk GraphRAG substrate: versioned ingestion of contracts and company knowledge into cited answers";
    public SemanticVersionNumber Version => "1.0.0";

    // IDataModule (TDS v2.0 §4.3, milestone M4 contract): one PostgreSQL
    // schema per plugin; the host's PersistenceMigrationService migrates or
    // EnsureCreates this schema at startup.
    public string Schema => "knowledgeactivation";
    public Type DbContextType => typeof(KnowledgeActivationDbContext);
    public string? MigrationsAssembly => null;

    public void ConfigureServices(IServiceCollection services)
    {
        // Persistence: registered with the service-provider overload so
        // the connection string is resolved from the host's IConfiguration at
        // first use (the host may have rewritten it from OpenBao secrets, M3).
        services.AddDbContext<KnowledgeActivationDbContext>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? "Host=localhost;Port=5432;Database=erplight;Username=postgres;Password=postgres";
            options.UseNpgsql(connectionString);
        });

        // Schema provider (ISchemaProvider, M7 pattern): per-module JSON
        // Schema for the M9 plugin API surface and the M10 Postmaster schema
        // gateway.
        services.AddSingleton<KnowledgeActivationSchemaProvider>();
        services.AddSingleton<ISchemaProvider>(provider => provider.GetRequiredService<KnowledgeActivationSchemaProvider>());
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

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
        // Knowledge Activation module is healthy if it can be initialized
        return Task.FromResult(HealthStatus.Healthy);
    }

    public IEnumerable<NavigationItem> GetNavigationItems()
    {
        return new List<NavigationItem>
        {
            new NavigationItem
            {
                Text = "Knowledge Activation",
                Href = "/knowledge-activation",
                Icon = "bi bi-mortarboard",
                Order = 104,
                Children = new List<NavigationItem>
                {
                    new NavigationItem
                    {
                        Text = "Knowledge Sources",
                        Href = "/knowledge-activation/sources",
                        Icon = "bi bi-journal-text",
                        Order = 1
                    },
                    new NavigationItem
                    {
                        Text = "Knowledge Search",
                        Href = "/knowledge-activation/search",
                        Icon = "bi bi-search",
                        Order = 2
                    }
                }
            }
        };
    }
}
