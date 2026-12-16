using ERP.Plugin.FinancialServices.Entities;
using Xunit;

namespace ERP.Plugin.FinancialServices.Tests;

/// <summary>
/// Payment flow tests (TDS v3.0 sections 7.2 and 10, milestone M20):
/// the ISO 20022 payment flow demo of the M20 exit criteria. The
/// suite walks one instruction through the full lifecycle
/// (initiated, validated, settled, returned) and pins every refusal
/// rule of <see cref="PaymentFlowService"/>, so the payment flow is
/// demonstrated end to end in code.
/// </summary>
public class PaymentFlowTests
{
    [Fact]
    public void PaymentFlow_Demo_WalksOneInstructionFromInitiatedToSettled()
    {
        // Arrange: one instruction with two credit transfers, the ISO
        // 20022 shapes (debtor, creditor, end-to-end id, instructed
        // amount, currency).
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        var first = NewTransfer(instruction.Id, "E2E-2026-0001", 1200m);
        var second = NewTransfer(instruction.Id, "E2E-2026-0002", 350m);
        Assert.Equal(PaymentInstructionStatus.Initiated, instruction.Status);

        // Act: validate, then settle.
        flow.Validate(instruction, new[] { first, second });
        var validated = instruction.Status;
        flow.Settle(instruction, new[] { first, second });

        // Assert: the walk reached Settled through Validated.
        Assert.Equal(PaymentInstructionStatus.Validated, validated);
        Assert.Equal(PaymentInstructionStatus.Settled, instruction.Status);
    }

    [Fact]
    public void Validate_MovesInitiatedInstructionToValidated()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        var transfer = NewTransfer(instruction.Id, "E2E-2026-0003", 99.50m);

        // Act
        flow.Validate(instruction, new[] { transfer });

        // Assert
        Assert.Equal(PaymentInstructionStatus.Validated, instruction.Status);
    }

    [Fact]
    public void Validate_RefusesInstructionWithoutTransfers()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => flow.Validate(instruction, Array.Empty<CreditTransfer>()));
        Assert.Contains("at least one credit transfer", error.Message);
        Assert.Equal(PaymentInstructionStatus.Initiated, instruction.Status);
    }

    [Fact]
    public void Validate_RefusesInstructionWithoutDebtor()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        instruction.DebtorPartyId = Guid.Empty;

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => flow.Validate(instruction, new[] { NewTransfer(instruction.Id, "E2E-2026-0004", 10m) }));
        Assert.Contains("no debtor party", error.Message);
    }

    [Fact]
    public void Validate_RefusesBlankEndToEndId()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => flow.Validate(instruction, new[] { NewTransfer(instruction.Id, "", 10m) }));
        Assert.Contains("end-to-end id", error.Message);
    }

    [Fact]
    public void Validate_RefusesDuplicateEndToEndIds()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => flow.Validate(instruction, new[]
            {
                NewTransfer(instruction.Id, "E2E-2026-0005", 10m),
                NewTransfer(instruction.Id, "E2E-2026-0005", 20m)
            }));
        Assert.Contains("duplicated", error.Message);
    }

    [Fact]
    public void Validate_RefusesForeignTransfer()
    {
        // Arrange: the transfer belongs to another instruction.
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => flow.Validate(instruction, new[] { NewTransfer(Guid.NewGuid(), "E2E-2026-0006", 10m) }));
        Assert.Contains("does not belong to the instruction", error.Message);
    }

    [Fact]
    public void Validate_RefusesNonPositiveAmount()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => flow.Validate(instruction, new[] { NewTransfer(instruction.Id, "E2E-2026-0007", 0m) }));
        Assert.Contains("non-positive instructed amount", error.Message);
    }

    [Fact]
    public void Validate_RefusesInvalidCurrency()
    {
        // Arrange: "EURO" is not a three-letter ISO 4217 code.
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        var transfer = NewTransfer(instruction.Id, "E2E-2026-0008", 10m);
        transfer.Currency = "EURO";

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => flow.Validate(instruction, new[] { transfer }));
        Assert.Contains("invalid ISO 4217 currency", error.Message);
    }

    [Fact]
    public void Reject_MovesInitiatedInstructionToRejected()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();

        // Act
        flow.Reject(instruction, "debtor account closed");

        // Assert
        Assert.Equal(PaymentInstructionStatus.Rejected, instruction.Status);
    }

    [Fact]
    public void Reject_RefusesBlankReason()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();

        // Act + Assert
        Assert.Throws<ArgumentException>(() => flow.Reject(instruction, " "));
        Assert.Equal(PaymentInstructionStatus.Initiated, instruction.Status);
    }

    [Fact]
    public void Reject_RefusesValidatedInstruction()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        flow.Validate(instruction, new[] { NewTransfer(instruction.Id, "E2E-2026-0009", 10m) });

        // Act + Assert
        Assert.Throws<InvalidOperationException>(() => flow.Reject(instruction, "too late"));
        Assert.Equal(PaymentInstructionStatus.Validated, instruction.Status);
    }

    [Fact]
    public void Settle_RefusesUnvalidatedInstruction()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => flow.Settle(instruction, new[] { NewTransfer(instruction.Id, "E2E-2026-0010", 10m) }));
        Assert.Contains("Only a validated instruction can be settled", error.Message);
        Assert.Equal(PaymentInstructionStatus.Initiated, instruction.Status);
    }

    [Fact]
    public void Validate_RefusesAlreadyValidatedInstruction()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        var transfers = new[] { NewTransfer(instruction.Id, "E2E-2026-0011", 10m) };
        flow.Validate(instruction, transfers);

        // Act + Assert
        Assert.Throws<InvalidOperationException>(() => flow.Validate(instruction, transfers));
        Assert.Equal(PaymentInstructionStatus.Validated, instruction.Status);
    }

    [Fact]
    public void RecordReturn_CreatesReturnRowOnSettledInstruction()
    {
        // Arrange: walk to settled, then return one transfer.
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        var transfer = NewTransfer(instruction.Id, "E2E-2026-0012", 500m);
        flow.Validate(instruction, new[] { transfer });
        flow.Settle(instruction, new[] { transfer });

        // Act
        var paymentReturn = flow.RecordReturn(instruction, transfer, "insufficient-funds", 250m, new DateTime(2026, 12, 18));

        // Assert
        Assert.Equal(transfer.Id, paymentReturn.CreditTransferId);
        Assert.Equal("insufficient-funds", paymentReturn.ReasonCode);
        Assert.Equal(250m, paymentReturn.ReturnedAmount);
        Assert.Equal(new DateTime(2026, 12, 18), paymentReturn.ReturnedOn);
        Assert.Equal(PaymentInstructionStatus.Settled, instruction.Status);
    }

    [Fact]
    public void RecordReturn_RefusesNonSettledInstruction()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        var transfer = NewTransfer(instruction.Id, "E2E-2026-0013", 500m);

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => flow.RecordReturn(instruction, transfer, "insufficient-funds", 250m, new DateTime(2026, 12, 18)));
        Assert.Contains("Only a settled instruction", error.Message);
    }

    [Fact]
    public void RecordReturn_RefusesForeignTransfer()
    {
        // Arrange: a settled instruction, but the transfer belongs to
        // another instruction.
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        flow.Validate(instruction, new[] { NewTransfer(instruction.Id, "E2E-2026-0014", 10m) });
        flow.Settle(instruction, new[] { NewTransfer(instruction.Id, "E2E-2026-0014", 10m) });
        var foreign = NewTransfer(Guid.NewGuid(), "E2E-2026-0015", 500m);

        // Act + Assert
        Assert.Throws<InvalidOperationException>(
            () => flow.RecordReturn(instruction, foreign, "insufficient-funds", 250m, new DateTime(2026, 12, 18)));
    }

    [Fact]
    public void RecordReturn_RefusesAmountAboveInstructed()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        var transfer = NewTransfer(instruction.Id, "E2E-2026-0016", 500m);
        flow.Validate(instruction, new[] { transfer });
        flow.Settle(instruction, new[] { transfer });

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => flow.RecordReturn(instruction, transfer, "insufficient-funds", 500.01m, new DateTime(2026, 12, 18)));
        Assert.Contains("cannot exceed the instructed amount", error.Message);
    }

    [Fact]
    public void RecordReturn_RefusesBlankReasonCode()
    {
        // Arrange
        var flow = new PaymentFlowService();
        var instruction = NewInstruction();
        var transfer = NewTransfer(instruction.Id, "E2E-2026-0017", 500m);
        flow.Validate(instruction, new[] { transfer });
        flow.Settle(instruction, new[] { transfer });

        // Act + Assert
        Assert.Throws<ArgumentException>(
            () => flow.RecordReturn(instruction, transfer, " ", 250m, new DateTime(2026, 12, 18)));
    }

    private static PaymentInstruction NewInstruction()
        => new()
        {
            Id = Guid.NewGuid(),
            InstructionNumber = "PMT-2026-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant(),
            DebtorPartyId = Guid.NewGuid(),
            RequestedExecutionDate = new DateTime(2026, 12, 17)
        };

    private static CreditTransfer NewTransfer(Guid instructionId, string endToEndId, decimal amount)
        => new()
        {
            Id = Guid.NewGuid(),
            PaymentInstructionId = instructionId,
            EndToEndId = endToEndId,
            CreditorPartyId = Guid.NewGuid(),
            InstructedAmount = amount,
            Currency = "DKK"
        };
}
