# Financial Services plugin (ERP.Plugin.FinancialServices)

Financial-services module for ErpLight: the payment model with ISO 20022
business-concept vocabulary as design guidance (public shapes and names
only, no licensed material copied; licensing deferred, Lars decision
2026-12-08). Industry module (TDS v3.0 sections 7.2 and 10.3, milestone
M20): the first of the two financial-vertical modules of the milestone.

- Module id: `FinancialServices`, class
  `ERP.Plugin.FinancialServices.FinancialServicesModule`.
- Services: the module registers `FinancialServicesDbContext`,
  `FinancialServicesSchemaProvider` and the payment-flow domain service
  `PaymentFlowService` in `ConfigureServices`.
- Persistence: PostgreSQL schema `financialservices` (org-standard DB,
  milestone M8 pattern); created at host startup for plugins implementing
  `IDataModule` (EnsureCreated until plugin migrations land with the
  persistence hardening pass).
- Model: `PaymentInstruction` (unique instruction number, debtor party
  as a logical ref to the Party schema, requested execution day, the
  Initiated/Validated/Rejected/Settled lifecycle), `CreditTransfer`
  (instruction FK Restrict, end-to-end id unique per instruction,
  creditor party logical ref, instructed amount + ISO 4217 currency,
  remittance information) and `PaymentReturn` (transfer FK Restrict,
  reason code, returned amount, returned day). Cross-plugin references
  are logical Guids, never FKs across schemas.
- Payment flow: `PaymentFlowService` is the pure domain flow (no
  persistence, module template v1): validate an instruction against its
  transfers, reject, settle, and record returns on settled transfers,
  with every rule refusal throwing `InvalidOperationException`. The
  `PaymentFlowTests` suite walks the full ISO 20022 payment flow
  end to end: the M20 exit-criteria payment flow demo.
- JSON Schema: `FinancialServicesSchemaProvider` (`ISchemaProvider`)
  serves a draft 2020-12 document generated from the plugin's EF Core
  model, so data-entry forms validate against the database (milestone
  M8 pattern).
- REST API: read-only minimal-API endpoints under
  `/api/financialservices` (milestone M9 pattern, behind the
  `Plugin-FinancialServices` policy):
  `GET /api/financialservices/instructions`,
  `GET /api/financialservices/instructions/{instructionId}`,
  `GET /api/financialservices/instructions/{instructionId}/transfers`
  and
  `GET /api/financialservices/instructions/{instructionId}/returns`
  (financialservices schema, via `FinancialServicesApi`); served by the
  host in the merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.FinancialServices` (GitHub Packages +
NuGet.org).
