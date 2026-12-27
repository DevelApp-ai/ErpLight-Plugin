# ErpLight-Plugin

Plugin library for [ErpLight](https://github.com/DevelApp-ai/ErpLight) (public, MIT).

Product site: [erplight.org](https://erplight.org). Documentation:
[docs.erplight.org](https://docs.erplight.org) — the per-plugin reference pages under
`/plugins/` are generated from this repo's `docs/<name>/README.md` and the site
rebuilds on every push to `main` of this repo and of ErpLight
(`.github/workflows/docs-notify.yml` sends a `repository_dispatch` to
DevelApp-ai/ErpLight-Website, which assembles the docs).

Per TDS v2.0 §6 (milestone M5), all ErpLight plugin sources live here, one folder
per plugin:

```
plugins/<Name>/ERP.Plugin.<Name>/     plugin project + code
tests/ERP.Plugin.<Name>.Tests/        xUnit tests (plain Assert, org rule)
docs/<name>/                          per-plugin docs, feeds docs.erplight.org
```

Seventeen modules ship today: the sixteen industry modules Party,
Products, Orders, Inventory, Finance, HR, Projects,
ProfessionalServices, Manufacturing, FinancialServices, Insurance,
HealthCare, Telecommunications, DigitalInfrastructure, ECommerce and
Travel, plus the Knowledge Activation substrate module (TDS v3.0
sections 6.9 and 9.3, milestone M24: the Legaldesk GraphRAG
substrate, contracts-first with clause-level citations). The industry
module
template is frozen at [docs/Module-Template-v1.md](docs/Module-Template-v1.md)
(M19, TDS v3.0 section 7.1): new industry modules follow it end to
end; the Knowledge Activation module follows the substrate design of
TDS v3.0 section 9 instead.

Plugins reference the published `DevelApp.ErpLight.SharedKernel` NuGet package
(the contract), not a project reference. Each plugin is packed, signed (Certum,
org decisions #38/#73) and published to GitHub Packages, GitHub Releases and
NuGet.org by `.github/workflows/ci-cd.yml` on main pushes and releases, in the
fixed #73 order and stable-only on NuGet.org. The ErpLight host consumes pinned
plugin package versions (`DevelApp.ErpLight.Plugin.<Name>`).

License hygiene: this is a public repo. Only original DevelApp code; no raw
Data-Model-Resource files or report dumps (Wiley license, TDS §10).

## Build and test

```
dotnet restore ErpLight-Plugin.sln
dotnet build ErpLight-Plugin.sln -c Release
dotnet test ErpLight-Plugin.sln -c Release --no-build
```

## More

- Host repository: [DevelApp-ai/ErpLight](https://github.com/DevelApp-ai/ErpLight)
- Documentation site: [docs.erplight.org](https://docs.erplight.org)
- Product site: [erplight.org](https://erplight.org)
