# Party plugin (ERP.Plugin.Party)

Party (CRM core) module for ErpLight: the party hierarchy (persons and
organizations), party roles, customers, postal addresses, contact mechanisms
and communication events.

- Module id: `Party`, class `ERP.Plugin.Party.PartyModule`.
- Services: none yet (wave 1 is data + schema); the module registers
  `PartyDbContext` and `PartySchemaProvider` in `ConfigureServices`.
- Persistence: PostgreSQL schema `party` (org-standard DB, milestone M7);
  created at host startup for plugins implementing `IDataModule`
  (EnsureCreated until plugin migrations land with the M8 persistence
  hardening pass).
- JSON Schema: `PartySchemaProvider` (`ISchemaProvider`) serves a draft
  2020-12 document generated from the plugin's EF Core model, so
  data-entry forms validate against the database (milestone M7).
- REST API: read-only minimal-API endpoints under `/api/party`
  (milestone M9, behind the `Plugin-Party` policy):
  `GET /api/party/parties`, `GET /api/party/parties/{partyId}` and
  `GET /api/party/customers` (party schema, via `PartyApi`); served by
  the host in the merged OpenAPI document.

Package: `DevelApp.ErpLight.Plugin.Party` (GitHub Packages + NuGet.org).
