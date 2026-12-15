using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Manufacturing.Entities;

/// <summary>
/// A production asset of the plant (TDS v3.0 section 7.2, milestone
/// M19): the equipment master of the ISA-95 level 3 production model.
/// Equipment carries a class code so scheduling can filter by asset
/// class without hard-wiring class semantics into the module.
/// </summary>
public class Equipment : Entity
{
    /// <summary>Stable business identifier of the equipment.</summary>
    public string EquipmentNumber { get; set; } = string.Empty;

    /// <summary>The equipment class code, e.g. "cnc-mill", "press" or "conveyor".</summary>
    public string EquipmentClassCode { get; set; } = string.Empty;

    /// <summary>The operational state of the equipment.</summary>
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Available;
}

/// <summary>Operational states of a piece of equipment.</summary>
public enum EquipmentStatus
{
    Available,
    Down,
    Retired
}

/// <summary>
/// The definition of a material that flows through production
/// (TDS v3.0 section 7.2, milestone M19): the material master of the
/// ISA-95 level 4 boundary. Quantities are carried by the schedules
/// and performances; the definition carries identity and the unit of
/// measure the plant counts in.
/// </summary>
public class MaterialDefinition : Entity
{
    /// <summary>Stable business identifier of the material.</summary>
    public string MaterialNumber { get; set; } = string.Empty;

    /// <summary>The unit of measure the material is counted in, e.g. "pcs" or "kg".</summary>
    public string UnitOfMeasure { get; set; } = "pcs";

    /// <summary>What the material is, in plant language.</summary>
    public string? Description { get; set; }
}

/// <summary>
/// The plan for producing one material on one piece of equipment
/// (TDS v3.0 section 7.2, milestone M19): the ISA-95 level 3
/// production schedule. The schedule is anchored on a Projects work
/// effort (a logical Guid reference, never an FK across schemas), so
/// the production plan rides on the same work-effort spine as the
/// Projects module; equipment and material stay schema-internal FKs.
/// </summary>
public class ProductionSchedule : Entity
{
    /// <summary>Stable business identifier of the schedule.</summary>
    public string ScheduleNumber { get; set; } = string.Empty;

    /// <summary>The work effort the schedule is anchored on (logical reference to the Projects schema).</summary>
    public Guid WorkEffortId { get; set; }

    /// <summary>The equipment the material is produced on (manufacturing schema FK).</summary>
    public Guid EquipmentId { get; set; }

    /// <summary>The material being produced (manufacturing schema FK).</summary>
    public Guid MaterialDefinitionId { get; set; }

    /// <summary>The planned production quantity in the material's unit of measure.</summary>
    public decimal PlannedQuantity { get; set; }

    /// <summary>The planned production start.</summary>
    public DateTime PlannedStart { get; set; }

    /// <summary>The planned production end.</summary>
    public DateTime PlannedEnd { get; set; }

    /// <summary>The lifecycle state of the schedule.</summary>
    public ProductionScheduleStatus Status { get; set; } = ProductionScheduleStatus.Planned;
}

/// <summary>Lifecycle states of a production schedule.</summary>
public enum ProductionScheduleStatus
{
    Planned,
    Released,
    Closed
}

/// <summary>
/// What actually happened on one production schedule (TDS v3.0
/// section 7.2, milestone M19): the ISA-95 level 3 production
/// performance. The reported and scrap quantities reconcile against
/// the schedule's planned quantity; the schedule link is a
/// schema-internal FK with Restrict delete behavior so a performance
/// never dangles after its schedule is gone.
/// </summary>
public class ProductionPerformance : Entity
{
    /// <summary>Stable business identifier of the performance record.</summary>
    public string PerformanceNumber { get; set; } = string.Empty;

    /// <summary>The schedule the performance reports on (manufacturing schema FK).</summary>
    public Guid ProductionScheduleId { get; set; }

    /// <summary>The good quantity reported, in the material's unit of measure.</summary>
    public decimal ReportedQuantity { get; set; }

    /// <summary>The scrapped quantity reported, in the material's unit of measure.</summary>
    public decimal ScrapQuantity { get; set; }

    /// <summary>The day the performance was reported.</summary>
    public DateTime ReportedOn { get; set; }
}
