# Digital Infrastructure plugin (ERP.Plugin.DigitalInfrastructure)

Digital Infrastructure/Software Hosting module for ErpLight: hosted
tenants, subscriptions, resource pools, service level agreements and
the FinOps cost-allocation hooks. Industry module (TDS v3.0 sections
7.2 and 7, milestone M22): the second of the two M22 modules. The
industry models arrive later with the specific industries: this
module ships the ways of working first and will be amended for the
industry complexity handling later.

- Module id: `DigitalInfrastructure`, class
  `ERP.Plugin.DigitalInfrastructure.DigitalInfrastructureModule`.
- Services: `FinOpsCostAllocationService` (pure domain singleton, no
  persistence): splits one resource pool's period cost across the
  subscribed tenants through the active `CostAllocationRule` hooks.
  Fixed-basis rules are allocated first, then the remaining cost is
  split across the share-basis rules by relative weight, with the
  last share absorbing the rounding residue so the allocations
  always sum back to the pool period cost. Retired rules never
  allocate. Registered in `ConfigureServices` alongside
  `DigitalInfrastructureDbContext` and
  `DigitalInfrastructureSchemaProvider`.
- Persistence: PostgreSQL schema `digitalinfrastructure` (org-standard
  DB, milestone M8 pattern); created at host startup for plugins
  implementing `IDataModule` (EnsureCreated until plugin migrations
  land with the persistence hardening pass).
- Model: `HostedTenant` (unique TenantNumber, name, logical ref to
  the Party schema for the hosted organization,
  Active/Suspended/Offboarded lifecycle), `Subscription` (unique
  SubscriptionNumber, tenant FK Restrict, plan name, valid-from/to
  window, Active/Suspended/Terminated lifecycle), `ResourcePool`
  (unique PoolNumber, Compute/Storage/Network kind, capacity +
  unit), `ServiceLevelAgreement` (unique SlaNumber, metric name,
  target percent, measurement window, Active/Retired lifecycle) and
  `CostAllocationRule` (unique RuleNumber, pool FK Restrict, tenant
  FK Restrict, Share/Fixed basis, weight, fixed amount,
  Active/Retired lifecycle). Cross-plugin references are logical
  Guids, never FKs across schemas.
- JSON Schema: `DigitalInfrastructureSchemaProvider`
  (`ISchemaProvider`) serves a draft 2020-12 document generated from
  the plugin's EF Core model, so data-entry forms validate against
  the database (milestone M8 pattern).
- REST API: read-only minimal-API endpoints under
  `/api/digitalinfrastructure` (milestone M9 pattern, behind the
  `Plugin-DigitalInfrastructure` policy):
  `GET /api/digitalinfrastructure/hosted-tenants`,
  `GET /api/digitalinfrastructure/hosted-tenants/{tenantId}`,
  `GET /api/digitalinfrastructure/hosted-tenants/{tenantId}/subscriptions`,
  `GET /api/digitalinfrastructure/subscriptions`,
  `GET /api/digitalinfrastructure/subscriptions/{subscriptionId}`,
  `GET /api/digitalinfrastructure/resource-pools`,
  `GET /api/digitalinfrastructure/resource-pools/{poolId}`,
  `GET /api/digitalinfrastructure/resource-pools/{poolId}/cost-allocation-rules`,
  `GET /api/digitalinfrastructure/service-level-agreements` and
  `GET /api/digitalinfrastructure/service-level-agreements/{slaId}`
  (digitalinfrastructure schema, via `DigitalInfrastructureApi`);
  served by the host in the merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.DigitalInfrastructure` (GitHub
Packages + NuGet.org).
