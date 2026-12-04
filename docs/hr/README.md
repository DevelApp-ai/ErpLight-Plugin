# HR plugin (ERP.Plugin.HR)

Human resources module for ErpLight: employees, positions, employment records,
pay checks and party skills.

- Module id: `HR`, class `ERP.Plugin.HR.HRModule`.
- Services: none yet (wave 2 is data + schema); the module registers
  `HrDbContext` and `HrSchemaProvider` in `ConfigureServices`.
- Persistence: PostgreSQL schema `hr` (org-standard DB, milestone M8);
  created at host startup for plugins implementing `IDataModule`
  (EnsureCreated until plugin migrations land with the persistence hardening
  pass).
- JSON Schema: `HrSchemaProvider` (`ISchemaProvider`) serves a draft
  2020-12 document generated from the plugin's EF Core model, so data-entry
  forms validate against the database (milestone M8).
- REST API: read-only minimal-API endpoints under `/api/hr`
  (milestone M9, behind the `Plugin-HR` policy):
  `GET /api/hr/employees`, `GET /api/hr/employees/{employeeId}` and
  `GET /api/hr/positions` (hr schema, via `HrApi`); served by the host
  in the merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.HR` (GitHub Packages + NuGet.org).
