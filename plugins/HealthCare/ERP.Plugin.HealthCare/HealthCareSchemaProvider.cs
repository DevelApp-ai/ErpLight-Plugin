using ERP.Plugin.HealthCare.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.HealthCare;

/// <summary>
/// JSON Schema provider for the Health Care module (ISchemaProvider,
/// TDS v3.0 section 7, milestone M21): the draft 2020-12 document is
/// generated once from the plugin's EF Core model and cached; it
/// mirrors the healthcare schema's constraints so data-entry forms
/// validate against the database. Kept off the module class because
/// the RPCF IPluginClass.Module property already uses the Module
/// name.
/// </summary>
public class HealthCareSchemaProvider : ISchemaProvider
{
    public string Module => "HealthCare";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<HealthCareDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new HealthCareDbContext(options);
        return EntityJsonSchemaGenerator.Generate("HealthCare", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
