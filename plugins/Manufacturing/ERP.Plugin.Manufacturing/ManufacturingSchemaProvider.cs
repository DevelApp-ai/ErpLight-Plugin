using ERP.Plugin.Manufacturing.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Manufacturing;

/// <summary>
/// JSON Schema provider for the Manufacturing module (ISchemaProvider,
/// TDS v3.0 section 7, milestone M19): the draft 2020-12 document is
/// generated once from the plugin's EF Core model and cached; it
/// mirrors the manufacturing schema's constraints so data-entry
/// forms validate against the database. Kept off the module class
/// because the RPCF IPluginClass.Module property already uses the
/// Module name.
/// </summary>
public class ManufacturingSchemaProvider : ISchemaProvider
{
    public string Module => "Manufacturing";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<ManufacturingDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new ManufacturingDbContext(options);
        return EntityJsonSchemaGenerator.Generate("Manufacturing", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
