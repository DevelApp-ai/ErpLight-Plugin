# ErpLight-Plugin

Plugin library for [ErpLight](https://github.com/DevelApp-ai/ErpLight) (public, MIT).

Per TDS v2.0 §6 (milestone M5), all ErpLight plugin sources live here, one folder
per plugin:

```
plugins/<Name>/ERP.Plugin.<Name>/     plugin project + code
tests/ERP.Plugin.<Name>.Tests/        xUnit tests (plain Assert, org rule)
docs/<name>/                          per-plugin docs, feeds docs.erplight.org
```

Plugins reference the published `DevelApp.ErpLight.SharedKernel` NuGet package
(the contract), not a project reference. Each plugin is packed, signed (Certum,
org decisions #38/#73) and published to GitHub Packages, GitHub Releases and
NuGet.org by `.github/workflows/ci-cd.yml` on main pushes and releases. The
ErpLight host consumes pinned plugin package versions.

License hygiene: this is a public repo. Only original DevelApp code; no raw
Data-Model-Resource files or report dumps (Wiley license, TDS §10).

## Build and test

```
dotnet restore ErpLight-Plugin.sln
dotnet build ErpLight-Plugin.sln -c Release
dotnet test ErpLight-Plugin.sln -c Release --no-build
```
