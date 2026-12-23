# Travel plugin (ERP.Plugin.Travel)

Travel module for ErpLight: the SCRDM-shaped touchpoints for
bookings and supply chain itineraries. Industry module (TDS v3.0
sections 7.2 and 7, milestone M23): the second of the two M23
modules. The SCRDM touchpoint vocabulary is used as public design
guidance only: no licensed material is copied and no certified
conformance is claimed, the same posture as the GS1 code lists of
part 1, ISO 20022 (M20), FHIR (M21) and TMF (M22). The industry
models arrive later with the specific industries; this module ships
the ways of working first.

- Module id: `Travel`, class
  `ERP.Plugin.Travel.TravelModule`.
- Services: `ItineraryService` (pure domain singleton, no
  persistence): the booking, touchpoint and leg anchor mapping plus
  the itinerary validation rules: the legs must belong to the
  booking, the sequences must be strictly increasing, and each leg
  must continue where the previous leg ended (leg continuity);
  refusals are `InvalidOperationException` naming the violated
  rule, and a blank or invalid business value is an
  `ArgumentException`. The country code is a plain two-letter
  public shape (trimmed and uppercased; no ISO 3166 table copied,
  no conformance claimed). Registered in `ConfigureServices`
  alongside `TravelDbContext` and `TravelSchemaProvider`.
- Persistence: PostgreSQL schema `travel` (org-standard DB,
  milestone M8 pattern); created at host startup for plugins
  implementing `IDataModule` (EnsureCreated until plugin migrations
  land with the persistence hardening pass).
- Model: `TravelBooking` (unique BookingNumber, logical ref to the
  Party schema for the traveling customer organization,
  Requested/Confirmed/Completed/Cancelled lifecycle),
  `Touchpoint` (unique TouchpointNumber, name,
  Station/Airport/Port/Warehouse kind, two-letter country code) and
  `BookingLeg` (Restrict FKs to its booking and its from and to
  touchpoints, sequence, departure and arrival times).
  Cross-plugin references are logical Guids, never FKs across
  schemas.
- JSON Schema: `TravelSchemaProvider` (`ISchemaProvider`) serves a
  draft 2020-12 document generated from the plugin's EF Core model,
  so data-entry forms validate against the database (milestone M8
  pattern).
- REST API: read-only minimal-API endpoints under `/api/travel`
  (milestone M9 pattern, behind the `Plugin-Travel` policy):
  `GET /api/travel/travel-bookings`,
  `GET /api/travel/travel-bookings/{bookingId}`,
  `GET /api/travel/travel-bookings/{bookingId}/legs`,
  `GET /api/travel/touchpoints` and
  `GET /api/travel/touchpoints/{touchpointId}`
  (travel schema, via `TravelApi`); served by the host in the
  merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.Travel` (GitHub Packages +
NuGet.org).
