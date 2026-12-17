using ERP.Plugin.DigitalInfrastructure.Entities;

namespace ERP.Plugin.DigitalInfrastructure;

/// <summary>
/// One FinOps cost allocation of a resource pool period (TDS v3.0
/// section 7.2, milestone M22): the tenant receiving the slice, the
/// rule that produced it, the rule's basis and the allocated amount.
/// The allocations always sum back to the pool period cost, so the
/// FinOps books balance to the cent.
/// </summary>
public sealed record CostAllocation(
    Guid TenantId,
    string RuleNumber,
    CostAllocationBasis Basis,
    decimal Amount);

/// <summary>
/// The FinOps cost-allocation domain service of the Digital
/// Infrastructure module (TDS v3.0 section 7.2, milestone M22): the
/// deliberate cost-allocation hook of the hosting surface, splitting
/// one resource pool's period cost across the subscribed tenants
/// through the active CostAllocationRule hooks. Fixed-basis rules
/// are allocated first, then the remaining cost is split across the
/// share-basis rules by relative weight; the last share absorbs the
/// rounding residue so the allocations always sum back to the pool
/// period cost exactly. The service is pure arithmetic: it never
/// touches persistence, so the read-only API surface and the later
/// billing services share one allocation contract. Retired rules
/// never allocate. Refusals throw
/// <see cref="InvalidOperationException"/> naming the violated rule;
/// an invalid cost or rule value is an
/// <see cref="ArgumentException"/>.
/// </summary>
public sealed class FinOpsCostAllocationService
{
    /// <summary>
    /// Splits one resource pool's period cost across the subscribed
    /// tenants through the active rules. Fixed rules are allocated
    /// first (ordered by rule number), then the remaining cost is
    /// split across the share rules by relative weight (ordered by
    /// rule number), with the last share absorbing the rounding
    /// residue.
    /// </summary>
    /// <param name="poolPeriodCost">The pool's cost for the allocated period; cannot be negative.</param>
    /// <param name="rules">The pool's cost-allocation rules; only active rules allocate.</param>
    /// <exception cref="ArgumentException">The pool period cost is negative, a fixed amount is negative, or a share weight is not positive.</exception>
    /// <exception cref="InvalidOperationException">No active rules remain, the fixed allocations exceed the pool period cost, or a remainder is left with no share rules.</exception>
    public IReadOnlyList<CostAllocation> Allocate(decimal poolPeriodCost, IReadOnlyList<CostAllocationRule> rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        if (poolPeriodCost < 0)
        {
            throw new ArgumentException("The pool period cost cannot be negative.", nameof(poolPeriodCost));
        }

        var active = rules
            .Where(rule => rule.Status == CostAllocationRuleStatus.Active)
            .OrderBy(rule => rule.RuleNumber, StringComparer.Ordinal)
            .ThenBy(rule => rule.Id)
            .ToList();
        if (active.Count == 0)
        {
            throw new InvalidOperationException("The allocation carries no active rules.");
        }

        var allocations = new List<CostAllocation>();
        var remaining = poolPeriodCost;

        foreach (var rule in active.Where(rule => rule.Basis == CostAllocationBasis.Fixed))
        {
            if (rule.FixedAmount < 0)
            {
                throw new ArgumentException("The fixed amount cannot be negative.", nameof(rules));
            }

            if (rule.FixedAmount > remaining)
            {
                throw new InvalidOperationException("The fixed allocations exceed the pool period cost.");
            }

            remaining -= rule.FixedAmount;
            allocations.Add(new CostAllocation(rule.TenantId, rule.RuleNumber, rule.Basis, rule.FixedAmount));
        }

        var shareRules = active
            .Where(rule => rule.Basis == CostAllocationBasis.Share)
            .ToList();
        if (shareRules.Count == 0)
        {
            if (remaining > 0)
            {
                throw new InvalidOperationException("The allocation carries no share rules for the remaining cost.");
            }

            return allocations;
        }

        foreach (var rule in shareRules)
        {
            if (rule.Weight <= 0)
            {
                throw new ArgumentException("The share weight must be positive.", nameof(rules));
            }
        }

        var totalWeight = shareRules.Sum(rule => rule.Weight);
        var allocatedShares = 0m;
        for (var index = 0; index < shareRules.Count; index++)
        {
            var rule = shareRules[index];
            decimal amount;
            if (index == shareRules.Count - 1)
            {
                // The last share absorbs the rounding residue so the
                // allocations always sum back to the pool period cost.
                amount = remaining - allocatedShares;
            }
            else
            {
                amount = decimal.Round(
                    remaining * rule.Weight / totalWeight,
                    2,
                    MidpointRounding.AwayFromZero);
                allocatedShares += amount;
            }

            allocations.Add(new CostAllocation(rule.TenantId, rule.RuleNumber, rule.Basis, amount));
        }

        return allocations;
    }
}
