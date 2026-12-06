using ERP.SharedKernel.Events;

namespace ERP.Plugin.Inventory.Events;

/// <summary>
/// Event published when a product is added to inventory.
/// Other modules can subscribe to this event to react accordingly.
/// </summary>
public class ProductAddedEvent : DomainEvent
{
    public Guid ProductId { get; }
    public string ProductName { get; }
    public string ProductCode { get; }
    public int Quantity { get; }
    public decimal UnitPrice { get; }
    public string Category { get; }

    public ProductAddedEvent(Guid productId, string productName, string productCode, int quantity, decimal unitPrice, string category)
    {
        ProductId = productId;
        ProductName = productName;
        ProductCode = productCode;
        Quantity = quantity;
        UnitPrice = unitPrice;
        Category = category;
    }
}

/// <summary>
/// Event published when inventory stock is updated.
/// </summary>
public class StockUpdatedEvent : DomainEvent
{
    public Guid ProductId { get; }
    public string ProductCode { get; }
    public int PreviousQuantity { get; }
    public int NewQuantity { get; }
    public string UpdateReason { get; }
    public DateTime UpdatedAt { get; }

    public StockUpdatedEvent(Guid productId, string productCode, int previousQuantity, int newQuantity, string updateReason)
    {
        ProductId = productId;
        ProductCode = productCode;
        PreviousQuantity = previousQuantity;
        NewQuantity = newQuantity;
        UpdateReason = updateReason;
        UpdatedAt = DateTime.UtcNow;
    }
}

/// <summary>
/// Event published when a product's stock level falls below a threshold.
/// </summary>
public class LowStockAlertEvent : DomainEvent
{
    public Guid ProductId { get; }
    public string ProductName { get; }
    public string ProductCode { get; }
    public int CurrentQuantity { get; }
    public int ThresholdLevel { get; }

    public LowStockAlertEvent(Guid productId, string productName, string productCode, int currentQuantity, int thresholdLevel)
    {
        ProductId = productId;
        ProductName = productName;
        ProductCode = productCode;
        CurrentQuantity = currentQuantity;
        ThresholdLevel = thresholdLevel;
    }
}

/// <summary>
/// Integration event published by the reorder-point job executor
/// (TDS v2.0 §4.7, milestone M12) for every product at or below its
/// low-stock threshold. It flows through the PostgreSQL outbox to
/// in-process handlers and the Postmaster transport, so purchasing and
/// external systems can trigger replenishment.
/// </summary>
public class ReorderPointReachedEvent : IntegrationEvent
{
    /// <summary>
    /// Gets the product at or below its reorder point.
    /// </summary>
    public Guid ProductId { get; init; }

    /// <summary>
    /// Gets the product's name.
    /// </summary>
    public string ProductName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the product's code.
    /// </summary>
    public string ProductCode { get; init; } = string.Empty;

    /// <summary>
    /// Gets the current stock quantity.
    /// </summary>
    public int Quantity { get; init; }

    /// <summary>
    /// Gets the low-stock threshold acting as the reorder point.
    /// </summary>
    public int LowStockThreshold { get; init; }
}
