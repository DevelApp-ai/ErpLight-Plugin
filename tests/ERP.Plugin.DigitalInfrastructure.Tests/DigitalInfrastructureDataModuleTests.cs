using System.Text.Json.Nodes;
using ERP.Plugin.DigitalInfrastructure.Data;
using ERP.Plugin.DigitalInfrastructure.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.DigitalInfrastructure.Tests;

/// <summary>
/// Data-module tests for the Digital Infrastructure plugin (TDS v3.0
/// section 7, milestone M22): the module contract, the
/// digitalinfrastructure schema mapping and the generated JSON Schema
/// for the hosted tenant, subscription, resource pool, service level
/// agreement and FinOps cost-allocation entities.
/// </summary>
public class DigitalInfrastructureDataModuleTests
{
    [Fact]
    public void DigitalInfrastructureModule_IsADataModule_WithDigitalInfrastructureSchemaAndDbContext()
    {
        // Arrange
        var module = new DigitalInfrastructureModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("digitalinfrastructure", dataModule.Schema);
        Assert.Equal(typeof(DigitalInfrastructureDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void DigitalInfrastructureModule_IdAndVersion_FollowTheModuleTemplate()
    {
        // Arrange
        var module = new DigitalInfrastructureModule();

        // Act + Assert
        Assert.Equal("DigitalInfrastructure", module.ModuleId);
        Assert.Equal("DigitalInfrastructure", module.Module.ToString());
        Assert.Equal("DigitalInfrastructureModule", module.Name.ToString());
        Assert.Equal("1.0.0", module.Version.ToString());
    }

    [Fact]
    public void DigitalInfrastructureDbContext_UsesDigitalInfrastructureDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("digitalinfrastructure", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void DigitalInfrastructureDbContext_MapsAllModuleEntities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(HostedTenant)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Subscription)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ResourcePool)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ServiceLevelAgreement)));
        Assert.NotNull(context.Model.FindEntityType(typeof(CostAllocationRule)));
    }

    [Fact]
    public void DigitalInfrastructureDbContext_KeepsUniqueBusinessNumbersAndLogicalRefs()
    {
        // Arrange
        using var context = NewContext();

        // Act
        var tenant = context.Model.FindEntityType(typeof(HostedTenant))!;
        var subscription = context.Model.FindEntityType(typeof(Subscription))!;
        var pool = context.Model.FindEntityType(typeof(ResourcePool))!;
        var agreement = context.Model.FindEntityType(typeof(ServiceLevelAgreement))!;
        var rule = context.Model.FindEntityType(typeof(CostAllocationRule))!;

        // Assert: the business numbers are unique, and the only
        // schema-internal FKs are the subscription to its tenant and the
        // cost-allocation rule to its pool and tenant.
        foreach (var (entityType, numberProperty) in new[]
                 {
                     (tenant, nameof(HostedTenant.TenantNumber)),
                     (subscription, nameof(Subscription.SubscriptionNumber)),
                     (pool, nameof(ResourcePool.PoolNumber)),
                     (agreement, nameof(ServiceLevelAgreement.SlaNumber)),
                     (rule, nameof(CostAllocationRule.RuleNumber))
                 })
        {
            var numberIndex = entityType.GetIndexes()
                .Single(index => index.Properties.Single().Name == numberProperty);
            Assert.True(numberIndex.IsUnique);
        }

        var subscriptionFks = subscription.GetForeignKeys().ToList();
        var tenantFk = Assert.Single(subscriptionFks);
        Assert.Equal(nameof(Subscription.TenantId), tenantFk.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, tenantFk.DeleteBehavior);
        Assert.Equal(typeof(HostedTenant), tenantFk.PrincipalEntityType.ClrType);

        var ruleFks = rule.GetForeignKeys().ToList();
        Assert.Equal(2, ruleFks.Count);
        Assert.All(ruleFks, fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        var poolFk = ruleFks.Single(fk => fk.Properties.Single().Name == nameof(CostAllocationRule.PoolId));
        var ruleTenantFk = ruleFks.Single(fk => fk.Properties.Single().Name == nameof(CostAllocationRule.TenantId));
        Assert.Equal(typeof(ResourcePool), poolFk.PrincipalEntityType.ClrType);
        Assert.Equal(typeof(HostedTenant), ruleTenantFk.PrincipalEntityType.ClrType);

        // The hosted organization party reference stays logical: no FK
        // crosses the schema boundary.
        Assert.Empty(tenant.GetForeignKeys());
        Assert.Empty(pool.GetForeignKeys());
        Assert.Empty(agreement.GetForeignKeys());
    }

    [Fact]
    public void DigitalInfrastructureSchemaProvider_ExposesDigitalInfrastructureModuleSchema()
    {
        // Arrange
        var provider = new DigitalInfrastructureSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("DigitalInfrastructure", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("DigitalInfrastructure module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "HostedTenant", "Subscription", "ResourcePool",
                     "ServiceLevelAgreement", "CostAllocationRule"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void DigitalInfrastructureSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new DigitalInfrastructureSchemaProvider().GetSchema())!;

        // Act
        var tenant = Definition(schema, "HostedTenant");
        var properties = Properties(tenant);
        var required = (JsonArray)tenant["required"]!;

        // Assert
        Assert.Contains("TenantNumber", required.Select(node => (string?)node));
        Assert.Contains("Name", required.Select(node => (string?)node));

        var tenantNumber = (JsonObject)properties["TenantNumber"]!;
        Assert.Equal("string", (string?)tenantNumber["type"]);
        Assert.Equal(32, (int?)tenantNumber["maxLength"]);

        var name = (JsonObject)properties["Name"]!;
        Assert.Equal("string", (string?)name["type"]);
        Assert.Equal(200, (int?)name["maxLength"]);

        // Enums map to string + enum arrays.
        var pool = Properties(Definition(schema, "ResourcePool"));
        var kind = (JsonObject)pool["Kind"]!;
        var kindValues = (JsonArray)kind["enum"]!;
        Assert.Contains("Compute", kindValues.Select(node => (string?)node));
        Assert.Contains("Storage", kindValues.Select(node => (string?)node));
        Assert.Contains("Network", kindValues.Select(node => (string?)node));

        var rule = Properties(Definition(schema, "CostAllocationRule"));
        var basis = (JsonObject)rule["Basis"]!;
        var basisValues = (JsonArray)basis["enum"]!;
        Assert.Contains("Share", basisValues.Select(node => (string?)node));
        Assert.Contains("Fixed", basisValues.Select(node => (string?)node));
    }

    [Fact]
    public void DigitalInfrastructureSchema_AnnotatesLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new DigitalInfrastructureSchemaProvider().GetSchema())!;

        // Act
        var tenant = Properties(Definition(schema, "HostedTenant"));
        var subscription = Properties(Definition(schema, "Subscription"));
        var rule = Properties(Definition(schema, "CostAllocationRule"));

        // Assert: the declared FKs (subscription to tenant, rule to pool
        // and tenant) carry the generated description; the logical
        // cross-schema ref (the hosted organization party) is a plain
        // Guid without an FK description.
        var subscriptionTenantId = (JsonObject)subscription["TenantId"]!;
        Assert.Contains("Foreign key", (string?)subscriptionTenantId["description"]);
        Assert.Equal("string", (string?)subscriptionTenantId["type"]);
        Assert.Equal("uuid", (string?)subscriptionTenantId["format"]);

        var rulePoolId = (JsonObject)rule["PoolId"]!;
        Assert.Contains("Foreign key", (string?)rulePoolId["description"]);
        var ruleTenantId = (JsonObject)rule["TenantId"]!;
        Assert.Contains("Foreign key", (string?)ruleTenantId["description"]);

        var partyId = (JsonObject)tenant["PartyId"]!;
        Assert.Null((string?)partyId["description"]);
        Assert.Equal("uuid", (string?)partyId["format"]);
    }

    [Fact]
    public void DigitalInfrastructureModule_IsAPluginModuleWithCapabilities()
    {
        // Arrange
        var module = new DigitalInfrastructureModule();

        // Act + Assert: the module template (TDS v3.0 section 7.1) needs
        // the M8 data module and the M9 endpoint contributor capabilities.
        Assert.IsAssignableFrom<IPluginModule>(module);
        Assert.IsAssignableFrom<INavigationProvider>(module);
        Assert.IsAssignableFrom<IDataModule>(module);
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    private static DigitalInfrastructureDbContext NewContext()
        => new(
            new DbContextOptionsBuilder<DigitalInfrastructureDbContext>()
                .UseNpgsql("Host=localhost;Database=erplight")
                .Options);

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
