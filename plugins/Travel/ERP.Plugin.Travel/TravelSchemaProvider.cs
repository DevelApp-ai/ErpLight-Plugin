using ERP.Plugin.Travel.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Travel;

/// <summary>
/// JSON Schema provider for the Travel module (ISchemaProvider,
/// TDS v3.0 section 7, milestone M23): the draft 2020-12 document is
/// generated once from the plugin's EF Core model and cached; it
/// mirrors the travel schema's constraints so data-entry forms
/// validate against the database. Kept off the module class because
/// the RPCF IPluginClass.Module property already uses the Module
/// name.
/// </summary>
public class TravelSchemaProvider : ISchemaProvider
{
    public string Module => "Travel";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<TravelDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new TravelDbContext(options);
        return EntityJsonSchemaGenerator.Generate("Travel", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
