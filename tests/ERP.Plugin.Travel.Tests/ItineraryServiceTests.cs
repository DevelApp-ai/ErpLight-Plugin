using ERP.Plugin.Travel.Entities;
using Xunit;

namespace ERP.Plugin.Travel.Tests;

/// <summary>
/// Itinerary domain service tests (TDS v3.0 section 7.2, milestone
/// M23): the booking, touchpoint and leg anchor mapping and the
/// itinerary validation rules (leg continuity, strictly increasing
/// sequences), refusals naming the violated rule. The SCRDM
/// vocabulary is public design guidance only: no licensed material
/// exercised.
/// </summary>
public class ItineraryServiceTests
{
    private static ItineraryService Service() => new();

    private static Touchpoint Touchpoint(ItineraryService service, string number, string name, TouchpointKind kind)
        => service.ToTouchpointAnchor(number, name, kind, "DK");

    [Fact]
    public void ToBookingAnchor_MapsTheBookingAnchor()
    {
        // Arrange
        var service = Service();
        var customerPartyId = Guid.NewGuid();

        // Act
        var booking = service.ToBookingAnchor(" BK-1001 ", customerPartyId);

        // Assert
        Assert.NotEqual(Guid.Empty, booking.Id);
        Assert.Equal("BK-1001", booking.BookingNumber);
        Assert.Equal(customerPartyId, booking.CustomerPartyId);
        Assert.Equal(TravelBookingStatus.Requested, booking.Status);
    }

    [Fact]
    public void ToBookingAnchor_BlankBookingNumber_ThrowsArgumentException()
    {
        // Arrange
        var service = Service();

        // Act + Assert: ArgumentException carries the parameter name
        // suffix, so the message is asserted with Contains.
        var error = Assert.Throws<ArgumentException>(
            () => service.ToBookingAnchor("  ", Guid.NewGuid()));
        Assert.Contains("The booking number is required.", error.Message);
    }

    [Fact]
    public void ToBookingAnchor_PartylessCustomer_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = Service();

        // Act + Assert: the booking anchors on the Party schema, so a
        // partyless booking is refused.
        var error = Assert.Throws<InvalidOperationException>(
            () => service.ToBookingAnchor("BK-1001", Guid.Empty));
        Assert.Equal("The travel booking carries no customer party id.", error.Message);
    }

    [Fact]
    public void ToTouchpointAnchor_MapsTheTouchpointAnchor()
    {
        // Arrange
        var service = Service();

        // Act
        var touchpoint = service.ToTouchpointAnchor(
            " TP-CPH-1 ", " Copenhagen Central Station ", TouchpointKind.Station, " dk ");

        // Assert: the country code is a plain two-letter public shape,
        // trimmed and uppercased.
        Assert.NotEqual(Guid.Empty, touchpoint.Id);
        Assert.Equal("TP-CPH-1", touchpoint.TouchpointNumber);
        Assert.Equal("Copenhagen Central Station", touchpoint.Name);
        Assert.Equal(TouchpointKind.Station, touchpoint.Kind);
        Assert.Equal("DK", touchpoint.CountryCode);
    }

    [Fact]
    public void ToTouchpointAnchor_WrongCountryCode_ThrowsArgumentException()
    {
        // Arrange
        var service = Service();

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(
            () => service.ToTouchpointAnchor("TP-CPH-1", "Copenhagen Central Station", TouchpointKind.Station, "dkk"));
        Assert.Contains("The country code must be exactly two letters.", error.Message);
    }

    [Fact]
    public void ToBookingLegAnchor_SameTouchpoint_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = Service();
        var booking = service.ToBookingAnchor("BK-1001", Guid.NewGuid());
        var station = Touchpoint(service, "TP-CPH-1", "Copenhagen Central Station", TouchpointKind.Station);
        var departure = new DateTime(2026, 12, 23, 8, 0, 0);

        // Act + Assert: a leg cannot depart and arrive at the same
        // touchpoint.
        var error = Assert.Throws<InvalidOperationException>(
            () => service.ToBookingLegAnchor(booking, station, station, 1, departure, departure.AddHours(1)));
        Assert.Equal("The leg departs and arrives at the same touchpoint.", error.Message);
    }

    [Fact]
    public void ToBookingLegAnchor_ReversedTimes_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = Service();
        var booking = service.ToBookingAnchor("BK-1001", Guid.NewGuid());
        var copenhagen = Touchpoint(service, "TP-CPH-1", "Copenhagen Central Station", TouchpointKind.Station);
        var arlanda = Touchpoint(service, "TP-ARN-1", "Stockholm Arlanda", TouchpointKind.Airport);
        var departure = new DateTime(2026, 12, 23, 8, 0, 0);

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => service.ToBookingLegAnchor(booking, copenhagen, arlanda, 1, departure, departure));
        Assert.Equal("The leg arrival must be after its departure.", error.Message);
    }

    [Fact]
    public void ValidateItinerary_AcceptsAContinuousItinerary()
    {
        // Arrange
        var service = Service();
        var booking = service.ToBookingAnchor("BK-1001", Guid.NewGuid());
        var copenhagen = Touchpoint(service, "TP-CPH-1", "Copenhagen Central Station", TouchpointKind.Station);
        var arlanda = Touchpoint(service, "TP-ARN-1", "Stockholm Arlanda", TouchpointKind.Airport);
        var oslo = Touchpoint(service, "TP-OSL-1", "Oslo Central Station", TouchpointKind.Station);
        var morning = new DateTime(2026, 12, 23, 8, 0, 0);
        var firstLeg = service.ToBookingLegAnchor(booking, copenhagen, arlanda, 1, morning, morning.AddHours(1));
        var secondLeg = service.ToBookingLegAnchor(booking, arlanda, oslo, 2, morning.AddHours(2), morning.AddHours(3));

        // Act: the two legs form one continuous itinerary.
        var itinerary = service.ValidateItinerary(booking, new[] { firstLeg, secondLeg });

        // Assert: the validated itinerary is the given legs in order.
        Assert.Same(firstLeg, itinerary[0]);
        Assert.Same(secondLeg, itinerary[1]);
    }

    [Fact]
    public void ValidateItinerary_RefusesBrokenItineraries()
    {
        // Arrange
        var service = Service();
        var booking = service.ToBookingAnchor("BK-1001", Guid.NewGuid());
        var copenhagen = Touchpoint(service, "TP-CPH-1", "Copenhagen Central Station", TouchpointKind.Station);
        var arlanda = Touchpoint(service, "TP-ARN-1", "Stockholm Arlanda", TouchpointKind.Airport);
        var oslo = Touchpoint(service, "TP-OSL-1", "Oslo Central Station", TouchpointKind.Station);
        var morning = new DateTime(2026, 12, 23, 8, 0, 0);
        var firstLeg = service.ToBookingLegAnchor(booking, copenhagen, arlanda, 1, morning, morning.AddHours(1));
        var secondLeg = service.ToBookingLegAnchor(booking, arlanda, oslo, 2, morning.AddHours(2), morning.AddHours(3));

        // Act + Assert: each broken itinerary is refused naming the rule.
        Assert.Equal(
            "The itinerary carries no legs.",
            Assert.Throws<InvalidOperationException>(
                () => service.ValidateItinerary(booking, Array.Empty<BookingLeg>())).Message);

        var stalled = service.ToBookingLegAnchor(booking, arlanda, oslo, 1, morning.AddHours(2), morning.AddHours(3));
        Assert.Equal(
            "The leg sequences must be strictly increasing.",
            Assert.Throws<InvalidOperationException>(
                () => service.ValidateItinerary(booking, new[] { firstLeg, stalled })).Message);

        var detour = service.ToBookingLegAnchor(booking, oslo, arlanda, 2, morning.AddHours(2), morning.AddHours(3));
        Assert.Equal(
            "The leg does not continue the previous leg.",
            Assert.Throws<InvalidOperationException>(
                () => service.ValidateItinerary(booking, new[] { firstLeg, detour })).Message);
    }
}
