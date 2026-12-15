using System.Text.Json.Nodes;
using ERP.Plugin.Manufacturing.Data;
using ERP.Plugin.Manufacturing.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.Manufacturing.Tests;

/// <summary>
/// Data-module tests for the Manufacturing plugin (TDS v3.0 section 7,
/// milestone M19): the module contract, the manufacturing schema
/// mapping and the generated JSON Schema for the equipment,
/// material-definition, production-schedule and production-performance
/// entities.
/// </summary>
public class ManufacturingDataModuleTests
{
    [Fact]
    public void ManufacturingModule_IsADataModule_WithManufacturingSchemaAndDbContext()
    {
        // Arrange
        var module = new ManufacturingModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("manufacturing", dataModule.Schema);
        Assert.Equal(typeof(ManufacturingDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void ManufacturingModule_IdAndVersion_FollowTheModuleTemplate()
    {
        // Arrange
        var module = new ManufacturingModule();

        // Act + Assert
        Assert.Equal("Manufacturing", module.ModuleId);
        Assert.Equal("Manufacturing", module.Module.ToString());
        Assert.Equal("ManufacturingModule", module.Name.ToString());
        Assert.Equal("1.0.0", module.Version.ToString());
    }

    [Fact]
    public void ManufacturingDbContext_UsesManufacturingDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("manufacturing", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void ManufacturingDbContext_MapsAllModuleEntities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(Equipment)));
        Assert.NotNull(context.Model.FindEntityType(typeof(MaterialDefinition)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ProductionSchedule)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ProductionPerformance)));
    }

    [Fact]
    public void ManufacturingDbContext_KeepsUniqueBusinessNumbersAndLogicalRefs()
    {
        // Arrange
        using var context = NewContext();

        // Act
        var equipment = context.Model.FindEntityType(typeof(Equipment))!;
        var material = context.Model.FindEntityType(typeof(MaterialDefinition))!;
        var schedule = context.Model.FindEntityType(typeof(ProductionSchedule))!;
        var performance = context.Model.FindEntityType(typeof(ProductionPerformance))!;

        // Assert: the business numbers are unique across all four entities.
        var equipmentNumberIndex = equipment.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(Equipment.EquipmentNumber));
        Assert.True(equipmentNumberIndex.IsUnique);
        var materialNumberIndex = material.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(MaterialDefinition.MaterialNumber));
        Assert.True(materialNumberIndex.IsUnique);
        var scheduleNumberIndex = schedule.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(ProductionSchedule.ScheduleNumber));
        Assert.True(scheduleNumberIndex.IsUnique);
        var performanceNumberIndex = performance.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(ProductionPerformance.PerformanceNumber));
        Assert.True(performanceNumberIndex.IsUnique);

        // The schema-internal FKs all sit on the schedule and performance
        // entities, all Restrict: schedule to equipment, schedule to
        // material, performance to schedule.
        var scheduleFks = schedule.GetForeignKeys().ToList();
        Assert.Equal(2, scheduleFks.Count);
        Assert.All(scheduleFks, foreignKey => Assert.Equal(DeleteBehavior.Restrict, foreignKey.DeleteBehavior));

        var performanceFks = performance.GetForeignKeys().ToList();
        var scheduleFk = Assert.Single(performanceFks);
        Assert.Equal(nameof(ProductionPerformance.ProductionScheduleId), scheduleFk.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, scheduleFk.DeleteBehavior);

        // The work-effort anchor stays logical: no FK crosses the
        // schema boundary.
        Assert.Empty(equipment.GetForeignKeys());
        Assert.Empty(material.GetForeignKeys());
    }

    [Fact]
    public void ManufacturingSchemaProvider_ExposesManufacturingModuleSchema()
    {
        // Arrange
        var provider = new ManufacturingSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("Manufacturing", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("Manufacturing module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "Equipment", "MaterialDefinition", "ProductionSchedule", "ProductionPerformance"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void ManufacturingSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new ManufacturingSchemaProvider().GetSchema())!;

        // Act
        var equipment = Definition(schema, "Equipment");
        var properties = Properties(equipment);
        var required = (JsonArray)equipment["required"]!;

        // Assert
        Assert.Contains("EquipmentNumber", required.Select(node => (string?)node));
        Assert.Contains("EquipmentClassCode", required.Select(node => (string?)node));

        var equipmentNumber = (JsonObject)properties["EquipmentNumber"]!;
        Assert.Equal("string", (string?)equipmentNumber["type"]);
        Assert.Equal(32, (int?)equipmentNumber["maxLength"]);

        var material = Properties(Definition(schema, "MaterialDefinition"));
        var unitOfMeasure = (JsonObject)material["UnitOfMeasure"]!;
        Assert.Equal("string", (string?)unitOfMeasure["type"]);
        Assert.Equal(8, (int?)unitOfMeasure["maxLength"]);

        // Enums map to string + enum arrays.
        var status = (JsonObject)properties["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Available", statusValues.Select(node => (string?)node));
        Assert.Contains("Retired", statusValues.Select(node => (string?)node));
    }

    [Fact]
    public void ManufacturingSchema_AnnotatesLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new ManufacturingSchemaProvider().GetSchema())!;

        // Act
        var schedule = Properties(Definition(schema, "ProductionSchedule"));

        // Assert: the declared schema-internal FKs (schedule to equipment
        // and material) carry the generated description; the logical
        // cross-schema work-effort anchor is a plain Guid without an FK
        // description.
        var equipmentId = (JsonObject)schedule["EquipmentId"]!;
        Assert.Contains("Foreign key", (string?)equipmentId["description"]);
        Assert.Equal("string", (string?)equipmentId["type"]);
        Assert.Equal("uuid", (string?)equipmentId["format"]);

        var materialDefinitionId = (JsonObject)schedule["MaterialDefinitionId"]!;
        Assert.Contains("Foreign key", (string?)materialDefinitionId["description"]);

        var workEffortId = (JsonObject)schedule["WorkEffortId"]!;
        Assert.Null((string?)workEffortId["description"]);
        Assert.Equal("uuid", (string?)workEffortId["format"]);
    }

    [Fact]
    public void ManufacturingModule_IsAPluginModuleWithCapabilities()
    {
        // Arrange
        var module = new ManufacturingModule();

        // Act + Assert: the module template (TDS v3.0 section 7.1) needs
        // the M8 data module and the M9 endpoint contributor capabilities.
        Assert.IsAssignableFrom<IPluginModule>(module);
        Assert.IsAssignableFrom<INavigationProvider>(module);
        Assert.IsAssignableFrom<IDataModule>(module);
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    private static ManufacturingDbContext NewContext()
        => new(
            new DbContextOptionsBuilder<ManufacturingDbContext>()
                .UseNpgsql("Host=localhost;Database=erplight")
                .Options);

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
