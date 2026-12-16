using ERP.Plugin.FinancialServices.Entities;

namespace ERP.Plugin.FinancialServices;

/// <summary>
/// The payment-flow domain service of the Financial Services module
/// (TDS v3.0 sections 7.2 and 10, milestone M20): the ISO 20022
/// payment flow as pure domain logic, the payment flow demo of the
/// M20 exit criteria. The service validates one payment instruction
/// against its credit transfers, walks the Initiated, Validated,
/// Rejected and Settled lifecycle and records payment returns on
/// settled transfers. It never touches persistence: the read-only
/// API surface stays read-only by design (module template v1, M19),
/// and the later write services will drive the same rules when the
/// industry modules gain write endpoints. Rule refusals throw
/// <see cref="InvalidOperationException"/> naming the violated rule.
/// </summary>
public sealed class PaymentFlowService
{
    /// <summary>
    /// Validates the instruction against its credit transfers and
    /// moves it from Initiated to Validated.
    /// </summary>
    /// <exception cref="InvalidOperationException">The instruction is not initiated, or a payment rule is violated.</exception>
    public void Validate(PaymentInstruction instruction, IReadOnlyCollection<CreditTransfer> transfers)
    {
        ArgumentNullException.ThrowIfNull(instruction);
        ArgumentNullException.ThrowIfNull(transfers);

        GuardStatus(instruction, PaymentInstructionStatus.Initiated, "Only an initiated instruction can be validated.");
        AssertTransfers(instruction, transfers);

        instruction.Status = PaymentInstructionStatus.Validated;
    }

    /// <summary>
    /// Rejects the instruction with a reason and moves it from
    /// Initiated to Rejected.
    /// </summary>
    /// <exception cref="ArgumentException">The rejection reason is blank.</exception>
    /// <exception cref="InvalidOperationException">The instruction is not initiated.</exception>
    public void Reject(PaymentInstruction instruction, string reason)
    {
        ArgumentNullException.ThrowIfNull(instruction);

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("The rejection reason is required.", nameof(reason));
        }

        GuardStatus(instruction, PaymentInstructionStatus.Initiated, "Only an initiated instruction can be rejected.");

        instruction.Status = PaymentInstructionStatus.Rejected;
    }

    /// <summary>
    /// Settles the instruction and moves it from Validated to
    /// Settled; the transfers are re-checked so settlement never
    /// rides on a stale validation.
    /// </summary>
    /// <exception cref="InvalidOperationException">The instruction is not validated, or a payment rule is violated.</exception>
    public void Settle(PaymentInstruction instruction, IReadOnlyCollection<CreditTransfer> transfers)
    {
        ArgumentNullException.ThrowIfNull(instruction);
        ArgumentNullException.ThrowIfNull(transfers);

        GuardStatus(instruction, PaymentInstructionStatus.Validated, "Only a validated instruction can be settled.");
        AssertTransfers(instruction, transfers);

        instruction.Status = PaymentInstructionStatus.Settled;
    }

    /// <summary>
    /// Records the payment return of one settled credit transfer. The
    /// return is created in memory; the later write services persist
    /// it, the same way the flow state itself lands with them.
    /// </summary>
    /// <exception cref="ArgumentException">The reason code is blank.</exception>
    /// <exception cref="InvalidOperationException">The instruction is not settled, the transfer is foreign, or the amount is out of range.</exception>
    public PaymentReturn RecordReturn(
        PaymentInstruction instruction,
        CreditTransfer transfer,
        string reasonCode,
        decimal returnedAmount,
        DateTime returnedOn)
    {
        ArgumentNullException.ThrowIfNull(instruction);
        ArgumentNullException.ThrowIfNull(transfer);

        if (string.IsNullOrWhiteSpace(reasonCode))
        {
            throw new ArgumentException("The return reason code is required.", nameof(reasonCode));
        }

        GuardStatus(instruction, PaymentInstructionStatus.Settled, "Only a settled instruction can have transfers returned.");

        if (transfer.PaymentInstructionId != instruction.Id)
        {
            throw new InvalidOperationException("The transfer does not belong to the instruction.");
        }

        if (returnedAmount <= 0)
        {
            throw new InvalidOperationException("The returned amount must be positive.");
        }

        if (returnedAmount > transfer.InstructedAmount)
        {
            throw new InvalidOperationException("The returned amount cannot exceed the instructed amount.");
        }

        return new PaymentReturn
        {
            Id = Guid.NewGuid(),
            CreditTransferId = transfer.Id,
            ReasonCode = reasonCode.Trim(),
            ReturnedAmount = returnedAmount,
            ReturnedOn = returnedOn,
        };
    }

    /// <summary>Guards one lifecycle step: the instruction must sit at the expected status.</summary>
    private static void GuardStatus(PaymentInstruction instruction, PaymentInstructionStatus expected, string message)
    {
        if (instruction.Status != expected)
        {
            throw new InvalidOperationException(message + " The instruction is " + instruction.Status + ".");
        }
    }

    /// <summary>
    /// Checks the instruction against its transfers: every transfer
    /// belongs to the instruction, carries an end-to-end id, a
    /// creditor, a positive instructed amount and a valid ISO 4217
    /// currency, and the end-to-end ids are unique within the
    /// instruction.
    /// </summary>
    private static void AssertTransfers(PaymentInstruction instruction, IReadOnlyCollection<CreditTransfer> transfers)
    {
        var errors = new List<string>();

        if (transfers.Count == 0)
        {
            errors.Add("The instruction must carry at least one credit transfer.");
        }

        if (instruction.DebtorPartyId == Guid.Empty)
        {
            errors.Add("The instruction has no debtor party.");
        }

        var endToEndIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var transfer in transfers)
        {
            var label = string.IsNullOrWhiteSpace(transfer.EndToEndId) ? "(blank)" : transfer.EndToEndId;

            if (transfer.PaymentInstructionId != instruction.Id)
            {
                errors.Add("The transfer with end-to-end id '" + label + "' does not belong to the instruction.");
            }

            if (string.IsNullOrWhiteSpace(transfer.EndToEndId))
            {
                errors.Add("Every credit transfer must carry an end-to-end id.");
            }
            else if (!endToEndIds.Add(transfer.EndToEndId))
            {
                errors.Add("The end-to-end id '" + transfer.EndToEndId + "' is duplicated.");
            }

            if (transfer.CreditorPartyId == Guid.Empty)
            {
                errors.Add("The transfer with end-to-end id '" + label + "' has no creditor party.");
            }

            if (transfer.InstructedAmount <= 0)
            {
                errors.Add("The transfer with end-to-end id '" + label + "' has a non-positive instructed amount.");
            }

            if (!IsCurrency(transfer.Currency))
            {
                errors.Add("The transfer with end-to-end id '" + label + "' has an invalid ISO 4217 currency.");
            }
        }

        if (errors.Count > 0)
        {
            throw new InvalidOperationException("The payment instruction is not valid: " + string.Join(" ", errors));
        }
    }

    /// <summary>An ISO 4217 currency code is three letters, e.g. "EUR" or "DKK".</summary>
    private static bool IsCurrency(string currency)
        => currency is { Length: 3 } && currency.All(char.IsLetter);
}
