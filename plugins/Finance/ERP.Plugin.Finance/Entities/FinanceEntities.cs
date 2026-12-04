using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Finance.Entities;

/// <summary>
/// Invoice header (DMR Vol 1 subject area 7-x Invoicing, TDS v2.0 §5,
/// milestone M8): billed amounts to a party. Invoice items carry the line
/// amounts; payments are applied via payment applications.
/// </summary>
public class Invoice : Entity
{
    /// <summary>Stable business identifier of the invoice.</summary>
    public string InvoiceNumber { get; set; } = string.Empty;

    public DateTime InvoiceDate { get; set; }

    /// <summary>Payment due date; null = due on receipt.</summary>
    public DateTime? DueDate { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    /// <summary>ISO 4217 currency code.</summary>
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>Billing account the invoice is issued against (finance schema FK).</summary>
    public Guid BillingAccountId { get; set; }

    /// <summary>Billed party (logical reference to the party schema, DMR 2-x).</summary>
    public Guid PartyId { get; set; }

    public string? Description { get; set; }
}

/// <summary>Lifecycle states of an invoice.</summary>
public enum InvoiceStatus
{
    Draft,
    Sent,
    PartiallyPaid,
    Paid,
    Overdue,
    Cancelled
}

/// <summary>A billed line on an invoice (quantity times unit price).</summary>
public class InvoiceItem : Entity
{
    /// <summary>The invoicing invoice (finance schema FK).</summary>
    public Guid InvoiceId { get; set; }

    /// <summary>Billed product (logical reference to the products schema, DMR 3-x).</summary>
    public Guid ProductId { get; set; }

    public string? Description { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    /// <summary>Tax rate applied to the line, as a fraction (0.25 = 25%).</summary>
    public decimal? TaxRate { get; set; }
}

/// <summary>
/// A received or issued payment (DMR Vol 1 subject area 7-x Invoicing).
/// Payments are applied to invoices via <see cref="PaymentApplication"/>.
/// </summary>
public class Payment : Entity
{
    /// <summary>Stable business identifier of the payment.</summary>
    public string PaymentNumber { get; set; } = string.Empty;

    public DateTime PaymentDate { get; set; }

    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; } = PaymentMethod.BankTransfer;

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    /// <summary>ISO 4217 currency code.</summary>
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>Paying/receiving party (logical reference to the party schema).</summary>
    public Guid PartyId { get; set; }

    /// <summary>External reference, e.g. bank transaction id.</summary>
    public string? Reference { get; set; }
}

/// <summary>How a payment was tendered.</summary>
public enum PaymentMethod
{
    Cash,
    BankTransfer,
    CreditCard,
    Check,
    Other
}

/// <summary>Lifecycle states of a payment.</summary>
public enum PaymentStatus
{
    Pending,
    Completed,
    Failed,
    Reversed
}

/// <summary>
/// The application of (part of) a payment to one invoice (DMR 7-x
/// Invoicing): payments can be split across invoices and invoices can be
/// settled by several payments.
/// </summary>
public class PaymentApplication : Entity
{
    /// <summary>The applied payment (finance schema FK).</summary>
    public Guid PaymentId { get; set; }

    /// <summary>The settled invoice (finance schema FK).</summary>
    public Guid InvoiceId { get; set; }

    /// <summary>Amount of the payment applied to this invoice.</summary>
    public decimal AmountApplied { get; set; }
}

/// <summary>
/// The billing relationship with a party (DMR 7-x Invoicing): invoices are
/// issued against the account, which carries the balance.
/// </summary>
public class BillingAccount : Entity
{
    /// <summary>Stable business identifier of the billing account.</summary>
    public string AccountNumber { get; set; } = string.Empty;

    /// <summary>Accounted party (logical reference to the party schema).</summary>
    public Guid PartyId { get; set; }

    public string? Description { get; set; }
}

/// <summary>
/// General ledger account (DMR Vol 1 subject area 8-x Accounting): the
/// chart of accounts; the optional parent reference builds the account tree.
/// </summary>
public class GlAccount : Entity
{
    /// <summary>Chart-of-accounts code, e.g. "1000".</summary>
    public string AccountCode { get; set; } = string.Empty;

    public string AccountName { get; set; } = string.Empty;

    public GlAccountType AccountType { get; set; } = GlAccountType.Asset;

    /// <summary>Parent account for the chart tree (null = root).</summary>
    public Guid? ParentAccountId { get; set; }

    /// <summary>Whether journal lines may be posted directly to this account.</summary>
    public bool IsPostable { get; set; }
}

/// <summary>The five basic account categories of the chart of accounts.</summary>
public enum GlAccountType
{
    Asset,
    Liability,
    Equity,
    Revenue,
    Expense
}

/// <summary>
/// Accounting transaction header (DMR 8-x Accounting): a posted business
/// event in the general ledger.
/// </summary>
public class AccountingTransaction : Entity
{
    /// <summary>Stable business identifier of the transaction.</summary>
    public string TransactionNumber { get; set; } = string.Empty;

    public DateTime TransactionDate { get; set; }

    public string? Description { get; set; }

    /// <summary>When the transaction was posted to the ledger; null = unposted.</summary>
    public DateTime? PostedAt { get; set; }
}

/// <summary>
/// A planned amount for a ledger account over a period (DMR 8-x Accounting).
/// </summary>
public class Budget : Entity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>The budgeted ledger account (finance schema FK).</summary>
    public Guid GlAccountId { get; set; }

    /// <summary>First day of the budgeted period.</summary>
    public DateTime PeriodStart { get; set; }

    /// <summary>Last day of the budgeted period; null = open-ended.</summary>
    public DateTime? PeriodEnd { get; set; }

    public decimal Amount { get; set; }

    public BudgetStatus Status { get; set; } = BudgetStatus.Draft;
}

/// <summary>Lifecycle states of a budget.</summary>
public enum BudgetStatus
{
    Draft,
    Active,
    Closed
}

/// <summary>
/// A booked depreciation of an asset over a period (DMR 8-x Accounting):
/// posts an expense amount to the given ledger account.
/// </summary>
public class Depreciation : Entity
{
    public string? Description { get; set; }

    /// <summary>The ledger account the depreciation is posted to (finance schema FK).</summary>
    public Guid GlAccountId { get; set; }

    public decimal Amount { get; set; }

    public DateTime DepreciationDate { get; set; }

    /// <summary>Useful life of the depreciated asset, in years.</summary>
    public int? UsefulLifeYears { get; set; }
}
