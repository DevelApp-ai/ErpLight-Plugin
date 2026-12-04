using ERP.Plugin.Finance.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Finance;

/// <summary>
/// JSON Schema provider for the Finance module (ISchemaProvider, TDS v2.0
/// §4.3, R9, milestone M8). The draft 2020-12 document is generated once from
/// the plugin's EF Core model and cached; it mirrors the finance schema's
/// constraints so data-entry forms (json-subschema-form, M11) validate
/// against the database. Kept off the module class because the RPCF
/// IPluginClass.Module property already uses the Module name.
/// </summary>
public class FinanceSchemaProvider : ISchemaProvider
{
    public string Module => "Finance";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new FinanceDbContext(options);
        return EntityJsonSchemaGenerator.Generate("Finance", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
