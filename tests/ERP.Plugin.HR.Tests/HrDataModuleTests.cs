using System.Text.Json.Nodes;
using ERP.Plugin.HR.Data;
using ERP.Plugin.HR.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.HR.Tests;

/// <summary>
/// DMR wave 2 data-module tests (TDS v2.0 §5, milestone M8): the module
/// contract, the hr schema mapping and the generated JSON Schema for the
/// HR (DMR 9-x) entities.
/// </summary>
public class HrDataModuleTests
{
    [Fact]
    public void HRModule_IsADataModule_WithHrSchemaAndDbContext()
    {
        // Arrange
        var module = new HRModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("hr", dataModule.Schema);
        Assert.Equal(typeof(HrDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void HrDbContext_UsesHrDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("hr", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void HrDbContext_MapsAllWave2Entities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(Employee)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Position)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Employment)));
        Assert.NotNull(context.Model.FindEntityType(typeof(PayCheck)));
        Assert.NotNull(context.Model.FindEntityType(typeof(PartySkill)));
    }

    [Fact]
    public void HrSchemaProvider_ExposesHrModuleSchema()
    {
        // Arrange
        var provider = new HrSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("HR", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("HR module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "Employee", "Position", "Employment", "PayCheck", "PartySkill"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void HrSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new HrSchemaProvider().GetSchema())!;
        var employee = Definition(schema, "Employee");
        var properties = Properties(employee);

        // Act
        var required = (JsonArray)employee["required"]!;
        var employeeNumber = (JsonObject)properties["EmployeeNumber"]!;

        // Assert
        Assert.Contains("EmployeeNumber", required.Select(node => (string?)node));
        Assert.Contains("HiredDate", required.Select(node => (string?)node));
        Assert.Contains("PartyId", required.Select(node => (string?)node));
        Assert.Equal("string", (string?)employeeNumber["type"]);
        Assert.Equal(32, (int?)employeeNumber["maxLength"]);

        // Enums map to string + enum arrays.
        var status = (JsonObject)Properties(Definition(schema, "Employment"))["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Active", statusValues.Select(node => (string?)node));
        Assert.Contains("Terminated", statusValues.Select(node => (string?)node));
    }

    [Fact]
    public void HrSchema_AnnotatesForeignKeys()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new HrSchemaProvider().GetSchema())!;

        var employmentProperties = Properties(Definition(schema, "Employment"));
        var payCheckProperties = Properties(Definition(schema, "PayCheck"));

        // Act
        var employeeId = (JsonObject)employmentProperties["EmployeeId"]!;
        var positionId = (JsonObject)employmentProperties["PositionId"]!;
        var payCheckEmployeeId = (JsonObject)payCheckProperties["EmployeeId"]!;

        // Assert
        Assert.Equal("Foreign key to Employee.", (string?)employeeId["description"]);
        Assert.Equal("Foreign key to Position.", (string?)positionId["description"]);
        Assert.Equal("Foreign key to Employee.", (string?)payCheckEmployeeId["description"]);
    }

    private static HrDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<HrDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        return new HrDbContext(options);
    }

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
