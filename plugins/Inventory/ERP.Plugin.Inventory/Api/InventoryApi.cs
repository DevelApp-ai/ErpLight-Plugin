using ERP.Plugin.Inventory.Services;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ERP.Plugin.Inventory;

/// <summary>
/// Minimal-API surface of the Inventory plugin (TDS v2.0 §4.1/R3,
/// milestone M9): read-only stock endpoints over
/// <see cref="IInventoryService"/>, contributed through
/// <see cref="IEndpointContributor"/> and mapped by the host into the
/// /api/inventory route group, which already requires the per-plugin
/// authorization policy; patterns are relative to that group.
/// </summary>
public static class InventoryApi
{
    /// <summary>
    /// Maps the plugin's read-only stock endpoints onto the host's
    /// /api/inventory group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/products",
            async Task<IResult> (IInventoryService inventory) =>
            {
                var products = await inventory.GetProductsAsync();
                return Results.Ok(products);
            });

        endpoints.MapGet(
            "/products/{productId}",
            async Task<IResult> (IInventoryService inventory, Guid productId) =>
            {
                var product = await inventory.GetProductAsync(productId);
                return product is null ? Results.NotFound() : Results.Ok(product);
            });

        endpoints.MapGet(
            "/low-stock",
            async Task<IResult> (IInventoryService inventory) =>
            {
                var lowStock = await inventory.GetLowStockProductsAsync();
                return Results.Ok(lowStock);
            });
    }
}
