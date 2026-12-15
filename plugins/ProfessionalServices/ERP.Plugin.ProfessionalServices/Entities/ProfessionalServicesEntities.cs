using ERP.SharedKernel.Entities;

namespace ERP.Plugin.ProfessionalServices.Entities;

/// <summary>
/// A reimbursable expense logged by a party against a work effort
/// (TDS v3.0 section 7.2, milestone M19): the expense leg of the
/// Professional Services time/expense/billing model. The work effort
/// and the working party are logical Guid references to the Projects
/// and Party schemas, never FKs across schemas.
/// </summary>
public class Expense : Entity
{
    /// <summary>Stable business identifier of the expense.</summary>
    public string ExpenseNumber { get; set; } = string.Empty;

    /// <summary>The work effort the expense is logged against (logical reference to the Projects schema).</summary>
    public Guid WorkEffortId { get; set; }

    /// <summary>The spending party (logical reference to the Party schema).</summary>
    public Guid PartyId { get; set; }

    /// <summary>The day the expense was incurred.</summary>
    public DateTime ExpenseDate { get; set; }

    /// <summary>The expense category code, e.g. "travel", "lodging" or "software".</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>The expense amount.</summary>
    public decimal Amount { get; set; }

    /// <summary>The ISO 4217 currency code, e.g. "EUR" or "DKK".</summary>
    public string Currency { get; set; } = "EUR";

    /// <summary>What the expense was for.</summary>
    public string? Description { get; set; }

    /// <summary>The approval workflow state of the expense.</summary>
    public ExpenseStatus Status { get; set; } = ExpenseStatus.Draft;
}

/// <summary>Workflow states of an expense.</summary>
public enum ExpenseStatus
{
    Draft,
    Submitted,
    Approved,
    Rejected,
    Reimbursed
}

/// <summary>
/// The hourly billing rate of one working party (TDS v3.0 section 7.2,
/// milestone M19): optionally scoped to one work effort, with a
/// validity window. The rate rows are history: a new rate lands as a
/// new row with a new ValidFrom, and the effective rate is the row
/// whose window contains the billing day.
/// </summary>
public class BillingRate : Entity
{
    /// <summary>The working party the rate applies to (logical reference to the Party schema).</summary>
    public Guid PartyId { get; set; }

    /// <summary>The work effort the rate is scoped to; null = the party's default rate (logical reference to the Projects schema).</summary>
    public Guid? WorkEffortId { get; set; }

    /// <summary>The hourly rate billed for the party's time.</summary>
    public decimal HourlyRate { get; set; }

    /// <summary>The ISO 4217 currency code of the rate.</summary>
    public string Currency { get; set; } = "EUR";

    /// <summary>The first day the rate applies.</summary>
    public DateTime ValidFrom { get; set; }

    /// <summary>The last day the rate applies; null = open-ended (the newest row wins on overlap).</summary>
    public DateTime? ValidTo { get; set; }
}

/// <summary>
/// The billing document of one engagement (TDS v3.0 section 7.2,
/// milestone M19): one invoice for a customer party, anchored on the
/// engagement's project work effort. Invoice lines draw on the
/// Projects time entries and the Professional Services expenses
/// through logical Guid references, so billing never copies source
/// data it can point at.
/// </summary>
public class EngagementInvoice : Entity
{
    /// <summary>Stable business identifier of the invoice.</summary>
    public string InvoiceNumber { get; set; } = string.Empty;

    /// <summary>The billed customer party (logical reference to the Party schema).</summary>
    public Guid CustomerPartyId { get; set; }

    /// <summary>The engagement's project work effort (logical reference to the Projects schema).</summary>
    public Guid ProjectWorkEffortId { get; set; }

    /// <summary>The day the invoice was issued.</summary>
    public DateTime IssuedOn { get; set; }

    /// <summary>The day the invoice is due; null = due on receipt.</summary>
    public DateTime? DueOn { get; set; }

    /// <summary>The invoice lifecycle state.</summary>
    public EngagementInvoiceStatus Status { get; set; } = EngagementInvoiceStatus.Draft;
}

/// <summary>Lifecycle states of an engagement invoice.</summary>
public enum EngagementInvoiceStatus
{
    Draft,
    Issued,
    Paid,
    Voided
}

/// <summary>
/// One billing line of an engagement invoice (TDS v3.0 section 7.2,
/// milestone M19): a time line draws on a Projects time entry, an
/// expense line draws on a Professional Services expense, and a fee
/// line is a fixed fee entered as its own amount. The source
/// references stay logical Guids; the line carries the billed
/// quantity and price as of billing time.
/// </summary>
public class InvoiceLine : Entity
{
    /// <summary>The invoice the line belongs to (professionalservices schema FK).</summary>
    public Guid EngagementInvoiceId { get; set; }

    /// <summary>What the line bills: time, expense or fee.</summary>
    public InvoiceLineType LineType { get; set; } = InvoiceLineType.Time;

    /// <summary>The Projects time entry the line bills; null for expense and fee lines (logical reference).</summary>
    public Guid? TimeEntryRef { get; set; }

    /// <summary>The Professional Services expense the line bills; null for time and fee lines (logical reference).</summary>
    public Guid? ExpenseRef { get; set; }

    /// <summary>The work effort the line is anchored on; null for unanchored fee lines (logical reference to the Projects schema).</summary>
    public Guid? WorkEffortId { get; set; }

    /// <summary>The billed quantity: hours for time lines, units for expense lines, 1 for fee lines.</summary>
    public decimal Quantity { get; set; }

    /// <summary>The billed price per unit.</summary>
    public decimal UnitPrice { get; set; }

    /// <summary>The line total (Quantity times UnitPrice).</summary>
    public decimal Amount { get; set; }

    /// <summary>What the line says on the invoice.</summary>
    public string? Description { get; set; }
}

/// <summary>The source of an invoice line's amount.</summary>
public enum InvoiceLineType
{
    Time,
    Expense,
    Fee
}
