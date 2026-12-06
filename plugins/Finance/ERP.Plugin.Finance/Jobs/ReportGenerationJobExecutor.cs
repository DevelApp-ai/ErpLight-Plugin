using System.Text.Json;
using DevelApp.Utility.Model;
using ERP.Plugin.Finance.Events;
using ERP.Plugin.Finance.Services;
using ERP.SharedKernel.Events;
using ERP.SharedKernel.Jobs;

namespace ERP.Plugin.Finance.Jobs;

/// <summary>
/// Report-generation job executor (TDS v2.0 §4.7, milestone M12; org
/// decision #89): aggregates the invoices into the finance outstanding
/// report, returns it as the job's returned data and publishes a
/// <see cref="ReportGeneratedEvent"/> integration event so external
/// reporting/BI systems receive the summary through the outbox and the
/// Postmaster transport.
/// </summary>
public class ReportGenerationJobExecutor : IJobExecutor
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IInvoiceService _invoiceService;
    private readonly IIntegrationEventBus _integrationEventBus;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReportGenerationJobExecutor"/>
    /// class.
    /// </summary>
    /// <param name="invoiceService">The invoice service.</param>
    /// <param name="integrationEventBus">The integration event bus.</param>
    public ReportGenerationJobExecutor(IInvoiceService invoiceService, IIntegrationEventBus integrationEventBus)
    {
        _invoiceService = invoiceService ?? throw new ArgumentNullException(nameof(invoiceService));
        _integrationEventBus = integrationEventBus ?? throw new ArgumentNullException(nameof(integrationEventBus));
    }

    /// <summary>
    /// Gets the executor identity used by schedules and job rows.
    /// </summary>
    public IdentifierString Name => "FinanceReportGeneration";

    /// <summary>
    /// Gets the owning plugin module.
    /// </summary>
    public NamespaceString Module => "Finance";

    /// <summary>
    /// Gets the executor description.
    /// </summary>
    public string Description => "Generates the finance outstanding report and publishes the summary (TDS v2.0 4.7, M12)";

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
            var outstanding = invoices
                .Where(invoice => invoice.Status == InvoiceStatus.Pending)
                .ToList();
            var totalOutstanding = outstanding.Sum(invoice => invoice.Amount);

            _integrationEventBus.PublishAsync(new ReportGeneratedEvent
            {
                ReportType = "finance-outstanding",
                GeneratedAtUtc = now,
                InvoiceCount = outstanding.Count,
                TotalOutstanding = totalOutstanding,
                CorrelationId = jobExecutionContext.CorrelationId,
                SourceModule = "Finance"
            }).GetAwaiter().GetResult();

            jobExecutionContext.Log.Add(
                $"Report finance-outstanding: {outstanding.Count} invoice(s), {totalOutstanding} outstanding");

            var report = JsonSerializer.Serialize(new OutstandingReport
            {
                ReportType = "finance-outstanding",
                GeneratedAtUtc = now,
                InvoiceCount = outstanding.Count,
                TotalOutstanding = totalOutstanding
            }, JsonOptions);
            return (true, report, string.Empty);
        }
        catch (Exception ex)
        {
            return (false, string.Empty, ex.Message);
        }
    }

    private sealed class OutstandingReport
    {
        public string ReportType { get; init; } = string.Empty;

        public DateTime GeneratedAtUtc { get; init; }

        public int InvoiceCount { get; init; }

        public decimal TotalOutstanding { get; init; }
    }
}
