using ERP.Plugin.Manufacturing.Data;
using ERP.Plugin.Manufacturing.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.Manufacturing;

/// <summary>
/// Minimal-API surface of the Manufacturing plugin (TDS v3.0 section 7,
/// milestone M19): read-only equipment, material-definition,
/// production-schedule and production-performance endpoints over the
/// plugin's persistence schema, contributed through
/// <see cref="IEndpointContributor"/> and mapped by the host into the
/// /api/manufacturing route group, which already requires the
/// per-plugin authorization policy; patterns are relative to that
/// group. Handlers project to plain DTOs, so raw EF entities never
/// cross the API boundary.
/// </summary>
public static class ManufacturingApi
{
    /// <summary>
    /// Maps the plugin's read-only manufacturing endpoints onto the
    /// host's /api/manufacturing group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/equipment",
            async Task<IResult> (ManufacturingDbContext database) =>
            {
                var equipment = await database.Equipment
                    .OrderBy(item => item.EquipmentNumber)
                    .ToListAsync();
                return Results.Ok(equipment
                    .Select(item => new EquipmentDto(
                        item.Id,
                        item.EquipmentNumber,
                        item.EquipmentClassCode,
                        item.Status.ToString())));
            });

        endpoints.MapGet(
            "/equipment/{equipmentId}",
            async Task<IResult> (ManufacturingDbContext database, Guid equipmentId) =>
            {
                var item = await database.Equipment
                    .FirstOrDefaultAsync(candidate => candidate.Id == equipmentId);
                return item is null
                    ? Results.NotFound()
                    : Results.Ok(new EquipmentDto(
                        item.Id,
                        item.EquipmentNumber,
                        item.EquipmentClassCode,
                        item.Status.ToString()));
            });

        endpoints.MapGet(
            "/materials",
            async Task<IResult> (ManufacturingDbContext database) =>
            {
                var materials = await database.MaterialDefinitions
                    .OrderBy(material => material.MaterialNumber)
                    .ToListAsync();
                return Results.Ok(materials
                    .Select(material => new MaterialDefinitionDto(
                        material.Id,
                        material.MaterialNumber,
                        material.UnitOfMeasure,
                        material.Description)));
            });

        endpoints.MapGet(
            "/materials/{materialDefinitionId}",
            async Task<IResult> (ManufacturingDbContext database, Guid materialDefinitionId) =>
            {
                var material = await database.MaterialDefinitions
                    .FirstOrDefaultAsync(candidate => candidate.Id == materialDefinitionId);
                return material is null
                    ? Results.NotFound()
                    : Results.Ok(new MaterialDefinitionDto(
                        material.Id,
                        material.MaterialNumber,
                        material.UnitOfMeasure,
                        material.Description));
            });

        endpoints.MapGet(
            "/production-schedules",
            async Task<IResult> (ManufacturingDbContext database) =>
            {
                var schedules = await database.ProductionSchedules
                    .OrderBy(schedule => schedule.PlannedStart)
                    .ThenBy(schedule => schedule.ScheduleNumber)
                    .ToListAsync();
                return Results.Ok(schedules
                    .Select(schedule => new ProductionScheduleDto(
                        schedule.Id,
                        schedule.ScheduleNumber,
                        schedule.WorkEffortId,
                        schedule.EquipmentId,
                        schedule.MaterialDefinitionId,
                        schedule.PlannedQuantity,
                        schedule.PlannedStart,
                        schedule.PlannedEnd,
                        schedule.Status.ToString())));
            });

        endpoints.MapGet(
            "/production-schedules/{productionScheduleId}",
            async Task<IResult> (ManufacturingDbContext database, Guid productionScheduleId) =>
            {
                var schedule = await database.ProductionSchedules
                    .FirstOrDefaultAsync(candidate => candidate.Id == productionScheduleId);
                return schedule is null
                    ? Results.NotFound()
                    : Results.Ok(new ProductionScheduleDto(
                        schedule.Id,
                        schedule.ScheduleNumber,
                        schedule.WorkEffortId,
                        schedule.EquipmentId,
                        schedule.MaterialDefinitionId,
                        schedule.PlannedQuantity,
                        schedule.PlannedStart,
                        schedule.PlannedEnd,
                        schedule.Status.ToString()));
            });

        endpoints.MapGet(
            "/production-performances",
            async Task<IResult> (ManufacturingDbContext database) =>
            {
                var performances = await database.ProductionPerformances
                    .OrderByDescending(performance => performance.ReportedOn)
                    .ThenBy(performance => performance.PerformanceNumber)
                    .ToListAsync();
                return Results.Ok(performances
                    .Select(performance => new ProductionPerformanceDto(
                        performance.Id,
                        performance.PerformanceNumber,
                        performance.ProductionScheduleId,
                        performance.ReportedQuantity,
                        performance.ScrapQuantity,
                        performance.ReportedOn)));
            });
    }

    /// <summary>Equipment row served by GET /api/manufacturing/equipment.</summary>
    public sealed record EquipmentDto(
        Guid Id,
        string EquipmentNumber,
        string EquipmentClassCode,
        string Status);

    /// <summary>Material-definition row served by GET /api/manufacturing/materials.</summary>
    public sealed record MaterialDefinitionDto(
        Guid Id,
        string MaterialNumber,
        string UnitOfMeasure,
        string? Description);

    /// <summary>Production-schedule row served by GET /api/manufacturing/production-schedules.</summary>
    public sealed record ProductionScheduleDto(
        Guid Id,
        string ScheduleNumber,
        Guid WorkEffortId,
        Guid EquipmentId,
        Guid MaterialDefinitionId,
        decimal PlannedQuantity,
        DateTime PlannedStart,
        DateTime PlannedEnd,
        string Status);

    /// <summary>Production-performance row served by GET /api/manufacturing/production-performances.</summary>
    public sealed record ProductionPerformanceDto(
        Guid Id,
        string PerformanceNumber,
        Guid ProductionScheduleId,
        decimal ReportedQuantity,
        decimal ScrapQuantity,
        DateTime ReportedOn);
}
