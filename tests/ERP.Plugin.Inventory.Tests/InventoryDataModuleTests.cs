using System.Text.Json.Nodes;
using ERP.Plugin.Inventory.Data;
using ERP.Plugin.Inventory.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.Inventory.Tests;

/// <summary>
/// DMR wave 2 data-module tests (TDS v2.0 §5, milestone M8): the module
/// contract, the inventory schema mapping and the generated JSON Schema for
/// the shipment (DMR 5-x) entities.
/// </summary>
public class InventoryDataModuleTests
{
    [Fact]
    public void InventoryModule_IsADataModule_WithInventorySchemaAndDbContext()
    {
        // Arrange
        var module = new InventoryModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("inventory", dataModule.Schema);
        Assert.Equal(typeof(InventoryDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void InventoryDbContext_UsesInventoryDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("inventory", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void InventoryDbContext_MapsAllWave2Entities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(Shipment)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ShipmentItem)));
        Assert.NotNull(context.Model.FindEntityType(typeof(BillOfLading)));
        Assert.NotNull(context.Model.FindEntityType(typeof(InventoryItem)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ItemIssuance)));
    }

    [Fact]
    public void InventorySchemaProvider_ExposesInventoryModuleSchema()
    {
        // Arrange
        var provider = new InventorySchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("Inventory", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("Inventory module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "Shipment", "ShipmentItem", "BillOfLading", "InventoryItem",
                     "ItemIssuance"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void InventorySchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new InventorySchemaProvider().GetSchema())!;
        var shipment = Definition(schema, "Shipment");
        var properties = Properties(shipment);

        // Act
        var required = (JsonArray)shipment["required"]!;
        var shipmentNumber = (JsonObject)properties["ShipmentNumber"]!;
        var trackingNumber = (JsonObject)properties["TrackingNumber"]!;

        // Assert
        Assert.Contains("ShipmentNumber", required.Select(node => (string?)node));
        Assert.Contains("ShipmentDate", required.Select(node => (string?)node));
        Assert.Contains("FromPartyId", required.Select(node => (string?)node));
        Assert.Equal("string", (string?)shipmentNumber["type"]);
        Assert.Equal(32, (int?)shipmentNumber["maxLength"]);
        Assert.Equal("string", (string?)trackingNumber["type"]);
        Assert.Equal(64, (int?)trackingNumber["maxLength"]);

        // Enums map to string + enum arrays.
        var status = (JsonObject)properties["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("InTransit", statusValues.Select(node => (string?)node));
        Assert.Contains("Delivered", statusValues.Select(node => (string?)node));
    }

    [Fact]
    public void InventorySchema_AnnotatesForeignKeys()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new InventorySchemaProvider().GetSchema())!;

        var itemProperties = Properties(Definition(schema, "ShipmentItem"));
        var billProperties = Properties(Definition(schema, "BillOfLading"));
        var issuanceProperties = Properties(Definition(schema, "ItemIssuance"));

        // Act
        var shipmentId = (JsonObject)itemProperties["ShipmentId"]!;
        var billShipmentId = (JsonObject)billProperties["ShipmentId"]!;
        var inventoryItemId = (JsonObject)issuanceProperties["InventoryItemId"]!;

        // Assert
        Assert.Equal("Foreign key to Shipment.", (string?)shipmentId["description"]);
        Assert.Equal("Foreign key to Shipment.", (string?)billShipmentId["description"]);
        Assert.Equal("Foreign key to InventoryItem.", (string?)inventoryItemId["description"]);
    }

    private static InventoryDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        return new InventoryDbContext(options);
    }

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
