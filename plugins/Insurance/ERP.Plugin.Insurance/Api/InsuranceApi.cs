using ERP.Plugin.Insurance.Data;
using ERP.Plugin.Insurance.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Insurance;

/// <summary>
/// Minimal-API surface of the Insurance plugin (TDS v3.0 section 7,
/// milestone M20): read-only policy, claim and claim-item endpoints
/// over the plugin's persistence schema, contributed through
/// <see cref="IEndpointContributor"/> and mapped by the host into
/// the /api/insurance route group, which already requires the
/// per-plugin authorization policy; patterns are relative to that
/// group. Handlers project to plain DTOs, so raw EF entities never
/// cross the API boundary.
/// </summary>
public static class InsuranceApi
{
    /// <summary>
    /// Maps the plugin's read-only insurance endpoints onto the
    /// host's /api/insurance group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/policies",
            async Task<IResult> (InsuranceDbContext database) =>
            {
                var policies = await database.Policies
                    .OrderByDescending(policy => policy.EffectiveFrom)
                    .ThenBy(policy => policy.PolicyNumber)
                    .ToListAsync();
                return Results.Ok(policies
                    .Select(policy => new InsurancePolicyDto(
                        policy.Id,
                        policy.PolicyNumber,
                        policy.CustomerPartyId,
                        policy.ProductLine,
                        policy.EffectiveFrom,
                        policy.EffectiveTo,
                        policy.Status.ToString())));
            });

        endpoints.MapGet(
            "/policies/{policyId}",
            async Task<IResult> (InsuranceDbContext database, Guid policyId) =>
            {
                var policy = await database.Policies
                    .FirstOrDefaultAsync(candidate => candidate.Id == policyId);
                return policy is null
                    ? Results.NotFound()
                    : Results.Ok(new InsurancePolicyDto(
                        policy.Id,
                        policy.PolicyNumber,
                        policy.CustomerPartyId,
                        policy.ProductLine,
                        policy.EffectiveFrom,
                        policy.EffectiveTo,
                        policy.Status.ToString()));
            });

        endpoints.MapGet(
            "/claims",
            async Task<IResult> (InsuranceDbContext database) =>
            {
                var claims = await database.Claims
                    .OrderByDescending(claim => claim.ReportedOn)
                    .ThenBy(claim => claim.ClaimNumber)
                    .ToListAsync();
                return Results.Ok(claims
                    .Select(claim => new ClaimDto(
                        claim.Id,
                        claim.ClaimNumber,
                        claim.InsurancePolicyId,
                        claim.OccurredOn,
                        claim.ReportedOn,
                        claim.ClaimAmount,
                        claim.Status.ToString())));
            });

        endpoints.MapGet(
            "/claims/{claimId}",
            async Task<IResult> (InsuranceDbContext database, Guid claimId) =>
            {
                var claim = await database.Claims
                    .FirstOrDefaultAsync(candidate => candidate.Id == claimId);
                return claim is null
                    ? Results.NotFound()
                    : Results.Ok(new ClaimDto(
                        claim.Id,
                        claim.ClaimNumber,
                        claim.InsurancePolicyId,
                        claim.OccurredOn,
                        claim.ReportedOn,
                        claim.ClaimAmount,
                        claim.Status.ToString()));
            });

        endpoints.MapGet(
            "/claims/{claimId}/items",
            async Task<IResult> (InsuranceDbContext database, Guid claimId) =>
            {
                var items = await database.ClaimItems
                    .Where(item => item.ClaimId == claimId)
                    .OrderBy(item => item.Id)
                    .ToListAsync();
                return Results.Ok(items
                    .Select(item => new ClaimItemDto(
                        item.Id,
                        item.ClaimId,
                        item.Description,
                        item.Amount)));
            });
    }

    /// <summary>Policy row served by GET /api/insurance/policies.</summary>
    public sealed record InsurancePolicyDto(
        Guid Id,
        string PolicyNumber,
        Guid CustomerPartyId,
        string ProductLine,
        DateTime EffectiveFrom,
        DateTime? EffectiveTo,
        string Status);

    /// <summary>Claim row served by GET /api/insurance/claims.</summary>
    public sealed record ClaimDto(
        Guid Id,
        string ClaimNumber,
        Guid InsurancePolicyId,
        DateTime OccurredOn,
        DateTime ReportedOn,
        decimal ClaimAmount,
        string Status);

    /// <summary>Claim-item row served by GET /api/insurance/claims/{id}/items.</summary>
    public sealed record ClaimItemDto(
        Guid Id,
        Guid ClaimId,
        string Description,
        decimal Amount);
}
