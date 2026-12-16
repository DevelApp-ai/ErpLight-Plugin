using ERP.Plugin.FinancialServices.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.FinancialServices;

/// <summary>
/// JSON Schema provider for the Financial Services module
/// (ISchemaProvider, TDS v3.0 section 7, milestone M20): the draft
/// 2020-12 document is generated once from the plugin's EF Core model
/// and cached; it mirrors the financialservices schema's constraints
/// so data-entry forms validate against the database. Kept off the
/// module class because the RPCF IPluginClass.Module property already
/// uses the Module name.
/// </summary>
public class FinancialServicesSchemaProvider : ISchemaProvider
{
    public string Module => "FinancialServices";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<FinancialServicesDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new FinancialServicesDbContext(options);
        return EntityJsonSchemaGenerator.Generate("FinancialServices", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
