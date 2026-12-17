using ERP.Plugin.Telecommunications.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Telecommunications;

/// <summary>
/// JSON Schema provider for the Telecommunications module
/// (ISchemaProvider, TDS v3.0 section 7, milestone M22): the draft
/// 2020-12 document is generated once from the plugin's EF Core model
/// and cached; it mirrors the telecommunications schema's constraints
/// so data-entry forms validate against the database. Kept off the
/// module class because the RPCF IPluginClass.Module property already
/// uses the Module name.
/// </summary>
public class TelecommunicationsSchemaProvider : ISchemaProvider
{
    public string Module => "Telecommunications";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<TelecommunicationsDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new TelecommunicationsDbContext(options);
        return EntityJsonSchemaGenerator.Generate("Telecommunications", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
