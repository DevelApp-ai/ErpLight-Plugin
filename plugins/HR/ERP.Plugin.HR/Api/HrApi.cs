using ERP.Plugin.HR.Data;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.HR;

/// <summary>
/// Minimal-API surface of the HR plugin (TDS v2.0 §4.1/R3, milestone M9):
/// read-only HR endpoints over the plugin's persistence schema (the plugin
/// has no application services yet), contributed through
/// <see cref="IEndpointContributor"/> and mapped by the host into the
/// /api/hr route group, which already requires the per-plugin
/// authorization policy; patterns are relative to that group. Handlers
/// project to plain DTOs, so raw EF entities never cross the API boundary.
/// </summary>
public static class HrApi
{
    /// <summary>
    /// Maps the plugin's read-only HR endpoints onto the host's /api/hr
    /// group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/employees",
            async Task<IResult> (HrDbContext database) =>
            {
                var employees = await database.Employees
                    .OrderBy(employee => employee.EmployeeNumber)
                    .ToListAsync();
                return Results.Ok(employees
                    .Select(employee => new EmployeeDto(
                        employee.Id,
                        employee.EmployeeNumber,
                        employee.PartyId,
                        employee.HiredDate,
                        employee.TerminatedDate)));
            });

        endpoints.MapGet(
            "/employees/{employeeId}",
            async Task<IResult> (HrDbContext database, Guid employeeId) =>
            {
                var employee = await database.Employees
                    .FirstOrDefaultAsync(candidate => candidate.Id == employeeId);
                return employee is null
                    ? Results.NotFound()
                    : Results.Ok(new EmployeeDto(
                        employee.Id,
                        employee.EmployeeNumber,
                        employee.PartyId,
                        employee.HiredDate,
                        employee.TerminatedDate));
            });

        endpoints.MapGet(
            "/positions",
            async Task<IResult> (HrDbContext database) =>
            {
                var positions = await database.Positions
                    .OrderBy(position => position.PositionTitle)
                    .ToListAsync();
                return Results.Ok(positions
                    .Select(position => new PositionDto(
                        position.Id,
                        position.PositionTitle,
                        position.StandardSalary)));
            });
    }

    /// <summary>Employee row served by GET /api/hr/employees.</summary>
    public sealed record EmployeeDto(Guid Id, string EmployeeNumber, Guid PartyId, DateTime HiredDate, DateTime? TerminatedDate);

    /// <summary>Position row served by GET /api/hr/positions.</summary>
    public sealed record PositionDto(Guid Id, string PositionTitle, decimal? StandardSalary);
}
