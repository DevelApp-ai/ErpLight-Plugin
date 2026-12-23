using ERP.Plugin.Travel.Entities;

namespace ERP.Plugin.Travel;

/// <summary>
/// The itinerary domain service of the Travel module (TDS v3.0
/// section 7.2, milestone M23): the deliberate itinerary rules over
/// the SCRDM-shaped booking, touchpoint and leg anchors (public
/// vocabulary as design guidance only: no licensed material copied
/// and no conformance claimed, the same posture as the GS1 code
/// lists of part 1). The service maps the booking, touchpoint and
/// leg anchors in memory for the later write services, and validates
/// one itinerary end to end: the legs must belong to the booking,
/// the sequences must be strictly increasing, and each leg must
/// continue where the previous leg ended (leg continuity). The
/// service is pure domain logic: it never touches persistence, so
/// the read-only API surface and the later write services share one
/// itinerary contract. Refusals throw
/// <see cref="InvalidOperationException"/> naming the violated
/// rule; a blank or invalid business value is an
/// <see cref="ArgumentException"/>.
/// </summary>
public sealed class ItineraryService
{
    /// <summary>
    /// Maps one customer organization to a travel booking anchor.
    /// The anchor is created in memory; the later write services
    /// persist it.
    /// </summary>
    /// <exception cref="ArgumentException">The booking number is blank.</exception>
    /// <exception cref="InvalidOperationException">The booking carries no customer party id.</exception>
    public TravelBooking ToBookingAnchor(string bookingNumber, Guid customerPartyId)
    {
        if (string.IsNullOrWhiteSpace(bookingNumber))
        {
            throw new ArgumentException("The booking number is required.", nameof(bookingNumber));
        }

        if (customerPartyId == Guid.Empty)
        {
            throw new InvalidOperationException("The travel booking carries no customer party id.");
        }

        return new TravelBooking
        {
            Id = Guid.NewGuid(),
            BookingNumber = bookingNumber.Trim(),
            CustomerPartyId = customerPartyId,
            Status = TravelBookingStatus.Requested,
        };
    }

    /// <summary>
    /// Maps one place to a touchpoint anchor. The country code is a
    /// plain two-letter public shape: trimmed and uppercased, never
    /// an ISO 3166 table lookup. The anchor is created in memory;
    /// the later write services persist it.
    /// </summary>
    /// <exception cref="ArgumentException">The touchpoint number is blank, or the country code is not two letters.</exception>
    /// <exception cref="InvalidOperationException">The touchpoint carries no name.</exception>
    public Touchpoint ToTouchpointAnchor(
        string touchpointNumber,
        string name,
        TouchpointKind kind,
        string countryCode)
    {
        if (string.IsNullOrWhiteSpace(touchpointNumber))
        {
            throw new ArgumentException("The touchpoint number is required.", nameof(touchpointNumber));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("The touchpoint carries no name.");
        }

        if (string.IsNullOrWhiteSpace(countryCode))
        {
            throw new ArgumentException("The country code is required.", nameof(countryCode));
        }

        var code = countryCode.Trim();
        if (code.Length != 2)
        {
            throw new ArgumentException("The country code must be exactly two letters.", nameof(countryCode));
        }

        if (!code.All(char.IsLetter))
        {
            throw new ArgumentException("The country code must be letters only.", nameof(countryCode));
        }

        return new Touchpoint
        {
            Id = Guid.NewGuid(),
            TouchpointNumber = touchpointNumber.Trim(),
            Name = name.Trim(),
            Kind = kind,
            CountryCode = code.ToUpperInvariant(),
        };
    }

    /// <summary>
    /// Maps one booking and its two touchpoints to a leg anchor.
    /// The anchor is created in memory; the later write services
    /// persist it.
    /// </summary>
    /// <exception cref="ArgumentException">The sequence is below one.</exception>
    /// <exception cref="InvalidOperationException">The booking or a touchpoint carries no id, the leg departs and arrives at the same touchpoint, or the arrival is not after the departure.</exception>
    public BookingLeg ToBookingLegAnchor(
        TravelBooking booking,
        Touchpoint from,
        Touchpoint to,
        int sequence,
        DateTime departure,
        DateTime arrival)
    {
        ArgumentNullException.ThrowIfNull(booking);
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        if (sequence < 1)
        {
            throw new ArgumentException("The sequence must be one or more.", nameof(sequence));
        }

        if (booking.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The travel booking carries no id.");
        }

        if (from.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The departure touchpoint carries no id.");
        }

        if (to.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The arrival touchpoint carries no id.");
        }

        if (from.Id == to.Id)
        {
            throw new InvalidOperationException("The leg departs and arrives at the same touchpoint.");
        }

        if (arrival <= departure)
        {
            throw new InvalidOperationException("The leg arrival must be after its departure.");
        }

        return new BookingLeg
        {
            Id = Guid.NewGuid(),
            BookingId = booking.Id,
            FromTouchpointId = from.Id,
            ToTouchpointId = to.Id,
            Sequence = sequence,
            Departure = departure,
            Arrival = arrival,
        };
    }

    /// <summary>
    /// Validates one itinerary end to end: the legs must belong to
    /// the booking, the sequences must be strictly increasing in
    /// the given order, and each leg must continue where the
    /// previous leg ended (leg continuity). Returns the validated
    /// legs in their given itinerary order.
    /// </summary>
    /// <exception cref="InvalidOperationException">The booking carries no id, the itinerary carries no legs, a leg belongs to another booking, the sequences are not strictly increasing, or a leg does not continue the previous leg.</exception>
    public IReadOnlyList<BookingLeg> ValidateItinerary(
        TravelBooking booking,
        IReadOnlyList<BookingLeg> legs)
    {
        ArgumentNullException.ThrowIfNull(booking);
        ArgumentNullException.ThrowIfNull(legs);
        if (booking.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The travel booking carries no id.");
        }

        if (legs.Count == 0)
        {
            throw new InvalidOperationException("The itinerary carries no legs.");
        }

        BookingLeg? previous = null;
        foreach (var leg in legs)
        {
            if (leg.BookingId != booking.Id)
            {
                throw new InvalidOperationException("The leg does not belong to the travel booking.");
            }

            if (previous is not null)
            {
                if (leg.Sequence <= previous.Sequence)
                {
                    throw new InvalidOperationException("The leg sequences must be strictly increasing.");
                }

                if (leg.FromTouchpointId != previous.ToTouchpointId)
                {
                    throw new InvalidOperationException("The leg does not continue the previous leg.");
                }
            }

            previous = leg;
        }

        return legs;
    }
}
