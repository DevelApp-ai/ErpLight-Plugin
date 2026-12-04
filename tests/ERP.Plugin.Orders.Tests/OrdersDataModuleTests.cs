using System.Text.Json.Nodes;
using ERP.Plugin.Orders.Data;
using ERP.Plugin.Orders.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.Orders.Tests;

/// <summary>
/// DMR wave 1 data-module tests (TDS v2.0 §5, milestone M7): the module
/// contract, the orders schema mapping and the generated JSON Schema.
/// Cross-plugin references (customer, supplier, product) are logical Guids:
/// no foreign keys cross plugin schemas.
/// </summary>
public class OrdersDataModuleTests
{
    [Fact]
    public void OrdersModule_IsADataModule_WithOrdersSchemaAndDbContext()
    {
        // Arrange
        var module = new OrdersModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("orders", dataModule.Schema);
        Assert.Equal(typeof(OrdersDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void OrdersDbContext_UsesOrdersDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("orders", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void OrdersDbContext_MapsAllWave1Entities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(Order)));
        Assert.NotNull(context.Model.FindEntityType(typeof(SalesOrder)));
        Assert.NotNull(context.Model.FindEntityType(typeof(PurchaseOrder)));
        Assert.NotNull(context.Model.FindEntityType(typeof(OrderItem)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Quote)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Agreement)));
    }

    [Fact]
    public void OrderHierarchy_IsTablePerHierarchy_InSingleOrderTable()
    {
        // Arrange
        using var context = NewContext();
        var order = context.Model.FindEntityType(typeof(Order))!;
        var salesOrder = context.Model.FindEntityType(typeof(SalesOrder))!;
        var purchaseOrder = context.Model.FindEntityType(typeof(PurchaseOrder))!;

        // Act + Assert
        Assert.Equal("Order", order.GetTableName());
        Assert.Equal(order.GetTableName(), salesOrder.GetTableName());
        Assert.Equal(order.GetTableName(), purchaseOrder.GetTableName());
    }

    [Fact]
    public void OrdersSchemaProvider_ExposesOrdersModuleSchema()
    {
        // Arrange
        var provider = new OrdersSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("Orders", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("Orders module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "Order", "SalesOrder", "PurchaseOrder", "OrderItem", "Quote", "Agreement"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void OrdersSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new OrdersSchemaProvider().GetSchema())!;
        var salesOrder = Definition(schema, "SalesOrder");
        var properties = Properties(salesOrder);

        // Act
        var required = (JsonArray)salesOrder["required"]!;
        var orderNumber = (JsonObject)properties["OrderNumber"]!;
        var unitPrice = (JsonObject)Properties(Definition(schema, "OrderItem"))["UnitPrice"]!;

        // Assert
        Assert.Contains("OrderNumber", required.Select(node => (string?)node));
        Assert.Contains("OrderDate", required.Select(node => (string?)node));
        Assert.Contains("Status", required.Select(node => (string?)node));
        Assert.Contains("CustomerPartyId", required.Select(node => (string?)node));

        Assert.Equal("string", (string?)orderNumber["type"]);
        Assert.Equal(32, (int?)orderNumber["maxLength"]);
        Assert.Equal("number", (string?)unitPrice["type"]);
    }

    [Fact]
    public void OrdersSchema_AnnotatesForeignKeysAndLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new OrdersSchemaProvider().GetSchema())!;

        var salesOrderProperties = Properties(Definition(schema, "SalesOrder"));
        var orderItemProperties = Properties(Definition(schema, "OrderItem"));

        // Act
        var orderItemOrderId = (JsonObject)orderItemProperties["OrderId"]!;
        var customerPartyId = (JsonObject)salesOrderProperties["CustomerPartyId"]!;
        var status = (JsonObject)salesOrderProperties["Status"]!;

        // Assert
        // The one declared foreign key (orders schema) is annotated.
        Assert.Equal("Foreign key to Order.", (string?)orderItemOrderId["description"]);

        // Cross-plugin references stay logical: no FK annotation.
        Assert.Null(customerPartyId["description"]);

        // Enums become string + enum constraints.
        Assert.Equal(
            new[] { "Created", "Approved", "Fulfilled", "Cancelled" },
            ((JsonArray)status["enum"]!).Select(node => (string?)node));
    }

    private static OrdersDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<OrdersDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        return new OrdersDbContext(options);
    }

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
