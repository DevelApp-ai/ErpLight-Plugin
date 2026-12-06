using System.Text.Json;
using ERP.Plugin.Finance.Events;
using ERP.Plugin.Finance.Jobs;
using ERP.Plugin.Finance.Services;
using ERP.SharedKernel.Events;
using ERP.SharedKernel.Jobs;
using Xunit;

namespace ERP.Plugin.Finance.Tests;

/// <summary>
/// Tests for the <see cref="ReportGenerationJobExecutor"/> (TDS v2.0
/// §4.7, milestone M12): the finance-outstanding report aggregates the
/// pending invoices, is returned as job data and published as a
/// <see cref="ReportGeneratedEvent"/> integration event.
/// </summary>
public class ReportGenerationJobExecutorTests
{
    private sealed class FakeInvoiceService : IInvoiceService
    {
        public List<InvoiceDto> Invoices { get; set; } = new();

        public Task<InvoiceDto> CreateInvoiceAsync(CreateInvoiceRequest request)
            => throw new NotSupportedException("not used by the report job");

        public Task<InvoiceDto?> GetInvoiceAsync(Guid invoiceId)
            => Task.FromResult(Invoices.FirstOrDefault(invoice => invoice.Id == invoiceId));

        public Task<IEnumerable<InvoiceDto>> GetInvoicesAsync()
            => Task.FromResult<IEnumerable<InvoiceDto>>(Invoices);

        public Task<bool> MarkInvoiceAsPaidAsync(Guid invoiceId, decimal amount, string paymentMethod)
            => Task.FromResult(true);
    }

    private sealed class FakeIntegrationEventBus : IIntegrationEventBus
    {
        public List<IntegrationEvent> Published { get; } = new();

        public bool ThrowOnPublish { get; set; }

        public Task PublishAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
        {
            if (ThrowOnPublish)
            {
                throw new InvalidOperationException("outbox down");
            }

            Published.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeJobExecutionLog : IJobExecutionLog
    {
        public List<string> Messages { get; } = new();

        public void Add(string message) => Messages.Add(message);

        IReadOnlyList<string> IJobExecutionLog.Messages => Messages;
    }

    private sealed class FakeJobExecutionContext : IJobExecutionContext
    {
        public string JobId => "43";
        public string CorrelationId => "corr-report-test";
        public string JobExecutorName => "FinanceReportGeneration";
        public string EmittedBy => "ERP.Host";
        public string TriggerId => "report.trigger";
        public string TriggerExpression => "0 0 5 ? * MON";
        public DateTimeOffset EnqueuedAtUtc => DateTimeOffset.UtcNow;
        public CancellationToken CancellationToken => CancellationToken.None;
        public IDictionary<string, string> Properties { get; } = new Dictionary<string, string>();
        public IJobExecutionLog Log { get; } = new FakeJobExecutionLog();
    }

    private static InvoiceDto NewInvoice(InvoiceStatus status, decimal amount)
        => new()
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = "INV-001",
            CustomerId = "CUST-001",
            CustomerName = "Test Customer",
            Amount = amount,
            DueDate = DateTime.UtcNow.AddDays(-30),
            Status = status
        };

    [Fact]
    public void ExecuteJob_PublishesOutstandingReportEvent()
    {
        // Arrange: two pending invoices and one paid invoice.
        var invoiceService = new FakeInvoiceService
        {
            Invoices =
            {
                NewInvoice(InvoiceStatus.Pending, 100.00m),
                NewInvoice(InvoiceStatus.Pending, 250.50m),
                NewInvoice(InvoiceStatus.Paid, 999.00m)
            }
        };
        var bus = new FakeIntegrationEventBus();
        var executor = new ReportGenerationJobExecutor(invoiceService, bus);

        // Act
        var (success, returnedJobData, error) = executor.ExecuteJob(new FakeJobExecutionContext(), "{}");

        // Assert
        Assert.True(success);
        Assert.Equal(string.Empty, error);
        var report = Assert.Single(bus.Published.OfType<ReportGeneratedEvent>());
        Assert.Equal("finance-outstanding", report.ReportType);
        Assert.Equal(2, report.InvoiceCount);
        Assert.Equal(350.50m, report.TotalOutstanding);
        Assert.Equal("corr-report-test", report.CorrelationId);
        Assert.Equal("Finance", report.SourceModule);

        using var document = JsonDocument.Parse(returnedJobData);
        Assert.Equal("finance-outstanding", document.RootElement.GetProperty("reportType").GetString());
        Assert.Equal(2, document.RootElement.GetProperty("invoiceCount").GetInt32());
        Assert.Equal(350.50m, document.RootElement.GetProperty("totalOutstanding").GetDecimal());
    }

    [Fact]
    public void ExecuteJob_NoPendingInvoices_ReportsZero()
    {
        // Arrange
        var invoiceService = new FakeInvoiceService
        {
            Invoices = { NewInvoice(InvoiceStatus.Paid, 500.00m) }
        };
        var bus = new FakeIntegrationEventBus();
        var executor = new ReportGenerationJobExecutor(invoiceService, bus);

        // Act
        var (success, returnedJobData, error) = executor.ExecuteJob(new FakeJobExecutionContext(), "{}");

        // Assert
        Assert.True(success);
        Assert.Equal(string.Empty, error);
        var report = Assert.Single(bus.Published.OfType<ReportGeneratedEvent>());
        Assert.Equal(0, report.InvoiceCount);
        Assert.Equal(0m, report.TotalOutstanding);
        using var document = JsonDocument.Parse(returnedJobData);
        Assert.Equal(0, document.RootElement.GetProperty("invoiceCount").GetInt32());
    }

    [Fact]
    public void ExecuteJob_BusThrows_ReturnsFailure()
    {
        // Arrange
        var invoiceService = new FakeInvoiceService
        {
            Invoices = { NewInvoice(InvoiceStatus.Pending, 100.00m) }
        };
        var bus = new FakeIntegrationEventBus { ThrowOnPublish = true };
        var executor = new ReportGenerationJobExecutor(invoiceService, bus);

        // Act
        var (success, returnedJobData, error) = executor.ExecuteJob(new FakeJobExecutionContext(), "{}");

        // Assert
        Assert.False(success);
        Assert.Equal(string.Empty, returnedJobData);
        Assert.Contains("outbox down", error);
    }

    [Fact]
    public void Executor_DescribesItselfForSchedules()
    {
        // Arrange
        var executor = new ReportGenerationJobExecutor(new FakeInvoiceService(), new FakeIntegrationEventBus());

        // Act / Assert: schedule rows address the executor by this identity.
        Assert.Equal("FinanceReportGeneration", executor.Name.ToString());
        Assert.Equal("Finance", executor.Module.ToString());
        Assert.False(string.IsNullOrEmpty(executor.Description));
        Assert.False(string.IsNullOrEmpty(executor.Version.ToString()));
    }
}
