# Finance plugin (ERP.Plugin.Finance)

Finance module for ErpLight: invoice management, payment processing and
financial reporting.

- Module id: `Finance`, class `ERP.Plugin.Finance.FinanceModule`.
- Services: `IInvoiceService` / `InvoiceService` (registered in
  `ConfigureServices`).
- Events: see `Events/FinanceEvents.cs` (published on the host event bus via
  `IEventPublisher`).
- Persistence: PostgreSQL schema `finance` (org-standard DB, milestone M4);
  the host's `PersistenceMigrationService` migrates plugin schemas at startup
  for plugins implementing `IDataModule`.

Package: `DevelApp.ErpLight.Plugin.Finance` (GitHub Packages + NuGet.org).
