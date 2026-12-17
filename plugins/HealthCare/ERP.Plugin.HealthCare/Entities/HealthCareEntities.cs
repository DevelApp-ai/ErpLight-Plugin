using ERP.SharedKernel.Entities;

namespace ERP.Plugin.HealthCare.Entities;

/// <summary>
/// One FHIR Patient anchor (TDS v3.0 section 7.2, milestone M21): the
/// health care counterpart of one Party/Person in the Party schema,
/// shaped after the public HL7 FHIR Patient resource as an
/// interoperability anchor. FHIR is open, but the resource model is
/// deliberately not imported whole (TDS guidance): the anchor keeps
/// the public shape fields (identifier, family and given name, birth
/// date, gender, active flag). The party is a logical Guid reference to
/// the Party schema, never an FK across schemas; the deliberate
/// Party/Person mapping is the part 2 interchange service, and the
/// industry complexity handling is amended later when the specific
/// industry models arrive (Lars 2026-12-17).
/// </summary>
public class Patient : Entity
{
    /// <summary>Stable business identifier of the patient (the FHIR identifier anchor).</summary>
    public string PatientNumber { get; set; } = string.Empty;

    /// <summary>The Party/Person this patient anchors (logical reference to the Party schema).</summary>
    public Guid PartyId { get; set; }

    /// <summary>The family name (the FHIR name.family anchor).</summary>
    public string FamilyName { get; set; } = string.Empty;

    /// <summary>The given name (the FHIR name.given anchor).</summary>
    public string GivenName { get; set; } = string.Empty;

    /// <summary>The day the person was born; null = unknown.</summary>
    public DateTime? BirthDate { get; set; }

    /// <summary>The gender code, e.g. "male", "female", "other" or "unknown".</summary>
    public string Gender { get; set; } = string.Empty;

    /// <summary>Whether the patient record is part of the active clinical scope.</summary>
    public bool Active { get; set; } = true;
}

/// <summary>
/// One FHIR Practitioner anchor (TDS v3.0 section 7.2, milestone M21):
/// the health care counterpart of one Party/Person acting as a
/// practitioner, shaped after the public HL7 FHIR Practitioner
/// resource. The party is a logical Guid reference to the Party schema;
/// encounters reference the practitioner with a schema-internal FK.
/// </summary>
public class Practitioner : Entity
{
    /// <summary>Stable business identifier of the practitioner (the FHIR identifier anchor).</summary>
    public string PractitionerNumber { get; set; } = string.Empty;

    /// <summary>The Party/Person this practitioner anchors (logical reference to the Party schema).</summary>
    public Guid PartyId { get; set; }

    /// <summary>The family name (the FHIR name.family anchor).</summary>
    public string FamilyName { get; set; } = string.Empty;

    /// <summary>The given name (the FHIR name.given anchor).</summary>
    public string GivenName { get; set; } = string.Empty;

    /// <summary>Whether the practitioner record is active.</summary>
    public bool Active { get; set; } = true;
}

/// <summary>
/// One FHIR Organization anchor (TDS v3.0 section 7.2, milestone M21):
/// the health care counterpart of one Party/Organization in the Party
/// schema, shaped after the public HL7 FHIR Organization resource:
/// the legal name and the registration number as the identifier
/// anchor. The party is a logical Guid reference to the Party schema.
/// </summary>
public class Organization : Entity
{
    /// <summary>Stable business identifier of the organization (the FHIR identifier anchor).</summary>
    public string OrganizationNumber { get; set; } = string.Empty;

    /// <summary>The Party/Organization this care organization anchors (logical reference to the Party schema).</summary>
    public Guid PartyId { get; set; }

    /// <summary>The legal name of the care organization.</summary>
    public string LegalName { get; set; } = string.Empty;

    /// <summary>The company registration number, e.g. the VAT number.</summary>
    public string RegistrationNumber { get; set; } = string.Empty;

    /// <summary>Whether the organization record is active.</summary>
    public bool Active { get; set; } = true;
}

/// <summary>
/// One FHIR Observation anchor (TDS v3.0 section 7.2, milestone M21):
/// one measurement or assessment of one patient, shaped after the
/// public HL7 FHIR Observation resource as an anchor-level public
/// shape: a code, the effective time, the typed value with its unit,
/// and the status. The patient is a schema-internal FK with Restrict
/// delete behavior; the code is a plain code string (e.g. a lab code),
/// with no licensed terminology copied.
/// </summary>
public class Observation : Entity
{
    /// <summary>The patient the observation belongs to (healthcare schema FK).</summary>
    public Guid PatientId { get; set; }

    /// <summary>The observation code, e.g. a lab or vital-sign code.</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>The time the observation was effective.</summary>
    public DateTime EffectiveOn { get; set; }

    /// <summary>The observed value.</summary>
    public decimal Value { get; set; }

    /// <summary>The unit of the value, e.g. "mmHg".</summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>The observation lifecycle state.</summary>
    public ObservationStatus Status { get; set; } = ObservationStatus.Preliminary;
}

/// <summary>Lifecycle states of an observation (the FHIR status anchor).</summary>
public enum ObservationStatus
{
    Preliminary,
    Final,
    Cancelled
}

/// <summary>
/// One FHIR Encounter anchor (TDS v3.0 section 7.2, milestone M21):
/// one care contact between one patient and one practitioner, shaped
/// after the public HL7 FHIR Encounter resource as an anchor-level
/// public shape: the period and the status. The patient and the
/// practitioner are schema-internal FKs with Restrict delete behavior.
/// </summary>
public class Encounter : Entity
{
    /// <summary>Stable business identifier of the encounter.</summary>
    public string EncounterNumber { get; set; } = string.Empty;

    /// <summary>The patient the encounter is about (healthcare schema FK).</summary>
    public Guid PatientId { get; set; }

    /// <summary>The practitioner who held the encounter (healthcare schema FK).</summary>
    public Guid PractitionerId { get; set; }

    /// <summary>The day and time the encounter started.</summary>
    public DateTime PeriodStart { get; set; }

    /// <summary>The day and time the encounter ended; null = still open.</summary>
    public DateTime? PeriodEnd { get; set; }

    /// <summary>The encounter lifecycle state (the FHIR status anchor).</summary>
    public EncounterStatus Status { get; set; } = EncounterStatus.Planned;
}

/// <summary>Lifecycle states of an encounter.</summary>
public enum EncounterStatus
{
    Planned,
    InProgress,
    Finished,
    Cancelled
}
