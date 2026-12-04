using ERP.Plugin.Orders.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Orders;

/// <summary>
/// JSON Schema provider for the Orders module (ISchemaProvider, TDS v2.0
/// §4.3, R9, milestone M7). The draft 2020-12 document is generated once from
/// the plugin's EF Core model and cached; it mirrors the orders schema's
/// constraints so data-entry forms (json-subschema-form, M11) validate
/// against the database. Kept off the module class because the RPCF
/// IPluginClass.Module property already uses the Module name.
/// </summary>
public class OrdersSchemaProvider : ISchemaProvider
{
    public string Module => "Orders";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new OrdersDbContext(options);
        return EntityJsonSchemaGenerator.Generate("Orders", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
