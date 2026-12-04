using ERP.SharedKernel.Entities;

namespace ERP.Plugin.HR.Entities;

/// <summary>
/// Employee (DMR Vol 1 subject area 9-x HR, TDS v2.0 §5, milestone M8): a
/// worker engaged by the organization. The person's names and contact data
/// stay in the party schema (DMR 2-x); the employee carries the employment
/// relationship via a logical party reference.
/// </summary>
public class Employee : Entity
{
    /// <summary>Stable business identifier of the employee.</summary>
    public string EmployeeNumber { get; set; } = string.Empty;

    /// <summary>The employed party (logical reference to the party schema, DMR 2-x).</summary>
    public Guid PartyId { get; set; }

    /// <summary>First day of employment.</summary>
    public DateTime HiredDate { get; set; }

    /// <summary>Last day of employment; null = currently employed.</summary>
    public DateTime? TerminatedDate { get; set; }
}

/// <summary>
/// Position (DMR 9-x HR): a job slot in the organization that employees
/// occupy through employments.
/// </summary>
public class Position : Entity
{
    public string PositionTitle { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Standard annual salary for the position; null = negotiated.</summary>
    public decimal? StandardSalary { get; set; }
}

/// <summary>
/// Employment (DMR 9-x HR): the engagement of an employee in a position for
/// a period.
/// </summary>
public class Employment : Entity
{
    /// <summary>The employed worker (hr schema FK).</summary>
    public Guid EmployeeId { get; set; }

    /// <summary>The occupied position (hr schema FK).</summary>
    public Guid PositionId { get; set; }

    public DateTime StartDate { get; set; }

    /// <summary>End of the employment period; null = ongoing.</summary>
    public DateTime? EndDate { get; set; }

    public EmploymentStatus Status { get; set; } = EmploymentStatus.Active;
}

/// <summary>Lifecycle states of an employment.</summary>
public enum EmploymentStatus
{
    Active,
    OnLeave,
    Terminated
}

/// <summary>
/// Pay check (DMR 9-x HR): a disbursement of wages to an employee for a
/// pay period.
/// </summary>
public class PayCheck : Entity
{
    /// <summary>The paid employee (hr schema FK).</summary>
    public Guid EmployeeId { get; set; }

    /// <summary>Stable business identifier of the check.</summary>
    public string CheckNumber { get; set; } = string.Empty;

    /// <summary>First day of the covered pay period.</summary>
    public DateTime PayPeriodStart { get; set; }

    /// <summary>Last day of the covered pay period.</summary>
    public DateTime PayPeriodEnd { get; set; }

    public decimal GrossAmount { get; set; }

    public decimal NetAmount { get; set; }

    public PayCheckStatus Status { get; set; } = PayCheckStatus.Draft;
}

/// <summary>Lifecycle states of a pay check.</summary>
public enum PayCheckStatus
{
    Draft,
    Issued,
    Paid,
    Cancelled
}

/// <summary>
/// Party skill (DMR 9-x HR): a skill held by a party (employee, candidate,
/// contractor), linked across schemas by the logical party reference.
/// </summary>
public class PartySkill : Entity
{
    /// <summary>The skilled party (logical reference to the party schema, DMR 2-x).</summary>
    public Guid PartyId { get; set; }

    public string SkillName { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>Self-assessed proficiency, 1-5; null = unrated.</summary>
    public int? SkillLevel { get; set; }
}
