# Inventory plugin (ERP.Plugin.Inventory)

Inventory module for ErpLight: stock tracking, product quantities and low-stock
alerts.

- Module id: `Inventory`, class `ERP.Plugin.Inventory.InventoryModule`.
- Services: `IInventoryService` / `InventoryService` (registered in
  `ConfigureServices`).
- Events: see `Events/InventoryEvents.cs` (e.g. `LowStockAlertEvent`), published
  on the host event bus via `IEventPublisher`.
- Persistence: PostgreSQL schema `inventory` (org-standard DB, milestone M4);
  migrated at host startup for plugins implementing `IDataModule`.

Package: `DevelApp.ErpLight.Plugin.Inventory` (GitHub Packages + NuGet.org).
