using System.Text.Json;
using DevelApp.Utility.Model;
using ERP.Plugin.Finance.Events;
using ERP.Plugin.Finance.Services;
using ERP.SharedKernel.Events;
using ERP.SharedKernel.Jobs;

namespace ERP.Plugin.Finance.Jobs;

/// <summary>
/// Payment-dunning job executor (TDS v2.0 §4.7, milestone M12; org
/// decision #89): scans the invoices for overdue payments and publishes a
/// <see cref="PaymentDunningEvent"/> integration event per overdue
/// invoice. Executed by the host's JobDispatcher through the
/// PJR-aligned <see cref="IJobExecutor"/> contract; optional job data
/// is JSON and currently unused (future: dunning levels/escalation).
/// The contract is synchronous (PJR shape); the async service calls are
/// awaited with GetAwaiter().GetResult().
/// </summary>
public class DunningJobExecutor : IJobExecutor
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IInvoiceService _invoiceService;
    private readonly IIntegrationEventBus _integrationEventBus;

    /// <summary>
    /// Initializes a new instance of the <see cref="DunningJobExecutor"/>
    /// class.
    /// </summary>
    /// <param name="invoiceService">The invoice service.</param>
    /// <param name="integrationEventBus">The integration event bus.</param>
    public DunningJobExecutor(IInvoiceService invoiceService, IIntegrationEventBus integrationEventBus)
    {
        _invoiceService = invoiceService ?? throw new ArgumentNullException(nameof(invoiceService));
        _integrationEventBus = integrationEventBus ?? throw new ArgumentNullException(nameof(integrationEventBus));
    }

    /// <summary>
    /// Gets the executor identity used by schedules and job rows.
    /// </summary>
    public IdentifierString Name => "FinanceDunning";

    /// <summary>
    /// Gets the owning plugin module.
    /// </summary>
    public NamespaceString Module => "Finance";

    /// <summary>
    /// Gets the executor description.
    /// </summary>
    public string Description => "Scans invoices for overdue payments and publishes dunning events (TDS v2.0 4.7, M12)";

    /// <summary>
    /// Gets the executor version.
    /// </summary>
    public SemanticVersionNumber Version => "1.0.0";

    /// <inheritdoc />
    public (bool success, string returnedJobData, string error) ExecuteJob(IJobExecutionContext jobExecutionContext, string jobData)
    {
        try
        {
            var invoices = _invoiceService.GetInvoicesAsync().GetAwaiter().GetResult().ToList();
            var now = DateTime.UtcNow;
            var overdue = invoices
                .Where(invoice => invoice.Status == InvoiceStatus.Pending && invoice.DueDate < now)
                .ToList();

            foreach (var invoice in overdue)
            {
                _integrationEventBus.PublishAsync(new PaymentDunningEvent
                {
                    InvoiceId = invoice.Id,
                    InvoiceNumber = invoice.InvoiceNumber,
                    CustomerId = invoice.CustomerId,
                    Amount = invoice.Amount,
                    DueDate = invoice.DueDate,
                    DaysOverdue = (int)(now - invoice.DueDate).TotalDays,
                    CorrelationId = jobExecutionContext.CorrelationId,
                    SourceModule = "Finance"
                }).GetAwaiter().GetResult();
            }

            jobExecutionContext.Log.Add($"Dunning checked {invoices.Count} invoice(s), {overdue.Count} overdue");

            var summary = JsonSerializer.Serialize(new DunningSummary
            {
                CheckedInvoices = invoices.Count,
                OverdueCount = overdue.Count
            }, JsonOptions);
            return (true, summary, string.Empty);
        }
        catch (Exception ex)
        {
            return (false, string.Empty, ex.Message);
        }
    }

    private sealed class DunningSummary
    {
        public int CheckedInvoices { get; init; }

        public int OverdueCount { get; init; }
    }
}
