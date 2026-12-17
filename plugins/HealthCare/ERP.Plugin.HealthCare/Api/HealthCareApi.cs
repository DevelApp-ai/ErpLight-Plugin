using ERP.Plugin.HealthCare.Data;
using ERP.Plugin.HealthCare.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.HealthCare;

/// <summary>
/// Minimal-API surface of the Health Care plugin (TDS v3.0 section 7,
/// milestone M21): read-only patient, practitioner, organization,
/// observation and encounter endpoints over the plugin's persistence
/// schema, contributed through <see cref="IEndpointContributor"/> and
/// mapped by the host into the /api/healthcare route group, which
/// already requires the per-plugin authorization policy; patterns are
/// relative to that group. Handlers project to plain DTOs, so raw EF
/// entities never cross the API boundary. The AI capability
/// resolution endpoint (M21 part 3) is read-only too: it serves the
/// manifest resolved against the deployment-mode flag.
/// </summary>
public static class HealthCareApi
{
    /// <summary>
    /// Maps the plugin's read-only health care endpoints onto the
    /// host's /api/healthcare group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/patients",
            async Task<IResult> (HealthCareDbContext database) =>
            {
                var patients = await database.Patients
                    .OrderBy(patient => patient.FamilyName)
                    .ThenBy(patient => patient.GivenName)
                    .ThenBy(patient => patient.PatientNumber)
                    .ToListAsync();
                return Results.Ok(patients
                    .Select(patient => new PatientDto(
                        patient.Id,
                        patient.PatientNumber,
                        patient.PartyId,
                        patient.FamilyName,
                        patient.GivenName,
                        patient.BirthDate,
                        patient.Gender,
                        patient.Active)));
            });

        endpoints.MapGet(
            "/patients/{patientId}",
            async Task<IResult> (HealthCareDbContext database, Guid patientId) =>
            {
                var patient = await database.Patients
                    .FirstOrDefaultAsync(candidate => candidate.Id == patientId);
                return patient is null
                    ? Results.NotFound()
                    : Results.Ok(new PatientDto(
                        patient.Id,
                        patient.PatientNumber,
                        patient.PartyId,
                        patient.FamilyName,
                        patient.GivenName,
                        patient.BirthDate,
                        patient.Gender,
                        patient.Active));
            });

        endpoints.MapGet(
            "/practitioners",
            async Task<IResult> (HealthCareDbContext database) =>
            {
                var practitioners = await database.Practitioners
                    .OrderBy(practitioner => practitioner.FamilyName)
                    .ThenBy(practitioner => practitioner.GivenName)
                    .ThenBy(practitioner => practitioner.PractitionerNumber)
                    .ToListAsync();
                return Results.Ok(practitioners
                    .Select(practitioner => new PractitionerDto(
                        practitioner.Id,
                        practitioner.PractitionerNumber,
                        practitioner.PartyId,
                        practitioner.FamilyName,
                        practitioner.GivenName,
                        practitioner.Active)));
            });

        endpoints.MapGet(
            "/practitioners/{practitionerId}",
            async Task<IResult> (HealthCareDbContext database, Guid practitionerId) =>
            {
                var practitioner = await database.Practitioners
                    .FirstOrDefaultAsync(candidate => candidate.Id == practitionerId);
                return practitioner is null
                    ? Results.NotFound()
                    : Results.Ok(new PractitionerDto(
                        practitioner.Id,
                        practitioner.PractitionerNumber,
                        practitioner.PartyId,
                        practitioner.FamilyName,
                        practitioner.GivenName,
                        practitioner.Active));
            });

        endpoints.MapGet(
            "/organizations",
            async Task<IResult> (HealthCareDbContext database) =>
            {
                var organizations = await database.Organizations
                    .OrderBy(organization => organization.LegalName)
                    .ThenBy(organization => organization.OrganizationNumber)
                    .ToListAsync();
                return Results.Ok(organizations
                    .Select(organization => new OrganizationDto(
                        organization.Id,
                        organization.OrganizationNumber,
                        organization.PartyId,
                        organization.LegalName,
                        organization.RegistrationNumber,
                        organization.Active)));
            });

        endpoints.MapGet(
            "/organizations/{organizationId}",
            async Task<IResult> (HealthCareDbContext database, Guid organizationId) =>
            {
                var organization = await database.Organizations
                    .FirstOrDefaultAsync(candidate => candidate.Id == organizationId);
                return organization is null
                    ? Results.NotFound()
                    : Results.Ok(new OrganizationDto(
                        organization.Id,
                        organization.OrganizationNumber,
                        organization.PartyId,
                        organization.LegalName,
                        organization.RegistrationNumber,
                        organization.Active));
            });

        endpoints.MapGet(
            "/observations",
            async Task<IResult> (HealthCareDbContext database) =>
            {
                var observations = await database.Observations
                    .OrderByDescending(observation => observation.EffectiveOn)
                    .ThenBy(observation => observation.Code)
                    .ToListAsync();
                return Results.Ok(observations
                    .Select(observation => new ObservationDto(
                        observation.Id,
                        observation.PatientId,
                        observation.Code,
                        observation.EffectiveOn,
                        observation.Value,
                        observation.Unit,
                        observation.Status.ToString())));
            });

        endpoints.MapGet(
            "/observations/{observationId}",
            async Task<IResult> (HealthCareDbContext database, Guid observationId) =>
            {
                var observation = await database.Observations
                    .FirstOrDefaultAsync(candidate => candidate.Id == observationId);
                return observation is null
                    ? Results.NotFound()
                    : Results.Ok(new ObservationDto(
                        observation.Id,
                        observation.PatientId,
                        observation.Code,
                        observation.EffectiveOn,
                        observation.Value,
                        observation.Unit,
                        observation.Status.ToString()));
            });

        endpoints.MapGet(
            "/encounters",
            async Task<IResult> (HealthCareDbContext database) =>
            {
                var encounters = await database.Encounters
                    .OrderByDescending(encounter => encounter.PeriodStart)
                    .ThenBy(encounter => encounter.EncounterNumber)
                    .ToListAsync();
                return Results.Ok(encounters
                    .Select(encounter => new EncounterDto(
                        encounter.Id,
                        encounter.EncounterNumber,
                        encounter.PatientId,
                        encounter.PractitionerId,
                        encounter.PeriodStart,
                        encounter.PeriodEnd,
                        encounter.Status.ToString())));
            });

        endpoints.MapGet(
            "/encounters/{encounterId}",
            async Task<IResult> (HealthCareDbContext database, Guid encounterId) =>
            {
                var encounter = await database.Encounters
                    .FirstOrDefaultAsync(candidate => candidate.Id == encounterId);
                return encounter is null
                    ? Results.NotFound()
                    : Results.Ok(new EncounterDto(
                        encounter.Id,
                        encounter.EncounterNumber,
                        encounter.PatientId,
                        encounter.PractitionerId,
                        encounter.PeriodStart,
                        encounter.PeriodEnd,
                        encounter.Status.ToString()));
            });

        // AI capability resolution (TDS v3.0 sections 9.2 and 10.4, M21
        // part 3): the read-only view of the strict tier manifest resolved
        // against the deployment-mode flag; clinical-safe (the default)
        // disables the autonomous tier and the response documents why.
        endpoints.MapGet(
            "/ai-capabilities",
            (AiTierPolicyService policy) =>
                Results.Ok(new AiCapabilityReportDto(
                    policy.DeploymentModeName,
                    policy.ResolveCapabilities()
                        .Select(capability => new AiCapabilityDto(
                            capability.CapabilityId,
                            capability.Name,
                            (int)capability.Tier,
                            capability.Description,
                            capability.Enabled,
                            capability.DisabledReason))
                        .ToList())));
    }

    /// <summary>Patient row served by GET /api/healthcare/patients.</summary>
    public sealed record PatientDto(
        Guid Id,
        string PatientNumber,
        Guid PartyId,
        string FamilyName,
        string GivenName,
        DateTime? BirthDate,
        string Gender,
        bool Active);

    /// <summary>Practitioner row served by GET /api/healthcare/practitioners.</summary>
    public sealed record PractitionerDto(
        Guid Id,
        string PractitionerNumber,
        Guid PartyId,
        string FamilyName,
        string GivenName,
        bool Active);

    /// <summary>Organization row served by GET /api/healthcare/organizations.</summary>
    public sealed record OrganizationDto(
        Guid Id,
        string OrganizationNumber,
        Guid PartyId,
        string LegalName,
        string RegistrationNumber,
        bool Active);

    /// <summary>Observation row served by GET /api/healthcare/observations.</summary>
    public sealed record ObservationDto(
        Guid Id,
        Guid PatientId,
        string Code,
        DateTime EffectiveOn,
        decimal Value,
        string Unit,
        string Status);

    /// <summary>Encounter row served by GET /api/healthcare/encounters.</summary>
    public sealed record EncounterDto(
        Guid Id,
        string EncounterNumber,
        Guid PatientId,
        Guid PractitionerId,
        DateTime PeriodStart,
        DateTime? PeriodEnd,
        string Status);

    /// <summary>
    /// The module's AI capability manifest resolved against the
    /// deployment-mode flag, served by GET /api/healthcare/ai-capabilities
    /// (TDS v3.0 sections 9.2 and 10.4, milestone M21): the strict tiers
    /// with the boundary of each capability documented, so consumers see
    /// why the autonomous tier is off in clinical-safe mode.
    /// </summary>
    public sealed record AiCapabilityReportDto(
        string DeploymentMode,
        IReadOnlyList<AiCapabilityDto> Capabilities);

    /// <summary>One resolved AI capability row.</summary>
    public sealed record AiCapabilityDto(
        string CapabilityId,
        string Name,
        int Tier,
        string Description,
        bool Enabled,
        string? DisabledReason);
}
