using ERP.Plugin.Telecommunications.Data;
using ERP.Plugin.Telecommunications.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Telecommunications;

/// <summary>
/// Minimal-API surface of the Telecommunications plugin (TDS v3.0
/// section 7, milestone M22): read-only product specification,
/// offering and product order endpoints over the plugin's persistence
/// schema, contributed through <see cref="IEndpointContributor"/> and
/// mapped by the host into the /api/telecommunications route group,
/// which already requires the per-plugin authorization policy;
/// patterns are relative to that group. Handlers project to plain
/// DTOs, so raw EF entities never cross the API boundary.
/// </summary>
public static class TelecommunicationsApi
{
    /// <summary>
    /// Maps the plugin's read-only telecommunications endpoints onto
    /// the host's /api/telecommunications group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/product-specifications",
            async Task<IResult> (TelecommunicationsDbContext database) =>
            {
                var specifications = await database.ProductSpecifications
                    .OrderBy(specification => specification.Name)
                    .ThenBy(specification => specification.SpecificationNumber)
                    .ToListAsync();
                return Results.Ok(specifications
                    .Select(specification => new ProductSpecificationDto(
                        specification.Id,
                        specification.SpecificationNumber,
                        specification.Name,
                        specification.Description,
                        specification.Status.ToString())));
            });

        endpoints.MapGet(
            "/product-specifications/{specificationId}",
            async Task<IResult> (TelecommunicationsDbContext database, Guid specificationId) =>
            {
                var specification = await database.ProductSpecifications
                    .FirstOrDefaultAsync(candidate => candidate.Id == specificationId);
                return specification is null
                    ? Results.NotFound()
                    : Results.Ok(new ProductSpecificationDto(
                        specification.Id,
                        specification.SpecificationNumber,
                        specification.Name,
                        specification.Description,
                        specification.Status.ToString()));
            });

        endpoints.MapGet(
            "/product-offerings",
            async Task<IResult> (TelecommunicationsDbContext database) =>
            {
                var offerings = await database.ProductOfferings
                    .OrderBy(offering => offering.Name)
                    .ThenBy(offering => offering.OfferingNumber)
                    .ToListAsync();
                return Results.Ok(offerings
                    .Select(offering => new ProductOfferingDto(
                        offering.Id,
                        offering.OfferingNumber,
                        offering.Name,
                        offering.SpecificationId,
                        offering.MonthlyRecurringAmount,
                        offering.OneTimeAmount,
                        offering.Status.ToString())));
            });

        endpoints.MapGet(
            "/product-offerings/{offeringId}",
            async Task<IResult> (TelecommunicationsDbContext database, Guid offeringId) =>
            {
                var offering = await database.ProductOfferings
                    .FirstOrDefaultAsync(candidate => candidate.Id == offeringId);
                return offering is null
                    ? Results.NotFound()
                    : Results.Ok(new ProductOfferingDto(
                        offering.Id,
                        offering.OfferingNumber,
                        offering.Name,
                        offering.SpecificationId,
                        offering.MonthlyRecurringAmount,
                        offering.OneTimeAmount,
                        offering.Status.ToString()));
            });

        endpoints.MapGet(
            "/product-orders",
            async Task<IResult> (TelecommunicationsDbContext database) =>
            {
                var orders = await database.ProductOrders
                    .OrderByDescending(order => order.OrderedOn)
                    .ThenBy(order => order.OrderNumber)
                    .ToListAsync();
                return Results.Ok(orders
                    .Select(order => new ProductOrderDto(
                        order.Id,
                        order.OrderNumber,
                        order.CustomerPartyId,
                        order.OrderedOn,
                        order.Status.ToString())));
            });

        endpoints.MapGet(
            "/product-orders/{orderId}",
            async Task<IResult> (TelecommunicationsDbContext database, Guid orderId) =>
            {
                var order = await database.ProductOrders
                    .FirstOrDefaultAsync(candidate => candidate.Id == orderId);
                return order is null
                    ? Results.NotFound()
                    : Results.Ok(new ProductOrderDto(
                        order.Id,
                        order.OrderNumber,
                        order.CustomerPartyId,
                        order.OrderedOn,
                        order.Status.ToString()));
            });

        endpoints.MapGet(
            "/product-orders/{orderId}/items",
            async Task<IResult> (TelecommunicationsDbContext database, Guid orderId) =>
            {
                var items = await database.ProductOrderItems
                    .Where(item => item.OrderId == orderId)
                    .OrderBy(item => item.OfferingId)
                    .ThenBy(item => item.Id)
                    .ToListAsync();
                return Results.Ok(items
                    .Select(item => new ProductOrderItemDto(
                        item.Id,
                        item.OrderId,
                        item.OfferingId,
                        item.Quantity,
                        item.Action.ToString())));
            });
    }

    /// <summary>Product specification row served by GET /api/telecommunications/product-specifications.</summary>
    public sealed record ProductSpecificationDto(
        Guid Id,
        string SpecificationNumber,
        string Name,
        string Description,
        string Status);

    /// <summary>Product offering row served by GET /api/telecommunications/product-offerings.</summary>
    public sealed record ProductOfferingDto(
        Guid Id,
        string OfferingNumber,
        string Name,
        Guid SpecificationId,
        decimal MonthlyRecurringAmount,
        decimal OneTimeAmount,
        string Status);

    /// <summary>Product order row served by GET /api/telecommunications/product-orders.</summary>
    public sealed record ProductOrderDto(
        Guid Id,
        string OrderNumber,
        Guid CustomerPartyId,
        DateTime OrderedOn,
        string Status);

    /// <summary>Product order item row served by GET /api/telecommunications/product-orders/{orderId}/items.</summary>
    public sealed record ProductOrderItemDto(
        Guid Id,
        Guid OrderId,
        Guid OfferingId,
        int Quantity,
        string Action);
}
