using System.Text.Json.Nodes;
using ERP.Plugin.Insurance.Data;
using ERP.Plugin.Insurance.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.Insurance.Tests;

/// <summary>
/// Data-module tests for the Insurance plugin (TDS v3.0 section 7,
/// milestone M20): the module contract, the insurance schema mapping
/// and the generated JSON Schema for the policy, claim and claim-item
/// entities.
/// </summary>
public class InsuranceDataModuleTests
{
    [Fact]
    public void InsuranceModule_IsADataModule_WithInsuranceSchemaAndDbContext()
    {
        // Arrange
        var module = new InsuranceModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("insurance", dataModule.Schema);
        Assert.Equal(typeof(InsuranceDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void InsuranceModule_IdAndVersion_FollowTheModuleTemplate()
    {
        // Arrange
        var module = new InsuranceModule();

        // Act + Assert
        Assert.Equal("Insurance", module.ModuleId);
        Assert.Equal("Insurance", module.Module.ToString());
        Assert.Equal("InsuranceModule", module.Name.ToString());
        Assert.Equal("1.0.0", module.Version.ToString());
    }

    [Fact]
    public void InsuranceDbContext_UsesInsuranceDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("insurance", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void InsuranceDbContext_MapsAllModuleEntities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(InsurancePolicy)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Claim)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ClaimItem)));
    }

    [Fact]
    public void InsuranceDbContext_KeepsUniqueBusinessNumbersAndLogicalRefs()
    {
        // Arrange
        using var context = NewContext();

        // Act
        var policy = context.Model.FindEntityType(typeof(InsurancePolicy))!;
        var claim = context.Model.FindEntityType(typeof(Claim))!;

        // Assert: the business numbers are unique, and the only
        // schema-internal FKs are the claim to its policy and the item
        // to its claim.
        var policyNumberIndex = policy.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(InsurancePolicy.PolicyNumber));
        Assert.True(policyNumberIndex.IsUnique);
        var claimNumberIndex = claim.GetIndexes()
            .Single(index => index.Properties.Single().Name == nameof(Claim.ClaimNumber));
        Assert.True(claimNumberIndex.IsUnique);

        var claimFks = claim.GetForeignKeys().ToList();
        var policyFk = Assert.Single(claimFks);
        Assert.Equal(nameof(Claim.InsurancePolicyId), policyFk.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, policyFk.DeleteBehavior);

        var item = context.Model.FindEntityType(typeof(ClaimItem))!;
        var itemFks = item.GetForeignKeys().ToList();
        var claimFk = Assert.Single(itemFks);
        Assert.Equal(nameof(ClaimItem.ClaimId), claimFk.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, claimFk.DeleteBehavior);

        // The customer reference stays logical: no FK crosses the schema
        // boundary.
        Assert.Empty(policy.GetForeignKeys());
    }

    [Fact]
    public void InsuranceSchemaProvider_ExposesInsuranceModuleSchema()
    {
        // Arrange
        var provider = new InsuranceSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("Insurance", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("Insurance module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "InsurancePolicy", "Claim", "ClaimItem"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void InsuranceSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new InsuranceSchemaProvider().GetSchema())!;

        // Act
        var policy = Definition(schema, "InsurancePolicy");
        var properties = Properties(policy);
        var required = (JsonArray)policy["required"]!;

        // Assert
        Assert.Contains("PolicyNumber", required.Select(node => (string?)node));
        Assert.Contains("CustomerPartyId", required.Select(node => (string?)node));

        var policyNumber = (JsonObject)properties["PolicyNumber"]!;
        Assert.Equal("string", (string?)policyNumber["type"]);
        Assert.Equal(32, (int?)policyNumber["maxLength"]);

        var productLine = (JsonObject)properties["ProductLine"]!;
        Assert.Equal("string", (string?)productLine["type"]);
        Assert.Equal(64, (int?)productLine["maxLength"]);

        // Enums map to string + enum arrays.
        var status = (JsonObject)properties["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Active", statusValues.Select(node => (string?)node));
        Assert.Contains("Cancelled", statusValues.Select(node => (string?)node));

        var claim = Properties(Definition(schema, "Claim"));
        var claimStatus = (JsonObject)claim["Status"]!;
        var claimStatusValues = (JsonArray)claimStatus["enum"]!;
        Assert.Contains("Received", claimStatusValues.Select(node => (string?)node));
        Assert.Contains("Settled", claimStatusValues.Select(node => (string?)node));
    }

    [Fact]
    public void InsuranceSchema_AnnotatesLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new InsuranceSchemaProvider().GetSchema())!;

        // Act
        var claim = Properties(Definition(schema, "Claim"));
        var policy = Properties(Definition(schema, "InsurancePolicy"));

        // Assert: the declared FKs (claim to policy, item to claim)
        // carry the generated description; the logical cross-schema
        // refs are plain Guids without FK descriptions.
        var insurancePolicyId = (JsonObject)claim["InsurancePolicyId"]!;
        Assert.Contains("Foreign key", (string?)insurancePolicyId["description"]);
        Assert.Equal("string", (string?)insurancePolicyId["type"]);
        Assert.Equal("uuid", (string?)insurancePolicyId["format"]);

        var item = Properties(Definition(schema, "ClaimItem"));
        var claimId = (JsonObject)item["ClaimId"]!;
        Assert.Contains("Foreign key", (string?)claimId["description"]);

        var customerPartyId = (JsonObject)policy["CustomerPartyId"]!;
        Assert.Null((string?)customerPartyId["description"]);
        Assert.Equal("uuid", (string?)customerPartyId["format"]);
    }

    [Fact]
    public void InsuranceModule_IsAPluginModuleWithCapabilities()
    {
        // Arrange
        var module = new InsuranceModule();

        // Act + Assert: the module template (TDS v3.0 section 7.1) needs
        // the M8 data module and the M9 endpoint contributor capabilities.
        Assert.IsAssignableFrom<IPluginModule>(module);
        Assert.IsAssignableFrom<INavigationProvider>(module);
        Assert.IsAssignableFrom<IDataModule>(module);
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    private static InsuranceDbContext NewContext()
        => new(
            new DbContextOptionsBuilder<InsuranceDbContext>()
                .UseNpgsql("Host=localhost;Database=erplight")
                .Options);

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
