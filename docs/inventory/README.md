# Inventory plugin (ERP.Plugin.Inventory)

Inventory module for ErpLight: stock tracking, shipments, product quantities
and low-stock alerts.

- Module id: `Inventory`, class `ERP.Plugin.Inventory.InventoryModule`.
- Services: `IInventoryService` / `InventoryService` (registered in
  `ConfigureServices`).
- Events: see `Events/InventoryEvents.cs` (e.g. `LowStockAlertEvent`), published
  on the host event bus via `IEventPublisher`.
- Persistence: PostgreSQL schema `inventory` (org-standard DB, milestone M8);
  created at host startup for plugins implementing `IDataModule`
  (EnsureCreated until plugin migrations land with the persistence hardening
  pass).
- JSON Schema: `InventorySchemaProvider` (`ISchemaProvider`) serves a draft
  2020-12 document generated from the plugin's EF Core model, so data-entry
  forms validate against the database (milestone M8).
- REST API: read-only minimal-API endpoints under `/api/inventory`
  (milestone M9, behind the `Plugin-Inventory` policy):
  `GET /api/inventory/products`,
  `GET /api/inventory/products/{productId}` and
  `GET /api/inventory/low-stock` (`IInventoryService`, via
  `InventoryApi`); served by the host in the merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.Inventory` (GitHub Packages + NuGet.org).
