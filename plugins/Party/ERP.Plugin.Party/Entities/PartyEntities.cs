using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Party.Entities;

/// <summary>
/// Core party hierarchy (DMR Vol 1 subject area 2-x Party, TDS v2.0 §5,
/// milestone M7): a party is any person or organization the ERP relates to.
/// Table-per-hierarchy with <see cref="Person"/> and
/// <see cref="Organization"/> in the party schema's Party table.
/// </summary>
public abstract class Party : Entity
{
    /// <summary>Stable business identifier of the party.</summary>
    public string PartyNumber { get; set; } = string.Empty;

    /// <summary>Free-form notes about the party.</summary>
    public string? Notes { get; set; }
}

/// <summary>A party that is a natural person.</summary>
public class Person : Party
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
}

/// <summary>A party that is a legal organization.</summary>
public class Organization : Party
{
    public string LegalName { get; set; } = string.Empty;

    /// <summary>Company registration / VAT number.</summary>
    public string? RegistrationNumber { get; set; }
}

/// <summary>Kinds of roles a party can hold over time.</summary>
public enum PartyRoleType
{
    Customer,
    Supplier,
    Employee,
    Contact
}

/// <summary>
/// A role held by a party for a period (DMR party role): the same party can
/// be customer, supplier, employee, ... over time.
/// </summary>
public class PartyRole : Entity
{
    /// <summary>Reference to the party holding the role.</summary>
    public Guid PartyId { get; set; }

    public PartyRoleType RoleType { get; set; }

    /// <summary>When the role became effective.</summary>
    public DateTime FromDate { get; set; }

    /// <summary>When the role ended, if it ended (null = ongoing).</summary>
    public DateTime? ThruDate { get; set; }
}

/// <summary>Lifecycle status of a customer.</summary>
public enum CustomerStatus
{
    Active,
    Inactive,
    Blocked
}

/// <summary>
/// Customer record (DMR customer party-role specialization) for the parties
/// the business sells to: billing identity and credit terms.
/// </summary>
public class Customer : Entity
{
    /// <summary>Reference to the party that is this customer.</summary>
    public Guid PartyId { get; set; }

    /// <summary>Stable business identifier of the customer.</summary>
    public string CustomerNumber { get; set; } = string.Empty;

    public CustomerStatus Status { get; set; }

    /// <summary>Granted credit limit in the billing currency.</summary>
    public decimal CreditLimit { get; set; }
}
