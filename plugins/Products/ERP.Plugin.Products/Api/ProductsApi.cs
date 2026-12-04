using ERP.Plugin.Products.Data;
using ERP.Plugin.Products.Services;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Products;

/// <summary>
/// Minimal-API surface of the Products plugin (TDS v2.0 §4.1/R3, milestone
/// M9): read-only catalog endpoints contributed through
/// <see cref="IEndpointContributor"/>. The host maps them into the
/// /api/products route group, which already requires the per-plugin
/// authorization policy; patterns are relative to that group.
/// </summary>
public static class ProductsApi
{
    /// <summary>
    /// Maps the plugin's read-only catalog endpoints onto the host's
    /// /api/products group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        // Catalog reads over the registered IProductCatalogService.
        endpoints.MapGet(
            "/{productId}",
            async Task<IResult> (IProductCatalogService catalog, Guid productId) =>
            {
                var product = await catalog.GetProductAsync(productId);
                return product is null ? Results.NotFound() : Results.Ok(product);
            });

        endpoints.MapGet(
            "/by-category/{category}",
            async Task<IResult> (IProductCatalogService catalog, string category) =>
            {
                var products = await catalog.GetProductsByCategoryAsync(category);
                return Results.Ok(products);
            });

        // Catalog structure reads over the plugin's own persistence schema.
        endpoints.MapGet(
            "/categories",
            async Task<IResult> (ProductsDbContext database) =>
            {
                var categories = await database.ProductCategories
                    .OrderBy(category => category.Name)
                    .ToListAsync();
                return Results.Ok(categories
                    .Select(category => new CategoryDto(category.Id, category.Name, category.ParentCategoryId)));
            });

        endpoints.MapGet(
            "/brands",
            async Task<IResult> (ProductsDbContext database) =>
            {
                var brands = await database.Brands
                    .OrderBy(brand => brand.Name)
                    .ToListAsync();
                return Results.Ok(brands.Select(brand => new BrandDto(brand.Id, brand.Name)));
            });
    }

    /// <summary>Category row served by GET /api/products/categories.</summary>
    public sealed record CategoryDto(Guid Id, string Name, Guid? ParentCategoryId);

    /// <summary>Brand row served by GET /api/products/brands.</summary>
    public sealed record BrandDto(Guid Id, string Name);
}
