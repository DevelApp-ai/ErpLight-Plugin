using ERP.SharedKernel.Entities;

namespace ERP.Plugin.FinancialServices.Entities;

/// <summary>
/// One customer payment instruction (TDS v3.0 section 7.2, milestone
/// M20): the debtor's ordered payment, named after the ISO 20022
/// business concept as design guidance (public shapes only, no
/// licensed material copied; licensing deferred, Lars 2026-12-08).
/// The debtor is a logical Guid reference to the Party schema, never
/// an FK across schemas. The lifecycle runs through the
/// <see cref="PaymentFlowService"/>: initiated, validated, rejected
/// or settled.
/// </summary>
public class PaymentInstruction : Entity
{
    /// <summary>Stable business identifier of the instruction.</summary>
    public string InstructionNumber { get; set; } = string.Empty;

    /// <summary>The paying party (logical reference to the Party schema).</summary>
    public Guid DebtorPartyId { get; set; }

    /// <summary>The day the debtor asked the payment to be executed.</summary>
    public DateTime RequestedExecutionDate { get; set; }

    /// <summary>The payment flow state: initiated, validated, rejected or settled.</summary>
    public PaymentInstructionStatus Status { get; set; } = PaymentInstructionStatus.Initiated;
}

/// <summary>Lifecycle states of a payment instruction.</summary>
public enum PaymentInstructionStatus
{
    Initiated,
    Validated,
    Rejected,
    Settled
}

/// <summary>
/// One credit transfer of a payment instruction (TDS v3.0 section
/// 7.2, milestone M20): the debtor-to-creditor leg, named after the
/// ISO 20022 business concept as design guidance. The end-to-end id
/// follows the instruction through the whole flow; the creditor is a
/// logical Guid reference to the Party schema. The instructed amount
/// and ISO 4217 currency carry the transfer value.
/// </summary>
public class CreditTransfer : Entity
{
    /// <summary>The instruction the transfer belongs to (financialservices schema FK).</summary>
    public Guid PaymentInstructionId { get; set; }

    /// <summary>The end-to-end id that follows the transfer through the payment flow.</summary>
    public string EndToEndId { get; set; } = string.Empty;

    /// <summary>The beneficiary party (logical reference to the Party schema).</summary>
    public Guid CreditorPartyId { get; set; }

    /// <summary>The instructed amount to move to the creditor.</summary>
    public decimal InstructedAmount { get; set; }

    /// <summary>The ISO 4217 currency code of the instructed amount, e.g. "EUR" or "DKK".</summary>
    public string Currency { get; set; } = "EUR";

    /// <summary>The remittance information travels with the transfer, e.g. an invoice reference.</summary>
    public string? RemittanceInformation { get; set; }
}

/// <summary>
/// One payment return (TDS v3.0 section 7.2, milestone M20): the
/// send-back of a settled credit transfer, named after the ISO 20022
/// business concept as design guidance. The reason code is a free
/// business code (e.g. "insufficient-funds" or "closed-account"), not
/// a licensed code list.
/// </summary>
public class PaymentReturn : Entity
{
    /// <summary>The returned credit transfer (financialservices schema FK).</summary>
    public Guid CreditTransferId { get; set; }

    /// <summary>The business reason the transfer came back, e.g. "insufficient-funds".</summary>
    public string ReasonCode { get; set; } = string.Empty;

    /// <summary>The amount returned to the debtor.</summary>
    public decimal ReturnedAmount { get; set; }

    /// <summary>The day the return was executed.</summary>
    public DateTime ReturnedOn { get; set; }
}
