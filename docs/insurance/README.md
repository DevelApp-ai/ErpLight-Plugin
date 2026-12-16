# Insurance plugin (ERP.Plugin.Insurance)

Insurance module for ErpLight: the policy and claims model with the ISO
20022 business-model vocabulary as design guidance only (public shapes
and names, no licensed material copied; licensing deferred, Lars
decision 2026-12-08). Industry module (TDS v3.0 sections 7.2 and 10.3,
milestone M20): the second of the two financial-vertical modules of the
milestone.

- Module id: `Insurance`, class
  `ERP.Plugin.Insurance.InsuranceModule`.
- Services: none yet (the module registers `InsuranceDbContext` and
  `InsuranceSchemaProvider` in `ConfigureServices`).
- Persistence: PostgreSQL schema `insurance` (org-standard DB,
  milestone M8 pattern); created at host startup for plugins implementing
  `IDataModule` (EnsureCreated until plugin migrations land with the
  persistence hardening pass).
- Model: `InsurancePolicy` (unique PolicyNumber, insured customer party
  as a logical ref, product line, validity window, Active/Lapsed/
  Cancelled lifecycle), `Claim` (unique ClaimNumber, policy FK Restrict,
  occurrence and reported days, claimed amount, Received/
  UnderInvestigation/Decided/Settled/Closed lifecycle) and `ClaimItem`
  (claim FK Restrict, description, amount). Cross-plugin references are
  logical Guids, never FKs across schemas.
- JSON Schema: `InsuranceSchemaProvider` (`ISchemaProvider`) serves a
  draft 2020-12 document generated from the plugin's EF Core model,
  so data-entry forms validate against the database (milestone M8
  pattern).
- REST API: read-only minimal-API endpoints under `/api/insurance`
  (milestone M9 pattern, behind the `Plugin-Insurance` policy):
  `GET /api/insurance/policies`,
  `GET /api/insurance/policies/{policyId}`,
  `GET /api/insurance/claims`,
  `GET /api/insurance/claims/{claimId}` and
  `GET /api/insurance/claims/{claimId}/items`
  (insurance schema, via `InsuranceApi`); served by the host in the
  merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.Insurance` (GitHub Packages +
NuGet.org).
