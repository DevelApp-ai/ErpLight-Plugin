using System.Text.Json.Nodes;
using ERP.Plugin.Telecommunications.Entities;

namespace ERP.Plugin.Telecommunications;

/// <summary>
/// One customer of the telecommunications ordering surface as seen by
/// the Telecommunications module (TDS v3.0 section 7.2, milestone M22):
/// the deliberate projection the interchange maps from and to. The
/// party id is the join to the Party schema; the party number is the
/// Party schema's business identifier, which the TMF-shaped anchors
/// deliberately never duplicate (the Party schema stays the source of
/// truth, the same way as the FHIR anchors of M21).
/// </summary>
public sealed record CatalogCustomer(
    Guid PartyId,
    string PartyNumber,
    string Name);

/// <summary>
/// One product order and its items consumed from a TMF-shaped
/// productOrder resource (TDS v3.0 section 7.2, milestone M22): the
/// anchors are created in memory, so the later write services persist
/// them the same way the flow state lands with them.
/// </summary>
public sealed record TmfOrderBundle(
    ProductOrder Order,
    IReadOnlyList<ProductOrderItem> Items);

/// <summary>
/// The TMF-shaped interchange domain service of the Telecommunications
/// module (TDS v3.0 section 7.2, milestone M22): the deliberate
/// catalog and ordering interchange over public shapes (the TMF Open
/// API specifications are licensed: vocabulary as design guidance
/// only, no licensed material copied, licensing deferred). The
/// service maps the customer to the TMF-relatedParty shape, projects
/// one offering and its specification to a TMF-shaped
/// productOffering resource both ways, and projects one order with
/// its items to a TMF-shaped productOrder resource both ways: the
/// catalog/ordering interchange demo of the M22 exit criteria. The
/// service is pure mapping: it never touches persistence, so the
/// read-only API surface and the later write services share one
/// interchange contract. The party number is deliberately never
/// duplicated on the resources: the Party schema stays the source of
/// truth and the party id is the join. Mapping refusals throw
/// <see cref="InvalidOperationException"/> naming the violated rule; a
/// blank or invalid business value is an
/// <see cref="ArgumentException"/>.
/// </summary>
public sealed class TmfInterchangeService
{
    /// <summary>
    /// Maps one catalog specification and its commercial shape to an
    /// offering anchor. The anchor is created in memory; the later
    /// write services persist it.
    /// </summary>
    /// <exception cref="ArgumentException">The offering number is blank.</exception>
    /// <exception cref="InvalidOperationException">The specification carries no id or no name.</exception>
    public ProductOffering ToOfferingAnchor(
        ProductSpecification specification,
        string offeringNumber,
        string name,
        decimal monthlyRecurringAmount,
        decimal oneTimeAmount)
    {
        ArgumentNullException.ThrowIfNull(specification);
        if (string.IsNullOrWhiteSpace(offeringNumber))
        {
            throw new ArgumentException("The offering number is required.", nameof(offeringNumber));
        }

        if (specification.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The specification carries no id.");
        }

        if (string.IsNullOrWhiteSpace(specification.Name))
        {
            throw new InvalidOperationException("The specification carries no name.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("The offering carries no name.");
        }

        return new ProductOffering
        {
            Id = Guid.NewGuid(),
            OfferingNumber = offeringNumber.Trim(),
            Name = name.Trim(),
            SpecificationId = specification.Id,
            MonthlyRecurringAmount = monthlyRecurringAmount,
            OneTimeAmount = oneTimeAmount,
            Status = ProductOfferingStatus.Active,
        };
    }

    /// <summary>
    /// Maps one catalog customer to an order anchor. The anchor is
    /// created in memory; the later write services persist it.
    /// </summary>
    /// <exception cref="ArgumentException">The order number is blank.</exception>
    /// <exception cref="InvalidOperationException">The customer carries no party id.</exception>
    public ProductOrder ToOrderAnchor(CatalogCustomer customer, string orderNumber, DateTime orderedOn)
    {
        ArgumentNullException.ThrowIfNull(customer);
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            throw new ArgumentException("The order number is required.", nameof(orderNumber));
        }

        if (customer.PartyId == Guid.Empty)
        {
            throw new InvalidOperationException("The catalog customer carries no party id.");
        }

        return new ProductOrder
        {
            Id = Guid.NewGuid(),
            OrderNumber = orderNumber.Trim(),
            CustomerPartyId = customer.PartyId,
            OrderedOn = orderedOn,
            Status = ProductOrderStatus.Acknowledged,
        };
    }

    /// <summary>
    /// Maps one order and one offering to an order item anchor. The
    /// anchor is created in memory; the later write services persist
    /// it.
    /// </summary>
    /// <exception cref="ArgumentException">The quantity is below one.</exception>
    /// <exception cref="InvalidOperationException">The order or the offering carries no id.</exception>
    public ProductOrderItem ToOrderItemAnchor(
        ProductOrder order,
        ProductOffering offering,
        int quantity,
        ProductOrderItemAction action)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(offering);
        if (quantity < 1)
        {
            throw new ArgumentException("The quantity must be one or more.", nameof(quantity));
        }

        if (order.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The order carries no id.");
        }

        if (offering.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The offering carries no id.");
        }

        return new ProductOrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            OfferingId = offering.Id,
            Quantity = quantity,
            Action = action,
        };
    }

    /// <summary>
    /// Projects one catalog customer to the TMF-relatedParty shape
    /// (the public shape only: id and name). The party number is
    /// deliberately never duplicated: the Party schema stays the
    /// source of truth and the party id is the join.
    /// </summary>
    /// <exception cref="InvalidOperationException">The customer carries no party id.</exception>
    public JsonObject ToEngagedParty(CatalogCustomer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);
        if (customer.PartyId == Guid.Empty)
        {
            throw new InvalidOperationException("The catalog customer carries no party id.");
        }

        return new JsonObject
        {
            ["id"] = customer.PartyId.ToString(),
            ["name"] = customer.Name,
            ["referredType"] = "Party",
        };
    }

    /// <summary>
    /// Consumes one TMF-relatedParty shape back into the catalog
    /// customer projection. The party number stays empty on purpose;
    /// a foreign relatedParty without an id maps to an unlinked
    /// customer.
    /// </summary>
    public CatalogCustomer FromEngagedParty(JsonObject relatedParty)
    {
        ArgumentNullException.ThrowIfNull(relatedParty);
        return new CatalogCustomer(
            Guid.TryParse((string?)relatedParty["id"], out var partyId) ? partyId : Guid.Empty,
            string.Empty,
            (string?)relatedParty["name"] ?? string.Empty);
    }

    /// <summary>
    /// Projects one offering anchor and its specification to a
    /// TMF-shaped productOffering resource: the public shapes only
    /// (id, name, status, the specification link and the two price
    /// anchors), with the module-owned offering number carried
    /// explicitly so the round trip keeps the anchor whole.
    /// </summary>
    /// <exception cref="InvalidOperationException">The offering carries no id, or the specification carries no id.</exception>
    public JsonObject ToTmfProductOffering(ProductOffering offering, ProductSpecification specification)
    {
        ArgumentNullException.ThrowIfNull(offering);
        ArgumentNullException.ThrowIfNull(specification);
        if (offering.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The offering carries no id.");
        }

        if (specification.Id == Guid.Empty)
        {
            throw new InvalidOperationException("The specification carries no id.");
        }

        return new JsonObject
        {
            ["id"] = offering.Id.ToString(),
            ["offeringNumber"] = offering.OfferingNumber,
            ["name"] = offering.Name,
            ["status"] = offering.Status.ToString(),
            ["isSellable"] = offering.Status == ProductOfferingStatus.Active,
            ["productSpecification"] = new JsonObject
            {
                ["id"] = specification.Id.ToString(),
                ["name"] = specification.Name,
            },
            ["productOfferingPrice"] = new JsonArray(
                new JsonObject
                {
                    ["name"] = "monthly-recurring",
                    ["amount"] = offering.MonthlyRecurringAmount,
                },
                new JsonObject
                {
                    ["name"] = "one-time",
                    ["amount"] = offering.OneTimeAmount,
                }),
        };
    }

    /// <summary>
    /// Consumes one TMF-shaped productOffering resource back into an
    /// offering anchor. The resource must carry its offering number,
    /// its name and its specification link; the prices default to
    /// zero when absent.
    /// </summary>
    /// <exception cref="InvalidOperationException">The resource carries no offering number, no name, no specification link, or an unknown status.</exception>
    public ProductOffering FromTmfProductOffering(JsonObject resource)
    {
        ArgumentNullException.ThrowIfNull(resource);

        var offeringNumber = (string?)resource["offeringNumber"];
        if (string.IsNullOrWhiteSpace(offeringNumber))
        {
            throw new InvalidOperationException("The product offering resource carries no offering number.");
        }

        var name = (string?)resource["name"];
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("The product offering resource carries no name.");
        }

        if (resource["productSpecification"] is not JsonObject specification
            || !Guid.TryParse((string?)specification["id"], out var specificationId))
        {
            throw new InvalidOperationException("The product offering resource carries no specification link.");
        }

        var status = ProductOfferingStatus.Active;
        if (resource["status"] is { } statusNode)
        {
            var statusText = (string?)statusNode;
            if (!Enum.TryParse(statusText, out status))
            {
                throw new InvalidOperationException("The product offering status '" + statusText + "' is unknown.");
            }
        }

        return new ProductOffering
        {
            Id = Guid.TryParse((string?)resource["id"], out var id) ? id : Guid.NewGuid(),
            OfferingNumber = offeringNumber,
            Name = name,
            SpecificationId = specificationId,
            MonthlyRecurringAmount = PriceOf(resource, "monthly-recurring"),
            OneTimeAmount = PriceOf(resource, "one-time"),
            Status = status,
        };
    }

    /// <summary>
    /// Projects one order anchor and its items to a TMF-shaped
    /// productOrder resource: the public shapes only (id, state, order
    /// date, the related party and the order items with their offering
    /// links), with the module-owned order number carried explicitly
    /// so the round trip keeps the anchor whole.
    /// </summary>
    /// <exception cref="InvalidOperationException">The order carries no party id, or no items, or an item belongs to another order.</exception>
    public JsonObject ToTmfProductOrder(ProductOrder order, IReadOnlyList<ProductOrderItem> items)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(items);
        if (order.CustomerPartyId == Guid.Empty)
        {
            throw new InvalidOperationException("The product order carries no customer party id.");
        }

        if (items.Count == 0)
        {
            throw new InvalidOperationException("The product order carries no order items.");
        }

        foreach (var item in items)
        {
            if (item.OrderId != order.Id)
            {
                throw new InvalidOperationException("The order item does not belong to the order.");
            }
        }

        var orderItems = new JsonArray();
        foreach (var item in items)
        {
            orderItems.Add(new JsonObject
            {
                ["id"] = item.Id.ToString(),
                ["quantity"] = item.Quantity,
                ["action"] = item.Action.ToString(),
                ["productOffering"] = new JsonObject
                {
                    ["id"] = item.OfferingId.ToString(),
                },
            });
        }

        return new JsonObject
        {
            ["id"] = order.Id.ToString(),
            ["orderNumber"] = order.OrderNumber,
            ["state"] = order.Status.ToString(),
            ["orderDate"] = order.OrderedOn.ToString("yyyy-MM-ddTHH:mm:ss"),
            ["relatedParty"] = new JsonArray(new JsonObject
            {
                ["id"] = order.CustomerPartyId.ToString(),
                ["name"] = "customer",
                ["referredType"] = "Party",
            }),
            ["orderItem"] = orderItems,
        };
    }

    /// <summary>
    /// Consumes one TMF-shaped productOrder resource back into an
    /// order anchor and its items. The resource must carry its order
    /// number, a valid order date, its related party and at least one
    /// order item.
    /// </summary>
    /// <exception cref="InvalidOperationException">The resource carries no order number, no valid order date, no related party, no order items, or an unknown state or action.</exception>
    public TmfOrderBundle FromTmfProductOrder(JsonObject resource)
    {
        ArgumentNullException.ThrowIfNull(resource);

        var orderNumber = (string?)resource["orderNumber"];
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            throw new InvalidOperationException("The product order resource carries no order number.");
        }

        if (!DateTime.TryParseExact(
                (string?)resource["orderDate"],
                "yyyy-MM-ddTHH:mm:ss",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None,
                out var orderedOn))
        {
            throw new InvalidOperationException("The product order resource carries no valid order date.");
        }

        if (resource["relatedParty"] is not JsonArray parties || parties.Count == 0
            || parties[0] is not JsonObject party
            || !Guid.TryParse((string?)party["id"], out var customerPartyId))
        {
            throw new InvalidOperationException("The product order resource carries no related party.");
        }

        var status = ProductOrderStatus.Acknowledged;
        if (resource["state"] is { } stateNode)
        {
            var stateText = (string?)stateNode;
            if (!Enum.TryParse(stateText, out status))
            {
                throw new InvalidOperationException("The product order state '" + stateText + "' is unknown.");
            }
        }

        if (resource["orderItem"] is not JsonArray itemNodes || itemNodes.Count == 0)
        {
            throw new InvalidOperationException("The product order resource carries no order items.");
        }

        var order = new ProductOrder
        {
            Id = Guid.TryParse((string?)resource["id"], out var id) ? id : Guid.NewGuid(),
            OrderNumber = orderNumber,
            CustomerPartyId = customerPartyId,
            OrderedOn = orderedOn,
            Status = status,
        };

        var items = new List<ProductOrderItem>();
        foreach (var node in itemNodes)
        {
            if (node is not JsonObject item)
            {
                throw new InvalidOperationException("The order item is not an object.");
            }

            if (item["productOffering"] is not JsonObject offeringLink
                || !Guid.TryParse((string?)offeringLink["id"], out var offeringId))
            {
                throw new InvalidOperationException("The order item carries no offering link.");
            }

            var action = ProductOrderItemAction.Add;
            if (item["action"] is { } actionNode)
            {
                var actionText = (string?)actionNode;
                if (!Enum.TryParse(actionText, out action))
                {
                    throw new InvalidOperationException("The order item action '" + actionText + "' is unknown.");
                }
            }

            items.Add(new ProductOrderItem
            {
                Id = Guid.TryParse((string?)item["id"], out var itemId) ? itemId : Guid.NewGuid(),
                OrderId = order.Id,
                OfferingId = offeringId,
                Quantity = item["quantity"]?.GetValue<int>() ?? 1,
                Action = action,
            });
        }

        return new TmfOrderBundle(order, items);
    }

    /// <summary>Reads one named price of a productOffering resource; absent prices are zero.</summary>
    private static decimal PriceOf(JsonObject resource, string priceName)
    {
        if (resource["productOfferingPrice"] is not JsonArray prices)
        {
            return 0;
        }

        foreach (var node in prices)
        {
            if (node is JsonObject price && (string?)price["name"] == priceName)
            {
                return price["amount"]?.GetValue<decimal>() ?? 0;
            }
        }

        return 0;
    }
}
