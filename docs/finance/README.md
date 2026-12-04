# Finance plugin (ERP.Plugin.Finance)

Finance module for ErpLight: invoice management, payment processing and
financial reporting.

- Module id: `Finance`, class `ERP.Plugin.Finance.FinanceModule`.
- Services: `IInvoiceService` / `InvoiceService` (registered in
  `ConfigureServices`).
- Events: see `Events/FinanceEvents.cs` (published on the host event bus via
  `IEventPublisher`).
- Persistence: PostgreSQL schema `finance` (org-standard DB, milestone M8);
  created at host startup for plugins implementing `IDataModule`
  (EnsureCreated until plugin migrations land with the persistence hardening
  pass).
- JSON Schema: `FinanceSchemaProvider` (`ISchemaProvider`) serves a draft
  2020-12 document generated from the plugin's EF Core model, so data-entry
  forms validate against the database (milestone M8).

Package: `DevelApp.ErpLight.Plugin.Finance` (GitHub Packages + NuGet.org).
