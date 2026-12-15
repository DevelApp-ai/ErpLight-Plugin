using ERP.Plugin.ProfessionalServices.Data;
using ERP.Plugin.ProfessionalServices.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace ERP.Plugin.ProfessionalServices;

/// <summary>
/// Minimal-API surface of the Professional Services plugin (TDS v3.0
/// section 7, milestone M19): read-only expense, billing-rate and
/// engagement-invoice endpoints over the plugin's persistence schema,
/// contributed through <see cref="IEndpointContributor"/> and mapped by
/// the host into the /api/professionalservices route group, which
/// already requires the per-plugin authorization policy; patterns are
/// relative to that group. Handlers project to plain DTOs, so raw EF
/// entities never cross the API boundary.
/// </summary>
public static class ProfessionalServicesApi
{
    /// <summary>
    /// Maps the plugin's read-only professional-services endpoints onto
    /// the host's /api/professionalservices group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/expenses",
            async Task<IResult> (ProfessionalServicesDbContext database) =>
            {
                var expenses = await database.Expenses
                    .OrderByDescending(expense => expense.ExpenseDate)
                    .ThenBy(expense => expense.ExpenseNumber)
                    .ToListAsync();
                return Results.Ok(expenses
                    .Select(expense => new ExpenseDto(
                        expense.Id,
                        expense.ExpenseNumber,
                        expense.WorkEffortId,
                        expense.PartyId,
                        expense.ExpenseDate,
                        expense.Category,
                        expense.Amount,
                        expense.Currency,
                        expense.Status.ToString())));
            });

        endpoints.MapGet(
            "/expenses/{expenseId}",
            async Task<IResult> (ProfessionalServicesDbContext database, Guid expenseId) =>
            {
                var expense = await database.Expenses
                    .FirstOrDefaultAsync(candidate => candidate.Id == expenseId);
                return expense is null
                    ? Results.NotFound()
                    : Results.Ok(new ExpenseDto(
                        expense.Id,
                        expense.ExpenseNumber,
                        expense.WorkEffortId,
                        expense.PartyId,
                        expense.ExpenseDate,
                        expense.Category,
                        expense.Amount,
                        expense.Currency,
                        expense.Status.ToString()));
            });

        endpoints.MapGet(
            "/billing-rates",
            async Task<IResult> (ProfessionalServicesDbContext database) =>
            {
                var rates = await database.BillingRates
                    .OrderBy(rate => rate.PartyId)
                    .ThenBy(rate => rate.ValidFrom)
                    .ToListAsync();
                return Results.Ok(rates
                    .Select(rate => new BillingRateDto(
                        rate.Id,
                        rate.PartyId,
                        rate.WorkEffortId,
                        rate.HourlyRate,
                        rate.Currency,
                        rate.ValidFrom,
                        rate.ValidTo)));
            });

        endpoints.MapGet(
            "/invoices",
            async Task<IResult> (ProfessionalServicesDbContext database) =>
            {
                var invoices = await database.EngagementInvoices
                    .OrderByDescending(invoice => invoice.IssuedOn)
                    .ThenBy(invoice => invoice.InvoiceNumber)
                    .ToListAsync();
                return Results.Ok(invoices
                    .Select(invoice => new EngagementInvoiceDto(
                        invoice.Id,
                        invoice.InvoiceNumber,
                        invoice.CustomerPartyId,
                        invoice.ProjectWorkEffortId,
                        invoice.IssuedOn,
                        invoice.DueOn,
                        invoice.Status.ToString())));
            });

        endpoints.MapGet(
            "/invoices/{engagementInvoiceId}",
            async Task<IResult> (ProfessionalServicesDbContext database, Guid engagementInvoiceId) =>
            {
                var invoice = await database.EngagementInvoices
                    .FirstOrDefaultAsync(candidate => candidate.Id == engagementInvoiceId);
                return invoice is null
                    ? Results.NotFound()
                    : Results.Ok(new EngagementInvoiceDto(
                        invoice.Id,
                        invoice.InvoiceNumber,
                        invoice.CustomerPartyId,
                        invoice.ProjectWorkEffortId,
                        invoice.IssuedOn,
                        invoice.DueOn,
                        invoice.Status.ToString()));
            });

        endpoints.MapGet(
            "/invoices/{engagementInvoiceId}/lines",
            async Task<IResult> (ProfessionalServicesDbContext database, Guid engagementInvoiceId) =>
            {
                var lines = await database.InvoiceLines
                    .Where(line => line.EngagementInvoiceId == engagementInvoiceId)
                    .OrderBy(line => line.Id)
                    .ToListAsync();
                return Results.Ok(lines
                    .Select(line => new InvoiceLineDto(
                        line.Id,
                        line.EngagementInvoiceId,
                        line.LineType.ToString(),
                        line.TimeEntryRef,
                        line.ExpenseRef,
                        line.WorkEffortId,
                        line.Quantity,
                        line.UnitPrice,
                        line.Amount)));
            });
    }

    /// <summary>Expense row served by GET /api/professionalservices/expenses.</summary>
    public sealed record ExpenseDto(
        Guid Id,
        string ExpenseNumber,
        Guid WorkEffortId,
        Guid PartyId,
        DateTime ExpenseDate,
        string Category,
        decimal Amount,
        string Currency,
        string Status);

    /// <summary>Billing-rate row served by GET /api/professionalservices/billing-rates.</summary>
    public sealed record BillingRateDto(
        Guid Id,
        Guid PartyId,
        Guid? WorkEffortId,
        decimal HourlyRate,
        string Currency,
        DateTime ValidFrom,
        DateTime? ValidTo);

    /// <summary>Engagement-invoice row served by GET /api/professionalservices/invoices.</summary>
    public sealed record EngagementInvoiceDto(
        Guid Id,
        string InvoiceNumber,
        Guid CustomerPartyId,
        Guid ProjectWorkEffortId,
        DateTime IssuedOn,
        DateTime? DueOn,
        string Status);

    /// <summary>Invoice-line row served by GET /api/professionalservices/invoices/{id}/lines.</summary>
    public sealed record InvoiceLineDto(
        Guid Id,
        Guid EngagementInvoiceId,
        string LineType,
        Guid? TimeEntryRef,
        Guid? ExpenseRef,
        Guid? WorkEffortId,
        decimal Quantity,
        decimal UnitPrice,
        decimal Amount);
}
