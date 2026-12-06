using System.Text.Json;
using DevelApp.Utility.Model;
using ERP.Plugin.Inventory.Events;
using ERP.Plugin.Inventory.Services;
using ERP.SharedKernel.Events;
using ERP.SharedKernel.Jobs;

namespace ERP.Plugin.Inventory.Jobs;

/// <summary>
/// Reorder-point job executor (TDS v2.0 §4.7, milestone M12; org decision
/// #89): checks every product's stock level against its reorder point
/// (low-stock threshold) and publishes a
/// <see cref="ReorderPointReachedEvent"/> integration event per product
/// at or below the point, so purchasing and external systems can react
/// through the outbox and the Postmaster transport.
/// </summary>
public class ReorderPointJobExecutor : IJobExecutor
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IInventoryService _inventoryService;
    private readonly IIntegrationEventBus _integrationEventBus;

    /// <summary>
    /// Initializes a new instance of the <see cref="ReorderPointJobExecutor"/>
    /// class.
    /// </summary>
    /// <param name="inventoryService">The inventory service.</param>
    /// <param name="integrationEventBus">The integration event bus.</param>
    public ReorderPointJobExecutor(IInventoryService inventoryService, IIntegrationEventBus integrationEventBus)
    {
        _inventoryService = inventoryService ?? throw new ArgumentNullException(nameof(inventoryService));
        _integrationEventBus = integrationEventBus ?? throw new ArgumentNullException(nameof(integrationEventBus));
    }

    /// <summary>
    /// Gets the executor identity used by schedules and job rows.
    /// </summary>
    public IdentifierString Name => "InventoryReorderPoint";

    /// <summary>
    /// Gets the owning plugin module.
    /// </summary>
    public NamespaceString Module => "Inventory";

    /// <summary>
    /// Gets the executor description.
    /// </summary>
    public string Description => "Checks stock levels against reorder points and publishes replenishment events (TDS v2.0 4.7, M12)";

    /// <summary>
    /// Gets the executor version.
    /// </summary>
    public SemanticVersionNumber Version => "1.0.0";

    /// <inheritdoc />
    public (bool success, string returnedJobData, string error) ExecuteJob(IJobExecutionContext jobExecutionContext, string jobData)
    {
        try
        {
            var products = _inventoryService.GetProductsAsync().GetAwaiter().GetResult().ToList();
            var reorder = products
                .Where(product => product.Quantity <= product.LowStockThreshold)
                .ToList();

            foreach (var product in reorder)
            {
                _integrationEventBus.PublishAsync(new ReorderPointReachedEvent
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    ProductCode = product.Code,
                    Quantity = product.Quantity,
                    LowStockThreshold = product.LowStockThreshold,
                    CorrelationId = jobExecutionContext.CorrelationId,
                    SourceModule = "Inventory"
                }).GetAwaiter().GetResult();
            }

            jobExecutionContext.Log.Add($"Reorder check covered {products.Count} product(s), {reorder.Count} at or below the reorder point");

            var summary = JsonSerializer.Serialize(new ReorderSummary
            {
                CheckedProducts = products.Count,
                ReorderCount = reorder.Count
            }, JsonOptions);
            return (true, summary, string.Empty);
        }
        catch (Exception ex)
        {
            return (false, string.Empty, ex.Message);
        }
    }

    private sealed class ReorderSummary
    {
        public int CheckedProducts { get; init; }

        public int ReorderCount { get; init; }
    }
}
