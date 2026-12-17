using System.Text.Json.Nodes;
using ERP.Plugin.Telecommunications.Data;
using ERP.Plugin.Telecommunications.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.Telecommunications.Tests;

/// <summary>
/// Data-module tests for the Telecommunications plugin (TDS v3.0
/// section 7, milestone M22): the module contract, the
/// telecommunications schema mapping and the generated JSON Schema for
/// the TMF-shaped product catalog and ordering entities.
/// </summary>
public class TelecommunicationsDataModuleTests
{
    [Fact]
    public void TelecommunicationsModule_IsADataModule_WithTelecommunicationsSchemaAndDbContext()
    {
        // Arrange
        var module = new TelecommunicationsModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("telecommunications", dataModule.Schema);
        Assert.Equal(typeof(TelecommunicationsDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void TelecommunicationsModule_IdAndVersion_FollowTheModuleTemplate()
    {
        // Arrange
        var module = new TelecommunicationsModule();

        // Act + Assert
        Assert.Equal("Telecommunications", module.ModuleId);
        Assert.Equal("Telecommunications", module.Module.ToString());
        Assert.Equal("TelecommunicationsModule", module.Name.ToString());
        Assert.Equal("1.0.0", module.Version.ToString());
    }

    [Fact]
    public void TelecommunicationsDbContext_UsesTelecommunicationsDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("telecommunications", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void TelecommunicationsDbContext_MapsAllModuleEntities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(ProductSpecification)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ProductOffering)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ProductOrder)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ProductOrderItem)));
    }

    [Fact]
    public void TelecommunicationsDbContext_KeepsUniqueBusinessNumbersAndLogicalRefs()
    {
        // Arrange
        using var context = NewContext();

        // Act
        var specification = context.Model.FindEntityType(typeof(ProductSpecification))!;
        var offering = context.Model.FindEntityType(typeof(ProductOffering))!;
        var order = context.Model.FindEntityType(typeof(ProductOrder))!;
        var orderItem = context.Model.FindEntityType(typeof(ProductOrderItem))!;

        // Assert: the business numbers are unique, and the only
        // schema-internal FKs are the offering to its specification and
        // the order item to its order and offering.
        foreach (var (entityType, numberProperty) in new[]
                 {
                     (specification, nameof(ProductSpecification.SpecificationNumber)),
                     (offering, nameof(ProductOffering.OfferingNumber)),
                     (order, nameof(ProductOrder.OrderNumber))
                 })
        {
            var numberIndex = entityType.GetIndexes()
                .Single(index => index.Properties.Single().Name == numberProperty);
            Assert.True(numberIndex.IsUnique);
        }

        var offeringFks = offering.GetForeignKeys().ToList();
        var specificationFk = Assert.Single(offeringFks);
        Assert.Equal(nameof(ProductOffering.SpecificationId), specificationFk.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, specificationFk.DeleteBehavior);
        Assert.Equal(typeof(ProductSpecification), specificationFk.PrincipalEntityType.ClrType);

        var orderItemFks = orderItem.GetForeignKeys().ToList();
        Assert.Equal(2, orderItemFks.Count);
        Assert.All(orderItemFks, fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        var orderFk = orderItemFks.Single(fk => fk.Properties.Single().Name == nameof(ProductOrderItem.OrderId));
        var offeringFk = orderItemFks.Single(fk => fk.Properties.Single().Name == nameof(ProductOrderItem.OfferingId));
        Assert.Equal(typeof(ProductOrder), orderFk.PrincipalEntityType.ClrType);
        Assert.Equal(typeof(ProductOffering), offeringFk.PrincipalEntityType.ClrType);

        // The customer party reference stays logical: no FK crosses the
        // schema boundary.
        Assert.Empty(specification.GetForeignKeys());
        Assert.Empty(order.GetForeignKeys());
    }

    [Fact]
    public void TelecommunicationsSchemaProvider_ExposesTelecommunicationsModuleSchema()
    {
        // Arrange
        var provider = new TelecommunicationsSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("Telecommunications", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("Telecommunications module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "ProductSpecification", "ProductOffering", "ProductOrder", "ProductOrderItem"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void TelecommunicationsSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new TelecommunicationsSchemaProvider().GetSchema())!;

        // Act
        var specification = Definition(schema, "ProductSpecification");
        var properties = Properties(specification);
        var required = (JsonArray)specification["required"]!;

        // Assert
        Assert.Contains("SpecificationNumber", required.Select(node => (string?)node));
        Assert.Contains("Name", required.Select(node => (string?)node));

        var specificationNumber = (JsonObject)properties["SpecificationNumber"]!;
        Assert.Equal("string", (string?)specificationNumber["type"]);
        Assert.Equal(32, (int?)specificationNumber["maxLength"]);

        var name = (JsonObject)properties["Name"]!;
        Assert.Equal("string", (string?)name["type"]);
        Assert.Equal(200, (int?)name["maxLength"]);

        // Enums map to string + enum arrays.
        var order = Properties(Definition(schema, "ProductOrder"));
        var status = (JsonObject)order["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Acknowledged", statusValues.Select(node => (string?)node));
        Assert.Contains("InProgress", statusValues.Select(node => (string?)node));
        Assert.Contains("Completed", statusValues.Select(node => (string?)node));

        var orderItem = Properties(Definition(schema, "ProductOrderItem"));
        var action = (JsonObject)orderItem["Action"]!;
        var actionValues = (JsonArray)action["enum"]!;
        Assert.Contains("Add", actionValues.Select(node => (string?)node));
        Assert.Contains("Modify", actionValues.Select(node => (string?)node));
        Assert.Contains("Remove", actionValues.Select(node => (string?)node));
    }

    [Fact]
    public void TelecommunicationsSchema_AnnotatesLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new TelecommunicationsSchemaProvider().GetSchema())!;

        // Act
        var offering = Properties(Definition(schema, "ProductOffering"));
        var orderItem = Properties(Definition(schema, "ProductOrderItem"));
        var order = Properties(Definition(schema, "ProductOrder"));

        // Assert: the declared FKs (offering to specification, order item
        // to order and offering) carry the generated description; the
        // logical cross-schema ref (the customer party) is a plain Guid
        // without an FK description.
        var offeringSpecificationId = (JsonObject)offering["SpecificationId"]!;
        Assert.Contains("Foreign key", (string?)offeringSpecificationId["description"]);
        Assert.Equal("string", (string?)offeringSpecificationId["type"]);
        Assert.Equal("uuid", (string?)offeringSpecificationId["format"]);

        var itemOrderId = (JsonObject)orderItem["OrderId"]!;
        Assert.Contains("Foreign key", (string?)itemOrderId["description"]);
        var itemOfferingId = (JsonObject)orderItem["OfferingId"]!;
        Assert.Contains("Foreign key", (string?)itemOfferingId["description"]);

        var customerPartyId = (JsonObject)order["CustomerPartyId"]!;
        Assert.Null((string?)customerPartyId["description"]);
        Assert.Equal("uuid", (string?)customerPartyId["format"]);
    }

    [Fact]
    public void TelecommunicationsModule_IsAPluginModuleWithCapabilities()
    {
        // Arrange
        var module = new TelecommunicationsModule();

        // Act + Assert: the module template (TDS v3.0 section 7.1) needs
        // the M8 data module and the M9 endpoint contributor capabilities.
        Assert.IsAssignableFrom<IPluginModule>(module);
        Assert.IsAssignableFrom<INavigationProvider>(module);
        Assert.IsAssignableFrom<IDataModule>(module);
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    private static TelecommunicationsDbContext NewContext()
        => new(
            new DbContextOptionsBuilder<TelecommunicationsDbContext>()
                .UseNpgsql("Host=localhost;Database=erplight")
                .Options);

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
