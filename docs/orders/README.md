# Orders plugin (ERP.Plugin.Orders)

Orders module for ErpLight: order lifecycle management, sales orders, purchase
orders and fulfillment.

- Module id: `Orders`, class `ERP.Plugin.Orders.OrdersModule`.
- Services: `IOrderService` / `OrderService` (registered in
  `ConfigureServices`).
- Events: see `Events/OrdersEvents.cs` (e.g. `OrderCreatedEvent`), published on
  the host event bus via `IEventPublisher`.
- Persistence: PostgreSQL schema `orders` (org-standard DB, milestone M7);
  created at host startup for plugins implementing `IDataModule`.
- JSON Schema: `OrdersSchemaProvider` (`ISchemaProvider`) serves a draft
  2020-12 document generated from the plugin's EF Core model, so data-entry
  forms validate against the database (milestone M7).
- REST API: read-only minimal-API endpoints under `/api/orders`
  (milestone M9, behind the `Plugin-Orders` policy):
  `GET /api/orders/{orderId}`, `GET /api/orders/by-customer/{customerId}`
  and `GET /api/orders/by-status/{status}` (`IOrderService`, via
  `OrdersApi`); served by the host in the merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.Orders` (GitHub Packages + NuGet.org).
