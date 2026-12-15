# Professional Services plugin (ERP.Plugin.ProfessionalServices)

Professional-services module for ErpLight: the time/expense/billing model
anchored on the Projects work efforts. First industry module (TDS v3.0
section 7.2, milestone M19): it ships first because it exercises the
industry module template end to end with minimal standards risk.

- Module id: `ProfessionalServices`, class
  `ERP.Plugin.ProfessionalServices.ProfessionalServicesModule`.
- Services: none yet (the module registers
  `ProfessionalServicesDbContext` and
  `ProfessionalServicesSchemaProvider` in `ConfigureServices`).
- Persistence: PostgreSQL schema `professionalservices` (org-standard
  DB, milestone M8 pattern); created at host startup for plugins
  implementing `IDataModule` (EnsureCreated until plugin migrations
  land with the persistence hardening pass).
- Model: `Expense` (logical refs to a Projects work effort and the
  spending Party), `BillingRate` (worker party, optional effort scope,
  hourly rate with a validity window), `EngagementInvoice` (customer
  party + engagement project work effort) and `InvoiceLine`
  (time/expense/fee lines drawing on logical refs to Projects time
  entries and Professional Services expenses). Cross-plugin references
  are logical Guids, never FKs across schemas.
- JSON Schema: `ProfessionalServicesSchemaProvider` (`ISchemaProvider`)
  serves a draft 2020-12 document generated from the plugin's EF Core
  model, so data-entry forms validate against the database (milestone
  M8 pattern).
- REST API: read-only minimal-API endpoints under
  `/api/professionalservices` (milestone M9 pattern, behind the
  `Plugin-ProfessionalServices` policy):
  `GET /api/professionalservices/expenses`,
  `GET /api/professionalservices/expenses/{expenseId}`,
  `GET /api/professionalservices/billing-rates`,
  `GET /api/professionalservices/invoices`,
  `GET /api/professionalservices/invoices/{engagementInvoiceId}` and
  `GET /api/professionalservices/invoices/{engagementInvoiceId}/lines`
  (professionalservices schema, via `ProfessionalServicesApi`); served
  by the host in the merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.ProfessionalServices` (GitHub
Packages + NuGet.org).
