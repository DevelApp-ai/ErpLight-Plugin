using ERP.Plugin.Party.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Party;

/// <summary>
/// Minimal-API surface of the Party plugin (TDS v2.0 §4.1/R3, milestone
/// M9): read-only CRM endpoints over the party persistence schema (the
/// plugin has no application services yet), contributed through
/// <see cref="IEndpointContributor"/> and mapped by the host into the
/// /api/party route group, which already requires the per-plugin
/// authorization policy; patterns are relative to that group. Handlers
/// project to plain DTOs, so raw EF entities never cross the API boundary.
/// </summary>
public static class PartyApi
{
    /// <summary>
    /// Maps the plugin's read-only CRM endpoints onto the host's
    /// /api/party group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        // NOTE: the abstract party base type is referenced as Entities.Party -
        // the simple name "Party" would resolve to the enclosing namespace.
        endpoints.MapGet(
            "/parties",
            async Task<IResult> (PartyDbContext database) =>
            {
                var parties = await database.Set<Entities.Party>()
                    .OrderBy(party => party.PartyNumber)
                    .ToListAsync();
                return Results.Ok(parties
                    .Select(party => new PartyDto(party.Id, party.PartyNumber, party.Notes)));
            });

        endpoints.MapGet(
            "/parties/{partyId}",
            async Task<IResult> (PartyDbContext database, Guid partyId) =>
            {
                var party = await database.Set<Entities.Party>()
                    .FirstOrDefaultAsync(candidate => candidate.Id == partyId);
                return party is null
                    ? Results.NotFound()
                    : Results.Ok(new PartyDto(party.Id, party.PartyNumber, party.Notes));
            });

        endpoints.MapGet(
            "/customers",
            async Task<IResult> (PartyDbContext database) =>
            {
                var customers = await database.Customers
                    .OrderBy(customer => customer.CustomerNumber)
                    .ToListAsync();
                return Results.Ok(customers
                    .Select(customer => new CustomerDto(
                        customer.Id,
                        customer.CustomerNumber,
                        customer.PartyId,
                        customer.Status.ToString(),
                        customer.CreditLimit)));
            });
    }

    /// <summary>Party row served by GET /api/party/parties.</summary>
    public sealed record PartyDto(Guid Id, string PartyNumber, string? Notes);

    /// <summary>Customer row served by GET /api/party/customers.</summary>
    public sealed record CustomerDto(Guid Id, string CustomerNumber, Guid PartyId, string Status, decimal CreditLimit);
}
