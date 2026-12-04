using ERP.Plugin.Projects.Data;
using ERP.SharedKernel.Contracts;
using ERP.SharedKernel.Schema;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Projects;

/// <summary>
/// JSON Schema provider for the Projects module (ISchemaProvider, TDS v2.0
/// §4.3, R9, milestone M8). The draft 2020-12 document is generated once from
/// the plugin's EF Core model and cached; it mirrors the projects schema's
/// constraints so data-entry forms (json-subschema-form, M11) validate
/// against the database. Kept off the module class because the RPCF
/// IPluginClass.Module property already uses the Module name.
/// </summary>
public class ProjectsSchemaProvider : ISchemaProvider
{
    public string Module => "Projects";

    private static readonly Lazy<string> SchemaDocument = new(GenerateSchemaDocument);

    private static string GenerateSchemaDocument()
    {
        var options = new DbContextOptionsBuilder<ProjectsDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        using var context = new ProjectsDbContext(options);
        return EntityJsonSchemaGenerator.Generate("Projects", context.Model);
    }

    public string GetSchema() => SchemaDocument.Value;
}
