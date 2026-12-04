# Projects plugin (ERP.Plugin.Projects)

Work-effort module for ErpLight: the work-effort hierarchy (projects, phases
and activities) and time entries against them.

- Module id: `Projects`, class `ERP.Plugin.Projects.ProjectsModule`.
- Services: none yet (wave 2 is data + schema); the module registers
  `ProjectsDbContext` and `ProjectsSchemaProvider` in `ConfigureServices`.
- Persistence: PostgreSQL schema `projects` (org-standard DB, milestone M8);
  created at host startup for plugins implementing `IDataModule`
  (EnsureCreated until plugin migrations land with the persistence hardening
  pass).
- JSON Schema: `ProjectsSchemaProvider` (`ISchemaProvider`) serves a draft
  2020-12 document generated from the plugin's EF Core model, so data-entry
  forms validate against the database (milestone M8).

Package: `DevelApp.ErpLight.Plugin.Projects` (GitHub Packages + NuGet.org).
