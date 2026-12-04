using ERP.Plugin.Orders.Services;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ERP.Plugin.Orders;

/// <summary>
/// Minimal-API surface of the Orders plugin (TDS v2.0 §4.1/R3, milestone
/// M9): read-only order endpoints over <see cref="IOrderService"/>,
/// contributed through <see cref="IEndpointContributor"/> and mapped by the
/// host into the /api/orders route group, which already requires the
/// per-plugin authorization policy; patterns are relative to that group.
/// </summary>
public static class OrdersApi
{
    /// <summary>
    /// Maps the plugin's read-only order endpoints onto the host's
    /// /api/orders group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/{orderId}",
            async Task<IResult> (IOrderService orders, Guid orderId) =>
            {
                var order = await orders.GetOrderAsync(orderId);
                return order is null ? Results.NotFound() : Results.Ok(order);
            });

        endpoints.MapGet(
            "/by-customer/{customerId}",
            async Task<IResult> (IOrderService orders, string customerId) =>
            {
                var matching = await orders.GetOrdersByCustomerAsync(customerId);
                return Results.Ok(matching);
            });

        endpoints.MapGet(
            "/by-status/{status}",
            async Task<IResult> (IOrderService orders, string status) =>
            {
                var matching = await orders.GetOrdersByStatusAsync(status);
                return Results.Ok(matching);
            });
    }
}
