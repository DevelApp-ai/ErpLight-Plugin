using System.Text.Json.Nodes;
using ERP.Plugin.Telecommunications.Entities;
using Xunit;

namespace ERP.Plugin.Telecommunications.Tests;

/// <summary>
/// TMF-shaped interchange tests (TDS v3.0 section 7.2, milestone M22):
/// the deliberate catalog and ordering interchange over public shapes,
/// the catalog/ordering interchange demo of the M22 exit criteria. The
/// TMF Open API specifications are licensed: vocabulary as design
/// guidance only, no licensed material copied.
/// </summary>
public class TmfInterchangeTests
{
    private static ProductSpecification Specification()
        => new()
        {
            Id = Guid.NewGuid(),
            SpecificationNumber = "SPEC-001",
            Name = "Business fiber",
            Description = "Symmetric fiber access",
            Status = ProductSpecificationStatus.Active,
        };

    private static CatalogCustomer Customer()
        => new(Guid.NewGuid(), "P-100", "Nordic Retail A/S");

    [Fact]
    public void ToOfferingAnchor_MapsTheCatalogAnchor()
    {
        // Arrange
        var service = new TmfInterchangeService();
        var specification = Specification();

        // Act
        var offering = service.ToOfferingAnchor(specification, " OFF-001 ", "Fiber 500/500", 499m, 0m);

        // Assert
        Assert.NotEqual(Guid.Empty, offering.Id);
        Assert.Equal("OFF-001", offering.OfferingNumber);
        Assert.Equal("Fiber 500/500", offering.Name);
        Assert.Equal(specification.Id, offering.SpecificationId);
        Assert.Equal(499m, offering.MonthlyRecurringAmount);
        Assert.Equal(0m, offering.OneTimeAmount);
        Assert.Equal(ProductOfferingStatus.Active, offering.Status);
    }

    [Fact]
    public void ToOfferingAnchor_BlankOfferingNumber_ThrowsArgumentException()
    {
        // Arrange
        var service = new TmfInterchangeService();

        // Act + Assert: ArgumentException carries the parameter name
        // suffix, so the message is asserted with Contains.
        var error = Assert.Throws<ArgumentException>(
            () => service.ToOfferingAnchor(Specification(), "  ", "Fiber 500/500", 499m, 0m));
        Assert.Contains("The offering number is required.", error.Message);
    }

    [Fact]
    public void ToOfferingAnchor_UnnamedSpecification_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = new TmfInterchangeService();
        var specification = new ProductSpecification { Id = Guid.NewGuid(), SpecificationNumber = "SPEC-001" };

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => service.ToOfferingAnchor(specification, "OFF-001", "Fiber 500/500", 499m, 0m));
        Assert.Equal("The specification carries no name.", error.Message);
    }

    [Fact]
    public void ToOrderAnchor_MapsTheOrderAnchor()
    {
        // Arrange
        var service = new TmfInterchangeService();
        var customer = Customer();
        var orderedOn = new DateTime(2026, 12, 17, 10, 30, 0);

        // Act
        var order = service.ToOrderAnchor(customer, " ORD-001 ", orderedOn);

        // Assert
        Assert.NotEqual(Guid.Empty, order.Id);
        Assert.Equal("ORD-001", order.OrderNumber);
        Assert.Equal(customer.PartyId, order.CustomerPartyId);
        Assert.Equal(orderedOn, order.OrderedOn);
        Assert.Equal(ProductOrderStatus.Acknowledged, order.Status);
    }

    [Fact]
    public void ToOrderAnchor_BlankOrderNumber_ThrowsArgumentException()
    {
        // Arrange
        var service = new TmfInterchangeService();

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(
            () => service.ToOrderAnchor(Customer(), "", new DateTime(2026, 12, 17)));
        Assert.Contains("The order number is required.", error.Message);
    }

    [Fact]
    public void ToOrderAnchor_PartylessCustomer_ThrowsInvalidOperationException()
    {
        // Arrange
        var service = new TmfInterchangeService();
        var customer = new CatalogCustomer(Guid.Empty, "P-100", "Nordic Retail A/S");

        // Act + Assert
        var error = Assert.Throws<InvalidOperationException>(
            () => service.ToOrderAnchor(customer, "ORD-001", new DateTime(2026, 12, 17)));
        Assert.Equal("The catalog customer carries no party id.", error.Message);
    }

    [Fact]
    public void ToOrderItemAnchor_InvalidQuantity_ThrowsArgumentException()
    {
        // Arrange
        var service = new TmfInterchangeService();
        var order = service.ToOrderAnchor(Customer(), "ORD-001", new DateTime(2026, 12, 17));
        var offering = service.ToOfferingAnchor(Specification(), "OFF-001", "Fiber 500/500", 499m, 0m);

        // Act + Assert
        var error = Assert.Throws<ArgumentException>(
            () => service.ToOrderItemAnchor(order, offering, 0, ProductOrderItemAction.Add));
        Assert.Contains("The quantity must be one or more.", error.Message);
    }

    [Fact]
    public void EngagedParty_RoundTripsAndToleratesForeignParties()
    {
        // Arrange
        var service = new TmfInterchangeService();
        var customer = Customer();

        // Act: the customer projects to the relatedParty shape and back.
        var engaged = service.ToEngagedParty(customer);
        var roundTrip = service.FromEngagedParty(engaged);

        // Assert: the party number is deliberately never duplicated on
        // the resource: the Party schema stays the source of truth and
        // the party id is the join.
        Assert.Equal(customer.PartyId, roundTrip.PartyId);
        Assert.Equal(customer.Name, roundTrip.Name);
        Assert.Equal(string.Empty, roundTrip.PartyNumber);

        // A foreign relatedParty without an id maps to an unlinked
        // customer instead of throwing.
        var foreign = service.FromEngagedParty(new JsonObject { ["name"] = "Foreign carrier" });
        Assert.Equal(Guid.Empty, foreign.PartyId);
    }

    [Fact]
    public void ToTmfProductOffering_ProjectsThePublicShape()
    {
        // Arrange
        var service = new TmfInterchangeService();
        var specification = Specification();
        var offering = service.ToOfferingAnchor(specification, "OFF-001", "Fiber 500/500", 499m, 0m);

        // Act
        var resource = service.ToTmfProductOffering(offering, specification);

        // Assert: the public shape only, with the module-owned offering
        // number carried explicitly.
        Assert.Equal(offering.Id.ToString(), (string?)resource["id"]);
        Assert.Equal("OFF-001", (string?)resource["offeringNumber"]);
        Assert.Equal("Fiber 500/500", (string?)resource["name"]);
        Assert.Equal("Active", (string?)resource["status"]);
        Assert.True((bool?)resource["isSellable"]);
        Assert.Equal(specification.Id.ToString(), (string?)resource["productSpecification"]?["id"]);
        Assert.Equal("Business fiber", (string?)resource["productSpecification"]?["name"]);
        Assert.Equal(2, ((JsonArray)resource["productOfferingPrice"]!).Count);
    }

    [Fact]
    public void FromTmfProductOffering_RoundTripsEveryModuleOwnedField()
    {
        // Arrange
        var service = new TmfInterchangeService();
        var specification = Specification();
        var offering = service.ToOfferingAnchor(specification, "OFF-001", "Fiber 500/500", 499m, 1200m);

        // Act: the offering projects to the TMF-shaped resource and back.
        var roundTrip = service.FromTmfProductOffering(
            service.ToTmfProductOffering(offering, specification));

        // Assert: every module-owned field survives the round trip.
        Assert.Equal(offering.Id, roundTrip.Id);
        Assert.Equal(offering.OfferingNumber, roundTrip.OfferingNumber);
        Assert.Equal(offering.Name, roundTrip.Name);
        Assert.Equal(offering.SpecificationId, roundTrip.SpecificationId);
        Assert.Equal(offering.MonthlyRecurringAmount, roundTrip.MonthlyRecurringAmount);
        Assert.Equal(offering.OneTimeAmount, roundTrip.OneTimeAmount);
        Assert.Equal(offering.Status, roundTrip.Status);
    }

    [Fact]
    public void ProductOrderInterchange_Demo_RoundTripsCatalogAndOrdering()
    {
        // The M22 exit criterion demo: the TMF-shaped catalog and
        // ordering interchange end to end through the real service:
        // a specification and its offering, a customer order over the
        // offering, the TMF-shaped resources, and back.
        // Arrange
        var service = new TmfInterchangeService();
        var specification = Specification();
        var offering = service.ToOfferingAnchor(specification, "OFF-001", "Fiber 500/500", 499m, 1200m);
        var customer = Customer();
        var orderedOn = new DateTime(2026, 12, 17, 10, 30, 0);
        var order = service.ToOrderAnchor(customer, "ORD-001", orderedOn);
        var firstItem = service.ToOrderItemAnchor(order, offering, 3, ProductOrderItemAction.Add);
        var secondItem = service.ToOrderItemAnchor(order, offering, 1, ProductOrderItemAction.Modify);

        // Act: the order with its items projects to the TMF-shaped
        // productOrder resource and back.
        var roundTrip = service.FromTmfProductOrder(
            service.ToTmfProductOrder(order, new[] { firstItem, secondItem }));

        // Assert: every module-owned field of the order and its items
        // survives the round trip, including the engaged party.
        Assert.Equal(order.Id, roundTrip.Order.Id);
        Assert.Equal(order.OrderNumber, roundTrip.Order.OrderNumber);
        Assert.Equal(customer.PartyId, roundTrip.Order.CustomerPartyId);
        Assert.Equal(orderedOn, roundTrip.Order.OrderedOn);
        Assert.Equal(order.Status, roundTrip.Order.Status);

        Assert.Equal(2, roundTrip.Items.Count);
        Assert.Equal(firstItem.Id, roundTrip.Items[0].Id);
        Assert.Equal(order.Id, roundTrip.Items[0].OrderId);
        Assert.Equal(offering.Id, roundTrip.Items[0].OfferingId);
        Assert.Equal(3, roundTrip.Items[0].Quantity);
        Assert.Equal(ProductOrderItemAction.Add, roundTrip.Items[0].Action);
        Assert.Equal(secondItem.Id, roundTrip.Items[1].Id);
        Assert.Equal(ProductOrderItemAction.Modify, roundTrip.Items[1].Action);
    }

    [Fact]
    public void FromTmfProductOrder_RefusesWrongShapes()
    {
        // Arrange
        var service = new TmfInterchangeService();
        var order = service.ToOrderAnchor(Customer(), "ORD-001", new DateTime(2026, 12, 17));
        var offering = service.ToOfferingAnchor(Specification(), "OFF-001", "Fiber 500/500", 499m, 0m);
        var item = service.ToOrderItemAnchor(order, offering, 1, ProductOrderItemAction.Add);
        var resource = service.ToTmfProductOrder(order, new[] { item });

        // Act + Assert: each wrong shape is refused naming the rule.
        var withoutParty = JsonNode.Parse(resource.ToJsonString())!.AsObject();
        withoutParty.Remove("relatedParty");
        Assert.Equal(
            "The product order resource carries no related party.",
            Assert.Throws<InvalidOperationException>(() => service.FromTmfProductOrder(withoutParty)).Message);

        var withoutItems = JsonNode.Parse(resource.ToJsonString())!.AsObject();
        withoutItems.Remove("orderItem");
        Assert.Equal(
            "The product order resource carries no order items.",
            Assert.Throws<InvalidOperationException>(() => service.FromTmfProductOrder(withoutItems)).Message);

        var unknownState = JsonNode.Parse(resource.ToJsonString())!.AsObject();
        unknownState["state"] = "teleported";
        Assert.Equal(
            "The product order state 'teleported' is unknown.",
            Assert.Throws<InvalidOperationException>(() => service.FromTmfProductOrder(unknownState)).Message);
    }
}
