using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Orders.Entities;

/// <summary>Lifecycle status of an order.</summary>
public enum OrderStatus
{
    Created,
    Approved,
    Fulfilled,
    Cancelled
}

/// <summary>
/// Order hierarchy (DMR Vol 1 subject area 4-x Orders, TDS v2.0 §5, milestone
/// M7): shared commercial attributes, specialized table-per-hierarchy into
/// <see cref="SalesOrder"/> and <see cref="PurchaseOrder"/>. The customer
/// reference is a logical reference to the Party plugin's schema: plugins
/// never share foreign keys across schemas, only Guid references.
/// </summary>
public abstract class Order : Entity
{
    /// <summary>Stable business identifier of the order.</summary>
    public string OrderNumber { get; set; } = string.Empty;

    public DateTime OrderDate { get; set; }

    public OrderStatus Status { get; set; }

    /// <summary>Logical reference to the ordering party (party schema).</summary>
    public Guid CustomerPartyId { get; set; }
}

/// <summary>An order placed by a customer on the business.</summary>
public class SalesOrder : Order
{
    /// <summary>Sales channel the order came through (e.g. "Web", "Retail").</summary>
    public string? SalesChannel { get; set; }
}

/// <summary>An order the business places on a supplier.</summary>
public class PurchaseOrder : Order
{
    /// <summary>Logical reference to the supplying party (party schema).</summary>
    public Guid SupplierPartyId { get; set; }

    public DateTime? ExpectedDeliveryDate { get; set; }
}

/// <summary>
/// A line on an order: which product (logical reference to the Products
/// plugin's schema), quantity, agreed unit price and line total.
/// </summary>
public class OrderItem : Entity
{
    /// <summary>The order the line belongs to (orders schema FK).</summary>
    public Guid OrderId { get; set; }

    /// <summary>Logical reference to the sold product (products schema).</summary>
    public Guid ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }
}

/// <summary>Lifecycle status of a quote.</summary>
public enum QuoteStatus
{
    Draft,
    Sent,
    Accepted,
    Expired
}

/// <summary>
/// A quote offered to a party, valid until a date (DMR quote): may become an
/// order once accepted.
/// </summary>
public class Quote : Entity
{
    public string QuoteNumber { get; set; } = string.Empty;

    /// <summary>Logical reference to the quoted party (party schema).</summary>
    public Guid PartyId { get; set; }

    public DateTime ValidUntil { get; set; }

    public QuoteStatus Status { get; set; }

    public decimal TotalAmount { get; set; }
}

/// <summary>
/// An agreement with a party over a period (DMR agreement): terms the orders
/// and invoices are settled under.
/// </summary>
public class Agreement : Entity
{
    public string AgreementNumber { get; set; } = string.Empty;

    /// <summary>Logical reference to the contracting party (party schema).</summary>
    public Guid PartyId { get; set; }

    public string Subject { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime? EndDate { get; set; }
}
