using System.Text.Json.Nodes;
using ERP.Plugin.HealthCare.Data;
using ERP.Plugin.HealthCare.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.HealthCare.Tests;

/// <summary>
/// Data-module tests for the Health Care plugin (TDS v3.0 section 7,
/// milestone M21): the module contract, the healthcare schema mapping
/// and the generated JSON Schema for the FHIR-anchored patient,
/// practitioner, organization, observation and encounter entities.
/// </summary>
public class HealthCareDataModuleTests
{
    [Fact]
    public void HealthCareModule_IsADataModule_WithHealthCareSchemaAndDbContext()
    {
        // Arrange
        var module = new HealthCareModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("healthcare", dataModule.Schema);
        Assert.Equal(typeof(HealthCareDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void HealthCareModule_IdAndVersion_FollowTheModuleTemplate()
    {
        // Arrange
        var module = new HealthCareModule();

        // Act + Assert
        Assert.Equal("HealthCare", module.ModuleId);
        Assert.Equal("HealthCare", module.Module.ToString());
        Assert.Equal("HealthCareModule", module.Name.ToString());
        Assert.Equal("1.0.0", module.Version.ToString());
    }

    [Fact]
    public void HealthCareDbContext_UsesHealthCareDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("healthcare", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void HealthCareDbContext_MapsAllModuleEntities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(Patient)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Practitioner)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Organization)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Observation)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Encounter)));
    }

    [Fact]
    public void HealthCareDbContext_KeepsUniqueBusinessNumbersAndLogicalRefs()
    {
        // Arrange
        using var context = NewContext();

        // Act
        var patient = context.Model.FindEntityType(typeof(Patient))!;
        var practitioner = context.Model.FindEntityType(typeof(Practitioner))!;
        var organization = context.Model.FindEntityType(typeof(Organization))!;
        var observation = context.Model.FindEntityType(typeof(Observation))!;
        var encounter = context.Model.FindEntityType(typeof(Encounter))!;

        // Assert: the business numbers are unique, and the only
        // schema-internal FKs are the observation to its patient and
        // the encounter to its patient and practitioner.
        foreach (var (entityType, numberProperty) in new[]
                 {
                     (patient, nameof(Patient.PatientNumber)),
                     (practitioner, nameof(Practitioner.PractitionerNumber)),
                     (organization, nameof(Organization.OrganizationNumber)),
                     (encounter, nameof(Encounter.EncounterNumber))
                 })
        {
            var numberIndex = entityType.GetIndexes()
                .Single(index => index.Properties.Single().Name == numberProperty);
            Assert.True(numberIndex.IsUnique);
        }

        var observationFks = observation.GetForeignKeys().ToList();
        var patientFk = Assert.Single(observationFks);
        Assert.Equal(nameof(Observation.PatientId), patientFk.Properties.Single().Name);
        Assert.Equal(DeleteBehavior.Restrict, patientFk.DeleteBehavior);

        var encounterFks = encounter.GetForeignKeys().ToList();
        Assert.Equal(2, encounterFks.Count);
        Assert.All(encounterFks, fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        var encounterPatientFk = encounterFks.Single(fk => fk.Properties.Single().Name == nameof(Encounter.PatientId));
        var encounterPractitionerFk = encounterFks.Single(fk => fk.Properties.Single().Name == nameof(Encounter.PractitionerId));
        Assert.Equal(typeof(Patient), encounterPatientFk.PrincipalEntityType.ClrType);
        Assert.Equal(typeof(Practitioner), encounterPractitionerFk.PrincipalEntityType.ClrType);

        // The party references stay logical: no FK crosses the schema
        // boundary.
        Assert.Empty(patient.GetForeignKeys());
        Assert.Empty(practitioner.GetForeignKeys());
        Assert.Empty(organization.GetForeignKeys());
    }

    [Fact]
    public void HealthCareSchemaProvider_ExposesHealthCareModuleSchema()
    {
        // Arrange
        var provider = new HealthCareSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("HealthCare", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("HealthCare module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "Patient", "Practitioner", "Organization", "Observation", "Encounter"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void HealthCareSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new HealthCareSchemaProvider().GetSchema())!;

        // Act
        var patient = Definition(schema, "Patient");
        var properties = Properties(patient);
        var required = (JsonArray)patient["required"]!;

        // Assert
        Assert.Contains("PatientNumber", required.Select(node => (string?)node));
        Assert.Contains("PartyId", required.Select(node => (string?)node));

        var patientNumber = (JsonObject)properties["PatientNumber"]!;
        Assert.Equal("string", (string?)patientNumber["type"]);
        Assert.Equal(32, (int?)patientNumber["maxLength"]);

        var familyName = (JsonObject)properties["FamilyName"]!;
        Assert.Equal("string", (string?)familyName["type"]);
        Assert.Equal(200, (int?)familyName["maxLength"]);

        // Enums map to string + enum arrays.
        var observation = Properties(Definition(schema, "Observation"));
        var status = (JsonObject)observation["Status"]!;
        var statusValues = (JsonArray)status["enum"]!;
        Assert.Contains("Preliminary", statusValues.Select(node => (string?)node));
        Assert.Contains("Final", statusValues.Select(node => (string?)node));
        Assert.Contains("Cancelled", statusValues.Select(node => (string?)node));

        var encounter = Properties(Definition(schema, "Encounter"));
        var encounterStatus = (JsonObject)encounter["Status"]!;
        var encounterStatusValues = (JsonArray)encounterStatus["enum"]!;
        Assert.Contains("Planned", encounterStatusValues.Select(node => (string?)node));
        Assert.Contains("Finished", encounterStatusValues.Select(node => (string?)node));
    }

    [Fact]
    public void HealthCareSchema_AnnotatesLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new HealthCareSchemaProvider().GetSchema())!;

        // Act
        var observation = Properties(Definition(schema, "Observation"));
        var encounter = Properties(Definition(schema, "Encounter"));
        var patient = Properties(Definition(schema, "Patient"));

        // Assert: the declared FKs (observation to patient, encounter
        // to patient and practitioner) carry the generated description;
        // the logical cross-schema refs are plain Guids without FK
        // descriptions.
        var observationPatientId = (JsonObject)observation["PatientId"]!;
        Assert.Contains("Foreign key", (string?)observationPatientId["description"]);
        Assert.Equal("string", (string?)observationPatientId["type"]);
        Assert.Equal("uuid", (string?)observationPatientId["format"]);

        var encounterPatientId = (JsonObject)encounter["PatientId"]!;
        Assert.Contains("Foreign key", (string?)encounterPatientId["description"]);
        var encounterPractitionerId = (JsonObject)encounter["PractitionerId"]!;
        Assert.Contains("Foreign key", (string?)encounterPractitionerId["description"]);

        var partyId = (JsonObject)patient["PartyId"]!;
        Assert.Null((string?)partyId["description"]);
        Assert.Equal("uuid", (string?)partyId["format"]);
    }

    [Fact]
    public void HealthCareModule_IsAPluginModuleWithCapabilities()
    {
        // Arrange
        var module = new HealthCareModule();

        // Act + Assert: the module template (TDS v3.0 section 7.1) needs
        // the M8 data module and the M9 endpoint contributor capabilities.
        Assert.IsAssignableFrom<IPluginModule>(module);
        Assert.IsAssignableFrom<INavigationProvider>(module);
        Assert.IsAssignableFrom<IDataModule>(module);
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    private static HealthCareDbContext NewContext()
        => new(
            new DbContextOptionsBuilder<HealthCareDbContext>()
                .UseNpgsql("Host=localhost;Database=erplight")
                .Options);

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
