# Products plugin (ERP.Plugin.Products)

Products catalog module for ErpLight: product catalog management, categories,
brands and specifications.

- Module id: `Products`, class `ERP.Plugin.Products.ProductsModule`.
- Services: `IProductCatalogService` / `ProductCatalogService` (registered in
  `ConfigureServices`).
- Events: see `Events/ProductsEvents.cs` (e.g. `ProductCatalogCreatedEvent`),
  published on the host event bus via `IEventPublisher`.
- Persistence: PostgreSQL schema `products` (org-standard DB, milestone M7);
  created at host startup for plugins implementing `IDataModule`.
- JSON Schema: `ProductsSchemaProvider` (`ISchemaProvider`) serves a draft
  2020-12 document generated from the plugin's EF Core model, so data-entry
  forms validate against the database (milestone M7).
- REST API: read-only minimal-API endpoints under `/api/products`
  (milestone M9, behind the `Plugin-Products` policy):
  `GET /api/products/{productId}` and `GET /api/products/by-category/{category}`
  (`IProductCatalogService`), plus `GET /api/products/categories` and
  `GET /api/products/brands` (products schema, via `ProductsApi`); served
  by the host in the merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.Products` (GitHub Packages + NuGet.org).
