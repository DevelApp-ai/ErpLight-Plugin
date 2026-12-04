using ERP.Plugin.Inventory.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Inventory;

/// <summary>
/// JSON Schema provider for the Inventory module (ISchemaProvider, TDS v2.0
/// §4.3, R9, milestone M8). The draft 2020-12 document is generated once from
/// the plugin's EF Core model and cached; it mirrors the inventory schema's
/// constraints so data-entry forms (json-subschema-form, M11) validate
/// against the database. Kept off the module class because the RPCF
/// IPluginClass.Module property already uses the Module name.
/// </summary>
public class InventorySchemaProvider : ISchemaProvider
{
    public string Module => "Inventory";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new InventoryDbContext(options);
        return EntityJsonSchemaGenerator.Generate("Inventory", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
