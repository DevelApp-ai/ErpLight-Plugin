using ERP.Plugin.Travel.Data;
using ERP.Plugin.Travel.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Travel;

/// <summary>
/// Minimal-API surface of the Travel plugin (TDS v3.0 section 7,
/// milestone M23): read-only travel booking, touchpoint and booking
/// leg endpoints over the plugin's persistence schema, contributed
/// through <see cref="IEndpointContributor"/> and mapped by the host
/// into the /api/travel route group, which already requires the
/// per-plugin authorization policy; patterns are relative to that
/// group. Handlers project to plain DTOs, so raw EF entities never
/// cross the API boundary.
/// </summary>
public static class TravelApi
{
    /// <summary>
    /// Maps the plugin's read-only travel endpoints onto the host's
    /// /api/travel group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/travel-bookings",
            async Task<IResult> (TravelDbContext database) =>
            {
                var bookings = await database.TravelBookings
                    .OrderBy(booking => booking.BookingNumber)
                    .ToListAsync();
                return Results.Ok(bookings
                    .Select(booking => new TravelBookingDto(
                        booking.Id,
                        booking.BookingNumber,
                        booking.CustomerPartyId,
                        booking.Status.ToString())));
            });

        endpoints.MapGet(
            "/travel-bookings/{bookingId}",
            async Task<IResult> (TravelDbContext database, Guid bookingId) =>
            {
                var booking = await database.TravelBookings
                    .FirstOrDefaultAsync(candidate => candidate.Id == bookingId);
                return booking is null
                    ? Results.NotFound()
                    : Results.Ok(new TravelBookingDto(
                        booking.Id,
                        booking.BookingNumber,
                        booking.CustomerPartyId,
                        booking.Status.ToString()));
            });

        endpoints.MapGet(
            "/travel-bookings/{bookingId}/legs",
            async Task<IResult> (TravelDbContext database, Guid bookingId) =>
            {
                var legs = await database.BookingLegs
                    .Where(leg => leg.BookingId == bookingId)
                    .OrderBy(leg => leg.Sequence)
                    .ThenBy(leg => leg.Id)
                    .ToListAsync();
                return Results.Ok(legs
                    .Select(leg => new BookingLegDto(
                        leg.Id,
                        leg.BookingId,
                        leg.FromTouchpointId,
                        leg.ToTouchpointId,
                        leg.Sequence,
                        leg.Departure,
                        leg.Arrival)));
            });

        endpoints.MapGet(
            "/touchpoints",
            async Task<IResult> (TravelDbContext database) =>
            {
                var touchpoints = await database.Touchpoints
                    .OrderBy(touchpoint => touchpoint.Name)
                    .ThenBy(touchpoint => touchpoint.TouchpointNumber)
                    .ToListAsync();
                return Results.Ok(touchpoints
                    .Select(touchpoint => new TouchpointDto(
                        touchpoint.Id,
                        touchpoint.TouchpointNumber,
                        touchpoint.Name,
                        touchpoint.Kind.ToString(),
                        touchpoint.CountryCode)));
            });

        endpoints.MapGet(
            "/touchpoints/{touchpointId}",
            async Task<IResult> (TravelDbContext database, Guid touchpointId) =>
            {
                var touchpoint = await database.Touchpoints
                    .FirstOrDefaultAsync(candidate => candidate.Id == touchpointId);
                return touchpoint is null
                    ? Results.NotFound()
                    : Results.Ok(new TouchpointDto(
                        touchpoint.Id,
                        touchpoint.TouchpointNumber,
                        touchpoint.Name,
                        touchpoint.Kind.ToString(),
                        touchpoint.CountryCode));
            });
    }

    /// <summary>Travel booking row served by GET /api/travel/travel-bookings.</summary>
    public sealed record TravelBookingDto(
        Guid Id,
        string BookingNumber,
        Guid CustomerPartyId,
        string Status);

    /// <summary>Touchpoint row served by GET /api/travel/touchpoints.</summary>
    public sealed record TouchpointDto(
        Guid Id,
        string TouchpointNumber,
        string Name,
        string Kind,
        string CountryCode);

    /// <summary>Booking leg row served by GET /api/travel/travel-bookings/{bookingId}/legs.</summary>
    public sealed record BookingLegDto(
        Guid Id,
        Guid BookingId,
        Guid FromTouchpointId,
        Guid ToTouchpointId,
        int Sequence,
        DateTime Departure,
        DateTime Arrival);
}
