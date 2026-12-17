using System.Text.Json.Nodes;
using ERP.Plugin.HealthCare;
using ERP.Plugin.HealthCare.Entities;
using Xunit;

namespace ERP.Plugin.HealthCare.Tests;

/// <summary>
/// FHIR interchange tests (TDS v3.0 sections 7.2 and 10.4, milestone
/// M21): the deliberate Party/Person to Patient/Practitioner mapping
/// in both directions, and the FHIR-shaped resource interchange of
/// the anchors. The patient and practitioner round trips are the
/// Patient/Practitioner interchange demo of the M21 exit criteria.
/// </summary>
public class FhirInterchangeTests
{
    private readonly FhirInterchangeService _service = new();

    [Fact]
    public void PatientInterchange_RoundTripsThroughAnchorAndFhir()
    {
        // Arrange: one Party/Person of the Party schema.
        var partyId = Guid.NewGuid();
        var person = new PartyPerson(partyId, "P-1001", "Anna", "Larsen", new DateTime(1979, 3, 12));

        // Act: the deliberate mapping to the anchor.
        var anchor = _service.ToPatientAnchor(person, "PT-0001");

        // Assert: the anchor keeps the party id as the join, the name
        // parts on the FHIR fields, and never duplicates the party
        // business number.
        Assert.NotEqual(Guid.Empty, anchor.Id);
        Assert.Equal("PT-0001", anchor.PatientNumber);
        Assert.Equal(partyId, anchor.PartyId);
        Assert.Equal("Larsen", anchor.FamilyName);
        Assert.Equal("Anna", anchor.GivenName);
        Assert.Equal(new DateTime(1979, 3, 12), anchor.BirthDate);
        Assert.Equal("unknown", anchor.Gender);
        Assert.True(anchor.Active);

        // Act: the FHIR-shaped public resource.
        var fhir = _service.ToFhirPatient(anchor);

        // Assert: the public shape only, with the party id as the
        // ErpLight extension.
        Assert.Equal("Patient", (string?)fhir["resourceType"]);
        Assert.Equal(anchor.Id.ToString(), (string?)fhir["id"]);
        Assert.Equal("PT-0001", (string?)fhir["identifier"]?[0]?["value"]);
        Assert.Equal("Larsen", (string?)fhir["name"]?[0]?["family"]);
        Assert.Equal("Anna", (string?)fhir["name"]?[0]?["given"]?[0]);
        Assert.Equal("1979-03-12", (string?)fhir["birthDate"]);
        Assert.Equal("unknown", (string?)fhir["gender"]);
        Assert.Equal(partyId.ToString(), (string?)fhir["extension"]?[0]?["valueString"]);

        // Act: the resource consumed back into an anchor.
        var consumed = _service.FromFhirPatient(fhir);

        // Assert: the round trip keeps every field the module owns.
        Assert.Equal(anchor.Id, consumed.Id);
        Assert.Equal(anchor.PatientNumber, consumed.PatientNumber);
        Assert.Equal(anchor.PartyId, consumed.PartyId);
        Assert.Equal(anchor.FamilyName, consumed.FamilyName);
        Assert.Equal(anchor.GivenName, consumed.GivenName);
        Assert.Equal(anchor.BirthDate, consumed.BirthDate);
        Assert.Equal(anchor.Gender, consumed.Gender);
        Assert.Equal(anchor.Active, consumed.Active);

        // Act: the anchor mapped back to the Party/Person projection.
        var mappedBack = _service.ToPartyPerson(consumed);

        // Assert: the deliberate reverse mapping; the party number
        // stays empty because the anchor never duplicates it.
        Assert.Equal(partyId, mappedBack.PartyId);
        Assert.Equal(string.Empty, mappedBack.PartyNumber);
        Assert.Equal("Anna", mappedBack.FirstName);
        Assert.Equal("Larsen", mappedBack.LastName);
        Assert.Equal(new DateTime(1979, 3, 12), mappedBack.DateOfBirth);
    }

    [Fact]
    public void PractitionerInterchange_RoundTripsThroughAnchorAndFhir()
    {
        // Arrange: one Party/Person of the Party schema.
        var partyId = Guid.NewGuid();
        var person = new PartyPerson(partyId, "P-2002", "Mikkel", "Sorensen", null);

        // Act: the deliberate mapping to the anchor.
        var anchor = _service.ToPractitionerAnchor(person, "PR-0007");

        // Assert: the anchor fields, with no birth date carried.
        Assert.NotEqual(Guid.Empty, anchor.Id);
        Assert.Equal("PR-0007", anchor.PractitionerNumber);
        Assert.Equal(partyId, anchor.PartyId);
        Assert.Equal("Sorensen", anchor.FamilyName);
        Assert.Equal("Mikkel", anchor.GivenName);
        Assert.True(anchor.Active);

        // Act: the FHIR-shaped public resource.
        var fhir = _service.ToFhirPractitioner(anchor);

        // Assert: the public shape only, with the party id extension.
        Assert.Equal("Practitioner", (string?)fhir["resourceType"]);
        Assert.Equal(anchor.Id.ToString(), (string?)fhir["id"]);
        Assert.Equal("PR-0007", (string?)fhir["identifier"]?[0]?["value"]);
        Assert.Equal("Sorensen", (string?)fhir["name"]?[0]?["family"]);
        Assert.Equal("Mikkel", (string?)fhir["name"]?[0]?["given"]?[0]);
        Assert.Equal(partyId.ToString(), (string?)fhir["extension"]?[0]?["valueString"]);

        // Act: the resource consumed back, then mapped to the person.
        var consumed = _service.FromFhirPractitioner(fhir);
        var mappedBack = _service.ToPartyPerson(consumed);

        // Assert: the round trip keeps the deliberate mapping whole.
        Assert.Equal(anchor.Id, consumed.Id);
        Assert.Equal(anchor.PractitionerNumber, consumed.PractitionerNumber);
        Assert.Equal(anchor.PartyId, consumed.PartyId);
        Assert.Equal(anchor.FamilyName, consumed.FamilyName);
        Assert.Equal(anchor.GivenName, consumed.GivenName);
        Assert.Equal(partyId, mappedBack.PartyId);
        Assert.Equal(string.Empty, mappedBack.PartyNumber);
        Assert.Equal("Mikkel", mappedBack.FirstName);
        Assert.Equal("Sorensen", mappedBack.LastName);
    }

    [Fact]
    public void FromFhirPatient_WithoutPartyExtension_MapsToUnlinkedAnchor()
    {
        // Arrange: a foreign Patient resource without the ErpLight
        // party extension.
        var resource = new JsonObject
        {
            ["resourceType"] = "Patient",
            ["identifier"] = new JsonArray(new JsonObject { ["value"] = "PT-9000" }),
            ["name"] = new JsonArray(new JsonObject
            {
                ["family"] = "Holm",
                ["given"] = new JsonArray("Ida"),
            }),
        };

        // Act: the resource consumed back into an anchor.
        var anchor = _service.FromFhirPatient(resource);

        // Assert: the anchor is unlinked, the mapping tolerates it.
        Assert.Equal("PT-9000", anchor.PatientNumber);
        Assert.Equal(Guid.Empty, anchor.PartyId);
        Assert.Equal("Holm", anchor.FamilyName);
        Assert.Equal("Ida", anchor.GivenName);
        Assert.Equal("unknown", anchor.Gender);
    }

    [Fact]
    public void ToPatientAnchor_BlankPatientNumber_ThrowsArgumentException()
    {
        // Arrange: a valid person with a blank business number.
        var person = new PartyPerson(Guid.NewGuid(), "P-1001", "Anna", "Larsen", null);

        // Act + Assert: the blank number is refused.
        var error = Assert.Throws<ArgumentException>(
            () => _service.ToPatientAnchor(person, "  "));
        // The exception message carries the parameter name suffix, so the
        // rule is asserted with Contains.
        Assert.Contains("The patient number is required.", error.Message);
    }

    [Fact]
    public void ToPractitionerAnchor_BlankPractitionerNumber_ThrowsArgumentException()
    {
        // Arrange: a valid person with a blank business number.
        var person = new PartyPerson(Guid.NewGuid(), "P-2002", "Mikkel", "Sorensen", null);

        // Act + Assert: the blank number is refused.
        var error = Assert.Throws<ArgumentException>(
            () => _service.ToPractitionerAnchor(person, ""));
        // The exception message carries the parameter name suffix, so the
        // rule is asserted with Contains.
        Assert.Contains("The practitioner number is required.", error.Message);
    }

    [Fact]
    public void ToPatientAnchor_EmptyPartyId_ThrowsInvalidOperationException()
    {
        // Arrange: a person without a party id.
        var person = new PartyPerson(Guid.Empty, "P-1001", "Anna", "Larsen", null);

        // Act + Assert: the mapping refuses to invent the join.
        var error = Assert.Throws<InvalidOperationException>(
            () => _service.ToPatientAnchor(person, "PT-0001"));
        Assert.Equal("The party person carries no party id.", error.Message);
    }

    [Fact]
    public void ToPatientAnchor_BlankFirstName_ThrowsInvalidOperationException()
    {
        // Arrange: a person without a first name.
        var person = new PartyPerson(Guid.NewGuid(), "P-1001", "  ", "Larsen", null);

        // Act + Assert: the mapping refuses the incomplete name.
        var error = Assert.Throws<InvalidOperationException>(
            () => _service.ToPatientAnchor(person, "PT-0001"));
        Assert.Equal("The party person carries no first name.", error.Message);
    }

    [Fact]
    public void ToPractitionerAnchor_BlankLastName_ThrowsInvalidOperationException()
    {
        // Arrange: a person without a last name.
        var person = new PartyPerson(Guid.NewGuid(), "P-2002", "Mikkel", "", null);

        // Act + Assert: the mapping refuses the incomplete name.
        var error = Assert.Throws<InvalidOperationException>(
            () => _service.ToPractitionerAnchor(person, "PR-0007"));
        Assert.Equal("The party person carries no last name.", error.Message);
    }

    [Fact]
    public void ToPartyPerson_EmptyPartyId_ThrowsInvalidOperationException()
    {
        // Arrange: an unlinked patient anchor.
        var patient = new Patient
        {
            PatientNumber = "PT-0001",
            PartyId = Guid.Empty,
            FamilyName = "Larsen",
            GivenName = "Anna",
        };

        // Act + Assert: the reverse mapping refuses to lose the join.
        var error = Assert.Throws<InvalidOperationException>(
            () => _service.ToPartyPerson(patient));
        Assert.Equal("The patient anchor carries no party id.", error.Message);
    }

    [Fact]
    public void FromFhirPatient_WrongResourceType_ThrowsInvalidOperationException()
    {
        // Arrange: a Practitioner resource consumed as a Patient.
        var resource = new JsonObject
        {
            ["resourceType"] = "Practitioner",
            ["identifier"] = new JsonArray(new JsonObject { ["value"] = "PR-0007" }),
            ["name"] = new JsonArray(new JsonObject
            {
                ["family"] = "Sorensen",
                ["given"] = new JsonArray("Mikkel"),
            }),
        };

        // Act + Assert: the resource type is refused.
        var error = Assert.Throws<InvalidOperationException>(
            () => _service.FromFhirPatient(resource));
        Assert.Equal("The resource is not a Patient.", error.Message);
    }

    [Fact]
    public void FromFhirPractitioner_MissingIdentifierValue_ThrowsInvalidOperationException()
    {
        // Arrange: a resource without an identifier value.
        var resource = new JsonObject
        {
            ["resourceType"] = "Practitioner",
            ["name"] = new JsonArray(new JsonObject
            {
                ["family"] = "Sorensen",
                ["given"] = new JsonArray("Mikkel"),
            }),
        };

        // Act + Assert: the business number is required.
        var error = Assert.Throws<InvalidOperationException>(
            () => _service.FromFhirPractitioner(resource));
        Assert.Equal("The resource carries no identifier value.", error.Message);
    }

    [Fact]
    public void FromFhirPatient_MissingFamilyName_ThrowsInvalidOperationException()
    {
        // Arrange: a resource name without a family name.
        var resource = new JsonObject
        {
            ["resourceType"] = "Patient",
            ["identifier"] = new JsonArray(new JsonObject { ["value"] = "PT-0001" }),
            ["name"] = new JsonArray(new JsonObject
            {
                ["given"] = new JsonArray("Anna"),
            }),
        };

        // Act + Assert: the incomplete name is refused.
        var error = Assert.Throws<InvalidOperationException>(
            () => _service.FromFhirPatient(resource));
        Assert.Equal("The resource name carries no family name.", error.Message);
    }

    [Fact]
    public void FromFhirPatient_MissingGivenName_ThrowsInvalidOperationException()
    {
        // Arrange: a resource name without a given name.
        var resource = new JsonObject
        {
            ["resourceType"] = "Patient",
            ["identifier"] = new JsonArray(new JsonObject { ["value"] = "PT-0001" }),
            ["name"] = new JsonArray(new JsonObject
            {
                ["family"] = "Larsen",
            }),
        };

        // Act + Assert: the incomplete name is refused.
        var error = Assert.Throws<InvalidOperationException>(
            () => _service.FromFhirPatient(resource));
        Assert.Equal("The resource name carries no given name.", error.Message);
    }
}
