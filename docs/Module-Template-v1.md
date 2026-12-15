# Industry Module Template v1 (frozen)

Milestone: M19 (#65), TDS v3.0 sections 7.1 and 7.2. This document freezes
the industry module template at v1. It was validated end to end by the two
M19 industry modules: Professional Services (PR #12) and Manufacturing
(PR #13), each shipped as a 1.0.0 plugin package with green 3-OS CI.

The template is the checklist a new industry module runs through before it
can ship. Both validating modules followed it exactly; deviations need a
tracker note and a version bump of this document.

## The checklist (validated by both modules)

1. Capabilities. The module class implements `IPluginModule`,
   `INavigationProvider`, `IDataModule` and `IEndpointContributor`, and
   ships a separate `ISchemaProvider` class. The RPCF
   `IPluginClass` properties (`Name`, `Module`, `Version`) sit on the
   module class; the schema provider is its own class because
   `IPluginClass.Module` is a `NamespaceString` and cannot co-implement
   `ISchemaProvider.Module` (string).
2. Identity. Module id and schema are PascalCase and lowercase
   respectively, both equal to the module name: `ProfessionalServices` /
   `professionalservices`, `Manufacturing` / `manufacturing`. The class is
   `<Name>Module`, the schema provider `<Name>SchemaProvider`, the API
   mapper `<Name>Api`, the context `<Name>DbContext` under `Data/`, the
   entities in one `Entities/<Name>Entities.cs` file.
3. Schema-per-plugin. The `IDataModule.Schema` names the plugin's own
   PostgreSQL schema; `MigrationsAssembly` stays null (EnsureCreated at
   host startup until plugin migrations land); the DbContext registers
   with the service-provider overload so the connection string resolves
   from the host configuration at first use.
4. Logical references. Cross-plugin references are logical Guid
   properties with a doc comment naming the target schema, never FKs
   across schemas. Schema-internal references may be real FKs with
   `Restrict` delete behavior (invoice line to invoice, schedule to
   equipment and material, performance to schedule). Test names pin this:
   `KeepsUniqueBusinessNumbersAndLogicalRefs`.
5. Business identifiers. Each master entity carries a stable business
   number with a unique index and a 32-char maximum; lifecycle states are
   enums (draft/submitted-style taxonomies), serialized as strings in
   JSON Schema and DTOs.
6. Read-only API conventions. `IEndpointContributor.MapEndpoints` maps
   GET-only endpoints with DTO projections so raw EF entities never cross
   the API boundary; patterns are relative to the host's
   `/api/{module}` group; unknown ids return 404; ordering is stable
   (business number or window). No write endpoints: industry modules
   write through their services in later milestones, and the M9 surface
   is read-only by design.
7. JSON Schema. The `ISchemaProvider` serves a draft 2020-12 document
   generated from the EF Core model by `EntityJsonSchemaGenerator`,
   cached with `Lazy<string>`, titled `<Module> module schema`; it
   mirrors the schema constraints so data-entry forms validate against
   the database.
8. Tests. One test project `tests/ERP.Plugin.<Name>.Tests/` with a
   data-module suite (module contract, default schema, entity mapping,
   unique numbers and FK/logical-ref integrity, schema document shape,
   required/enum/maxLength mirroring, FK descriptions) and an API suite
   (contributor contract, registered patterns, GET-only) using a
   recording `IEndpointRouteBuilder`. Plain `Assert`, AAA comments,
   explicit `using Xunit;` (this repo's convention).
9. Packaging. `<Version>` 1.0.0, `PackageId` `DevelApp.ErpLight.Plugin.<Name>`
   on `DevelApp.ErpLight.SharedKernel` 1.3.0 plus the standard package set;
   README under `docs/<name>/` (feeds docs.erplight.org); solution
   registration in one in-memory fetch-transform-push with BOM/CRLF
   preserved and structural assertions.
10. Host allowlist. New modules ship at 1.0.0, which the host
    `SupportedPluginVersions` already allows; the host
    `appsettings.json` `AllowedModules` gains the module id in the
    M19 part 4 wiring PR. A module that needs a NEW version number
    requires a host PR first.

## Registry-facing template items and their data homes

The template covers the plugin-side shape. These items are carried by the
host's registry-facing subsystems, not by plugin code, and an industry
module plugs into each by registering data, not by shipping code:

| Template item | Data home |
| --- | --- |
| Industry overlay schemas (L2/L3 layers on top of the module's L0/L1 core schema) | the M15 schema registry (overlay merge, most-restrictive-wins, effective-schema inspector) |
| Category taxonomies (industry code sets on the module's entities) | the M16 taxonomy engine (category rows and hierarchies as registry data) |
| Industry decision tables (e.g. the Manufacturing setup matrix and scrap allowance) | the M17 rules register (versioned decision tables as registry data, evaluated host-side) |
| Compliance pack bindings (personal-data and retention annotations on the module's fields) | `x-erplight.personal-data` / `x-erplight.retention` annotations carried by the registered schemas, read by the M18 data map, erasure planner and compliance pack export |
| UI metadata section maps (which sections a module's UI renders per entity) | section-map overlays in the M15 registry, consumed by the frontend via the schema gateway |

## Out of scope (tracker #65 notes)

- Certified conformance to licensed standards: deferred (Lars decision,
  2026-12-08); the Manufacturing module ships public shapes only.
- The annotation-carrying schema generation pipeline (org decision #26):
  the regeneration `--check` lands with that pipeline, not with the
  template.
- MES ambitions: ISA-95 levels 0-3 stay out by design; ErpLight is the
  level 4 system and the boundary objects are the schedule and the
  performance.
