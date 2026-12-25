using System.Globalization;
using System.Text.Json.Nodes;
using ERP.Plugin.ECommerce.Entities;
using Xunit;

namespace ERP.Plugin.ECommerce.Tests;

/// <summary>
/// UN/CEFACT-shaped interchange tests (TDS v3.0 section 7.2,
/// milestone M23): the deliberate catalog and ordering interchange
/// over the public cross-industry profile shapes, with every GTIN
/// and GLN validated through the built-in code lists, the GTIN/GLN
/// catalog demo of the M23 exit criteria. The UN/CEFACT profiles
/// are freely available material used as design guidance only, and
/// only the public GS1 key structures are exercised: no licensed
/// material, no conformance claimed.
/// </summary>
public class UcefactInterchangeTests
{
    private static UcefactInterchangeService Service()
        => new(new Gs1CodeListService());

    private static JsonObject OrderResource(UcefactInterchangeService service)
    {
        var item = service.ToCatalogItemAnchor("ITEM-001", "5901234123457", "Coffee beans", "Arabica");
        var supplier = service.ToTradingPartyAnchor("5450100000014", "Nordic Roast A/S", Guid.NewGuid());
        var buyer = service.ToTradingPartyAnchor("5719876000100", "Baltic Retail Oy", Guid.NewGuid());
        var order = service.ToOrderAnchor(buyer, supplier, "ORD-2001", new DateTime(2026, 12, 23, 11, 45, 0));
        var line = service.ToOrderItemAnchor(order, item, 3, 12.50m);
        return service.ToUcefactOrder(order, buyer, supplier, new[] { line }, new[] { item });
    }

    [Fact]
    public void ToCatalogItemAnchor_MapsTheCatalogAnchor()
    {
        // Arrange
        var service = Service();

        // Act
        var item = service.ToCatalogItemAnchor(
            " ITEM-001 ", " 5901234123457 ", " Coffee beans ", " Arabica ");

        // Assert: the keys are trimmed and validated through the
        // built-in code lists.
        Assert.NotEqual(Guid.Empty, item.Id);
        Assert.Equal("ITEM-001", item.ItemNumber);
        Assert.Equal("5901234123457", item.Gtin);
        Assert.Equal("Coffee beans", item.Name);
        Assert.Equal("Arabica", item.Description);
        Assert.Equal(CatalogItemStatus.Active, item.Status);
    }

    [Fact]
    public void ToCatalogItemAnchor_BlankItemNumber_ThrowsArgumentException()
    {
        // Arrange
        var service = Service();

        // Act + Assert: ArgumentException carries the parameter name
        // suffix, so the message is asserted with Contains.
        var error = Assert.Throws<ArgumentException>(
            () => service.ToCatalogItemAnchor("  ", "5901234123457", "Coffee beans", "Arabica"));
        Assert.Contains("The item number is required.", error.Message);
    }

    [Fact]
    public void ToCatalogItemAnchor_InvalidGtinCheckDigit_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = Service();

        // Act + Assert: the code-list contract names the violated
        // rule for a well-formed key with a bad check digit.
        var error = Assert.Throws<InvalidOperationException>(
            () => service.ToCatalogItemAnchor("ITEM-001", "5901234123458", "Coffee beans", "Arabica"));
        Assert.Equal("The GTIN check digit is invalid.", error.Message);
    }

    [Fact]
    public void ToTradingPartyAnchor_MapsTheTradingPartyAnchor()
    {
        // Arrange
        var service = Service();
        var partyId = Guid.NewGuid();

        // Act
        var supplier = service.ToTradingPartyAnchor(" 5450100000014 ", " Nordic Roast A/S ", partyId);

        // Assert
        Assert.NotEqual(Guid.Empty, supplier.Id);
        Assert.Equal("5450100000014", supplier.PartyGln);
        Assert.Equal("Nordic Roast A/S", supplier.Name);
        Assert.Equal(partyId, supplier.PartyId);
        Assert.Equal(TradingPartyStatus.Active, supplier.Status);
    }

    [Fact]
    public void ToTradingPartyAnchor_WrongGlnLength_ThrowsArgumentException()
    {
        // Arrange
        var service = Service();

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(
            () => service.ToTradingPartyAnchor("545010000001", "Nordic Roast A/S", Guid.NewGuid()));
        Assert.Contains("The GLN length must be exactly 13 digits.", error.Message);
    }

    [Fact]
    public void ToTradingPartyAnchor_PartylessTradingParty_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = Service();

        // Act + Assert: the trading party anchors on the Party
        // schema, so a partyless anchor is refused.
        var error = Assert.Throws<InvalidOperationException>(
            () => service.ToTradingPartyAnchor("5450100000014", "Nordic Roast A/S", Guid.Empty));
        Assert.Equal("The trading party carries no party id.", error.Message);
    }

    [Fact]
    public void ToOrderAnchor_BlankOrderNumber_ThrowsArgumentException()
    {
        // Arrange
        var service = Service();
        var supplier = service.ToTradingPartyAnchor("5450100000014", "Nordic Roast A/S", Guid.NewGuid());
        var buyer = service.ToTradingPartyAnchor("5719876000100", "Baltic Retail Oy", Guid.NewGuid());

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(
            () => service.ToOrderAnchor(buyer, supplier, "", new DateTime(2026, 12, 23)));
        Assert.Contains("The order number is required.", error.Message);
    }

    [Fact]
    public void ToOrderItemAnchor_InvalidQuantity_ThrowsArgumentException()
    {
        // Arrange
        var service = Service();
        var item = service.ToCatalogItemAnchor("ITEM-001", "5901234123457", "Coffee beans", "Arabica");
        var supplier = service.ToTradingPartyAnchor("5450100000014", "Nordic Roast A/S", Guid.NewGuid());
        var buyer = service.ToTradingPartyAnchor("5719876000100", "Baltic Retail Oy", Guid.NewGuid());
        var order = service.ToOrderAnchor(buyer, supplier, "ORD-2001", new DateTime(2026, 12, 23));

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(
            () => service.ToOrderItemAnchor(order, item, 0, 12.50m));
        Assert.Contains("The quantity must be one or more.", error.Message);
    }

    [Fact]
    public void CatalogLine_RoundTripsAndToleratesUnlinkedSuppliers()
    {
        // Arrange
        var service = Service();
        var item = service.ToCatalogItemAnchor("ITEM-001", "5901234123457", "Coffee beans", "Arabica");
        var supplier = service.ToTradingPartyAnchor("5450100000014", "Nordic Roast A/S", Guid.NewGuid());

        // Act: the catalog line projects to the profile-shaped
        // resource and back.
        var roundTrip = service.FromUcefactCatalogLine(
            service.ToUcefactCatalogLine(item, supplier));

        // Assert: every module-owned field of the item and its
        // supplier survives the round trip.
        Assert.Equal(item.Id, roundTrip.Item.Id);
        Assert.Equal(item.ItemNumber, roundTrip.Item.ItemNumber);
        Assert.Equal(item.Gtin, roundTrip.Item.Gtin);
        Assert.Equal(item.Name, roundTrip.Item.Name);
        Assert.Equal(item.Description, roundTrip.Item.Description);
        Assert.Equal(item.Status, roundTrip.Item.Status);
        Assert.Equal(supplier.Id, roundTrip.Supplier.Id);
        Assert.Equal(supplier.PartyGln, roundTrip.Supplier.PartyGln);
        Assert.Equal(supplier.Name, roundTrip.Supplier.Name);
        Assert.Equal(supplier.PartyId, roundTrip.Supplier.PartyId);

        // A foreign supplier without a party id maps to an unlinked
        // supplier instead of throwing: the Party schema stays the
        // source of truth and the party id is the join.
        var resource = service.ToUcefactCatalogLine(item, supplier);
        var foreign = JsonNode.Parse(resource.ToJsonString())!.AsObject();
        ((JsonObject)foreign["supplier"]!).Remove("partyId");
        var unlinked = service.FromUcefactCatalogLine(foreign);
        Assert.Equal(Guid.Empty, unlinked.Supplier.PartyId);
        Assert.Equal(supplier.PartyGln, unlinked.Supplier.PartyGln);
    }

    [Fact]
    public void ToUcefactCatalogLine_ProjectsThePublicShape()
    {
        // Arrange
        var service = Service();
        var item = service.ToCatalogItemAnchor("ITEM-001", "5901234123457", "Coffee beans", "Arabica");
        var supplier = service.ToTradingPartyAnchor("5450100000014", "Nordic Roast A/S", Guid.NewGuid());

        // Act
        var line = service.ToUcefactCatalogLine(item, supplier);

        // Assert: the public shape only, GTIN and GLN validated
        // through the built-in code lists, with the module-owned
        // item number carried explicitly.
        Assert.Equal(item.Id.ToString(), (string?)line["id"]);
        Assert.Equal("ITEM-001", (string?)line["itemNumber"]);
        Assert.Equal("5901234123457", (string?)line["gtin"]);
        Assert.Equal("Coffee beans", (string?)line["name"]);
        Assert.Equal("Active", (string?)line["status"]);
        Assert.Equal(supplier.Id.ToString(), (string?)line["supplier"]?["id"]);
        Assert.Equal("5450100000014", (string?)line["supplier"]?["gln"]);
        Assert.Equal("Nordic Roast A/S", (string?)line["supplier"]?["name"]);
        Assert.Equal("TradingParty", (string?)line["supplier"]?["referredType"]);
    }

    [Fact]
    public void CatalogInterchange_Demo_RoundTripsCatalogAndOrdering()
    {
        // The M23 exit criterion demo: the GTIN/GLN catalog and
        // ordering interchange end to end through the real service:
        // a GS1-identified catalog with its GLN-identified supplier,
        // a commerce order between two GLN-identified trading
        // parties, the UN/CEFACT profile-shaped resources, and back.
        // Arrange
        var service = Service();
        var coffee = service.ToCatalogItemAnchor("ITEM-001", "5901234123457", "Coffee beans", "Arabica");
        var chocolate = service.ToCatalogItemAnchor("ITEM-002", "4006381333931", "Chocolate bar", "Dark");
        var supplier = service.ToTradingPartyAnchor("5450100000014", "Nordic Roast A/S", Guid.NewGuid());
        var buyer = service.ToTradingPartyAnchor("5719876000100", "Baltic Retail Oy", Guid.NewGuid());
        var orderedOn = new DateTime(2026, 12, 23, 11, 45, 0);
        var order = service.ToOrderAnchor(buyer, supplier, "ORD-2001", orderedOn);
        var coffeeLine = service.ToOrderItemAnchor(order, coffee, 3, 12.50m);
        var chocolateLine = service.ToOrderItemAnchor(order, chocolate, 1, 9.99m);

        // Act: the catalog line and the order with its lines project
        // to the UN/CEFACT profile-shaped resources and back.
        var catalogRoundTrip = service.FromUcefactCatalogLine(
            service.ToUcefactCatalogLine(coffee, supplier));
        var orderRoundTrip = service.FromUcefactOrder(service.ToUcefactOrder(
            order, buyer, supplier, new[] { coffeeLine, chocolateLine }, new[] { coffee, chocolate }));

        // Assert: every module-owned field of the catalog line
        // survives the round trip, GTIN and GLN whole.
        Assert.Equal(coffee.Id, catalogRoundTrip.Item.Id);
        Assert.Equal(coffee.Gtin, catalogRoundTrip.Item.Gtin);
        Assert.Equal(supplier.PartyGln, catalogRoundTrip.Supplier.PartyGln);
        Assert.Equal(supplier.PartyId, catalogRoundTrip.Supplier.PartyId);

        // Assert: every module-owned field of the order and its
        // lines survives the round trip, buyer and seller GLNs
        // whole.
        Assert.Equal(order.Id, orderRoundTrip.Order.Id);
        Assert.Equal(order.OrderNumber, orderRoundTrip.Order.OrderNumber);
        Assert.Equal(buyer.Id, orderRoundTrip.Order.BuyerTradingPartyId);
        Assert.Equal(supplier.Id, orderRoundTrip.Order.SellerTradingPartyId);
        Assert.Equal(orderedOn, orderRoundTrip.Order.OrderedOn);
        Assert.Equal(order.Status, orderRoundTrip.Order.Status);

        Assert.Equal(2, orderRoundTrip.Items.Count);
        Assert.Equal(coffeeLine.Id, orderRoundTrip.Items[0].Id);
        Assert.Equal(order.Id, orderRoundTrip.Items[0].OrderId);
        Assert.Equal(coffee.Id, orderRoundTrip.Items[0].CatalogItemId);
        Assert.Equal(3, orderRoundTrip.Items[0].Quantity);
        Assert.Equal(12.50m, orderRoundTrip.Items[0].UnitPrice);
        Assert.Equal(chocolateLine.Id, orderRoundTrip.Items[1].Id);
        Assert.Equal(chocolate.Id, orderRoundTrip.Items[1].CatalogItemId);
        Assert.Equal(1, orderRoundTrip.Items[1].Quantity);
        Assert.Equal(9.99m, orderRoundTrip.Items[1].UnitPrice);
    }

    [Fact]
    public void FromUcefactOrder_RefusesWrongShapes()
    {
        // Arrange
        var service = Service();
        var resource = OrderResource(service);

        // Act + Assert: each wrong shape is refused naming the rule.
        var withoutBuyer = JsonNode.Parse(resource.ToJsonString())!.AsObject();
        withoutBuyer.Remove("buyer");
        Assert.Equal(
            "The commerce order resource carries no buyer.",
            Assert.Throws<InvalidOperationException>(() => service.FromUcefactOrder(withoutBuyer)).Message);

        var withoutLines = JsonNode.Parse(resource.ToJsonString())!.AsObject();
        withoutLines.Remove("orderLine");
        Assert.Equal(
            "The commerce order resource carries no order lines.",
            Assert.Throws<InvalidOperationException>(() => service.FromUcefactOrder(withoutLines)).Message);

        var unknownState = JsonNode.Parse(resource.ToJsonString())!.AsObject();
        unknownState["state"] = "teleported";
        Assert.Equal(
            "The commerce order state 'teleported' is unknown.",
            Assert.Throws<InvalidOperationException>(() => service.FromUcefactOrder(unknownState)).Message);
    }

    [Fact]
    public void OrderInterchange_KeepsTheInvariantWireShapeUnderANonInvariantLocale()
    {
        // Found by the z13-a Windows lane (da-DK regional settings): the
        // order date must serialize with the invariant culture, or the
        // locale's time separator leaks into the resource (11.45.00 under
        // Danish settings) and the invariant parse refuses the round trip
        // on every machine outside en-US.
        // Arrange
        var service = Service();
        var previous = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");

            // Act + Assert: under a locale whose time separator is not ":",
            // the resource keeps the invariant wire shape and the order
            // round trip still carries the ordered date whole.
            var resource = OrderResource(service);
            Assert.Equal("2026-12-23T11:45:00", (string?)resource["orderDate"]);
            var roundTrip = service.FromUcefactOrder(resource);
            Assert.Equal(new DateTime(2026, 12, 23, 11, 45, 0), roundTrip.Order.OrderedOn);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
