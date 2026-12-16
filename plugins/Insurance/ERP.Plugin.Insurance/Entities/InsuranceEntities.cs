using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Insurance.Entities;

/// <summary>
/// One insurance policy (TDS v3.0 section 7.2, milestone M20): the
/// coverage contract of one customer party, named after the ISO
/// 20022 business-model vocabulary as design guidance (public shapes
/// only, no licensed material copied; licensing deferred, Lars
/// 2026-12-08). The customer is a logical Guid reference to the
/// Party schema, never an FK across schemas. Claims of the same
/// customer attach to the policy as schema-internal FKs.
/// </summary>
public class InsurancePolicy : Entity
{
    /// <summary>Stable business identifier of the policy.</summary>
    public string PolicyNumber { get; set; } = string.Empty;

    /// <summary>The insured customer party (logical reference to the Party schema).</summary>
    public Guid CustomerPartyId { get; set; }

    /// <summary>The product line code, e.g. "property", "liability" or "life".</summary>
    public string ProductLine { get; set; } = string.Empty;

    /// <summary>The first day the policy is in force.</summary>
    public DateTime EffectiveFrom { get; set; }

    /// <summary>The last day the policy is in force; null = open-ended.</summary>
    public DateTime? EffectiveTo { get; set; }

    /// <summary>The policy lifecycle state.</summary>
    public InsurancePolicyStatus Status { get; set; } = InsurancePolicyStatus.Active;
}

/// <summary>Lifecycle states of an insurance policy.</summary>
public enum InsurancePolicyStatus
{
    Active,
    Lapsed,
    Cancelled
}

/// <summary>
/// One insurance claim (TDS v3.0 section 7.2, milestone M20): the
/// customer's notice of a loss against one policy, named after the
/// ISO 20022 business-model vocabulary as design guidance. The
/// claim walks the received, under-investigation, decided, settled,
/// closed lifecycle; the claimed amount is the customer's statement,
/// the claim items break the loss down.
/// </summary>
public class Claim : Entity
{
    /// <summary>Stable business identifier of the claim.</summary>
    public string ClaimNumber { get; set; } = string.Empty;

    /// <summary>The policy the claim is made against (insurance schema FK).</summary>
    public Guid InsurancePolicyId { get; set; }

    /// <summary>The day the loss occurred.</summary>
    public DateTime OccurredOn { get; set; }

    /// <summary>The day the customer reported the claim.</summary>
    public DateTime ReportedOn { get; set; }

    /// <summary>The amount the customer claims, in the policy currency.</summary>
    public decimal ClaimAmount { get; set; }

    /// <summary>The claim lifecycle state.</summary>
    public ClaimStatus Status { get; set; } = ClaimStatus.Received;
}

/// <summary>Lifecycle states of an insurance claim.</summary>
public enum ClaimStatus
{
    Received,
    UnderInvestigation,
    Decided,
    Settled,
    Closed
}

/// <summary>
/// One item of an insurance claim (TDS v3.0 section 7.2, milestone
/// M20): the per-loss breakdown of the claimed amount, e.g. one
/// damaged item, with its own amount.
/// </summary>
public class ClaimItem : Entity
{
    /// <summary>The claim the item belongs to (insurance schema FK).</summary>
    public Guid ClaimId { get; set; }

    /// <summary>What the item is, e.g. "roadside assistance".</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>The amount claimed for the item.</summary>
    public decimal Amount { get; set; }
}
