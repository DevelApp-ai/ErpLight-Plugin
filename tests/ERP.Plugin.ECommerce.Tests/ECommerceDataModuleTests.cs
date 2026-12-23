using System.Text.Json.Nodes;
using ERP.Plugin.ECommerce.Data;
using ERP.Plugin.ECommerce.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.ECommerce.Tests;

/// <summary>
/// Data-module tests for the E-Commerce plugin (TDS v3.0 section 7,
/// milestone M23): the module contract, the ecommerce schema mapping
/// and the generated JSON Schema for the GS1-anchored catalog, trading
/// party and commerce order entities.
/// </summary>
public class ECommerceDataModuleTests
{
    [Fact]
    public void ECommerceModule_IsADataModule_WithECommerceSchemaAndDbContext()
    {
        // Arrange
        var module = new ECommerceModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("ecommerce", dataModule.Schema);
        Assert.Equal(typeof(ECommerceDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void ECommerceModule_IdAndVersion_FollowTheModuleTemplate()
    {
        // Arrange
        var module = new ECommerceModule();

        // Act + Assert
        Assert.Equal("ECommerce", module.ModuleId);
        Assert.Equal("ECommerce", module.Module.ToString());
        Assert.Equal("ECommerceModule", module.Name.ToString());
        Assert.Equal("1.0.0", module.Version.ToString());
    }

    [Fact]
    public void ECommerceDbContext_UsesECommerceDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("ecommerce", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void ECommerceDbContext_MapsAllModuleEntities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(CatalogItem)));
        Assert.NotNull(context.Model.FindEntityType(typeof(TradingParty)));
        Assert.NotNull(context.Model.FindEntityType(typeof(CommerceOrder)));
        Assert.NotNull(context.Model.FindEntityType(typeof(CommerceOrderItem)));
    }

    [Fact]
    public void ECommerceDbContext_KeepsUniqueBusinessNumbersAndLogicalRefs()
    {
        // Arrange
        using var context = NewContext();

        // Act
        var item = context.Model.FindEntityType(typeof(CatalogItem))!;
        var party = context.Model.FindEntityType(typeof(TradingParty))!;
        var order = context.Model.FindEntityType(typeof(CommerceOrder))!;
        var line = context.Model.FindEntityType(typeof(CommerceOrderItem))!;

        // Assert: the business keys are unique (the trading party's unique
        // key is the GLN itself), and the only schema-internal FKs are the
        // order to its buyer and seller and the order line to its order and
        // catalog item.
        foreach (var (entityType, numberProperty) in new[]
                 {
                     (item, nameof(CatalogItem.ItemNumber)),
                     (party, nameof(TradingParty.PartyGln)),
                     (order, nameof(CommerceOrder.OrderNumber))
                 })
        {
            var numberIndex = entityType.GetIndexes()
                .Single(index => index.Properties.Single().Name == numberProperty);
            Assert.True(numberIndex.IsUnique);
        }

        var orderFks = order.GetForeignKeys().ToList();
        Assert.Equal(2, orderFks.Count);
        Assert.All(orderFks, fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        var buyerFk = orderFks.Single(fk => fk.Properties.Single().Name == nameof(CommerceOrder.BuyerTradingPartyId));
        var sellerFk = orderFks.Single(fk => fk.Properties.Single().Name == nameof(CommerceOrder.SellerTradingPartyId));
        Assert.Equal(typeof(TradingParty), buyerFk.PrincipalEntityType.ClrType);
        Assert.Equal(typeof(TradingParty), sellerFk.PrincipalEntityType.ClrType);

        var lineFks = line.GetForeignKeys().ToList();
        Assert.Equal(2, lineFks.Count);
        Assert.All(lineFks, fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        var orderFk = lineFks.Single(fk => fk.Properties.Single().Name == nameof(CommerceOrderItem.OrderId));
        var itemFk = lineFks.Single(fk => fk.Properties.Single().Name == nameof(CommerceOrderItem.CatalogItemId));
        Assert.Equal(typeof(CommerceOrder), orderFk.PrincipalEntityType.ClrType);
        Assert.Equal(typeof(CatalogItem), itemFk.PrincipalEntityType.ClrType);

        // The trading organization party reference stays logical: no FK
        // crosses the schema boundary.
        Assert.Empty(item.GetForeignKeys());
        Assert.Empty(party.GetForeignKeys());
    }

    [Fact]
    public void ECommerceSchemaProvider_ExposesECommerceModuleSchema()
    {
        // Arrange
        var provider = new ECommerceSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("ECommerce", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("ECommerce module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "CatalogItem", "TradingParty", "CommerceOrder", "CommerceOrderItem"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void ECommerceSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new ECommerceSchemaProvider().GetSchema())!;

        // Act
        var item = Definition(schema, "CatalogItem");
        var properties = Properties(item);
        var required = (JsonArray)item["required"]!;

        // Assert
        Assert.Contains("ItemNumber", required.Select(node => (string?)node));
        Assert.Contains("Name", required.Select(node => (string?)node));

        var itemNumber = (JsonObject)properties["ItemNumber"]!;
        Assert.Equal("string", (string?)itemNumber["type"]);
        Assert.Equal(32, (int?)itemNumber["maxLength"]);

        var gtin = (JsonObject)properties["Gtin"]!;
        Assert.Equal("string", (string?)gtin["type"]);
        Assert.Equal(14, (int?)gtin["maxLength"]);

        var party = Properties(Definition(schema, "TradingParty"));
        var partyGln = (JsonObject)party["PartyGln"]!;
        Assert.Equal(13, (int?)partyGln["maxLength"]);

        // Enums map to string + enum arrays.
        var order = Properties(Definition(schema, "CommerceOrder"));
        var status = (JsonObject)order["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Acknowledged", statusValues.Select(node => (string?)node));
        Assert.Contains("InProgress", statusValues.Select(node => (string?)node));
        Assert.Contains("Completed", statusValues.Select(node => (string?)node));
    }

    [Fact]
    public void ECommerceSchema_AnnotatesLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new ECommerceSchemaProvider().GetSchema())!;

        // Act
        var order = Properties(Definition(schema, "CommerceOrder"));
        var line = Properties(Definition(schema, "CommerceOrderItem"));
        var party = Properties(Definition(schema, "TradingParty"));

        // Assert: the declared FKs (order to buyer and seller, line to
        // order and catalog item) carry the generated description; the
        // logical cross-schema ref (the trading organization party) is a
        // plain Guid without an FK description.
        var buyerId = (JsonObject)order["BuyerTradingPartyId"]!;
        Assert.Contains("Foreign key", (string?)buyerId["description"]);
        Assert.Equal("string", (string?)buyerId["type"]);
        Assert.Equal("uuid", (string?)buyerId["format"]);

        var lineOrderId = (JsonObject)line["OrderId"]!;
        Assert.Contains("Foreign key", (string?)lineOrderId["description"]);
        var lineItemId = (JsonObject)line["CatalogItemId"]!;
        Assert.Contains("Foreign key", (string?)lineItemId["description"]);

        var organizationPartyId = (JsonObject)party["PartyId"]!;
        Assert.Null((string?)organizationPartyId["description"]);
        Assert.Equal("uuid", (string?)organizationPartyId["format"]);
    }

    [Fact]
    public void ECommerceModule_IsAPluginModuleWithCapabilities()
    {
        // Arrange
        var module = new ECommerceModule();

        // Act + Assert: the module template (TDS v3.0 section 7.1) needs
        // the M8 data module and the M9 endpoint contributor capabilities.
        Assert.IsAssignableFrom<IPluginModule>(module);
        Assert.IsAssignableFrom<INavigationProvider>(module);
        Assert.IsAssignableFrom<IDataModule>(module);
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    private static ECommerceDbContext NewContext()
        => new(
            new DbContextOptionsBuilder<ECommerceDbContext>()
                .UseNpgsql("Host=localhost;Database=erplight")
                .Options);

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
