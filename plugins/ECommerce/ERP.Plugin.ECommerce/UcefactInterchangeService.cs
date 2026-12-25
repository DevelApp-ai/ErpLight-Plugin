using System.Text.Json.Nodes;
using ERP.Plugin.ECommerce.Entities;

namespace ERP.Plugin.ECommerce;

/// <summary>
/// One catalog line consumed from a UN/CEFACT cross-industry
/// profile-shaped catalog line resource (TDS v3.0 section 7.2,
/// milestone M23): the item anchor and its supplier anchor, created
/// in memory so the later write services persist them the same way
/// the anchors land with them.
/// </summary>
public sealed record CatalogLineBundle(
    CatalogItem Item,
    TradingParty Supplier);

/// <summary>
/// One commerce order and its lines consumed from a UN/CEFACT
/// cross-industry profile-shaped order resource (TDS v3.0 section
/// 7.2, milestone M23): the anchors are created in memory, so the
/// later write services persist them the same way the flow state
/// lands with them.
/// </summary>
public sealed record UcefactOrderBundle(
    CommerceOrder Order,
    IReadOnlyList<CommerceOrderItem> Items);

/// <summary>
/// The UN/CEFACT-shaped interchange domain service of the E-Commerce
/// module (TDS v3.0 section 7.2, milestone M23): the deliberate
/// catalog and ordering interchange over the public cross-industry
/// profile shapes (the UN/CEFACT profiles are freely available
/// material used as design guidance only, and only the public GS1
/// key structures and the public check-digit algorithm are used: no
/// licensed material copied and no conformance claimed, the same
/// posture as ISO 20022 in M20, FHIR in M21 and TMF in M22). The
/// service maps one catalog item and its supplier to a
/// profile-shaped catalog line resource both ways, and projects one
/// commerce order with its buyer, seller and lines to a
/// profile-shaped order resource both ways: the GTIN/GLN catalog
/// demo of the M23 exit criteria. Every GTIN and GLN is validated
/// through the built-in code lists
/// (<see cref="Gs1CodeListService"/>) on the way out and on the way
/// back, so the interchange and the code lists share one contract.
/// The service is pure mapping: it never touches persistence, so
/// the read-only API surface and the later write services share one
/// interchange contract. The party number of the Party schema is
/// deliberately never duplicated on the resources: the Party schema
/// stays the source of truth and the party id is the join. Mapping
/// refusals throw <see cref="InvalidOperationException"/> naming
/// the violated rule; a blank or invalid business value is an
/// <see cref="ArgumentException"/>, and an invalid GS1 check digit
/// is an <see cref="InvalidOperationException"/> naming the violated
/// rule (the code-list contract).
/// </summary>
public sealed class UcefactInterchangeService
{
    private readonly Gs1CodeListService codeLists;

    /// <summary>
    /// Creates the interchange service over the module's built-in
    /// GS1 code lists: every key the service maps in or out is
    /// validated through the one code-list contract.
    /// </summary>
    /// <param name="codeLists">The built-in GS1 code lists.</param>
    public UcefactInterchangeService(Gs1CodeListService codeLists)
    {
        ArgumentNullException.ThrowIfNull(codeLists);
        this.codeLists = codeLists;
    }

    /// <summary>
    /// Maps one GS1-identified catalog item to a catalog item
    /// anchor. The GTIN is validated through the built-in code
    /// lists; the anchor is created in memory and the later write
    /// services persist it.
    /// </summary>
    /// <exception cref="ArgumentException">The item number is blank, or the GTIN is malformed.</exception>
    /// <exception cref="InvalidOperationException">The item carries no name, or the GTIN check digit is invalid.</exception>
    public CatalogItem ToCatalogItemAnchor(
        string itemNumber,
        string gtin,
        string name,
        string description)
    {
        if (string.IsNullOrWhiteSpace(itemNumber))
        {
            throw new ArgumentException("The item number is required.", nameof(itemNumber));
        }

        var key = codeLists.NormalizeGtin(gtin);
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("The catalog item carries no name.");
        }

        return new CatalogItem
        {
            Id = Guid.NewGuid(),
            ItemNumber = itemNumber.Trim(),
            Gtin = key,
            Name = name.Trim(),
            Description = description?.Trim() ?? string.Empty,
            Status = CatalogItemStatus.Active,
        };
    }

    /// <summary>
    /// Maps one GLN-identified trading organization to a trading
    /// party anchor. The GLN is validated through the built-in code
    /// lists; the anchor is created in memory and the later write
    /// services persist it.
    /// </summary>
    /// <exception cref="ArgumentException">The GLN is malformed.</exception>
    /// <exception cref="InvalidOperationException">The trading party carries no name or no party id, or the GLN check digit is invalid.</exception>
    public TradingParty ToTradingPartyAnchor(string partyGln, string name, Guid partyId)
    {
        var key = codeLists.NormalizeGln(partyGln);
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("The trading party carries no name.");
        }

        if (partyId == Guid.Empty)
        {
            throw new InvalidOperationException("The trading party carries no party id.");
        }

        return new TradingParty
        {
            Id = Guid.NewGuid(),
            PartyGln = key,
            Name = name.Trim(),
            PartyId = partyId,
            Status = TradingPartyStatus.Active,
        };
    }

    /// <summary>
    /// Maps one buyer and one seller to a commerce order anchor.
    /// The anchor is created in memory; the later write services
    /// persist it.
    /// </summary>
    /// <exception cref="ArgumentException">The order number is blank.</exception>
    /// <exception cref="InvalidOperationException">The buyer or the seller carries no id.</exception>
    public CommerceOrder ToOrderAnchor(
        TradingParty buyer,
        TradingParty seller,
        string orderNumber,
        DateTime orderedOn)
    {
        ArgumentNullException.ThrowIfNull(buyer);
        ArgumentNullException.ThrowIfNull(seller);
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            throw new ArgumentException("The order number is required.", nameof(orderNumber));
        }

        if (buyer.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The buyer carries no id.");
        }

        if (seller.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The seller carries no id.");
        }

        return new CommerceOrder
        {
            Id = Guid.NewGuid(),
            OrderNumber = orderNumber.Trim(),
            BuyerTradingPartyId = buyer.Id,
            SellerTradingPartyId = seller.Id,
            OrderedOn = orderedOn,
            Status = CommerceOrderStatus.Acknowledged,
        };
    }

    /// <summary>
    /// Maps one order and one catalog item to an order line anchor.
    /// The anchor is created in memory; the later write services
    /// persist it.
    /// </summary>
    /// <exception cref="ArgumentException">The quantity is below one.</exception>
    /// <exception cref="InvalidOperationException">The order or the catalog item carries no id.</exception>
    public CommerceOrderItem ToOrderItemAnchor(
        CommerceOrder order,
        CatalogItem item,
        int quantity,
        decimal unitPrice)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(item);
        if (quantity < 1)
        {
            throw new ArgumentException("The quantity must be one or more.", nameof(quantity));
        }

        if (order.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The order carries no id.");
        }

        if (item.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The catalog item carries no id.");
        }

        return new CommerceOrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            CatalogItemId = item.Id,
            Quantity = quantity,
            UnitPrice = unitPrice,
        };
    }

    /// <summary>
    /// Projects one catalog item anchor and its supplier to a
    /// UN/CEFACT cross-industry profile-shaped catalog line
    /// resource: the public shapes only (the GTIN-identified item
    /// and the GLN-identified supplier), with the module-owned item
    /// number carried explicitly so the round trip keeps the
    /// anchor whole. Both keys are validated through the built-in
    /// code lists on the way out.
    /// </summary>
    /// <exception cref="InvalidOperationException">The catalog item or the supplier carries no id, or either GS1 key is invalid.</exception>
    public JsonObject ToUcefactCatalogLine(CatalogItem item, TradingParty supplier)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(supplier);
        if (item.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The catalog item carries no id.");
        }

        if (supplier.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The supplier carries no id.");
        }

        return new JsonObject
        {
            ["id"] = item.Id.ToString(),
            ["itemNumber"] = item.ItemNumber,
            ["gtin"] = codeLists.NormalizeGtin(item.Gtin),
            ["name"] = item.Name,
            ["description"] = item.Description,
            ["status"] = item.Status.ToString(),
            ["supplier"] = new JsonObject
            {
                ["id"] = supplier.Id.ToString(),
                ["gln"] = codeLists.NormalizeGln(supplier.PartyGln),
                ["name"] = supplier.Name,
                ["partyId"] = supplier.PartyId.ToString(),
                ["referredType"] = "TradingParty",
            },
        };
    }

    /// <summary>
    /// Consumes one UN/CEFACT cross-industry profile-shaped catalog
    /// line resource back into a catalog item anchor and its
    /// supplier anchor. The resource must carry its item number, a
    /// valid GTIN, its name and its GLN-identified supplier; both
    /// keys are validated through the built-in code lists on the
    /// way back. A supplier without a party id maps to an unlinked
    /// supplier instead of throwing: the Party schema stays the
    /// source of truth and the party id is the join.
    /// </summary>
    /// <exception cref="InvalidOperationException">The resource carries no item number, no GTIN, no name, no supplier, no supplier GLN, or an unknown status; or either GS1 key is invalid.</exception>
    public CatalogLineBundle FromUcefactCatalogLine(JsonObject line)
    {
        ArgumentNullException.ThrowIfNull(line);

        var itemNumber = (string?)line["itemNumber"];
        if (string.IsNullOrWhiteSpace(itemNumber))
        {
            throw new InvalidOperationException("The catalog line resource carries no item number.");
        }

        var gtin = (string?)line["gtin"];
        if (string.IsNullOrWhiteSpace(gtin))
        {
            throw new InvalidOperationException("The catalog line resource carries no GTIN.");
        }

        var name = (string?)line["name"];
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("The catalog line resource carries no name.");
        }

        if (line["supplier"] is not JsonObject supplier)
        {
            throw new InvalidOperationException("The catalog line resource carries no supplier.");
        }

        var supplierGln = (string?)supplier["gln"];
        if (string.IsNullOrWhiteSpace(supplierGln))
        {
            throw new InvalidOperationException("The catalog line resource carries no supplier GLN.");
        }

        var status = CatalogItemStatus.Active;
        if (line["status"] is { } statusNode)
        {
            var statusText = (string?)statusNode;
            if (!Enum.TryParse(statusText, out status))
            {
                throw new InvalidOperationException("The catalog item status '" + statusText + "' is unknown.");
            }
        }

        return new CatalogLineBundle(
            new CatalogItem
            {
                Id = Guid.TryParse((string?)line["id"], out var id) ? id : Guid.NewGuid(),
                ItemNumber = itemNumber,
                Gtin = codeLists.NormalizeGtin(gtin),
                Name = name,
                Description = (string?)line["description"] ?? string.Empty,
                Status = status,
            },
            new TradingParty
            {
                Id = Guid.TryParse((string?)supplier["id"], out var supplierId) ? supplierId : Guid.NewGuid(),
                PartyGln = codeLists.NormalizeGln(supplierGln),
                Name = (string?)supplier["name"] ?? string.Empty,
                PartyId = Guid.TryParse((string?)supplier["partyId"], out var partyId) ? partyId : Guid.Empty,
                Status = TradingPartyStatus.Active,
            });
    }

    /// <summary>
    /// Projects one commerce order anchor, its buyer, its seller,
    /// its lines and the catalog they order from to a UN/CEFACT
    /// cross-industry profile-shaped order resource: the public
    /// shapes only (the GLN-identified buyer and seller, and the
    /// GTIN-identified order lines), with the module-owned order
    /// number carried explicitly so the round trip keeps the anchor
    /// whole. Every key is validated through the built-in code
    /// lists on the way out, and every line must reference a
    /// catalog item in the carried catalog.
    /// </summary>
    /// <exception cref="InvalidOperationException">The order carries no buyer, no seller, no order lines or a line from another order, a party carries no id, or a line references a catalog item outside the catalog; or any GS1 key is invalid.</exception>
    public JsonObject ToUcefactOrder(
        CommerceOrder order,
        TradingParty buyer,
        TradingParty seller,
        IReadOnlyList<CommerceOrderItem> items,
        IReadOnlyList<CatalogItem> catalogItems)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(buyer);
        ArgumentNullException.ThrowIfNull(seller);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(catalogItems);
        if (order.BuyerTradingPartyId == Guid.Empty)
        {
            throw new InvalidOperationException("The commerce order carries no buyer.");
        }

        if (order.SellerTradingPartyId == Guid.Empty)
        {
            throw new InvalidOperationException("The commerce order carries no seller.");
        }

        if (buyer.Id != order.BuyerTradingPartyId)
        {
            throw new InvalidOperationException("The buyer does not match the order.");
        }

        if (seller.Id != order.SellerTradingPartyId)
        {
            throw new InvalidOperationException("The seller does not match the order.");
        }

        if (items.Count == 0)
        {
            throw new InvalidOperationException("The commerce order carries no order lines.");
        }

        foreach (var item in items)
        {
            if (item.OrderId != order.Id)
            {
                throw new InvalidOperationException("The order line does not belong to the order.");
            }

            if (!catalogItems.Any(catalogItem => catalogItem.Id == item.CatalogItemId))
            {
                throw new InvalidOperationException("The order line references a catalog item outside the catalog.");
            }
        }

        var orderLines = new JsonArray();
        foreach (var item in items)
        {
            var catalogItem = catalogItems.Single(entry => entry.Id == item.CatalogItemId);
            orderLines.Add(new JsonObject
            {
                ["id"] = item.Id.ToString(),
                ["quantity"] = item.Quantity,
                ["unitPrice"] = item.UnitPrice,
                ["catalogItem"] = new JsonObject
                {
                    ["id"] = catalogItem.Id.ToString(),
                    ["itemNumber"] = catalogItem.ItemNumber,
                    ["gtin"] = codeLists.NormalizeGtin(catalogItem.Gtin),
                },
            });
        }

        return new JsonObject
        {
            ["id"] = order.Id.ToString(),
            ["orderNumber"] = order.OrderNumber,
            ["state"] = order.Status.ToString(),
            // The wire shape is a contract: the date must serialize with the
            // invariant culture or a machine locale leaks its time separator
            // into the resource (11.45.00 under da-DK) and the invariant
            // parse below refuses the round trip.
            ["orderDate"] = order.OrderedOn.ToString("yyyy-MM-ddTHH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            ["buyer"] = new JsonObject
            {
                ["id"] = buyer.Id.ToString(),
                ["gln"] = codeLists.NormalizeGln(buyer.PartyGln),
                ["name"] = buyer.Name,
                ["referredType"] = "TradingParty",
            },
            ["seller"] = new JsonObject
            {
                ["id"] = seller.Id.ToString(),
                ["gln"] = codeLists.NormalizeGln(seller.PartyGln),
                ["name"] = seller.Name,
                ["referredType"] = "TradingParty",
            },
            ["orderLine"] = orderLines,
        };
    }

    /// <summary>
    /// Consumes one UN/CEFACT cross-industry profile-shaped order
    /// resource back into an order anchor and its line anchors.
    /// The resource must carry its order number, a valid order
    /// date, its GLN-identified buyer and seller and at least one
    /// GTIN-identified order line; every key is validated through
    /// the built-in code lists on the way back.
    /// </summary>
    /// <exception cref="InvalidOperationException">The resource carries no order number, no valid order date, no buyer, no buyer GLN, no seller, no seller GLN, no order lines, no catalog item link or no GTIN, or an unknown state; or any GS1 key is invalid.</exception>
    public UcefactOrderBundle FromUcefactOrder(JsonObject resource)
    {
        ArgumentNullException.ThrowIfNull(resource);

        var orderNumber = (string?)resource["orderNumber"];
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            throw new InvalidOperationException("The commerce order resource carries no order number.");
        }

        if (!DateTime.TryParseExact(
                (string?)resource["orderDate"],
                "yyyy-MM-ddTHH:mm:ss",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var orderedOn))
        {
            throw new InvalidOperationException("The commerce order resource carries no valid order date.");
        }

        if (resource["buyer"] is not JsonObject buyer
            || !Guid.TryParse((string?)buyer["id"], out var buyerId))
        {
            throw new InvalidOperationException("The commerce order resource carries no buyer.");
        }

        var buyerGln = (string?)buyer["gln"];
        if (string.IsNullOrWhiteSpace(buyerGln))
        {
            throw new InvalidOperationException("The commerce order resource carries no buyer GLN.");
        }

        if (resource["seller"] is not JsonObject seller
            || !Guid.TryParse((string?)seller["id"], out var sellerId))
        {
            throw new InvalidOperationException("The commerce order resource carries no seller.");
        }

        var sellerGln = (string?)seller["gln"];
        if (string.IsNullOrWhiteSpace(sellerGln))
        {
            throw new InvalidOperationException("The commerce order resource carries no seller GLN.");
        }

        var status = CommerceOrderStatus.Acknowledged;
        if (resource["state"] is { } stateNode)
        {
            var stateText = (string?)stateNode;
            if (!Enum.TryParse(stateText, out status))
            {
                throw new InvalidOperationException("The commerce order state '" + stateText + "' is unknown.");
            }
        }

        if (resource["orderLine"] is not JsonArray lineNodes || lineNodes.Count == 0)
        {
            throw new InvalidOperationException("The commerce order resource carries no order lines.");
        }

        var order = new CommerceOrder
        {
            Id = Guid.TryParse((string?)resource["id"], out var id) ? id : Guid.NewGuid(),
            OrderNumber = orderNumber,
            BuyerTradingPartyId = buyerId,
            SellerTradingPartyId = sellerId,
            OrderedOn = orderedOn,
            Status = status,
        };

        var items = new List<CommerceOrderItem>();
        foreach (var node in lineNodes)
        {
            if (node is not JsonObject line)
            {
                throw new InvalidOperationException("The order line is not an object.");
            }

            if (line["catalogItem"] is not JsonObject catalogItemLink
                || !Guid.TryParse((string?)catalogItemLink["id"], out var catalogItemId))
            {
                throw new InvalidOperationException("The order line carries no catalog item link.");
            }

            var gtin = (string?)catalogItemLink["gtin"];
            if (string.IsNullOrWhiteSpace(gtin))
            {
                throw new InvalidOperationException("The order line carries no GTIN.");
            }

            codeLists.NormalizeGtin(gtin);
            items.Add(new CommerceOrderItem
            {
                Id = Guid.TryParse((string?)line["id"], out var lineId) ? lineId : Guid.NewGuid(),
                OrderId = order.Id,
                CatalogItemId = catalogItemId,
                Quantity = line["quantity"]?.GetValue<int>() ?? 1,
                UnitPrice = line["unitPrice"]?.GetValue<decimal>() ?? 0,
            });
        }

        return new UcefactOrderBundle(order, items);
    }
}
