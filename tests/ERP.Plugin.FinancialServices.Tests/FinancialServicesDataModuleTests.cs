using System.Text.Json.Nodes;
using ERP.Plugin.FinancialServices.Data;
using ERP.Plugin.FinancialServices.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.FinancialServices.Tests;

/// <summary>
/// Data-module tests for the Financial Services plugin (TDS v3.0
/// section 7, milestone M20): the module contract, the
/// financialservices schema mapping and the generated JSON Schema
/// for the payment instruction, credit transfer and payment return
/// entities.
/// </summary>
public class FinancialServicesDataModuleTests
{
    [Fact]
    public void FinancialServicesModule_IsADataModule_WithFinancialServicesSchemaAndDbContext()
    {
        // Arrange
        var module = new FinancialServicesModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("financialservices", dataModule.Schema);
        Assert.Equal(typeof(FinancialServicesDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void FinancialServicesModule_IdAndVersion_FollowTheModuleTemplate()
    {
        // Arrange
        var module = new FinancialServicesModule();

        // Act + Assert
        Assert.Equal("FinancialServices", module.ModuleId);
        Assert.Equal("FinancialServices", module.Module.ToString());
        Assert.Equal("FinancialServicesModule", module.Name.ToString());
        Assert.Equal("1.0.0", module.Version.ToString());
    }

    [Fact]
    public void FinancialServicesDbContext_UsesFinancialServicesDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("financialservices", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void FinancialServicesDbContext_MapsAllModuleEntities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(PaymentInstruction)));
        Assert.NotNull(context.Model.FindEntityType(typeof(CreditTransfer)));
        Assert.NotNull(context.Model.FindEntityType(typeof(PaymentReturn)));
    }

    [Fact]
    public void FinancialServicesDbContext_KeepsUniqueBusinessNumbersAndLogicalRefs()
    {
        // Arrange
        using var context = NewContext();

        // Act
        var instruction = context.Model.FindEntityType(typeof(PaymentInstruction))!;
        var transfer = context.Model.FindEntityType(typeof(CreditTransfer))!;

        // Assert: the instruction number is unique, and the end-to-end
        // id pair is unique inside one instruction.
        var instructionNumberIndex = instruction.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(PaymentInstruction.InstructionNumber));
        Assert.True(instructionNumberIndex.IsUnique);
        var endToEndIndex = transfer.GetIndexes()
            .Single(index => index.Properties.Select(property => property.Name).SequenceEqual(new[]
            {
                nameof(CreditTransfer.PaymentInstructionId), nameof(CreditTransfer.EndToEndId)
            }));
        Assert.True(endToEndIndex.IsUnique);

        // The schema-internal FKs are the transfer to its instruction and
        // the return to its transfer, both Restrict.
        var transferFks = transfer.GetForeignKeys().ToList();
        var instructionFk = Assert.Single(transferFks);
        Assert.Equal(nameof(CreditTransfer.PaymentInstructionId), instructionFk.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, instructionFk.DeleteBehavior);

        var paymentReturn = context.Model.FindEntityType(typeof(PaymentReturn))!;
        var returnFks = paymentReturn.GetForeignKeys().ToList();
        var transferFk = Assert.Single(returnFks);
        Assert.Equal(nameof(PaymentReturn.CreditTransferId), transferFk.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, transferFk.DeleteBehavior);

        // The party references stay logical: no FK crosses the schema
        // boundary.
        Assert.Empty(instruction.GetForeignKeys());
    }

    [Fact]
    public void FinancialServicesSchemaProvider_ExposesFinancialServicesModuleSchema()
    {
        // Arrange
        var provider = new FinancialServicesSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("FinancialServices", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("FinancialServices module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "PaymentInstruction", "CreditTransfer", "PaymentReturn"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void FinancialServicesSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new FinancialServicesSchemaProvider().GetSchema())!;

        // Act
        var instruction = Definition(schema, "PaymentInstruction");
        var properties = Properties(instruction);
        var required = (JsonArray)instruction["required"]!;

        // Assert
        Assert.Contains("InstructionNumber", required.Select(node => (string?)node));
        Assert.Contains("DebtorPartyId", required.Select(node => (string?)node));

        var instructionNumber = (JsonObject)properties["InstructionNumber"]!;
        Assert.Equal("string", (string?)instructionNumber["type"]);
        Assert.Equal(32, (int?)instructionNumber["maxLength"]);

        var transfer = Properties(Definition(schema, "CreditTransfer"));
        var endToEndId = (JsonObject)transfer["EndToEndId"]!;
        Assert.Equal("string", (string?)endToEndId["type"]);
        Assert.Equal(35, (int?)endToEndId["maxLength"]);

        var currency = (JsonObject)transfer["Currency"]!;
        Assert.Equal("string", (string?)currency["type"]);
        Assert.Equal(3, (int?)currency["maxLength"]);

        // Enums map to string + enum arrays.
        var status = (JsonObject)properties["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Initiated", statusValues.Select(node => (string?)node));
        Assert.Contains("Settled", statusValues.Select(node => (string?)node));
    }

    [Fact]
    public void FinancialServicesSchema_AnnotatesLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new FinancialServicesSchemaProvider().GetSchema())!;

        // Act
        var transfer = Properties(Definition(schema, "CreditTransfer"));
        var instruction = Properties(Definition(schema, "PaymentInstruction"));

        // Assert: the declared FKs (transfer to instruction, return to
        // transfer) carry the generated description; the logical
        // cross-schema refs are plain Guids without FK descriptions.
        var paymentInstructionId = (JsonObject)transfer["PaymentInstructionId"]!;
        Assert.Contains("Foreign key", (string?)paymentInstructionId["description"]);
        Assert.Equal("string", (string?)paymentInstructionId["type"]);
        Assert.Equal("uuid", (string?)paymentInstructionId["format"]);

        var paymentReturn = Properties(Definition(schema, "PaymentReturn"));
        var creditTransferId = (JsonObject)paymentReturn["CreditTransferId"]!;
        Assert.Contains("Foreign key", (string?)creditTransferId["description"]);

        var debtorPartyId = (JsonObject)instruction["DebtorPartyId"]!;
        Assert.Null((string?)debtorPartyId["description"]);
        Assert.Equal("uuid", (string?)debtorPartyId["format"]);
    }

    [Fact]
    public void FinancialServicesModule_IsAPluginModuleWithCapabilities()
    {
        // Arrange
        var module = new FinancialServicesModule();

        // Act + Assert: the module template (TDS v3.0 section 7.1) needs
        // the M8 data module and the M9 endpoint contributor capabilities.
        Assert.IsAssignableFrom<IPluginModule>(module);
        Assert.IsAssignableFrom<INavigationProvider>(module);
        Assert.IsAssignableFrom<IDataModule>(module);
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    private static FinancialServicesDbContext NewContext()
        => new(
            new DbContextOptionsBuilder<FinancialServicesDbContext>()
                .UseNpgsql("Host=localhost;Database=erplight")
                .Options);

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
