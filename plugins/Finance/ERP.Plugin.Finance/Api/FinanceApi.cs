using ERP.Plugin.Finance.Services;
using ERP.SharedKernel.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ERP.Plugin.Finance;

/// <summary>
/// Minimal-API surface of the Finance plugin (TDS v2.0 §4.1/R3, milestone
/// M9): read-only invoice endpoints over <see cref="IInvoiceService"/>,
/// contributed through <see cref="IEndpointContributor"/> and mapped by
/// the host into the /api/finance route group, which already requires the
/// per-plugin authorization policy; patterns are relative to that group.
/// </summary>
public static class FinanceApi
{
    /// <summary>
    /// Maps the plugin's read-only invoice endpoints onto the host's
    /// /api/finance group.
    /// </summary>
    /// <param name="endpoints">The group route builder provided by the host.</param>
    public static void Map(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
            "/invoices",
            async Task<IResult> (IInvoiceService invoices) =>
            {
                var all = await invoices.GetInvoicesAsync();
                return Results.Ok(all);
            });

        endpoints.MapGet(
            "/invoices/{invoiceId}",
            async Task<IResult> (IInvoiceService invoices, Guid invoiceId) =>
            {
                var invoice = await invoices.GetInvoiceAsync(invoiceId);
                return invoice is null ? Results.NotFound() : Results.Ok(invoice);
            });
    }
}
