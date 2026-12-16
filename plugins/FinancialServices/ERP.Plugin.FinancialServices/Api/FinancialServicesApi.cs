using ERP.Plugin.FinancialServices.Data;
using ERP.Plugin.FinancialServices.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.FinancialServices;

/// <summary>
/// Minimal-API surface of the Financial Services plugin (TDS v3.0
/// section 7, milestone M20): read-only payment instruction, credit
/// transfer and payment return endpoints over the plugin's
/// persistence schema, contributed through
/// <see cref="IEndpointContributor"/> and mapped by the host into
/// the /api/financialservices route group, which already requires the
/// per-plugin authorization policy; patterns are relative to that
/// group. Handlers project to plain DTOs, so raw EF entities never
/// cross the API boundary.
/// </summary>
public static class FinancialServicesApi
{
    /// <summary>
    /// Maps the plugin's read-only financial-services endpoints onto
    /// the host's /api/financialservices group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/instructions",
            async Task<IResult> (FinancialServicesDbContext database) =>
            {
                var instructions = await database.PaymentInstructions
                    .OrderByDescending(instruction => instruction.RequestedExecutionDate)
                    .ThenBy(instruction => instruction.InstructionNumber)
                    .ToListAsync();
                return Results.Ok(instructions
                    .Select(instruction => new PaymentInstructionDto(
                        instruction.Id,
                        instruction.InstructionNumber,
                        instruction.DebtorPartyId,
                        instruction.RequestedExecutionDate,
                        instruction.Status.ToString())));
            });

        endpoints.MapGet(
            "/instructions/{instructionId}",
            async Task<IResult> (FinancialServicesDbContext database, Guid instructionId) =>
            {
                var instruction = await database.PaymentInstructions
                    .FirstOrDefaultAsync(candidate => candidate.Id == instructionId);
                return instruction is null
                    ? Results.NotFound()
                    : Results.Ok(new PaymentInstructionDto(
                        instruction.Id,
                        instruction.InstructionNumber,
                        instruction.DebtorPartyId,
                        instruction.RequestedExecutionDate,
                        instruction.Status.ToString()));
            });

        endpoints.MapGet(
            "/instructions/{instructionId}/transfers",
            async Task<IResult> (FinancialServicesDbContext database, Guid instructionId) =>
            {
                var transfers = await database.CreditTransfers
                    .Where(transfer => transfer.PaymentInstructionId == instructionId)
                    .OrderBy(transfer => transfer.EndToEndId)
                    .ToListAsync();
                return Results.Ok(transfers
                    .Select(transfer => new CreditTransferDto(
                        transfer.Id,
                        transfer.PaymentInstructionId,
                        transfer.EndToEndId,
                        transfer.CreditorPartyId,
                        transfer.InstructedAmount,
                        transfer.Currency,
                        transfer.RemittanceInformation)));
            });

        endpoints.MapGet(
            "/instructions/{instructionId}/returns",
            async Task<IResult> (FinancialServicesDbContext database, Guid instructionId) =>
            {
                var transferIds = await database.CreditTransfers
                    .Where(transfer => transfer.PaymentInstructionId == instructionId)
                    .Select(transfer => transfer.Id)
                    .ToListAsync();
                var returns = await database.PaymentReturns
                    .Where(paymentReturn => transferIds.Contains(paymentReturn.CreditTransferId))
                    .OrderByDescending(paymentReturn => paymentReturn.ReturnedOn)
                    .ThenBy(paymentReturn => paymentReturn.Id)
                    .ToListAsync();
                return Results.Ok(returns
                    .Select(paymentReturn => new PaymentReturnDto(
                        paymentReturn.Id,
                        paymentReturn.CreditTransferId,
                        paymentReturn.ReasonCode,
                        paymentReturn.ReturnedAmount,
                        paymentReturn.ReturnedOn)));
            });
    }

    /// <summary>Payment-instruction row served by GET /api/financialservices/instructions.</summary>
    public sealed record PaymentInstructionDto(
        Guid Id,
        string InstructionNumber,
        Guid DebtorPartyId,
        DateTime RequestedExecutionDate,
        string Status);

    /// <summary>Credit-transfer row served by GET /api/financialservices/instructions/{id}/transfers.</summary>
    public sealed record CreditTransferDto(
        Guid Id,
        Guid PaymentInstructionId,
        string EndToEndId,
        Guid CreditorPartyId,
        decimal InstructedAmount,
        string Currency,
        string? RemittanceInformation);

    /// <summary>Payment-return row served by GET /api/financialservices/instructions/{id}/returns.</summary>
    public sealed record PaymentReturnDto(
        Guid Id,
        Guid CreditTransferId,
        string ReasonCode,
        decimal ReturnedAmount,
        DateTime ReturnedOn);
}
