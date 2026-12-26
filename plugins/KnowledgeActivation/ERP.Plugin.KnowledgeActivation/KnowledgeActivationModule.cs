using ERP.Plugin.KnowledgeActivation.Answers;
using ERP.Plugin.KnowledgeActivation.Chunking;
using ERP.Plugin.KnowledgeActivation.Data;
using ERP.Plugin.KnowledgeActivation.Embedding;
using ERP.Plugin.KnowledgeActivation.Ingestion;
using ERP.Plugin.KnowledgeActivation.Retrieval;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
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
/// The module carries the data layer (part 1: the versioned
/// knowledge sources, structure-aware chunks with embeddings, the
/// clause-level chunk links and the ingest runs of its own
/// PostgreSQL schema), the ingestion pipeline (part 2: the
/// structure-aware document chunker, the embedding providers, and
/// the versioned ingest service with supersede and deletion sync)
/// and the retrieval and answer surface (this part 3: cosine
/// retrieval over the current corpus, the chunk link traversal,
/// the citation assembler, the answer service with its synthesis
/// abstraction, and the read-only knowledge endpoints); the Elsa
/// workflows and the MCP tool surface arrive in the host parts of
/// the milestone. Contracts
/// come first: a contract source anchors to the host's
/// LegalContract register (milestone M16) through a logical Guid
/// reference, never an FK across schemas. Persisting in the
/// plugin's own PostgreSQL schema and exposed as JSON Schema via
/// <see cref="KnowledgeActivationSchemaProvider"/>.
/// </summary>
public class KnowledgeActivationModule : IPluginModule, INavigationProvider, IDataModule, IEndpointContributor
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

        // Structure-aware document chunker (milestone M24 part 2): the
        // domain wrapper over DevelApp.ai's own MarkdownStructureChunker
        // (Apache-2.0, org decision #70), the same chunking the Legaldesk
        // ingestion pipeline uses. Stateless singleton: the deterministic
        // projection serves every caller.
        services.AddSingleton<Chunking.KnowledgeDocumentChunker>();

        // Embeddings (milestone M24 part 2): the deterministic provider is
        // the default so ingestion and tests run everywhere with no model
        // download and no randomness; the Z-13 rig swaps in the local ONNX
        // vectorizer (multilingual-e5-large, the vector(1024) width the
        // pgvector upgrade comment records) or a configured provider.
        services.AddSingleton<Embedding.IEmbeddingProvider, Embedding.DeterministicEmbeddingProvider>();

        // Versioned ingestion service (milestone M24 part 2): content-hash
        // skip, supersede and deletion sync over the plugin's persistence
        // schema. Scoped: it shares the DbContext lifetime.
        services.AddScoped<Ingestion.KnowledgeIngestService>();

        // Retrieval service (milestone M24 part 3): cosine search over the
        // ACTIVE sources' current versions plus the one-hop chunk link
        // traversal. Scoped: it shares the DbContext lifetime.
        services.AddScoped<KnowledgeRetrievalService>();

        // Citation assembler (milestone M24 part 3): numbers and dedups the
        // answer citations. Stateless singleton.
        services.AddSingleton<CitationAssembler>();

        // Answer synthesis (milestone M24 part 3): the deterministic
        // extractive provider is the standalone default; the host (part 4)
        // registers the Mistral or local OpenAI-compatible providers over it.
        services.AddSingleton<IAnswerSynthesisProvider, DeterministicAnswerSynthesisProvider>();

        // Answer service (milestone M24 part 3): the cited-answer query
        // flow over retrieval, citations and synthesis. Scoped.
        services.AddScoped<KnowledgeAnswerService>();
    }

    public void Configure(IApplicationBuilder app)
    {
        // Configure module-specific middleware or routes here
    }

    // IEndpointContributor (TDS v2.0 §4.1/R3, milestone M9): read-only
    // minimal-API endpoints over the plugin's persistence schema, mapped
    // by the host into the /api/knowledgeactivation group which already
    // requires the per-plugin authorization policy. The synthesized
    // answers flow through the host workflows and the MCP tool surface
    // (part 4), not through endpoints.
    public void MapEndpoints(IEndpointRouteBuilder endpoints) => KnowledgeActivationApi.Map(endpoints);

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
