using System.Text.Json;
using ERP.Plugin.Finance.Events;
using ERP.Plugin.Finance.Jobs;
using ERP.Plugin.Finance.Services;
using ERP.SharedKernel.Events;
using ERP.SharedKernel.Jobs;
using Xunit;

namespace ERP.Plugin.Finance.Tests;

/// <summary>
/// Tests for the <see cref="DunningJobExecutor"/> (TDS v2.0 §4.7, milestone
/// M12): overdue pending invoices produce one dunning integration event
/// each (with the job correlation id), clean ledgers produce none, and bus
/// failures surface through the PJR contract's error return.
/// </summary>
public class DunningJobExecutorTests
{
    private sealed class FakeInvoiceService : IInvoiceService
    {
        public List<InvoiceDto> Invoices { get; set; } = new();

        public Task<InvoiceDto> CreateInvoiceAsync(CreateInvoiceRequest request)
        {
            var invoice = new InvoiceDto
            {
                Id = Guid.NewGuid(),
                InvoiceNumber = "INV-TEST",
                CustomerId = request.CustomerId,
                CustomerName = request.CustomerName,
                Amount = request.Amount,
                DueDate = request.DueDate,
                Status = InvoiceStatus.Pending
            };
            Invoices.Add(invoice);
            return Task.FromResult(invoice);
        }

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
        public string JobId => "42";
        public string CorrelationId => "corr-dunning-test";
        public string JobExecutorName => "FinanceDunning";
        public string EmittedBy => "ERP.Host";
        public string TriggerId => "dunning.trigger";
        public string TriggerExpression => "0 0 6 ? * *";
        public DateTimeOffset EnqueuedAtUtc => DateTimeOffset.UtcNow;
        public CancellationToken CancellationToken => CancellationToken.None;
        public IDictionary<string, string> Properties { get; } = new Dictionary<string, string>();
        public IJobExecutionLog Log { get; } = new FakeJobExecutionLog();
    }

    private static InvoiceDto NewInvoice(InvoiceStatus status, DateTime dueDate, decimal amount = 250.00m)
        => new()
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = "INV-001",
            CustomerId = "CUST-001",
            CustomerName = "Test Customer",
            Amount = amount,
            DueDate = dueDate,
            Status = status
        };

    [Fact]
    public void ExecuteJob_PublishesDunningEventPerOverdueInvoice()
    {
        // Arrange: one overdue pending invoice, one pending invoice not yet
        // due, one paid invoice that is overdue.
        var overdue = NewInvoice(InvoiceStatus.Pending, DateTime.UtcNow.AddDays(-10));
        var notDue = NewInvoice(InvoiceStatus.Pending, DateTime.UtcNow.AddDays(10));
        var paid = NewInvoice(InvoiceStatus.Paid, DateTime.UtcNow.AddDays(-10));
        var invoiceService = new FakeInvoiceService { Invoices = { overdue, notDue, paid } };
        var bus = new FakeIntegrationEventBus();
        var executor = new DunningJobExecutor(invoiceService, bus);

        // Act
        var (success, returnedJobData, error) = executor.ExecuteJob(new FakeJobExecutionContext(), "{}");

        // Assert
        Assert.True(success);
        Assert.Equal(string.Empty, error);
        var dunning = Assert.Single(bus.Published.OfType<PaymentDunningEvent>());
        Assert.Equal(overdue.Id, dunning.InvoiceId);
        Assert.Equal(overdue.InvoiceNumber, dunning.InvoiceNumber);
        Assert.Equal(overdue.CustomerId, dunning.CustomerId);
        Assert.Equal(overdue.Amount, dunning.Amount);
        Assert.Equal(overdue.DueDate, dunning.DueDate);
        Assert.Equal(10, dunning.DaysOverdue);
        Assert.Equal("corr-dunning-test", dunning.CorrelationId);
        Assert.Equal("Finance", dunning.SourceModule);

        using var document = JsonDocument.Parse(returnedJobData);
        Assert.Equal(3, document.RootElement.GetProperty("checkedInvoices").GetInt32());
        Assert.Equal(1, document.RootElement.GetProperty("overdueCount").GetInt32());
    }

    [Fact]
    public void ExecuteJob_NoOverdueInvoices_PublishesNothing()
    {
        // Arrange
        var invoiceService = new FakeInvoiceService
        {
            Invoices = { NewInvoice(InvoiceStatus.Pending, DateTime.UtcNow.AddDays(30)) }
        };
        var bus = new FakeIntegrationEventBus();
        var executor = new DunningJobExecutor(invoiceService, bus);

        // Act
        var (success, returnedJobData, error) = executor.ExecuteJob(new FakeJobExecutionContext(), "{}");

        // Assert
        Assert.True(success);
        Assert.Equal(string.Empty, error);
        Assert.Empty(bus.Published);
        using var document = JsonDocument.Parse(returnedJobData);
        Assert.Equal(0, document.RootElement.GetProperty("overdueCount").GetInt32());
    }

    [Fact]
    public void ExecuteJob_BusThrows_ReturnsFailure()
    {
        // Arrange
        var invoiceService = new FakeInvoiceService
        {
            Invoices = { NewInvoice(InvoiceStatus.Pending, DateTime.UtcNow.AddDays(-5)) }
        };
        var bus = new FakeIntegrationEventBus { ThrowOnPublish = true };
        var executor = new DunningJobExecutor(invoiceService, bus);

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
        var executor = new DunningJobExecutor(new FakeInvoiceService(), new FakeIntegrationEventBus());

        // Act / Assert: schedule rows address the executor by this identity.
        Assert.Equal("FinanceDunning", executor.Name.ToString());
        Assert.Equal("Finance", executor.Module.ToString());
        Assert.False(string.IsNullOrEmpty(executor.Description));
        Assert.False(string.IsNullOrEmpty(executor.Version.ToString()));
    }
}
