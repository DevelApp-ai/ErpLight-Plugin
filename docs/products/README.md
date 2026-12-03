# Products plugin (ERP.Plugin.Products)

Products catalog module for ErpLight: product catalog management, categories,
brands and specifications.

- Module id: `Products`, class `ERP.Plugin.Products.ProductsModule`.
- Services: `IProductCatalogService` / `ProductCatalogService` (registered in
  `ConfigureServices`).
- Events: see `Events/ProductsEvents.cs` (e.g. `ProductCatalogCreatedEvent`),
  published on the host event bus via `IEventPublisher`.
- Persistence: PostgreSQL schema `products` (org-standard DB, milestone M4);
  migrated at host startup for plugins implementing `IDataModule`.

Package: `DevelApp.ErpLight.Plugin.Products` (GitHub Packages + NuGet.org).
