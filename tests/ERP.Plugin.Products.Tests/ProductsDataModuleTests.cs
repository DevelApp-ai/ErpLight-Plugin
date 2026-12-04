using System.Text.Json.Nodes;
using ERP.Plugin.Products.Data;
using ERP.Plugin.Products.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.Products.Tests;

/// <summary>
/// DMR wave 1 data-module tests (TDS v2.0 §5, milestone M7): the module
/// contract, the products schema mapping and the generated JSON Schema.
/// </summary>
public class ProductsDataModuleTests
{
    [Fact]
    public void ProductsModule_IsADataModule_WithProductsSchemaAndDbContext()
    {
        // Arrange
        var module = new ProductsModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("products", dataModule.Schema);
        Assert.Equal(typeof(ProductsDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void ProductsDbContext_UsesProductsDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("products", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void ProductsDbContext_MapsAllWave1Entities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(Product)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Good)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Service)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ProductCategory)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Brand)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ProductFeature)));
        Assert.NotNull(context.Model.FindEntityType(typeof(ProductComponent)));
        Assert.NotNull(context.Model.FindEntityType(typeof(BasePrice)));
    }

    [Fact]
    public void ProductHierarchy_IsTablePerHierarchy_InSingleProductTable()
    {
        // Arrange
        using var context = NewContext();
        var product = context.Model.FindEntityType(typeof(Product))!;
        var good = context.Model.FindEntityType(typeof(Good))!;
        var service = context.Model.FindEntityType(typeof(Service))!;

        // Act + Assert
        Assert.Equal("Product", product.GetTableName());
        Assert.Equal(product.GetTableName(), good.GetTableName());
        Assert.Equal(product.GetTableName(), service.GetTableName());
    }

    [Fact]
    public void ProductsSchemaProvider_ExposesProductsModuleSchema()
    {
        // Arrange
        var provider = new ProductsSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("Products", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("Products module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "Product", "Good", "Service", "ProductCategory", "Brand",
                     "ProductFeature", "ProductComponent", "BasePrice"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void ProductsSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new ProductsSchemaProvider().GetSchema())!;
        var good = Definition(schema, "Good");
        var properties = Properties(good);

        // Act
        var required = (JsonArray)good["required"]!;
        var productNumber = (JsonObject)properties["ProductNumber"]!;
        var unitPrice = (JsonObject)properties["UnitPrice"]!;

        // Assert
        Assert.Contains("ProductNumber", required.Select(node => (string?)node));
        Assert.Contains("ProductName", required.Select(node => (string?)node));
        Assert.Contains("CategoryId", required.Select(node => (string?)node));
        Assert.Contains("BrandId", required.Select(node => (string?)node));

        Assert.Equal("string", (string?)productNumber["type"]);
        Assert.Equal(32, (int?)productNumber["maxLength"]);
        Assert.Equal("number", (string?)unitPrice["type"]);
    }

    [Fact]
    public void ProductsSchema_AnnotatesForeignKeys()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new ProductsSchemaProvider().GetSchema())!;

        var goodProperties = Properties(Definition(schema, "Good"));
        var componentProperties = Properties(Definition(schema, "ProductComponent"));

        // Act
        var categoryId = (JsonObject)goodProperties["CategoryId"]!;
        var brandId = (JsonObject)goodProperties["BrandId"]!;
        var assemblyProductId = (JsonObject)componentProperties["AssemblyProductId"]!;

        // Assert
        // Foreign keys declared up the inheritance chain annotate the
        // subtype's flattened properties too (TPH).
        Assert.Equal("Foreign key to ProductCategory.", (string?)categoryId["description"]);
        Assert.Equal("Foreign key to Brand.", (string?)brandId["description"]);
        Assert.Equal("Foreign key to Product.", (string?)assemblyProductId["description"]);
    }

    private static ProductsDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ProductsDbContext>()
            .UseNpgsql("Host=localhost;Database=erplight")
            .Options;
        return new ProductsDbContext(options);
    }

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
