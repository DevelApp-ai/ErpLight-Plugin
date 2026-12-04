using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Party.Entities;

/// <summary>
/// Postal address of a party (DMR postal address), with an optional validity
/// period so historical addresses are kept.
/// </summary>
public class PostalAddress : Entity
{
    /// <summary>Reference to the party the address belongs to.</summary>
    public Guid PartyId { get; set; }

    public string Address1 { get; set; } = string.Empty;
    public string? Address2 { get; set; }
    public string PostalCode { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;

    /// <summary>ISO 3166-1 alpha-2 country code.</summary>
    public string CountryCode { get; set; } = string.Empty;

    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
}

/// <summary>Kinds of contact mechanisms a party can be reached by.</summary>
public enum ContactMechanismType
{
    Email,
    Phone,
    Mobile,
    Fax,
    Web
}

/// <summary>What a contact mechanism is used for.</summary>
public enum ContactMechanismPurpose
{
    General,
    Billing,
    Shipping,
    Support
}

/// <summary>
/// A way to reach a party (DMR contact mechanism): email address, phone
/// number, web site, etc., tagged with a purpose.
/// </summary>
public class ContactMechanism : Entity
{
    /// <summary>Reference to the party the mechanism belongs to.</summary>
    public Guid PartyId { get; set; }

    public ContactMechanismType Type { get; set; }

    /// <summary>The mechanism value: email address, phone number, URL, ...</summary>
    public string Value { get; set; } = string.Empty;

    public ContactMechanismPurpose Purpose { get; set; }
}

/// <summary>Direction of a communication event.</summary>
public enum CommunicationDirection
{
    Inbound,
    Outbound
}

/// <summary>Channel a communication event happened over.</summary>
public enum CommunicationChannel
{
    Email,
    Phone,
    Meeting,
    Note
}

/// <summary>
/// A recorded interaction with a party (DMR communication event): calls,
/// emails, meetings and notes, kept as party history.
/// </summary>
public class CommunicationEvent : Entity
{
    /// <summary>Reference to the party the event concerns.</summary>
    public Guid PartyId { get; set; }

    public string Subject { get; set; } = string.Empty;

    /// <summary>Full body/content of the communication.</summary>
    public string? Body { get; set; }

    public CommunicationDirection Direction { get; set; }
    public CommunicationChannel Channel { get; set; }

    /// <summary>When the communication took place.</summary>
    public DateTime OccurredAt { get; set; }
}
