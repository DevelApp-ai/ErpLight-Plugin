using System.Text.Json.Nodes;
using ERP.Plugin.ProfessionalServices.Data;
using ERP.Plugin.ProfessionalServices.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.ProfessionalServices.Tests;

/// <summary>
/// Data-module tests for the Professional Services plugin (TDS v3.0
/// section 7, milestone M19): the module contract, the
/// professionalservices schema mapping and the generated JSON Schema
/// for the expense, billing-rate and engagement-invoice entities.
/// </summary>
public class ProfessionalServicesDataModuleTests
{
    [Fact]
    public void ProfessionalServicesModule_IsADataModule_WithProfessionalServicesSchemaAndDbContext()
    {
        // Arrange
        var module = new ProfessionalServicesModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("professionalservices", dataModule.Schema);
        Assert.Equal(typeof(ProfessionalServicesDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void ProfessionalServicesModule_IdAndVersion_FollowTheModuleTemplate()
    {
        // Arrange
        var module = new ProfessionalServicesModule();

        // Act + Assert
        Assert.Equal("ProfessionalServices", module.ModuleId);
        Assert.Equal("ProfessionalServices", module.Module.ToString());
        Assert.Equal("ProfessionalServicesModule", module.Name.ToString());
        Assert.Equal("1.0.0", module.Version.ToString());
    }

    [Fact]
    public void ProfessionalServicesDbContext_UsesProfessionalServicesDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("professionalservices", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void ProfessionalServicesDbContext_MapsAllModuleEntities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(Expense)));
        Assert.NotNull(context.Model.FindEntityType(typeof(BillingRate)));
        Assert.NotNull(context.Model.FindEntityType(typeof(EngagementInvoice)));
        Assert.NotNull(context.Model.FindEntityType(typeof(InvoiceLine)));
    }

    [Fact]
    public void ProfessionalServicesDbContext_KeepsUniqueBusinessNumbersAndLogicalRefs()
    {
        // Arrange
        using var context = NewContext();

        // Act
        var expense = context.Model.FindEntityType(typeof(Expense))!;
        var invoice = context.Model.FindEntityType(typeof(EngagementInvoice))!;

        // Assert: the business numbers are unique, and the only
        // schema-internal FK is the invoice line to its invoice.
        var expenseNumberIndex = expense.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(Expense.ExpenseNumber));
        Assert.True(expenseNumberIndex.IsUnique);
        var invoiceNumberIndex = invoice.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(EngagementInvoice.InvoiceNumber));
        Assert.True(invoiceNumberIndex.IsUnique);

        var line = context.Model.FindEntityType(typeof(InvoiceLine))!;
        var foreignKeys = line.GetForeignKeys().ToList();
        var invoiceFk = Assert.Single(foreignKeys);
        Assert.Equal(nameof(InvoiceLine.EngagementInvoiceId), invoiceFk.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, invoiceFk.DeleteBehavior);

        // The work-effort, party, time-entry and expense references stay
        // logical: no FK crosses the schema boundary.
        Assert.Empty(expense.GetForeignKeys());
        Assert.Empty(invoice.GetForeignKeys());
    }

    [Fact]
    public void ProfessionalServicesSchemaProvider_ExposesProfessionalServicesModuleSchema()
    {
        // Arrange
        var provider = new ProfessionalServicesSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("ProfessionalServices", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("ProfessionalServices module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "Expense", "BillingRate", "EngagementInvoice", "InvoiceLine"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void ProfessionalServicesSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new ProfessionalServicesSchemaProvider().GetSchema())!;

        // Act
        var expense = Definition(schema, "Expense");
        var properties = Properties(expense);
        var required = (JsonArray)expense["required"]!;

        // Assert
        Assert.Contains("ExpenseNumber", required.Select(node => (string?)node));
        Assert.Contains("WorkEffortId", required.Select(node => (string?)node));
        Assert.Contains("PartyId", required.Select(node => (string?)node));

        var expenseNumber = (JsonObject)properties["ExpenseNumber"]!;
        Assert.Equal("string", (string?)expenseNumber["type"]);
        Assert.Equal(32, (int?)expenseNumber["maxLength"]);

        var currency = (JsonObject)properties["Currency"]!;
        Assert.Equal("string", (string?)currency["type"]);
        Assert.Equal(3, (int?)currency["maxLength"]);

        // Enums map to string + enum arrays.
        var status = (JsonObject)properties["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Draft", statusValues.Select(node => (string?)node));
        Assert.Contains("Reimbursed", statusValues.Select(node => (string?)node));
    }

    [Fact]
    public void ProfessionalServicesSchema_AnnotatesLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new ProfessionalServicesSchemaProvider().GetSchema())!;

        // Act
        var expense = Properties(Definition(schema, "Expense"));
        var line = Properties(Definition(schema, "InvoiceLine"));

        // Assert: the declared FK (invoice line to invoice) carries the
        // generated description; the logical cross-schema refs are plain
        // Guids without FK descriptions.
        var engagementInvoiceId = (JsonObject)line["EngagementInvoiceId"]!;
        Assert.Contains("Foreign key", (string?)engagementInvoiceId["description"]);
        Assert.Equal("string", (string?)engagementInvoiceId["type"]);
        Assert.Equal("uuid", (string?)engagementInvoiceId["format"]);

        var workEffortId = (JsonObject)expense["WorkEffortId"]!;
        Assert.Null((string?)workEffortId["description"]);
        Assert.Equal("uuid", (string?)workEffortId["format"]);
    }

    [Fact]
    public void ProfessionalServicesModule_IsAPluginModuleWithCapabilities()
    {
        // Arrange
        var module = new ProfessionalServicesModule();

        // Act + Assert: the module template (TDS v3.0 section 7.1) needs
        // the M8 data module and the M9 endpoint contributor capabilities.
        Assert.IsAssignableFrom<IPluginModule>(module);
        Assert.IsAssignableFrom<INavigationProvider>(module);
        Assert.IsAssignableFrom<IDataModule>(module);
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    private static ProfessionalServicesDbContext NewContext()
        => new(
            new DbContextOptionsBuilder<ProfessionalServicesDbContext>()
                .UseNpgsql("Host=localhost;Database=erplight")
                .Options);

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
