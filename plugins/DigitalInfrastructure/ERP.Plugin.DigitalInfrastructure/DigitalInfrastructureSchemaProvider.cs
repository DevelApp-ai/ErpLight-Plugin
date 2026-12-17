using ERP.Plugin.DigitalInfrastructure.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.DigitalInfrastructure;

/// <summary>
/// JSON Schema provider for the Digital Infrastructure module
/// (ISchemaProvider, TDS v3.0 section 7, milestone M22): the draft
/// 2020-12 document is generated once from the plugin's EF Core model
/// and cached; it mirrors the digitalinfrastructure schema's
/// constraints so data-entry forms validate against the database.
/// Kept off the module class because the RPCF IPluginClass.Module
/// property already uses the Module name.
/// </summary>
public class DigitalInfrastructureSchemaProvider : ISchemaProvider
{
    public string Module => "DigitalInfrastructure";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<DigitalInfrastructureDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new DigitalInfrastructureDbContext(options);
        return EntityJsonSchemaGenerator.Generate("DigitalInfrastructure", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
