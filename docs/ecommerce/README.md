# E-Commerce plugin (ERP.Plugin.ECommerce)

E-Commerce module for ErpLight: the GS1 GTIN/GLN code sets as built-in
code lists and the UN/CEFACT cross-industry profile-shaped catalog
and order anchors. Industry module (TDS v3.0 sections 7.2 and 7,
milestone M23): the first of the two M23 modules. Only the public
GS1 key structures and the public check-digit algorithm are used: no
licensed GS1 material is copied and no certified conformance is
claimed; the UN/CEFACT cross-industry profiles anchor the
catalog/order interchange as freely available design guidance, the
same posture as ISO 20022 (M20), FHIR (M21) and TMF (M22). The
industry models arrive later with the specific industries; this
module ships the ways of working first.

- Module id: `ECommerce`, class
  `ERP.Plugin.ECommerce.ECommerceModule`.
- Services: `Gs1CodeListService` (pure domain singleton, no
  persistence): the built-in code lists, validating GTIN-8/12/13/14
  and GLN-13 keys with the public GS1 check-digit algorithm
  (malformed keys are `ArgumentException`, an invalid check digit is
  an `InvalidOperationException` naming the violated rule), and
  `UcefactInterchangeService` (pure domain singleton over the code
  lists, no persistence): the UN/CEFACT catalog/order interchange
  (part 2 of this milestone), mapping catalog lines and commerce
  orders with their lines to the public cross-industry profile
  shapes both ways, every GTIN and GLN validated through the code
  lists (mapping refusals are `InvalidOperationException` naming
  the violated rule). Registered in `ConfigureServices` alongside
  `ECommerceDbContext` and `ECommerceSchemaProvider`.
- Persistence: PostgreSQL schema `ecommerce` (org-standard DB,
  milestone M8 pattern); created at host startup for plugins
  implementing `IDataModule` (EnsureCreated until plugin migrations
  land with the persistence hardening pass).
- Model: `CatalogItem` (unique ItemNumber, GTIN, name, Draft/Active/
  Retired lifecycle), `TradingParty` (unique GLN as the business
  key, name, logical ref to the Party schema for the trading
  organization, Active/Inactive/Retired lifecycle), `CommerceOrder`
  (unique OrderNumber, Restrict FKs to its buyer and seller trading
  parties, ordered day, Acknowledged/InProgress/Completed/Cancelled/
  Rejected lifecycle) and `CommerceOrderItem` (Restrict FKs to its
  order and catalog item, quantity, unit price). Cross-plugin
  references are logical Guids, never FKs across schemas.
- JSON Schema: `ECommerceSchemaProvider` (`ISchemaProvider`) serves a
  draft 2020-12 document generated from the plugin's EF Core model,
  so data-entry forms validate against the database (milestone M8
  pattern).
- REST API: read-only minimal-API endpoints under `/api/ecommerce`
  (milestone M9 pattern, behind the `Plugin-ECommerce` policy):
  `GET /api/ecommerce/catalog-items`,
  `GET /api/ecommerce/catalog-items/{itemId}`,
  `GET /api/ecommerce/trading-parties`,
  `GET /api/ecommerce/trading-parties/{partyId}`,
  `GET /api/ecommerce/commerce-orders`,
  `GET /api/ecommerce/commerce-orders/{orderId}` and
  `GET /api/ecommerce/commerce-orders/{orderId}/items`
  (ecommerce schema, via `ECommerceApi`); served by the host in the
  merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.ECommerce` (GitHub Packages +
NuGet.org).
