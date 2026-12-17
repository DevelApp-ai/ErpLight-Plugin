using ERP.SharedKernel.Entities;

namespace ERP.Plugin.Telecommunications.Entities;

/// <summary>
/// One product specification of the telecommunications catalog (TDS
/// v3.0 section 7.2, milestone M22): the technical definition of a
/// sellable service, shaped after the TM Forum product catalog
/// vocabulary as a public shape. The TMF Open API specifications are
/// licensed, so this anchor keeps the public entity and field names
/// only, with no licensed material copied and licensing deferred (the
/// same posture as ISO 20022 in M20 and FHIR in M21).
/// </summary>
public class ProductSpecification : Entity
{
    /// <summary>Stable business identifier of the specification (the TMF catalog anchor).</summary>
    public string SpecificationNumber { get; set; } = string.Empty;

    /// <summary>The specification name shown in the catalog.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The specification description.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>The specification lifecycle state.</summary>
    public ProductSpecificationStatus Status { get; set; } = ProductSpecificationStatus.Draft;
}

/// <summary>Lifecycle states of a product specification.</summary>
public enum ProductSpecificationStatus
{
    Draft,
    Active,
    Retired
}

/// <summary>
/// One product offering of the telecommunications catalog (TDS v3.0
/// section 7.2, milestone M22): one sellable shape of one product
/// specification with its pricing anchors, shaped after the TM Forum
/// product catalog vocabulary as a public shape (monthly recurring and
/// one-time amounts; the full TMF pricing model is deliberately not
/// imported). The specification is a schema-internal FK with Restrict
/// delete behavior.
/// </summary>
public class ProductOffering : Entity
{
    /// <summary>Stable business identifier of the offering (the TMF catalog anchor).</summary>
    public string OfferingNumber { get; set; } = string.Empty;

    /// <summary>The offering name shown in the catalog.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The specification this offering sells (telecommunications schema FK).</summary>
    public Guid SpecificationId { get; set; }

    /// <summary>The monthly recurring price of the offering.</summary>
    public decimal MonthlyRecurringAmount { get; set; }

    /// <summary>The one-time price of the offering.</summary>
    public decimal OneTimeAmount { get; set; }

    /// <summary>The offering lifecycle state.</summary>
    public ProductOfferingStatus Status { get; set; } = ProductOfferingStatus.Active;
}

/// <summary>Lifecycle states of a product offering.</summary>
public enum ProductOfferingStatus
{
    Active,
    Inactive,
    Retired
}

/// <summary>
/// One product order of the telecommunications ordering surface (TDS
/// v3.0 section 7.2, milestone M22): one customer order over catalog
/// offerings, shaped after the TM Forum product ordering vocabulary as
/// a public shape. The customer is a logical Guid reference to the
/// Party schema, never an FK across schemas; the order items are
/// schema-internal children with Restrict delete behavior.
/// </summary>
public class ProductOrder : Entity
{
    /// <summary>Stable business identifier of the order (the TMF ordering anchor).</summary>
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>The Party/Organization placing the order (logical reference to the Party schema).</summary>
    public Guid CustomerPartyId { get; set; }

    /// <summary>The day the order was placed.</summary>
    public DateTime OrderedOn { get; set; }

    /// <summary>The order lifecycle state.</summary>
    public ProductOrderStatus Status { get; set; } = ProductOrderStatus.Acknowledged;
}

/// <summary>Lifecycle states of a product order.</summary>
public enum ProductOrderStatus
{
    Acknowledged,
    InProgress,
    Completed,
    Cancelled,
    Rejected
}

/// <summary>
/// One product order item (TDS v3.0 section 7.2, milestone M22): one
/// line of a product order referencing one catalog offering with its
/// quantity and action, shaped after the TM Forum product ordering
/// vocabulary as a public shape. The order and the offering are
/// schema-internal FKs with Restrict delete behavior.
/// </summary>
public class ProductOrderItem : Entity
{
    /// <summary>The order this item belongs to (telecommunications schema FK).</summary>
    public Guid OrderId { get; set; }

    /// <summary>The offering this item orders (telecommunications schema FK).</summary>
    public Guid OfferingId { get; set; }

    /// <summary>The ordered quantity.</summary>
    public int Quantity { get; set; }

    /// <summary>The order item action.</summary>
    public ProductOrderItemAction Action { get; set; } = ProductOrderItemAction.Add;
}

/// <summary>Actions of a product order item.</summary>
public enum ProductOrderItemAction
{
    Add,
    Modify,
    Remove
}
