using System.Text.Json.Nodes;
using ERP.Plugin.Party.Data;
using ERP.Plugin.Party.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.Party.Tests;

/// <summary>
/// DMR wave 1 data-module tests (TDS v2.0 §5, milestone M7): the module
/// contract, the party schema mapping and the generated JSON Schema.
/// </summary>
public class PartyDataModuleTests
{
    [Fact]
    public void PartyModule_IsADataModule_WithPartySchemaAndDbContext()
    {
        // Arrange
        var module = new PartyModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("party", dataModule.Schema);
        Assert.Equal(typeof(PartyDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void PartyDbContext_UsesPartyDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("party", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void PartyDbContext_MapsAllWave1Entities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(Entities.Party)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Person)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Organization)));
        Assert.NotNull(context.Model.FindEntityType(typeof(PartyRole)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Customer)));
        Assert.NotNull(context.Model.FindEntityType(typeof(PostalAddress)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ContactMechanism)));
        Assert.NotNull(context.Model.FindEntityType(typeof(CommunicationEvent)));
    }

    [Fact]
    public void PartyHierarchy_IsTablePerHierarchy_InSinglePartyTable()
    {
        // Arrange
        using var context = NewContext();
        var party = context.Model.FindEntityType(typeof(Entities.Party))!;
        var person = context.Model.FindEntityType(typeof(Person))!;
        var organization = context.Model.FindEntityType(typeof(Organization))!;

        // Act + Assert
        Assert.Equal("Party", party.GetTableName());
        Assert.Equal(party.GetTableName(), person.GetTableName());
        Assert.Equal(party.GetTableName(), organization.GetTableName());
    }

    [Fact]
    public void PartySchemaProvider_ExposesPartyModuleSchema()
    {
        // Arrange
        var provider = new PartySchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("Party", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("Party module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "Party", "Person", "Organization", "PartyRole", "Customer",
                     "PostalAddress", "ContactMechanism", "CommunicationEvent"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void PartySchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new PartySchemaProvider().GetSchema())!;
        var person = Definition(schema, "Person");
        var properties = Properties(person);

        // Act
        var required = (JsonArray)person["required"]!;
        var partyNumber = (JsonObject)properties["PartyNumber"]!;
        var dateOfBirth = (JsonObject)properties["DateOfBirth"]!;

        // Assert
        Assert.Contains("PartyNumber", required.Select(node => (string?)node));
        Assert.Contains("FirstName", required.Select(node => (string?)node));
        Assert.Contains("LastName", required.Select(node => (string?)node));

        Assert.Equal("string", (string?)partyNumber["type"]);
        Assert.Equal(32, (int?)partyNumber["maxLength"]);
        Assert.Equal("date-time", (string?)dateOfBirth["format"]);
    }

    [Fact]
    public void PartySchema_AnnotatesForeignKeysAndEnums()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new PartySchemaProvider().GetSchema())!;

        var roleProperties = Properties(Definition(schema, "PartyRole"));
        var customerProperties = Properties(Definition(schema, "Customer"));

        // Act
        var rolePartyId = (JsonObject)roleProperties["PartyId"]!;
        var customerPartyId = (JsonObject)customerProperties["PartyId"]!;
        var roleType = (JsonObject)roleProperties["RoleType"]!;
        var status = (JsonObject)customerProperties["Status"]!;

        // Assert
        // Declared foreign keys are annotated with the referenced entity.
        Assert.Equal("Foreign key to Party.", (string?)rolePartyId["description"]);
        Assert.Equal("Foreign key to Party.", (string?)customerPartyId["description"]);

        // Enums become string + enum constraints.
        Assert.Equal("string", (string?)roleType["type"]);
        Assert.Equal(
            new[] { "Customer", "Supplier", "Employee", "Contact" },
            ((JsonArray)roleType["enum"]!).Select(node => (string?)node));

        Assert.Equal(
            new[] { "Active", "Inactive", "Blocked" },
            ((JsonArray)status["enum"]!).Select(node => (string?)node));
    }

    private static PartyDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<PartyDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        return new PartyDbContext(options);
    }

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
