# Telecommunications plugin (ERP.Plugin.Telecommunications)

Telecommunications module for ErpLight: the TMF-shaped product catalog
and product ordering model with the TM Forum Open API vocabulary as
design guidance only (public entity and field names, no licensed
material copied; licensing deferred, the same posture as ISO 20022 in
M20 and FHIR in M21). Industry module (TDS v3.0 sections 7.2 and 7,
milestone M22): the first of the two M22 modules.

- Module id: `Telecommunications`, class
  `ERP.Plugin.Telecommunications.TelecommunicationsModule`.
- Services: `TmfInterchangeService` (pure domain singleton, no
  persistence): maps catalog and ordering anchors to the TMF-shaped
  public shapes both ways (productOffering, productOrder with its
  items, the engaged party); the party number is deliberately never
  duplicated on the resources, the Party schema stays the source of
  truth and the party id is the join. Registered in
  `ConfigureServices` alongside `TelecommunicationsDbContext` and
  `TelecommunicationsSchemaProvider`.
- Persistence: PostgreSQL schema `telecommunications` (org-standard
  DB, milestone M8 pattern); created at host startup for plugins
  implementing `IDataModule` (EnsureCreated until plugin migrations
  land with the persistence hardening pass).
- Model: `ProductSpecification` (unique SpecificationNumber, name,
  description, Draft/Active/Retired lifecycle), `ProductOffering`
  (unique OfferingNumber, specification FK Restrict, monthly
  recurring + one-time amounts, Active/Inactive/Retired lifecycle),
  `ProductOrder` (unique OrderNumber, customer party as a logical
  ref to the Party schema, ordered day, Acknowledged/InProgress/
  Completed/Cancelled/Rejected lifecycle) and `ProductOrderItem`
  (order FK Restrict, offering FK Restrict, quantity, Add/Modify/
  Remove action). Cross-plugin references are logical Guids, never
  FKs across schemas.
- JSON Schema: `TelecommunicationsSchemaProvider` (`ISchemaProvider`)
  serves a draft 2020-12 document generated from the plugin's EF Core
  model, so data-entry forms validate against the database (milestone
  M8 pattern).
- REST API: read-only minimal-API endpoints under
  `/api/telecommunications` (milestone M9 pattern, behind the
  `Plugin-Telecommunications` policy):
  `GET /api/telecommunications/product-specifications`,
  `GET /api/telecommunications/product-specifications/{specificationId}`,
  `GET /api/telecommunications/product-offerings`,
  `GET /api/telecommunications/product-offerings/{offeringId}`,
  `GET /api/telecommunications/product-orders`,
  `GET /api/telecommunications/product-orders/{orderId}` and
  `GET /api/telecommunications/product-orders/{orderId}/items`
  (telecommunications schema, via `TelecommunicationsApi`); served by
  the host in the merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.Telecommunications` (GitHub
Packages + NuGet.org).
