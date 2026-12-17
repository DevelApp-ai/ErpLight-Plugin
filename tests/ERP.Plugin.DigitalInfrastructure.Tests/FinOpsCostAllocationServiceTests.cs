using ERP.Plugin.DigitalInfrastructure.Entities;
using Xunit;

namespace ERP.Plugin.DigitalInfrastructure.Tests;

/// <summary>
/// FinOps cost-allocation tests (TDS v3.0 section 7.2, milestone
/// M22): the FinOpsCostAllocationService splits one resource pool's
/// period cost across the subscribed tenants through the active
/// CostAllocationRule hooks, with the allocations always summing
/// back to the pool period cost.
/// </summary>
public class FinOpsCostAllocationServiceTests
{
    [Fact]
    public void Allocate_SplitsPoolCostByShareWeights()
    {
        // Arrange
        var service = new FinOpsCostAllocationService();
        var first = Share("RULE-001", weight: 3m);
        var second = Share("RULE-002", weight: 1m);
        var third = Share("RULE-003", weight: 1m);

        // Act
        var allocations = service.Allocate(100m, new[] { first, second, third });

        // Assert: the cost splits by relative weight.
        Assert.Equal(3, allocations.Count);
        Assert.All(allocations, allocation => Assert.Equal(CostAllocationBasis.Share, allocation.Basis));
        Assert.Equal(60m, allocations[0].Amount);
        Assert.Equal(20m, allocations[1].Amount);
        Assert.Equal(20m, allocations[2].Amount);
        Assert.Equal(100m, allocations.Sum(allocation => allocation.Amount));
    }

    [Fact]
    public void Allocate_AppliesFixedAmountsFirstAndSplitsTheRemainderByShare()
    {
        // Arrange
        var service = new FinOpsCostAllocationService();
        var reserved = Fixed("RULE-001", fixedAmount: 30m);
        var first = Share("RULE-002", weight: 1m);
        var second = Share("RULE-003", weight: 1m);

        // Act
        var allocations = service.Allocate(100m, new[] { reserved, first, second });

        // Assert: the fixed allocation lands first, the remaining cost
        // splits across the share rules.
        Assert.Equal(3, allocations.Count);
        Assert.Equal(CostAllocationBasis.Fixed, allocations[0].Basis);
        Assert.Equal(30m, allocations[0].Amount);
        Assert.Equal(35m, allocations[1].Amount);
        Assert.Equal(35m, allocations[2].Amount);
        Assert.Equal(100m, allocations.Sum(allocation => allocation.Amount));
    }

    [Fact]
    public void Allocate_AlwaysSumsBackToThePoolPeriodCost()
    {
        // Arrange: the cost does not split evenly across the weights, so
        // the cent-level rounding residue has to land somewhere.
        var service = new FinOpsCostAllocationService();
        var first = Share("RULE-001", weight: 1m);
        var second = Share("RULE-002", weight: 1m);
        var third = Share("RULE-003", weight: 1m);

        // Act
        var allocations = service.Allocate(100.01m, new[] { first, second, third });

        // Assert: the first shares round to cents and the last share
        // absorbs the residue, so the books balance exactly.
        Assert.Equal(3, allocations.Count);
        Assert.Equal(33.34m, allocations[0].Amount);
        Assert.Equal(33.34m, allocations[1].Amount);
        Assert.Equal(33.33m, allocations[2].Amount);
        Assert.Equal(100.01m, allocations.Sum(allocation => allocation.Amount));
    }

    [Fact]
    public void Allocate_IgnoresRetiredRules()
    {
        // Arrange
        var service = new FinOpsCostAllocationService();
        var active = Share("RULE-001", weight: 1m);
        var retired = new CostAllocationRule
        {
            Id = Guid.NewGuid(),
            RuleNumber = "RULE-002",
            TenantId = Guid.NewGuid(),
            Basis = CostAllocationBasis.Share,
            Weight = 9m,
            Status = CostAllocationRuleStatus.Retired,
        };

        // Act
        var allocations = service.Allocate(100m, new[] { active, retired });

        // Assert: retired rules never allocate, so the active rule
        // carries the whole pool period cost.
        var allocation = Assert.Single(allocations);
        Assert.Equal(active.TenantId, allocation.TenantId);
        Assert.Equal(100m, allocation.Amount);
    }

    [Fact]
    public void Allocate_NoActiveRules_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = new FinOpsCostAllocationService();
        var retired = new CostAllocationRule
        {
            Id = Guid.NewGuid(),
            RuleNumber = "RULE-001",
            TenantId = Guid.NewGuid(),
            Basis = CostAllocationBasis.Share,
            Weight = 1m,
            Status = CostAllocationRuleStatus.Retired,
        };

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => service.Allocate(100m, new[] { retired }));
        Assert.Equal("The allocation carries no active rules.", error.Message);
    }

    [Fact]
    public void Allocate_NegativePoolCost_ThrowsArgumentException()
    {
        // Arrange
        var service = new FinOpsCostAllocationService();

        // Act + Assert: ArgumentException carries the parameter name
        // suffix, so the message is asserted with Contains.
        var error = Assert.Throws<ArgumentException>(
            () => service.Allocate(-0.01m, new[] { Share("RULE-001", weight: 1m) }));
        Assert.Contains("The pool period cost cannot be negative.", error.Message);
    }

    [Fact]
    public void Allocate_FixedAllocationsExceedThePoolPeriodCost_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = new FinOpsCostAllocationService();

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => service.Allocate(100m, new[] { Fixed("RULE-001", fixedAmount: 120m) }));
        Assert.Equal("The fixed allocations exceed the pool period cost.", error.Message);
    }

    [Fact]
    public void Allocate_NonPositiveShareWeight_ThrowsArgumentException()
    {
        // Arrange
        var service = new FinOpsCostAllocationService();

        // Act + Assert: ArgumentException carries the parameter name
        // suffix, so the message is asserted with Contains.
        var error = Assert.Throws<ArgumentException>(
            () => service.Allocate(100m, new[] { Share("RULE-001", weight: 0m) }));
        Assert.Contains("The share weight must be positive.", error.Message);
    }

    [Fact]
    public void Allocate_RemainderWithoutShareRules_ThrowsInvalidOperationException()
    {
        // Arrange: only a fixed rule, so a remainder would be left
        // unallocated with no share rules to carry it.
        var service = new FinOpsCostAllocationService();

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => service.Allocate(100m, new[] { Fixed("RULE-001", fixedAmount: 30m) }));
        Assert.Equal("The allocation carries no share rules for the remaining cost.", error.Message);
    }

    private static CostAllocationRule Share(string ruleNumber, decimal weight)
        => new()
        {
            Id = Guid.NewGuid(),
            RuleNumber = ruleNumber,
            TenantId = Guid.NewGuid(),
            Basis = CostAllocationBasis.Share,
            Weight = weight,
            Status = CostAllocationRuleStatus.Active,
        };

    private static CostAllocationRule Fixed(string ruleNumber, decimal fixedAmount)
        => new()
        {
            Id = Guid.NewGuid(),
            RuleNumber = ruleNumber,
            TenantId = Guid.NewGuid(),
            Basis = CostAllocationBasis.Fixed,
            FixedAmount = fixedAmount,
            Status = CostAllocationRuleStatus.Active,
        };
}
