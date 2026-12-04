using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Projects.Entities;

/// <summary>
/// Work effort hierarchy (DMR Vol 1 subject area 6-x Work effort, TDS v2.0
/// §5, milestone M8): the abstract base for all planned work, specialized
/// table-per-hierarchy into <see cref="Project"/>, <see cref="Phase"/> and
/// <see cref="Activity"/>. The optional parent reference builds the effort
/// tree (project -> phase -> activity).
/// </summary>
public abstract class WorkEffort : Entity
{
    /// <summary>Stable business identifier of the work effort.</summary>
    public string WorkEffortNumber { get; set; } = string.Empty;

    public string WorkEffortName { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Planned start; null = unscheduled.</summary>
    public DateTime? StartDate { get; set; }

    /// <summary>Planned end; null = open-ended.</summary>
    public DateTime? EndDate { get; set; }

    /// <summary>Parent work effort in the effort tree (projects schema FK).</summary>
    public Guid? ParentWorkEffortId { get; set; }
}

/// <summary>A whole engagement of work delivered to a customer.</summary>
public class Project : WorkEffort
{
    public ProjectStatus Status { get; set; } = ProjectStatus.Planned;

    /// <summary>The customer party (logical reference to the party schema, DMR 2-x).</summary>
    public Guid CustomerPartyId { get; set; }

    /// <summary>Approved budget for the project; null = unbudgeted.</summary>
    public decimal? BudgetedAmount { get; set; }
}

/// <summary>Lifecycle states of a project.</summary>
public enum ProjectStatus
{
    Planned,
    Active,
    OnHold,
    Completed,
    Cancelled
}

/// <summary>A subdivision of a project (typically a child of a project effort).</summary>
public class Phase : WorkEffort
{
    /// <summary>Sequential order of the phase inside its parent effort.</summary>
    public int? SequenceNumber { get; set; }
}

/// <summary>A single unit of work inside an effort.</summary>
public class Activity : WorkEffort
{
    /// <summary>Estimated effort in hours; null = unestimated.</summary>
    public decimal? EstimatedHours { get; set; }
}

/// <summary>
/// Time entry (DMR 6-x Work effort): logged effort by a party against a
/// work effort; time entries bill through invoicing (DMR 7-6).
/// </summary>
public class TimeEntry : Entity
{
    /// <summary>The effort the time is logged against (projects schema FK).</summary>
    public Guid WorkEffortId { get; set; }

    /// <summary>The working party (logical reference to the party schema, DMR 2-x).</summary>
    public Guid PartyId { get; set; }

    /// <summary>The day the work was performed.</summary>
    public DateTime EntryDate { get; set; }

    /// <summary>Logged effort in hours.</summary>
    public decimal Hours { get; set; }

    public string? Notes { get; set; }

    public TimeEntryStatus Status { get; set; } = TimeEntryStatus.Draft;
}

/// <summary>Workflow states of a time entry.</summary>
public enum TimeEntryStatus
{
    Draft,
    Submitted,
    Approved,
    Rejected
}
