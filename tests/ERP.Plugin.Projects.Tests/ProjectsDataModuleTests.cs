using System.Text.Json.Nodes;
using ERP.Plugin.Projects.Data;
using ERP.Plugin.Projects.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.Projects.Tests;

/// <summary>
/// DMR wave 2 data-module tests (TDS v2.0 §5, milestone M8): the module
/// contract, the projects schema mapping and the generated JSON Schema for
/// the work-effort (DMR 6-x) entities.
/// </summary>
public class ProjectsDataModuleTests
{
    [Fact]
    public void ProjectsModule_IsADataModule_WithProjectsSchemaAndDbContext()
    {
        // Arrange
        var module = new ProjectsModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("projects", dataModule.Schema);
        Assert.Equal(typeof(ProjectsDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void ProjectsDbContext_UsesProjectsDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("projects", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void ProjectsDbContext_MapsAllWave2Entities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(WorkEffort)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Project)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Phase)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Activity)));
        Assert.NotNull(context.Model.FindEntityType(typeof(TimeEntry)));
    }

    [Fact]
    public void WorkEffortHierarchy_IsTablePerHierarchy_InSingleWorkEffortTable()
    {
        // Arrange
        using var context = NewContext();
        var baseEffort = context.Model.FindEntityType(typeof(WorkEffort))!;
        var project = context.Model.FindEntityType(typeof(Project))!;
        var phase = context.Model.FindEntityType(typeof(Phase))!;
        var activity = context.Model.FindEntityType(typeof(Activity))!;

        // Act + Assert
        Assert.Equal("WorkEffort", baseEffort.GetTableName());
        Assert.Equal(baseEffort.GetTableName(), project.GetTableName());
        Assert.Equal(baseEffort.GetTableName(), phase.GetTableName());
        Assert.Equal(baseEffort.GetTableName(), activity.GetTableName());
    }

    [Fact]
    public void ProjectsSchemaProvider_ExposesProjectsModuleSchema()
    {
        // Arrange
        var provider = new ProjectsSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("Projects", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("Projects module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "WorkEffort", "Project", "Phase", "Activity", "TimeEntry"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void ProjectsSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new ProjectsSchemaProvider().GetSchema())!;
        var project = Definition(schema, "Project");
        var properties = Properties(project);

        // Act
        var required = (JsonArray)project["required"]!;
        var workEffortNumber = (JsonObject)properties["WorkEffortNumber"]!;
        var workEffortName = (JsonObject)properties["WorkEffortName"]!;

        // Assert
        // Base-class properties flatten onto the TPH subtype.
        Assert.Contains("WorkEffortNumber", required.Select(node => (string?)node));
        Assert.Contains("WorkEffortName", required.Select(node => (string?)node));
        Assert.Contains("CustomerPartyId", required.Select(node => (string?)node));
        Assert.Equal("string", (string?)workEffortNumber["type"]);
        Assert.Equal(32, (int?)workEffortNumber["maxLength"]);
        Assert.Equal("string", (string?)workEffortName["type"]);
        Assert.Equal(200, (int?)workEffortName["maxLength"]);

        // Enums map to string + enum arrays.
        var status = (JsonObject)properties["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Active", statusValues.Select(node => (string?)node));
        Assert.Contains("Completed", statusValues.Select(node => (string?)node));
    }

    [Fact]
    public void ProjectsSchema_AnnotatesForeignKeys()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new ProjectsSchemaProvider().GetSchema())!;

        var projectProperties = Properties(Definition(schema, "Project"));
        var timeEntryProperties = Properties(Definition(schema, "TimeEntry"));

        // Act
        var parentWorkEffortId = (JsonObject)projectProperties["ParentWorkEffortId"]!;
        var workEffortId = (JsonObject)timeEntryProperties["WorkEffortId"]!;

        // Assert
        // The self-reference declared on the base type annotates the TPH
        // subtype's flattened properties too.
        Assert.Equal("Foreign key to WorkEffort.", (string?)parentWorkEffortId["description"]);
        Assert.Equal("Foreign key to WorkEffort.", (string?)workEffortId["description"]);
    }

    private static ProjectsDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ProjectsDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        return new ProjectsDbContext(options);
    }

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
