using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Travel.Entities;

/// <summary>
/// One travel booking of the travel surface (TDS v3.0 section 7.2,
/// milestone M23): one booked journey of one customer organization,
/// shaped after the SCRDM touchpoint vocabulary as public design
/// guidance only (no licensed GS1 material copied and no conformance
/// claimed, the same posture as the GS1 code lists of part 1). The
/// customer anchors to the Party schema through a logical Guid
/// reference, never an FK across schemas, so the Party schema stays
/// the source of truth.
/// </summary>
public class TravelBooking : Entity
{
    /// <summary>Stable business identifier of the booking (the module-owned key).</summary>
    public string BookingNumber { get; set; } = string.Empty;

    /// <summary>The traveling customer organization (logical reference to the Party schema).</summary>
    public Guid CustomerPartyId { get; set; }

    /// <summary>The booking lifecycle state.</summary>
    public TravelBookingStatus Status { get; set; } = TravelBookingStatus.Requested;
}

/// <summary>Lifecycle states of a travel booking.</summary>
public enum TravelBookingStatus
{
    Requested,
    Confirmed,
    Completed,
    Cancelled
}

/// <summary>
/// One touchpoint of the travel surface (TDS v3.0 section 7.2,
/// milestone M23): one station, airport, port or warehouse where a
/// booked journey starts, changes mode or ends, shaped after the
/// SCRDM touchpoint vocabulary as public design guidance only. The
/// country code is a plain two-letter code field (a public shape; no
/// ISO 3166 table is copied and no conformance is claimed).
/// </summary>
public class Touchpoint : Entity
{
    /// <summary>Stable business identifier of the touchpoint (the module-owned key).</summary>
    public string TouchpointNumber { get; set; } = string.Empty;

    /// <summary>The touchpoint name shown on the travel surface.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The kind of place the touchpoint is.</summary>
    public TouchpointKind Kind { get; set; } = TouchpointKind.Station;

    /// <summary>The two-letter country code of the touchpoint location.</summary>
    public string CountryCode { get; set; } = string.Empty;
}

/// <summary>Kinds of place a touchpoint can be.</summary>
public enum TouchpointKind
{
    Station,
    Airport,
    Port,
    Warehouse
}

/// <summary>
/// One leg of a travel booking (TDS v3.0 section 7.2, milestone
/// M23): one continuous movement from one touchpoint to another,
/// carrying its position in the itinerary (the sequence) and its
/// departure and arrival times. The booking and the two touchpoints
/// are schema-internal FKs with Restrict delete behavior.
/// </summary>
public class BookingLeg : Entity
{
    /// <summary>The booking this leg belongs to (travel schema FK).</summary>
    public Guid BookingId { get; set; }

    /// <summary>The touchpoint the leg departs from (travel schema FK).</summary>
    public Guid FromTouchpointId { get; set; }

    /// <summary>The touchpoint the leg arrives at (travel schema FK).</summary>
    public Guid ToTouchpointId { get; set; }

    /// <summary>The position of the leg in the itinerary (one or more, strictly increasing).</summary>
    public int Sequence { get; set; }

    /// <summary>The departure time of the leg.</summary>
    public DateTime Departure { get; set; }

    /// <summary>The arrival time of the leg.</summary>
    public DateTime Arrival { get; set; }
}
