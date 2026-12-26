using ERP.Plugin.KnowledgeActivation.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.KnowledgeActivation;

/// <summary>
/// JSON Schema provider for the Knowledge Activation module
/// (ISchemaProvider, TDS v3.0 sections 6.9 and 9.3, milestone M24):
/// the draft 2020-12 document is generated once from the plugin's
/// EF Core model and cached; it mirrors the knowledgeactivation
/// schema's constraints so data-entry forms validate against the
/// database. Kept off the module class because the RPCF
/// IPluginClass.Module property already uses the Module name.
/// </summary>
public class KnowledgeActivationSchemaProvider : ISchemaProvider
{
    public string Module => "KnowledgeActivation";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<KnowledgeActivationDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new KnowledgeActivationDbContext(options);
        return EntityJsonSchemaGenerator.Generate("KnowledgeActivation", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
