using System.Text.Json.Nodes;
using ERP.Plugin.Finance.Data;
using ERP.Plugin.Finance.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.Finance.Tests;

/// <summary>
/// DMR wave 2 data-module tests (TDS v2.0 §5, milestone M8): the module
/// contract, the finance schema mapping and the generated JSON Schema for
/// the invoicing (DMR 7-x) and accounting (DMR 8-x) entities.
/// </summary>
public class FinanceDataModuleTests
{
    [Fact]
    public void FinanceModule_IsADataModule_WithFinanceSchemaAndDbContext()
    {
        // Arrange
        var module = new FinanceModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("finance", dataModule.Schema);
        Assert.Equal(typeof(FinanceDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void FinanceDbContext_UsesFinanceDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("finance", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void FinanceDbContext_MapsAllWave2Entities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(Invoice)));
        Assert.NotNull(context.Model.FindEntityType(typeof(InvoiceItem)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Payment)));
        Assert.NotNull(context.Model.FindEntityType(typeof(PaymentApplication)));
        Assert.NotNull(context.Model.FindEntityType(typeof(BillingAccount)));
        Assert.NotNull(context.Model.FindEntityType(typeof(GlAccount)));
        Assert.NotNull(context.Model.FindEntityType(typeof(AccountingTransaction)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Budget)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Depreciation)));
    }

    [Fact]
    public void FinanceSchemaProvider_ExposesFinanceModuleSchema()
    {
        // Arrange
        var provider = new FinanceSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("Finance", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("Finance module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "Invoice", "InvoiceItem", "Payment", "PaymentApplication",
                     "BillingAccount", "GlAccount", "AccountingTransaction",
                     "Budget", "Depreciation"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void FinanceSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new FinanceSchemaProvider().GetSchema())!;
        var invoice = Definition(schema, "Invoice");
        var properties = Properties(invoice);

        // Act
        var required = (JsonArray)invoice["required"]!;
        var invoiceNumber = (JsonObject)properties["InvoiceNumber"]!;
        var currencyCode = (JsonObject)properties["CurrencyCode"]!;

        // Assert
        Assert.Contains("InvoiceNumber", required.Select(node => (string?)node));
        Assert.Contains("InvoiceDate", required.Select(node => (string?)node));
        Assert.Contains("BillingAccountId", required.Select(node => (string?)node));
        Assert.Equal("string", (string?)invoiceNumber["type"]);
        Assert.Equal(32, (int?)invoiceNumber["maxLength"]);
        Assert.Equal("string", (string?)currencyCode["type"]);
        Assert.Equal(3, (int?)currencyCode["maxLength"]);

        // Enums map to string + enum arrays.
        var status = (JsonObject)properties["Status"]!;
        Assert.Equal("string", (string?)status["type"]);
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Draft", statusValues.Select(node => (string?)node));
        Assert.Contains("Paid", statusValues.Select(node => (string?)node));
    }

    [Fact]
    public void FinanceSchema_AnnotatesForeignKeys()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new FinanceSchemaProvider().GetSchema())!;

        var invoiceProperties = Properties(Definition(schema, "Invoice"));
        var itemProperties = Properties(Definition(schema, "InvoiceItem"));
        var applicationProperties = Properties(Definition(schema, "PaymentApplication"));

        // Act
        var billingAccountId = (JsonObject)invoiceProperties["BillingAccountId"]!;
        var invoiceId = (JsonObject)itemProperties["InvoiceId"]!;
        var paymentId = (JsonObject)applicationProperties["PaymentId"]!;
        var applicationInvoiceId = (JsonObject)applicationProperties["InvoiceId"]!;

        // Assert
        Assert.Equal("Foreign key to BillingAccount.", (string?)billingAccountId["description"]);
        Assert.Equal("Foreign key to Invoice.", (string?)invoiceId["description"]);
        Assert.Equal("Foreign key to Payment.", (string?)paymentId["description"]);
        Assert.Equal("Foreign key to Invoice.", (string?)applicationInvoiceId["description"]);
    }

    private static FinanceDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        return new FinanceDbContext(options);
    }

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
