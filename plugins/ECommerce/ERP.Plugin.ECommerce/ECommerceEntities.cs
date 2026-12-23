using ERP.SharedKernel.Entities;

namespace ERP.Plugin.ECommerce.Entities;

/// <summary>
/// One catalog item of the e-commerce trading surface (TDS v3.0 section
/// 7.2, milestone M23): one sellable thing in the electronic catalog,
/// identified by its GS1 GTIN (a public key structure validated by the
/// module's built-in code lists; no licensed GS1 material copied and
/// no conformance claimed). The GTIN is carried as the catalog key,
/// the ItemNumber stays the module-owned business identifier.
/// </summary>
public class CatalogItem : Entity
{
    /// <summary>Stable business identifier of the catalog item (the module-owned key).</summary>
    public string ItemNumber { get; set; } = string.Empty;

    /// <summary>The GS1 GTIN of the item (8, 12, 13 or 14 digits with a valid check digit).</summary>
    public string Gtin { get; set; } = string.Empty;

    /// <summary>The item name shown in the catalog.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The item description.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>The catalog item lifecycle state.</summary>
    public CatalogItemStatus Status { get; set; } = CatalogItemStatus.Draft;
}

/// <summary>Lifecycle states of a catalog item.</summary>
public enum CatalogItemStatus
{
    Draft,
    Active,
    Retired
}

/// <summary>
/// One trading party of the e-commerce trading surface (TDS v3.0
/// section 7.2, milestone M23): one buyer or seller organization in
/// the electronic trade, identified by its GS1 GLN (a public key
/// structure validated by the module's built-in code lists). The
/// organization anchors to the Party schema through a logical Guid
/// reference, never an FK across schemas, so the Party schema stays
/// the source of truth; the GLN is the trading key.
/// </summary>
public class TradingParty : Entity
{
    /// <summary>Stable business identifier of the trading party (the GS1 GLN, 13 digits with a valid check digit).</summary>
    public string PartyGln { get; set; } = string.Empty;

    /// <summary>The trading party name shown on the trading surface.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The trading organization (logical reference to the Party schema).</summary>
    public Guid PartyId { get; set; }

    /// <summary>The trading party lifecycle state.</summary>
    public TradingPartyStatus Status { get; set; } = TradingPartyStatus.Active;
}

/// <summary>Lifecycle states of a trading party.</summary>
public enum TradingPartyStatus
{
    Active,
    Inactive,
    Retired
}

/// <summary>
/// One commerce order of the e-commerce trading surface (TDS v3.0
/// section 7.2, milestone M23): one electronic trade order between
/// two trading parties, shaped after the UN/CEFACT cross-industry
/// order profile as a public shape (freely available material used
/// as design guidance only). The buyer and the seller are
/// schema-internal FKs with Restrict delete behavior; the order
/// items are schema-internal children with Restrict delete behavior.
/// </summary>
public class CommerceOrder : Entity
{
    /// <summary>Stable business identifier of the order (the module-owned key).</summary>
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>The buying trading party (ecommerce schema FK).</summary>
    public Guid BuyerTradingPartyId { get; set; }

    /// <summary>The selling trading party (ecommerce schema FK).</summary>
    public Guid SellerTradingPartyId { get; set; }

    /// <summary>The day the order was placed.</summary>
    public DateTime OrderedOn { get; set; }

    /// <summary>The order lifecycle state.</summary>
    public CommerceOrderStatus Status { get; set; } = CommerceOrderStatus.Acknowledged;
}

/// <summary>Lifecycle states of a commerce order.</summary>
public enum CommerceOrderStatus
{
    Acknowledged,
    InProgress,
    Completed,
    Cancelled,
    Rejected
}

/// <summary>
/// One commerce order line (TDS v3.0 section 7.2, milestone M23): one
/// line of a commerce order referencing one catalog item with its
/// quantity and unit price, shaped after the UN/CEFACT cross-industry
/// order line profile as a public shape. The order and the catalog
/// item are schema-internal FKs with Restrict delete behavior.
/// </summary>
public class CommerceOrderItem : Entity
{
    /// <summary>The order this line belongs to (ecommerce schema FK).</summary>
    public Guid OrderId { get; set; }

    /// <summary>The catalog item this line orders (ecommerce schema FK).</summary>
    public Guid CatalogItemId { get; set; }

    /// <summary>The ordered quantity.</summary>
    public int Quantity { get; set; }

    /// <summary>The unit price of the line.</summary>
    public decimal UnitPrice { get; set; }
}
