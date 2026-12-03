# Orders plugin (ERP.Plugin.Orders)

Orders module for ErpLight: order lifecycle management, sales orders, purchase
orders and fulfillment.

- Module id: `Orders`, class `ERP.Plugin.Orders.OrdersModule`.
- Services: `IOrderService` / `OrderService` (registered in `ConfigureServices`).
- Events: see `Events/OrdersEvents.cs` (e.g. `OrderCreatedEvent`), published on
  the host event bus via `IEventPublisher`.
- Persistence: PostgreSQL schema `orders` (org-standard DB, milestone M4);
  migrated at host startup for plugins implementing `IDataModule`.

Package: `DevelApp.ErpLight.Plugin.Orders` (GitHub Packages + NuGet.org).
