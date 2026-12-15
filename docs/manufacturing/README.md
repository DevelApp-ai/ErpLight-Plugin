# Manufacturing plugin (ERP.Plugin.Manufacturing)

Manufacturing module for ErpLight: the ISA-95 levels 3-4 production
model anchored on the Projects work efforts. Second industry module
(TDS v3.0 section 7.2, milestone M19): public shapes only, with MES
integration and licensing deferred per the design note.

- Module id: `Manufacturing`, class
  `ERP.Plugin.Manufacturing.ManufacturingModule`.
- Services: none yet (the module registers `ManufacturingDbContext`
  and `ManufacturingSchemaProvider` in `ConfigureServices`).
- Persistence: PostgreSQL schema `manufacturing` (org-standard DB,
  milestone M8 pattern); created at host startup for plugins
  implementing `IDataModule` (EnsureCreated until plugin migrations
  land with the persistence hardening pass).
- Model: `Equipment` (unique equipment number, class code,
  operational status), `MaterialDefinition` (unique material number,
  unit of measure), `ProductionSchedule` (unique schedule number,
  logical ref to the anchoring Projects work effort, schema-internal
  Restrict FKs to equipment and material, planned quantity and window,
  planned/released/closed) and `ProductionPerformance` (unique
  performance number, schema-internal Restrict FK to its schedule,
  reported and scrap quantities, report day). Cross-plugin references
  are logical Guids, never FKs across schemas.
- JSON Schema: `ManufacturingSchemaProvider` (`ISchemaProvider`)
  serves a draft 2020-12 document generated from the plugin's EF Core
  model, so data-entry forms validate against the database (milestone
  M8 pattern).
- REST API: read-only minimal-API endpoints under `/api/manufacturing`
  (milestone M9 pattern, behind the `Plugin-Manufacturing` policy):
  `GET /api/manufacturing/equipment`,
  `GET /api/manufacturing/equipment/{equipmentId}`,
  `GET /api/manufacturing/materials`,
  `GET /api/manufacturing/materials/{materialDefinitionId}`,
  `GET /api/manufacturing/production-schedules`,
  `GET /api/manufacturing/production-schedules/{productionScheduleId}`
  and `GET /api/manufacturing/production-performances`
  (manufacturing schema, via `ManufacturingApi`); served by the host in
  the merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.Manufacturing` (GitHub Packages +
NuGet.org).
