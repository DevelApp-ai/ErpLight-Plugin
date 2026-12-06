using System.Text.Json;
using ERP.Plugin.Inventory.Events;
using ERP.Plugin.Inventory.Jobs;
using ERP.Plugin.Inventory.Services;
using ERP.SharedKernel.Events;
using ERP.SharedKernel.Jobs;
using Xunit;

namespace ERP.Plugin.Inventory.Tests;

/// <summary>
/// Tests for the <see cref="ReorderPointJobExecutor"/> (TDS v2.0 §4.7,
/// milestone M12): products at or below their low-stock threshold produce
/// one reorder-point integration event each (with the job correlation id),
/// healthy stock produces none, and bus failures surface through the PJR
/// contract's error return.
/// </summary>
public class ReorderPointJobExecutorTests
{
    private sealed class FakeInventoryService : IInventoryService
    {
        public List<ProductDto> Products { get; set; } = new();

        public Task<ProductDto> AddProductAsync(AddProductRequest request)
            => throw new NotSupportedException("not used by the reorder job");

        public Task<ProductDto?> GetProductAsync(Guid productId)
            => Task.FromResult(Products.FirstOrDefault(product => product.Id == productId));

        public Task<IEnumerable<ProductDto>> GetProductsAsync()
            => Task.FromResult<IEnumerable<ProductDto>>(Products);

        public Task<bool> UpdateStockAsync(Guid productId, int newQuantity, string reason)
            => Task.FromResult(true);

        public Task<IEnumerable<ProductDto>> GetLowStockProductsAsync()
            => Task.FromResult(Products.Where(product => product.Quantity <= product.LowStockThreshold));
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
        public string JobId => "44";
        public string CorrelationId => "corr-reorder-test";
        public string JobExecutorName => "InventoryReorderPoint";
        public string EmittedBy => "ERP.Host";
        public string TriggerId => "reorder.trigger";
        public string TriggerExpression => "0 0 4 ? * *";
        public DateTimeOffset EnqueuedAtUtc => DateTimeOffset.UtcNow;
        public CancellationToken CancellationToken => CancellationToken.None;
        public IDictionary<string, string> Properties { get; } = new Dictionary<string, string>();
        public IJobExecutionLog Log { get; } = new FakeJobExecutionLog();
    }

    private static ProductDto NewProduct(int quantity, int lowStockThreshold)
        => new()
        {
            Id = Guid.NewGuid(),
            Name = "Test Product",
            Code = "TST-001",
            Category = "Test",
            Quantity = quantity,
            UnitPrice = 9.99m,
            LowStockThreshold = lowStockThreshold
        };

    [Fact]
    public void ExecuteJob_PublishesReorderEventPerProductAtOrBelowThreshold()
    {
        // Arrange: one product at the reorder point (quantity equal to the
        // threshold counts), one healthy product above it.
        var reorder = NewProduct(quantity: 5, lowStockThreshold: 10);
        var healthy = NewProduct(quantity: 50, lowStockThreshold: 10);
        var inventoryService = new FakeInventoryService { Products = { reorder, healthy } };
        var bus = new FakeIntegrationEventBus();
        var executor = new ReorderPointJobExecutor(inventoryService, bus);

        // Act
        var (success, returnedJobData, error) = executor.ExecuteJob(new FakeJobExecutionContext(), "{}");

        // Assert
        Assert.True(success);
        Assert.Equal(string.Empty, error);
        var reorderEvent = Assert.Single(bus.Published.OfType<ReorderPointReachedEvent>());
        Assert.Equal(reorder.Id, reorderEvent.ProductId);
        Assert.Equal(reorder.Name, reorderEvent.ProductName);
        Assert.Equal(reorder.Code, reorderEvent.ProductCode);
        Assert.Equal(reorder.Quantity, reorderEvent.Quantity);
        Assert.Equal(reorder.LowStockThreshold, reorderEvent.LowStockThreshold);
        Assert.Equal("corr-reorder-test", reorderEvent.CorrelationId);
        Assert.Equal("Inventory", reorderEvent.SourceModule);

        using var document = JsonDocument.Parse(returnedJobData);
        Assert.Equal(2, document.RootElement.GetProperty("checkedProducts").GetInt32());
        Assert.Equal(1, document.RootElement.GetProperty("reorderCount").GetInt32());
    }

    [Fact]
    public void ExecuteJob_AllStockHealthy_PublishesNothing()
    {
        // Arrange
        var inventoryService = new FakeInventoryService
        {
            Products = { NewProduct(quantity: 50, lowStockThreshold: 10) }
        };
        var bus = new FakeIntegrationEventBus();
        var executor = new ReorderPointJobExecutor(inventoryService, bus);

        // Act
        var (success, returnedJobData, error) = executor.ExecuteJob(new FakeJobExecutionContext(), "{}");

        // Assert
        Assert.True(success);
        Assert.Equal(string.Empty, error);
        Assert.Empty(bus.Published);
        using var document = JsonDocument.Parse(returnedJobData);
        Assert.Equal(0, document.RootElement.GetProperty("reorderCount").GetInt32());
    }

    [Fact]
    public void ExecuteJob_BusThrows_ReturnsFailure()
    {
        // Arrange
        var inventoryService = new FakeInventoryService
        {
            Products = { NewProduct(quantity: 1, lowStockThreshold: 10) }
        };
        var bus = new FakeIntegrationEventBus { ThrowOnPublish = true };
        var executor = new ReorderPointJobExecutor(inventoryService, bus);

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
        var executor = new ReorderPointJobExecutor(new FakeInventoryService(), new FakeIntegrationEventBus());

        // Act / Assert: schedule rows address the executor by this identity.
        Assert.Equal("InventoryReorderPoint", executor.Name.ToString());
        Assert.Equal("Inventory", executor.Module.ToString());
        Assert.False(string.IsNullOrEmpty(executor.Description));
        Assert.False(string.IsNullOrEmpty(executor.Version.ToString()));
    }
}
