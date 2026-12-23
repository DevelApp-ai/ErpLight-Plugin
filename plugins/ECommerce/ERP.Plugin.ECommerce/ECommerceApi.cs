using ERP.Plugin.ECommerce.Data;
using ERP.Plugin.ECommerce.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.ECommerce;

/// <summary>
/// Minimal-API surface of the E-Commerce plugin (TDS v3.0 section 7,
/// milestone M23): read-only catalog item, trading party and
/// commerce order endpoints over the plugin's persistence schema,
/// contributed through <see cref="IEndpointContributor"/> and mapped
/// by the host into the /api/ecommerce route group, which already
/// requires the per-plugin authorization policy; patterns are
/// relative to that group. Handlers project to plain DTOs, so raw
/// EF entities never cross the API boundary.
/// </summary>
public static class ECommerceApi
{
    /// <summary>
    /// Maps the plugin's read-only e-commerce endpoints onto the
    /// host's /api/ecommerce group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/catalog-items",
            async Task<IResult> (ECommerceDbContext database) =>
            {
                var items = await database.CatalogItems
                    .OrderBy(item => item.Name)
                    .ThenBy(item => item.ItemNumber)
                    .ToListAsync();
                return Results.Ok(items
                    .Select(item => new CatalogItemDto(
                        item.Id,
                        item.ItemNumber,
                        item.Gtin,
                        item.Name,
                        item.Description,
                        item.Status.ToString())));
            });

        endpoints.MapGet(
            "/catalog-items/{itemId}",
            async Task<IResult> (ECommerceDbContext database, Guid itemId) =>
            {
                var item = await database.CatalogItems
                    .FirstOrDefaultAsync(candidate => candidate.Id == itemId);
                return item is null
                    ? Results.NotFound()
                    : Results.Ok(new CatalogItemDto(
                        item.Id,
                        item.ItemNumber,
                        item.Gtin,
                        item.Name,
                        item.Description,
                        item.Status.ToString()));
            });

        endpoints.MapGet(
            "/trading-parties",
            async Task<IResult> (ECommerceDbContext database) =>
            {
                var parties = await database.TradingParties
                    .OrderBy(party => party.Name)
                    .ThenBy(party => party.PartyGln)
                    .ToListAsync();
                return Results.Ok(parties
                    .Select(party => new TradingPartyDto(
                        party.Id,
                        party.PartyGln,
                        party.Name,
                        party.PartyId,
                        party.Status.ToString())));
            });

        endpoints.MapGet(
            "/trading-parties/{partyId}",
            async Task<IResult> (ECommerceDbContext database, Guid partyId) =>
            {
                var party = await database.TradingParties
                    .FirstOrDefaultAsync(candidate => candidate.Id == partyId);
                return party is null
                    ? Results.NotFound()
                    : Results.Ok(new TradingPartyDto(
                        party.Id,
                        party.PartyGln,
                        party.Name,
                        party.PartyId,
                        party.Status.ToString()));
            });

        endpoints.MapGet(
            "/commerce-orders",
            async Task<IResult> (ECommerceDbContext database) =>
            {
                var orders = await database.CommerceOrders
                    .OrderByDescending(order => order.OrderedOn)
                    .ThenBy(order => order.OrderNumber)
                    .ToListAsync();
                return Results.Ok(orders
                    .Select(order => new CommerceOrderDto(
                        order.Id,
                        order.OrderNumber,
                        order.BuyerTradingPartyId,
                        order.SellerTradingPartyId,
                        order.OrderedOn,
                        order.Status.ToString())));
            });

        endpoints.MapGet(
            "/commerce-orders/{orderId}",
            async Task<IResult> (ECommerceDbContext database, Guid orderId) =>
            {
                var order = await database.CommerceOrders
                    .FirstOrDefaultAsync(candidate => candidate.Id == orderId);
                return order is null
                    ? Results.NotFound()
                    : Results.Ok(new CommerceOrderDto(
                        order.Id,
                        order.OrderNumber,
                        order.BuyerTradingPartyId,
                        order.SellerTradingPartyId,
                        order.OrderedOn,
                        order.Status.ToString()));
            });

        endpoints.MapGet(
            "/commerce-orders/{orderId}/items",
            async Task<IResult> (ECommerceDbContext database, Guid orderId) =>
            {
                var lines = await database.CommerceOrderItems
                    .Where(line => line.OrderId == orderId)
                    .OrderBy(line => line.CatalogItemId)
                    .ThenBy(line => line.Id)
                    .ToListAsync();
                return Results.Ok(lines
                    .Select(line => new CommerceOrderItemDto(
                        line.Id,
                        line.OrderId,
                        line.CatalogItemId,
                        line.Quantity,
                        line.UnitPrice)));
            });
    }

    /// <summary>Catalog item row served by GET /api/ecommerce/catalog-items.</summary>
    public sealed record CatalogItemDto(
        Guid Id,
        string ItemNumber,
        string Gtin,
        string Name,
        string Description,
        string Status);

    /// <summary>Trading party row served by GET /api/ecommerce/trading-parties.</summary>
    public sealed record TradingPartyDto(
        Guid Id,
        string PartyGln,
        string Name,
        Guid PartyId,
        string Status);

    /// <summary>Commerce order row served by GET /api/ecommerce/commerce-orders.</summary>
    public sealed record CommerceOrderDto(
        Guid Id,
        string OrderNumber,
        Guid BuyerTradingPartyId,
        Guid SellerTradingPartyId,
        DateTime OrderedOn,
        string Status);

    /// <summary>Commerce order line row served by GET /api/ecommerce/commerce-orders/{orderId}/items.</summary>
    public sealed record CommerceOrderItemDto(
        Guid Id,
        Guid OrderId,
        Guid CatalogItemId,
        int Quantity,
        decimal UnitPrice);
}
