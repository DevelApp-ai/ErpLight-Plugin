using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Inventory.Entities;

/// <summary>
/// Shipment header (DMR Vol 1 subject area 5-x Shipment, TDS v2.0 §5,
/// milestone M8): a consignment of items from one party to another.
/// Shipment items carry the planned/actual contents.
/// </summary>
public class Shipment : Entity
{
    /// <summary>Stable business identifier of the shipment.</summary>
    public string ShipmentNumber { get; set; } = string.Empty;

    public DateTime ShipmentDate { get; set; }

    /// <summary>Estimated arrival date; null = unknown.</summary>
    public DateTime? EstimatedArrival { get; set; }

    public ShipmentStatus Status { get; set; } = ShipmentStatus.Planned;

    /// <summary>Carrier company name.</summary>
    public string? Carrier { get; set; }

    /// <summary>Carrier tracking number.</summary>
    public string? TrackingNumber { get; set; }

    /// <summary>Origin party (logical reference to the party schema, DMR 2-x).</summary>
    public Guid FromPartyId { get; set; }

    /// <summary>Destination party (logical reference to the party schema).</summary>
    public Guid ToPartyId { get; set; }
}

/// <summary>Lifecycle states of a shipment.</summary>
public enum ShipmentStatus
{
    Planned,
    InTransit,
    Delivered,
    Cancelled
}

/// <summary>A product line on a shipment.</summary>
public class ShipmentItem : Entity
{
    /// <summary>The shipping shipment (inventory schema FK).</summary>
    public Guid ShipmentId { get; set; }

    /// <summary>Shipped product (logical reference to the products schema, DMR 3-x).</summary>
    public Guid ProductId { get; set; }

    public decimal Quantity { get; set; }

    public string? Description { get; set; }
}

/// <summary>
/// Bill of lading (DMR 5-x Shipment): the carrier's receipt document for a
/// shipment, issued when goods are handed over.
/// </summary>
public class BillOfLading : Entity
{
    /// <summary>Stable business identifier of the document.</summary>
    public string BillOfLadingNumber { get; set; } = string.Empty;

    /// <summary>The covered shipment (inventory schema FK).</summary>
    public Guid ShipmentId { get; set; }

    public DateTime IssuedDate { get; set; }

    /// <summary>Name of the issuing carrier.</summary>
    public string? CarrierName { get; set; }
}

/// <summary>
/// Inventory item (DMR 5-x Shipment): on-hand stock of a product at a
/// location; item issuances draw it down.
/// </summary>
public class InventoryItem : Entity
{
    /// <summary>Stocked product (logical reference to the products schema, DMR 3-x).</summary>
    public Guid ProductId { get; set; }

    /// <summary>Serial number of the stocked unit, when tracked individually.</summary>
    public string? SerialNumber { get; set; }

    public decimal QuantityOnHand { get; set; }

    /// <summary>Bin/warehouse location code.</summary>
    public string? BinLocation { get; set; }

    public InventoryItemStatus Status { get; set; } = InventoryItemStatus.Active;
}

/// <summary>Lifecycle states of an inventory item.</summary>
public enum InventoryItemStatus
{
    Active,
    OnHold,
    Depleted
}

/// <summary>
/// Item issuance (DMR 5-x Shipment): the physical withdrawal of stock from
/// an inventory item, e.g. to fulfil a shipment.
/// </summary>
public class ItemIssuance : Entity
{
    /// <summary>The inventory item drawn from (inventory schema FK).</summary>
    public Guid InventoryItemId { get; set; }

    /// <summary>The shipment the stock is issued to (inventory schema FK).</summary>
    public Guid ShipmentId { get; set; }

    public decimal Quantity { get; set; }

    public DateTime IssuedDate { get; set; }
}
