using ERP.SharedKernel.Events;

namespace ERP.Plugin.Finance.Events;

/// <summary>
/// Event published when an invoice is created in the Finance module.
/// Other modules can subscribe to this event to react accordingly.
/// </summary>
public class InvoiceCreatedEvent : DomainEvent
{
    public Guid InvoiceId { get; }
    public string InvoiceNumber { get; }
    public decimal Amount { get; }
    public string CustomerId { get; }
    public DateTime DueDate { get; }

    public InvoiceCreatedEvent(Guid invoiceId, string invoiceNumber, decimal amount, string customerId, DateTime dueDate)
    {
        InvoiceId = invoiceId;
        InvoiceNumber = invoiceNumber;
        Amount = amount;
        CustomerId = customerId;
        DueDate = dueDate;
    }
}

/// <summary>
/// Event published when a payment is received in the Finance module.
/// </summary>
public class PaymentReceivedEvent : DomainEvent
{
    public Guid PaymentId { get; }
    public Guid InvoiceId { get; }
    public decimal Amount { get; }
    public DateTime PaymentDate { get; }
    public string PaymentMethod { get; }

    public PaymentReceivedEvent(Guid paymentId, Guid invoiceId, decimal amount, DateTime paymentDate, string paymentMethod)
    {
        PaymentId = paymentId;
        InvoiceId = invoiceId;
        Amount = amount;
        PaymentDate = paymentDate;
        PaymentMethod = paymentMethod;
    }
}

/// <summary>
/// Integration event published by the payment-dunning job executor
/// (TDS v2.0 §4.7, milestone M12) for every overdue unpaid invoice. It
/// flows through the PostgreSQL outbox to in-process handlers and the
/// Postmaster transport, so external systems receive dunning notices.
/// </summary>
public class PaymentDunningEvent : IntegrationEvent
{
    /// <summary>
    /// Gets the overdue invoice's id.
    /// </summary>
    public Guid InvoiceId { get; init; }

    /// <summary>
    /// Gets the overdue invoice's number.
    /// </summary>
    public string InvoiceNumber { get; init; } = string.Empty;

    /// <summary>
    /// Gets the customer the invoice belongs to.
    /// </summary>
    public string CustomerId { get; init; } = string.Empty;

    /// <summary>
    /// Gets the outstanding amount.
    /// </summary>
    public decimal Amount { get; init; }

    /// <summary>
    /// Gets the invoice's due date (UTC).
    /// </summary>
    public DateTime DueDate { get; init; }

    /// <summary>
    /// Gets how many days the invoice is overdue.
    /// </summary>
    public int DaysOverdue { get; init; }
}

/// <summary>
/// Integration event published by the report-generation job executor
/// (TDS v2.0 §4.7, milestone M12) carrying the finance outstanding
/// report summary; delivered through the outbox and the Postmaster
/// transport to external reporting/BI systems.
/// </summary>
public class ReportGeneratedEvent : IntegrationEvent
{
    /// <summary>
    /// Gets the report type discriminator (e.g. "finance-outstanding").
    /// </summary>
    public string ReportType { get; init; } = string.Empty;

    /// <summary>
    /// Gets when the report was generated (UTC).
    /// </summary>
    public DateTime GeneratedAtUtc { get; init; }

    /// <summary>
    /// Gets the number of invoices included in the report.
    /// </summary>
    public int InvoiceCount { get; init; }

    /// <summary>
    /// Gets the total outstanding amount across the included invoices.
    /// </summary>
    public decimal TotalOutstanding { get; init; }
}
