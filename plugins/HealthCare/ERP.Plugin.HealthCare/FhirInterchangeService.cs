using System.Text.Json.Nodes;
using ERP.Plugin.HealthCare.Entities;

namespace ERP.Plugin.HealthCare;

/// <summary>
/// One Party/Person of the Party schema as seen by the Health Care
/// module (TDS v3.0 sections 7.2 and 10.4, milestone M21): the
/// deliberate projection the interchange maps from and to. The party id
/// is the join to the Party schema; the party number is the Party
/// schema's business identifier, which the FHIR anchors deliberately
/// never duplicate (the Party schema stays the source of truth).
/// </summary>
public sealed record PartyPerson(
    Guid PartyId,
    string PartyNumber,
    string FirstName,
    string LastName,
    DateTime? DateOfBirth);

/// <summary>
/// The FHIR interchange domain service of the Health Care module (TDS
/// v3.0 sections 7.2 and 10.4, milestone M21): the deliberate
/// Party/Person to Patient/Practitioner mapping in both directions,
/// and the FHIR-shaped resource interchange of the anchors, the
/// Patient/Practitioner interchange demo of the M21 exit criteria. The
/// service is pure mapping: it never touches persistence, so the
/// read-only API surface and the later write services share one
/// interchange contract. The FHIR projection stays on the public
/// resource shapes (resource type, identifier, name, birth date,
/// gender, active) and carries the ErpLight party id as a FHIR
/// extension, so a round trip loses nothing the module owns. Mapping
/// refusals throw <see cref="InvalidOperationException"/> naming the
/// violated rule; a blank business number is an
/// <see cref="ArgumentException"/>.
/// </summary>
public sealed class FhirInterchangeService
{
    /// <summary>
    /// Maps one Party/Person to a Patient anchor. The anchor is
    /// created in memory; the later write services persist it, the
    /// same way the flow state lands with them.
    /// </summary>
    /// <exception cref="ArgumentException">The patient number is blank.</exception>
    /// <exception cref="InvalidOperationException">The person carries no party id or no name.</exception>
    public Patient ToPatientAnchor(PartyPerson person, string patientNumber)
    {
        ArgumentNullException.ThrowIfNull(person);
        if (string.IsNullOrWhiteSpace(patientNumber))
        {
            throw new ArgumentException("The patient number is required.", nameof(patientNumber));
        }

        GuardPerson(person);

        return new Patient
        {
            Id = Guid.NewGuid(),
            PatientNumber = patientNumber.Trim(),
            PartyId = person.PartyId,
            FamilyName = person.LastName.Trim(),
            GivenName = person.FirstName.Trim(),
            BirthDate = person.DateOfBirth,
            Gender = "unknown",
            Active = true,
        };
    }

    /// <summary>
    /// Maps one Party/Person to a Practitioner anchor. The anchor is
    /// created in memory; the later write services persist it.
    /// </summary>
    /// <exception cref="ArgumentException">The practitioner number is blank.</exception>
    /// <exception cref="InvalidOperationException">The person carries no party id or no name.</exception>
    public Practitioner ToPractitionerAnchor(PartyPerson person, string practitionerNumber)
    {
        ArgumentNullException.ThrowIfNull(person);
        if (string.IsNullOrWhiteSpace(practitionerNumber))
        {
            throw new ArgumentException("The practitioner number is required.", nameof(practitionerNumber));
        }

        GuardPerson(person);

        return new Practitioner
        {
            Id = Guid.NewGuid(),
            PractitionerNumber = practitionerNumber.Trim(),
            PartyId = person.PartyId,
            FamilyName = person.LastName.Trim(),
            GivenName = person.FirstName.Trim(),
            Active = true,
        };
    }

    /// <summary>
    /// Maps one Patient anchor back to the Party/Person projection. The
    /// party number stays empty on purpose: the anchor never duplicates
    /// the Party schema's business identifier, the party id is the
    /// join.
    /// </summary>
    /// <exception cref="InvalidOperationException">The anchor carries no party id.</exception>
    public PartyPerson ToPartyPerson(Patient patient)
    {
        ArgumentNullException.ThrowIfNull(patient);
        GuardAnchor(patient.PartyId, "The patient anchor carries no party id.");

        return new PartyPerson(
            patient.PartyId,
            string.Empty,
            patient.GivenName,
            patient.FamilyName,
            patient.BirthDate);
    }

    /// <summary>
    /// Maps one Practitioner anchor back to the Party/Person
    /// projection. The party number stays empty on purpose, the same
    /// way as the patient mapping.
    /// </summary>
    /// <exception cref="InvalidOperationException">The anchor carries no party id.</exception>
    public PartyPerson ToPartyPerson(Practitioner practitioner)
    {
        ArgumentNullException.ThrowIfNull(practitioner);
        GuardAnchor(practitioner.PartyId, "The practitioner anchor carries no party id.");

        return new PartyPerson(
            practitioner.PartyId,
            string.Empty,
            practitioner.GivenName,
            practitioner.FamilyName,
            null);
    }

    /// <summary>
    /// Projects one Patient anchor to its FHIR-shaped Patient resource
    /// (the public shape only: resource type, identifier, name, birth
    /// date, gender, active). The ErpLight party id travels as a FHIR
    /// extension so the round trip keeps the deliberate mapping whole.
    /// </summary>
    public JsonObject ToFhirPatient(Patient patient)
    {
        ArgumentNullException.ThrowIfNull(patient);

        var resource = new JsonObject
        {
            ["resourceType"] = "Patient",
            ["id"] = patient.Id.ToString(),
            ["identifier"] = new JsonArray(new JsonObject
            {
                ["use"] = "official",
                ["value"] = patient.PatientNumber,
            }),
            ["name"] = new JsonArray(new JsonObject
            {
                ["family"] = patient.FamilyName,
                ["given"] = new JsonArray(patient.GivenName),
            }),
            ["active"] = patient.Active,
        };
        if (patient.BirthDate is { } birthDate)
        {
            resource["birthDate"] = birthDate.ToString("yyyy-MM-dd");
        }

        if (!string.IsNullOrWhiteSpace(patient.Gender))
        {
            resource["gender"] = patient.Gender;
        }

        resource["extension"] = new JsonArray(new JsonObject
        {
            ["url"] = "erplight-party-id",
            ["valueString"] = patient.PartyId.ToString(),
        });
        return resource;
    }

    /// <summary>
    /// Consumes one FHIR-shaped Patient resource back into a Patient
    /// anchor. The resource must be a Patient with an identifier value
    /// and a name; the party extension is optional, so a foreign
    /// resource maps to an unlinked anchor.
    /// </summary>
    /// <exception cref="InvalidOperationException">The resource is not a Patient, or carries no identifier value or no name.</exception>
    public Patient FromFhirPatient(JsonObject resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        GuardResourceType(resource, "Patient");

        var identifier = IdentifierValue(resource);
        var (family, given) = NameOf(resource);

        return new Patient
        {
            Id = ResourceId(resource),
            PatientNumber = identifier,
            PartyId = PartyExtension(resource),
            FamilyName = family,
            GivenName = given,
            BirthDate = BirthDateOf(resource),
            Gender = OptionalString(resource, "gender") ?? "unknown",
            Active = resource["active"]?.GetValue<bool>() ?? true,
        };
    }

    /// <summary>
    /// Projects one Practitioner anchor to its FHIR-shaped
    /// Practitioner resource (the public shape only), carrying the
    /// ErpLight party id as a FHIR extension.
    /// </summary>
    public JsonObject ToFhirPractitioner(Practitioner practitioner)
    {
        ArgumentNullException.ThrowIfNull(practitioner);

        return new JsonObject
        {
            ["resourceType"] = "Practitioner",
            ["id"] = practitioner.Id.ToString(),
            ["identifier"] = new JsonArray(new JsonObject
            {
                ["use"] = "official",
                ["value"] = practitioner.PractitionerNumber,
            }),
            ["name"] = new JsonArray(new JsonObject
            {
                ["family"] = practitioner.FamilyName,
                ["given"] = new JsonArray(practitioner.GivenName),
            }),
            ["active"] = practitioner.Active,
            ["extension"] = new JsonArray(new JsonObject
            {
                ["url"] = "erplight-party-id",
                ["valueString"] = practitioner.PartyId.ToString(),
            }),
        };
    }

    /// <summary>
    /// Consumes one FHIR-shaped Practitioner resource back into a
    /// Practitioner anchor; the party extension is optional, so a
    /// foreign resource maps to an unlinked anchor.
    /// </summary>
    /// <exception cref="InvalidOperationException">The resource is not a Practitioner, or carries no identifier value or no name.</exception>
    public Practitioner FromFhirPractitioner(JsonObject resource)
    {
        ArgumentNullException.ThrowIfNull(resource);
        GuardResourceType(resource, "Practitioner");

        var identifier = IdentifierValue(resource);
        var (family, given) = NameOf(resource);

        return new Practitioner
        {
            Id = ResourceId(resource),
            PractitionerNumber = identifier,
            PartyId = PartyExtension(resource),
            FamilyName = family,
            GivenName = given,
            Active = resource["active"]?.GetValue<bool>() ?? true,
        };
    }

    /// <summary>Guards the person projection: a party id and a name are required.</summary>
    private static void GuardPerson(PartyPerson person)
    {
        if (person.PartyId == Guid.Empty)
        {
            throw new InvalidOperationException("The party person carries no party id.");
        }

        if (string.IsNullOrWhiteSpace(person.FirstName))
        {
            throw new InvalidOperationException("The party person carries no first name.");
        }

        if (string.IsNullOrWhiteSpace(person.LastName))
        {
            throw new InvalidOperationException("The party person carries no last name.");
        }
    }

    /// <summary>Guards one anchor mapping: the party id is the join to the Party schema.</summary>
    private static void GuardAnchor(Guid partyId, string message)
    {
        if (partyId == Guid.Empty)
        {
            throw new InvalidOperationException(message);
        }
    }

    /// <summary>Guards the FHIR resource type against the expected type.</summary>
    private static void GuardResourceType(JsonObject resource, string expected)
    {
        if ((string?)resource["resourceType"] != expected)
        {
            throw new InvalidOperationException("The resource is not a " + expected + ".");
        }
    }

    /// <summary>Reads the official identifier value of the resource.</summary>
    private static string IdentifierValue(JsonObject resource)
    {
        if (resource["identifier"] is not JsonArray identifiers || identifiers.Count == 0
            || identifiers[0] is not JsonObject first
            || string.IsNullOrWhiteSpace((string?)first["value"]))
        {
            throw new InvalidOperationException("The resource carries no identifier value.");
        }

        return (string)first["value"]!;
    }

    /// <summary>Reads the family and given name of the resource.</summary>
    private static (string Family, string Given) NameOf(JsonObject resource)
    {
        if (resource["name"] is not JsonArray names || names.Count == 0 || names[0] is not JsonObject first)
        {
            throw new InvalidOperationException("The resource carries no name.");
        }

        var family = (string?)first["family"];
        if (string.IsNullOrWhiteSpace(family))
        {
            throw new InvalidOperationException("The resource name carries no family name.");
        }

        if (first["given"] is not JsonArray given || given.Count == 0
            || string.IsNullOrWhiteSpace(given[0]?.GetValue<string>()))
        {
            throw new InvalidOperationException("The resource name carries no given name.");
        }

        return (family, given[0]!.GetValue<string>());
    }

    /// <summary>Reads the resource id, or mints one when a foreign resource has none.</summary>
    private static Guid ResourceId(JsonObject resource)
    {
        var raw = (string?)resource["id"];
        return Guid.TryParse(raw, out var id) ? id : Guid.NewGuid();
    }

    /// <summary>Reads the ErpLight party id extension; a resource without it is unlinked.</summary>
    private static Guid PartyExtension(JsonObject resource)
    {
        if (resource["extension"] is not JsonArray extensions)
        {
            return Guid.Empty;
        }

        foreach (var node in extensions)
        {
            if (node is JsonObject extension
                && (string?)extension["url"] == "erplight-party-id"
                && Guid.TryParse((string?)extension["valueString"], out var partyId))
            {
                return partyId;
            }
        }

        return Guid.Empty;
    }

    /// <summary>Reads the birth date of a Patient resource; null = unknown.</summary>
    private static DateTime? BirthDateOf(JsonObject resource)
    {
        var raw = (string?)resource["birthDate"];
        return DateTime.TryParseExact(raw, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var birthDate)
            ? birthDate
            : null;
    }

    /// <summary>Reads one optional string element of the resource.</summary>
    private static string? OptionalString(JsonObject resource, string property)
        => (string?)resource[property];
}
