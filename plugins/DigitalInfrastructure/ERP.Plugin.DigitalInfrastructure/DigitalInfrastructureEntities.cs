using ERP.SharedKernel.Entities;

namespace ERP.Plugin.DigitalInfrastructure.Entities;

/// <summary>
/// One tenant of the digital infrastructure hosting surface (TDS
/// v3.0 section 7.2, milestone M22): one customer organization hosted
/// on the platform. The tenant anchors to the Party schema through a
/// logical Guid reference, never an FK across schemas, so the Party
/// schema stays the source of truth and the tenant carries only the
/// hosting surface's own business identity.
/// </summary>
public class HostedTenant : Entity
{
    /// <summary>Stable business identifier of the hosted tenant.</summary>
    public string TenantNumber { get; set; } = string.Empty;

    /// <summary>The tenant name shown on the hosting surface.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The hosted organization (logical reference to the Party schema).</summary>
    public Guid PartyId { get; set; }

    /// <summary>The tenant lifecycle state.</summary>
    public HostedTenantStatus Status { get; set; } = HostedTenantStatus.Active;
}

/// <summary>Lifecycle states of a hosted tenant.</summary>
public enum HostedTenantStatus
{
    Active,
    Suspended,
    Offboarded
}

/// <summary>
/// One subscription of the digital infrastructure hosting surface (TDS
/// v3.0 section 7.2, milestone M22): one tenant's plan window on the
/// platform. The tenant is a schema-internal FK with Restrict delete
/// behavior; the plan window is the billed period the FinOps
/// cost-allocation rules allocate over.
/// </summary>
public class Subscription : Entity
{
    /// <summary>Stable business identifier of the subscription.</summary>
    public string SubscriptionNumber { get; set; } = string.Empty;

    /// <summary>The tenant holding the subscription (digitalinfrastructure schema FK).</summary>
    public Guid TenantId { get; set; }

    /// <summary>The subscribed plan name.</summary>
    public string PlanName { get; set; } = string.Empty;

    /// <summary>The first day of the subscription window.</summary>
    public DateOnly ValidFrom { get; set; }

    /// <summary>The last day of the subscription window.</summary>
    public DateOnly ValidTo { get; set; }

    /// <summary>The subscription lifecycle state.</summary>
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
}

/// <summary>Lifecycle states of a subscription.</summary>
public enum SubscriptionStatus
{
    Active,
    Suspended,
    Terminated
}

/// <summary>
/// One resource pool of the digital infrastructure hosting surface
/// (TDS v3.0 section 7.2, milestone M22): one measurable block of
/// platform capacity (compute, storage or network) with its capacity
/// and unit. The pool is the FinOps cost-allocation target: its
/// period cost is split across the subscribed tenants by the
/// CostAllocationRule hooks.
/// </summary>
public class ResourcePool : Entity
{
    /// <summary>Stable business identifier of the pool.</summary>
    public string PoolNumber { get; set; } = string.Empty;

    /// <summary>The pool name shown on the hosting surface.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The kind of capacity the pool provides.</summary>
    public ResourcePoolKind Kind { get; set; } = ResourcePoolKind.Compute;

    /// <summary>The pool capacity in the pool's unit.</summary>
    public decimal Capacity { get; set; }

    /// <summary>The unit the capacity is measured in (vCPU, GiB, Mbit/s).</summary>
    public string Unit { get; set; } = string.Empty;
}

/// <summary>Kinds of capacity a resource pool provides.</summary>
public enum ResourcePoolKind
{
    Compute,
    Storage,
    Network
}

/// <summary>
/// One service level agreement of the digital infrastructure hosting
/// surface (TDS v3.0 section 7.2, milestone M22): one named target
/// metric with its target percentage and measurement window, the
/// contractual shape the hosting surface reports against.
/// </summary>
public class ServiceLevelAgreement : Entity
{
    /// <summary>Stable business identifier of the agreement.</summary>
    public string SlaNumber { get; set; } = string.Empty;

    /// <summary>The name of the agreement shown on the hosting surface.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The measured metric (for example monthly uptime).</summary>
    public string MetricName { get; set; } = string.Empty;

    /// <summary>The target percentage of the metric.</summary>
    public decimal TargetPercent { get; set; }

    /// <summary>The measurement window the target applies to (for example monthly).</summary>
    public string MeasurementWindow { get; set; } = string.Empty;

    /// <summary>The agreement lifecycle state.</summary>
    public ServiceLevelAgreementStatus Status { get; set; } = ServiceLevelAgreementStatus.Active;
}

/// <summary>Lifecycle states of a service level agreement.</summary>
public enum ServiceLevelAgreementStatus
{
    Active,
    Retired
}

/// <summary>
/// One FinOps cost-allocation hook of the digital infrastructure
/// hosting surface (TDS v3.0 section 7.2, milestone M22): one rule
/// tying one resource pool and one hosted tenant to an allocation
/// basis. A Share rule carries a relative weight, a Fixed rule
/// carries a fixed amount; the FinOpsCostAllocationService splits
/// the pool's period cost across the tenants through the active
/// rules. The pool and the tenant are schema-internal FKs with
/// Restrict delete behavior.
/// </summary>
public class CostAllocationRule : Entity
{
    /// <summary>Stable business identifier of the rule.</summary>
    public string RuleNumber { get; set; } = string.Empty;

    /// <summary>The pool the rule allocates costs of (digitalinfrastructure schema FK).</summary>
    public Guid PoolId { get; set; }

    /// <summary>The tenant the rule allocates costs to (digitalinfrastructure schema FK).</summary>
    public Guid TenantId { get; set; }

    /// <summary>The allocation basis of the rule.</summary>
    public CostAllocationBasis Basis { get; set; } = CostAllocationBasis.Share;

    /// <summary>The relative weight of a Share rule (ignored for Fixed rules).</summary>
    public decimal Weight { get; set; }

    /// <summary>The fixed amount of a Fixed rule (ignored for Share rules).</summary>
    public decimal FixedAmount { get; set; }

    /// <summary>The rule lifecycle state; retired rules never allocate.</summary>
    public CostAllocationRuleStatus Status { get; set; } = CostAllocationRuleStatus.Active;
}

/// <summary>Allocation bases of a cost-allocation rule.</summary>
public enum CostAllocationBasis
{
    Share,
    Fixed
}

/// <summary>Lifecycle states of a cost-allocation rule.</summary>
public enum CostAllocationRuleStatus
{
    Active,
    Retired
}
