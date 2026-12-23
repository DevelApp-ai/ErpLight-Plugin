using System.Text.Json.Nodes;
using ERP.Plugin.Travel.Data;
using ERP.Plugin.Travel.Entities;
using ERP.SharedKernel.Contracts;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ERP.Plugin.Travel.Tests;

/// <summary>
/// Data-module tests for the Travel plugin (TDS v3.0 section 7,
/// milestone M23): the module contract, the travel schema mapping
/// and the generated JSON Schema for the SCRDM-shaped booking,
/// touchpoint and leg entities.
/// </summary>
public class TravelDataModuleTests
{
    [Fact]
    public void TravelModule_IsADataModule_WithTravelSchemaAndDbContext()
    {
        // Arrange
        var module = new TravelModule();

        // Act
        var dataModule = Assert.IsAssignableFrom<IDataModule>(module);

        // Assert
        Assert.Equal("travel", dataModule.Schema);
        Assert.Equal(typeof(TravelDbContext), dataModule.DbContextType);
        Assert.Null(dataModule.MigrationsAssembly);
    }

    [Fact]
    public void TravelModule_IdAndVersion_FollowTheModuleTemplate()
    {
        // Arrange
        var module = new TravelModule();

        // Act + Assert
        Assert.Equal("Travel", module.ModuleId);
        Assert.Equal("Travel", module.Module.ToString());
        Assert.Equal("TravelModule", module.Name.ToString());
        Assert.Equal("1.0.0", module.Version.ToString());
    }

    [Fact]
    public void TravelDbContext_UsesTravelDefaultSchema()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.Equal("travel", context.Model.GetDefaultSchema());
    }

    [Fact]
    public void TravelDbContext_MapsAllModuleEntities()
    {
        // Arrange
        using var context = NewContext();

        // Act + Assert
        Assert.NotNull(context.Model.FindEntityType(typeof(TravelBooking)));
        Assert.NotNull(context.Model.FindEntityType(typeof(Touchpoint)));
        Assert.NotNull(context.Model.FindEntityType(typeof(BookingLeg)));
    }

    [Fact]
    public void TravelDbContext_KeepsUniqueBusinessNumbersAndLogicalRefs()
    {
        // Arrange
        using var context = NewContext();

        // Act
        var booking = context.Model.FindEntityType(typeof(TravelBooking))!;
        var touchpoint = context.Model.FindEntityType(typeof(Touchpoint))!;
        var leg = context.Model.FindEntityType(typeof(BookingLeg))!;

        // Assert: the business keys are unique, and the only
        // schema-internal FKs are the leg to its booking and to its from
        // and to touchpoints.
        foreach (var (entityType, numberProperty) in new[]
                 {
                     (booking, nameof(TravelBooking.BookingNumber)),
                     (touchpoint, nameof(Touchpoint.TouchpointNumber))
                 })
        {
            var numberIndex = entityType.GetIndexes()
                .Single(index => index.Properties.Single().Name == numberProperty);
            Assert.True(numberIndex.IsUnique);
        }

        var legFks = leg.GetForeignKeys().ToList();
        Assert.Equal(3, legFks.Count);
        Assert.All(legFks, fk => Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior));
        var bookingFk = legFks.Single(fk => fk.Properties.Single().Name == nameof(BookingLeg.BookingId));
        var fromFk = legFks.Single(fk => fk.Properties.Single().Name == nameof(BookingLeg.FromTouchpointId));
        var toFk = legFks.Single(fk => fk.Properties.Single().Name == nameof(BookingLeg.ToTouchpointId));
        Assert.Equal(typeof(TravelBooking), bookingFk.PrincipalEntityType.ClrType);
        Assert.Equal(typeof(Touchpoint), fromFk.PrincipalEntityType.ClrType);
        Assert.Equal(typeof(Touchpoint), toFk.PrincipalEntityType.ClrType);

        // The traveling customer party reference stays logical: no FK
        // crosses the schema boundary.
        Assert.Empty(booking.GetForeignKeys());
        Assert.Empty(touchpoint.GetForeignKeys());
    }

    [Fact]
    public void TravelSchemaProvider_ExposesTravelModuleSchema()
    {
        // Arrange
        var provider = new TravelSchemaProvider();

        // Act
        var schema = (JsonObject)JsonNode.Parse(provider.GetSchema())!;

        // Assert
        Assert.Equal("Travel", provider.Module);
        Assert.Equal("https://json-schema.org/draft/2020-12/schema", (string?)schema["$schema"]);
        Assert.Equal("Travel module schema", (string?)schema["title"]);

        var defs = (JsonObject)schema["$defs"]!;
        foreach (var entityName in new[]
                 {
                     "TravelBooking", "Touchpoint", "BookingLeg"
                 })
        {
            Assert.True(defs.ContainsKey(entityName), $"$defs should contain {entityName}");
        }
    }

    [Fact]
    public void TravelSchema_MirrorsRequiredAndConstraints()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new TravelSchemaProvider().GetSchema())!;

        // Act
        var booking = Definition(schema, "TravelBooking");
        var bookingRequired = (JsonArray)booking["required"]!;
        var touchpoint = Definition(schema, "Touchpoint");
        var touchpointProperties = Properties(touchpoint);
        var touchpointRequired = (JsonArray)touchpoint["required"]!;

        // Assert
        Assert.Contains("BookingNumber", bookingRequired.Select(node => (string?)node));
        Assert.Contains("TouchpointNumber", touchpointRequired.Select(node => (string?)node));
        Assert.Contains("Name", touchpointRequired.Select(node => (string?)node));

        var bookingNumber = (JsonObject)Properties(booking)["BookingNumber"]!;
        Assert.Equal("string", (string?)bookingNumber["type"]);
        Assert.Equal(32, (int?)bookingNumber["maxLength"]);

        var touchpointNumber = (JsonObject)touchpointProperties["TouchpointNumber"]!;
        Assert.Equal(32, (int?)touchpointNumber["maxLength"]);

        var countryCode = (JsonObject)touchpointProperties["CountryCode"]!;
        Assert.Equal("string", (string?)countryCode["type"]);
        Assert.Equal(2, (int?)countryCode["maxLength"]);

        // Enums map to string + enum arrays.
        var bookingStatus = (JsonObject)Properties(booking)["Status"]!;
        var statusValues = (JsonArray)bookingStatus["enum"]!;
        Assert.Contains("Requested", statusValues.Select(node => (string?)node));
        Assert.Contains("Confirmed", statusValues.Select(node => (string?)node));
        Assert.Contains("Cancelled", statusValues.Select(node => (string?)node));

        var kind = (JsonObject)touchpointProperties["Kind"]!;
        var kindValues = (JsonArray)kind["enum"]!;
        Assert.Contains("Station", kindValues.Select(node => (string?)node));
        Assert.Contains("Airport", kindValues.Select(node => (string?)node));
        Assert.Contains("Port", kindValues.Select(node => (string?)node));
        Assert.Contains("Warehouse", kindValues.Select(node => (string?)node));
    }

    [Fact]
    public void TravelSchema_AnnotatesLogicalReferences()
    {
        // Arrange
        var schema = (JsonObject)JsonNode.Parse(new TravelSchemaProvider().GetSchema())!;

        // Act
        var leg = Properties(Definition(schema, "BookingLeg"));
        var booking = Properties(Definition(schema, "TravelBooking"));

        // Assert: the declared FKs (leg to its booking and to its from and
        // to touchpoints) carry the generated description; the logical
        // cross-schema ref (the traveling customer party) is a plain Guid
        // without an FK description.
        var legBookingId = (JsonObject)leg["BookingId"]!;
        Assert.Contains("Foreign key", (string?)legBookingId["description"]);
        Assert.Equal("string", (string?)legBookingId["type"]);
        Assert.Equal("uuid", (string?)legBookingId["format"]);

        var legFromId = (JsonObject)leg["FromTouchpointId"]!;
        Assert.Contains("Foreign key", (string?)legFromId["description"]);
        var legToId = (JsonObject)leg["ToTouchpointId"]!;
        Assert.Contains("Foreign key", (string?)legToId["description"]);

        var customerPartyId = (JsonObject)booking["CustomerPartyId"]!;
        Assert.Null((string?)customerPartyId["description"]);
        Assert.Equal("uuid", (string?)customerPartyId["format"]);
    }

    [Fact]
    public void TravelModule_IsAPluginModuleWithCapabilities()
    {
        // Arrange
        var module = new TravelModule();

        // Act + Assert: the module template (TDS v3.0 section 7.1) needs
        // the M8 data module and the M9 endpoint contributor capabilities.
        Assert.IsAssignableFrom<IPluginModule>(module);
        Assert.IsAssignableFrom<INavigationProvider>(module);
        Assert.IsAssignableFrom<IDataModule>(module);
        Assert.IsAssignableFrom<IEndpointContributor>(module);
    }

    private static TravelDbContext NewContext()
        => new(
            new DbContextOptionsBuilder<TravelDbContext>()
                .UseNpgsql("Host=localhost;Database=erplight")
                .Options);

    private static JsonObject Definition(JsonObject schema, string entityName)
        => (JsonObject)((JsonObject)schema["$defs"]!)[entityName]!;

    private static JsonObject Properties(JsonObject definition)
        => (JsonObject)definition["properties"]!;
}
