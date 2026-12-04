using ERP.Plugin.Projects.Data;
using ERP.Plugin.Projects.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Projects;

/// <summary>
/// Minimal-API surface of the Projects plugin (TDS v2.0 §4.1/R3, milestone
/// M9): read-only work-effort endpoints over the plugin's persistence
/// schema (the plugin has no application services yet), contributed through
/// <see cref="IEndpointContributor"/> and mapped by the host into the
/// /api/projects route group, which already requires the per-plugin
/// authorization policy; patterns are relative to that group. Handlers
/// project to plain DTOs, so raw EF entities never cross the API boundary.
/// </summary>
public static class ProjectsApi
{
    /// <summary>
    /// Maps the plugin's read-only work-effort endpoints onto the host's
    /// /api/projects group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/work-efforts",
            async Task<IResult> (ProjectsDbContext database) =>
            {
                var efforts = await database.Set<WorkEffort>()
                    .OrderBy(effort => effort.WorkEffortNumber)
                    .ToListAsync();
                return Results.Ok(efforts
                    .Select(effort => new WorkEffortDto(
                        effort.Id,
                        effort.WorkEffortNumber,
                        effort.WorkEffortName,
                        effort.StartDate,
                        effort.EndDate)));
            });

        endpoints.MapGet(
            "/work-efforts/{workEffortId}",
            async Task<IResult> (ProjectsDbContext database, Guid workEffortId) =>
            {
                var effort = await database.Set<WorkEffort>()
                    .FirstOrDefaultAsync(candidate => candidate.Id == workEffortId);
                return effort is null
                    ? Results.NotFound()
                    : Results.Ok(new WorkEffortDto(
                        effort.Id,
                        effort.WorkEffortNumber,
                        effort.WorkEffortName,
                        effort.StartDate,
                        effort.EndDate));
            });

        endpoints.MapGet(
            "/time-entries",
            async Task<IResult> (ProjectsDbContext database) =>
            {
                var entries = await database.TimeEntries
                    .OrderByDescending(entry => entry.EntryDate)
                    .ToListAsync();
                return Results.Ok(entries
                    .Select(entry => new TimeEntryDto(
                        entry.Id,
                        entry.WorkEffortId,
                        entry.PartyId,
                        entry.EntryDate,
                        entry.Hours,
                        entry.Status.ToString())));
            });
    }

    /// <summary>Work-effort row served by GET /api/projects/work-efforts.</summary>
    public sealed record WorkEffortDto(Guid Id, string WorkEffortNumber, string WorkEffortName, DateTime? StartDate, DateTime? EndDate);

    /// <summary>Time-entry row served by GET /api/projects/time-entries.</summary>
    public sealed record TimeEntryDto(Guid Id, Guid WorkEffortId, Guid PartyId, DateTime EntryDate, decimal Hours, string Status);
}
