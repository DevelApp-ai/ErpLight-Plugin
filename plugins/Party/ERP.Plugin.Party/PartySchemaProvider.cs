using ERP.Plugin.Party.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Party;

/// <summary>
/// JSON Schema provider for the Party module (ISchemaProvider, TDS v2.0
/// §4.3, R9, milestone M7). The draft 2020-12 document is generated once from
/// the plugin's EF Core model and cached; it mirrors the party schema's
/// constraints (required, max length, enums, foreign keys) so data-entry
/// forms (json-subschema-form, M11) validate against the database. Kept off
/// the module class because the RPCF IPluginClass.Module property already
/// uses the Module name.
/// </summary>
public class PartySchemaProvider : ISchemaProvider
{
    public string Module => "Party";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<PartyDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new PartyDbContext(options);
        return EntityJsonSchemaGenerator.Generate("Party", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
