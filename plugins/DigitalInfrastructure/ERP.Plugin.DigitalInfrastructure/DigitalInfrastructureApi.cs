using ERP.Plugin.DigitalInfrastructure.Data;
using ERP.Plugin.DigitalInfrastructure.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.DigitalInfrastructure;

/// <summary>
/// Minimal-API surface of the Digital Infrastructure plugin (TDS
/// v3.0 section 7, milestone M22): read-only hosted tenant,
/// subscription, resource pool, service level agreement and FinOps
/// cost-allocation rule endpoints over the plugin's persistence
/// schema, contributed through <see cref="IEndpointContributor"/> and
/// mapped by the host into the /api/digitalinfrastructure route
/// group, which already requires the per-plugin authorization
/// policy; patterns are relative to that group. Handlers project to
/// plain DTOs, so raw EF entities never cross the API boundary.
/// </summary>
public static class DigitalInfrastructureApi
{
    /// <summary>
    /// Maps the plugin's read-only digital infrastructure endpoints
    /// onto the host's /api/digitalinfrastructure group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/hosted-tenants",
            async Task<IResult> (DigitalInfrastructureDbContext database) =>
            {
                var tenants = await database.HostedTenants
                    .OrderBy(tenant => tenant.Name)
                    .ThenBy(tenant => tenant.TenantNumber)
                    .ToListAsync();
                return Results.Ok(tenants
                    .Select(tenant => new HostedTenantDto(
                        tenant.Id,
                        tenant.TenantNumber,
                        tenant.Name,
                        tenant.PartyId,
                        tenant.Status.ToString())));
            });

        endpoints.MapGet(
            "/hosted-tenants/{tenantId}",
            async Task<IResult> (DigitalInfrastructureDbContext database, Guid tenantId) =>
            {
                var tenant = await database.HostedTenants
                    .FirstOrDefaultAsync(candidate => candidate.Id == tenantId);
                return tenant is null
                    ? Results.NotFound()
                    : Results.Ok(new HostedTenantDto(
                        tenant.Id,
                        tenant.TenantNumber,
                        tenant.Name,
                        tenant.PartyId,
                        tenant.Status.ToString()));
            });

        endpoints.MapGet(
            "/hosted-tenants/{tenantId}/subscriptions",
            async Task<IResult> (DigitalInfrastructureDbContext database, Guid tenantId) =>
            {
                var subscriptions = await database.Subscriptions
                    .Where(subscription => subscription.TenantId == tenantId)
                    .OrderBy(subscription => subscription.ValidFrom)
                    .ThenBy(subscription => subscription.SubscriptionNumber)
                    .ToListAsync();
                return Results.Ok(subscriptions
                    .Select(subscription => new SubscriptionDto(
                        subscription.Id,
                        subscription.SubscriptionNumber,
                        subscription.TenantId,
                        subscription.PlanName,
                        subscription.ValidFrom,
                        subscription.ValidTo,
                        subscription.Status.ToString())));
            });

        endpoints.MapGet(
            "/subscriptions",
            async Task<IResult> (DigitalInfrastructureDbContext database) =>
            {
                var subscriptions = await database.Subscriptions
                    .OrderBy(subscription => subscription.SubscriptionNumber)
                    .ToListAsync();
                return Results.Ok(subscriptions
                    .Select(subscription => new SubscriptionDto(
                        subscription.Id,
                        subscription.SubscriptionNumber,
                        subscription.TenantId,
                        subscription.PlanName,
                        subscription.ValidFrom,
                        subscription.ValidTo,
                        subscription.Status.ToString())));
            });

        endpoints.MapGet(
            "/subscriptions/{subscriptionId}",
            async Task<IResult> (DigitalInfrastructureDbContext database, Guid subscriptionId) =>
            {
                var subscription = await database.Subscriptions
                    .FirstOrDefaultAsync(candidate => candidate.Id == subscriptionId);
                return subscription is null
                    ? Results.NotFound()
                    : Results.Ok(new SubscriptionDto(
                        subscription.Id,
                        subscription.SubscriptionNumber,
                        subscription.TenantId,
                        subscription.PlanName,
                        subscription.ValidFrom,
                        subscription.ValidTo,
                        subscription.Status.ToString()));
            });

        endpoints.MapGet(
            "/resource-pools",
            async Task<IResult> (DigitalInfrastructureDbContext database) =>
            {
                var pools = await database.ResourcePools
                    .OrderBy(pool => pool.Name)
                    .ThenBy(pool => pool.PoolNumber)
                    .ToListAsync();
                return Results.Ok(pools
                    .Select(pool => new ResourcePoolDto(
                        pool.Id,
                        pool.PoolNumber,
                        pool.Name,
                        pool.Kind.ToString(),
                        pool.Capacity,
                        pool.Unit)));
            });

        endpoints.MapGet(
            "/resource-pools/{poolId}",
            async Task<IResult> (DigitalInfrastructureDbContext database, Guid poolId) =>
            {
                var pool = await database.ResourcePools
                    .FirstOrDefaultAsync(candidate => candidate.Id == poolId);
                return pool is null
                    ? Results.NotFound()
                    : Results.Ok(new ResourcePoolDto(
                        pool.Id,
                        pool.PoolNumber,
                        pool.Name,
                        pool.Kind.ToString(),
                        pool.Capacity,
                        pool.Unit));
            });

        endpoints.MapGet(
            "/resource-pools/{poolId}/cost-allocation-rules",
            async Task<IResult> (DigitalInfrastructureDbContext database, Guid poolId) =>
            {
                var rules = await database.CostAllocationRules
                    .Where(rule => rule.PoolId == poolId)
                    .OrderBy(rule => rule.RuleNumber)
                    .ThenBy(rule => rule.Id)
                    .ToListAsync();
                return Results.Ok(rules
                    .Select(rule => new CostAllocationRuleDto(
                        rule.Id,
                        rule.RuleNumber,
                        rule.PoolId,
                        rule.TenantId,
                        rule.Basis.ToString(),
                        rule.Weight,
                        rule.FixedAmount,
                        rule.Status.ToString())));
            });

        endpoints.MapGet(
            "/service-level-agreements",
            async Task<IResult> (DigitalInfrastructureDbContext database) =>
            {
                var agreements = await database.ServiceLevelAgreements
                    .OrderBy(agreement => agreement.Name)
                    .ThenBy(agreement => agreement.SlaNumber)
                    .ToListAsync();
                return Results.Ok(agreements
                    .Select(agreement => new ServiceLevelAgreementDto(
                        agreement.Id,
                        agreement.SlaNumber,
                        agreement.Name,
                        agreement.MetricName,
                        agreement.TargetPercent,
                        agreement.MeasurementWindow,
                        agreement.Status.ToString())));
            });

        endpoints.MapGet(
            "/service-level-agreements/{slaId}",
            async Task<IResult> (DigitalInfrastructureDbContext database, Guid slaId) =>
            {
                var agreement = await database.ServiceLevelAgreements
                    .FirstOrDefaultAsync(candidate => candidate.Id == slaId);
                return agreement is null
                    ? Results.NotFound()
                    : Results.Ok(new ServiceLevelAgreementDto(
                        agreement.Id,
                        agreement.SlaNumber,
                        agreement.Name,
                        agreement.MetricName,
                        agreement.TargetPercent,
                        agreement.MeasurementWindow,
                        agreement.Status.ToString()));
            });
    }

    /// <summary>Hosted tenant row served by GET /api/digitalinfrastructure/hosted-tenants.</summary>
    public sealed record HostedTenantDto(
        Guid Id,
        string TenantNumber,
        string Name,
        Guid PartyId,
        string Status);

    /// <summary>Subscription row served by GET /api/digitalinfrastructure/subscriptions.</summary>
    public sealed record SubscriptionDto(
        Guid Id,
        string SubscriptionNumber,
        Guid TenantId,
        string PlanName,
        DateOnly ValidFrom,
        DateOnly ValidTo,
        string Status);

    /// <summary>Resource pool row served by GET /api/digitalinfrastructure/resource-pools.</summary>
    public sealed record ResourcePoolDto(
        Guid Id,
        string PoolNumber,
        string Name,
        string Kind,
        decimal Capacity,
        string Unit);

    /// <summary>Service level agreement row served by GET /api/digitalinfrastructure/service-level-agreements.</summary>
    public sealed record ServiceLevelAgreementDto(
        Guid Id,
        string SlaNumber,
        string Name,
        string MetricName,
        decimal TargetPercent,
        string MeasurementWindow,
        string Status);

    /// <summary>Cost-allocation rule row served by GET /api/digitalinfrastructure/resource-pools/{poolId}/cost-allocation-rules.</summary>
    public sealed record CostAllocationRuleDto(
        Guid Id,
        string RuleNumber,
        Guid PoolId,
        Guid TenantId,
        string Basis,
        decimal Weight,
        decimal FixedAmount,
        string Status);
}
