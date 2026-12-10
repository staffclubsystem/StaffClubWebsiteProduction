# Technical Architecture & Implementation Guide

**Project:** Staff Club Website Update
**Client:** Staff Club Systems
**Development Partner:** Select Systems International
**Core Platform:** nopCommerce v4.90.8 (.NET 9.0)
**Solution:** `src/StaffClubProduction.sln`
**Development Site:** [https://staffclubsystem.selectsystems.com.au/](https://staffclubsystem.selectsystems.com.au/)

---

## 1. Architectural Philosophy

This repository is the assembled production solution for the Staff Club Website. The nopCommerce core remains standard apart from routine platform code; all customer-specific functionality is delivered through Select Systems International (SSI) plugins under `src/Plugins/SSI/`.

The architecture is strictly plugin-based:

- **Upgrade path:** nopCommerce 4.90.x platform patches can be applied to `src/Libraries` and `src/Presentation` without touching plugin code.
- **Independent module lifecycles:** each plugin keeps its own source repository in the `SelectSystemsInternational` organisation and is developed, versioned and released independently before being integrated here.
- **Single deployable artefact:** the solution compiles the core and every integrated plugin into one `Nop.Web` package, with plugin assemblies and views copied into the runtime plugin folders during the build.

## 2. Directory Structure

```
StaffClubWebsiteProduction/
├── src/
│   ├── StaffClubProduction.sln              # Visual Studio solution
│   ├── Directory.Build.props                # Shared build settings (net9.0)
│   ├── Build/                               # ClearPluginAssemblies build helper
│   ├── Libraries/
│   │   ├── Nop.Core/                        # Core primitives and domain base types
│   │   ├── Nop.Data/                        # EF Core data access
│   │   └── Nop.Services/                    # Business services
│   ├── Presentation/
│   │   ├── Nop.Web/                         # Executable web host
│   │   │   ├── Themes/DefaultClean/         # Standard nopCommerce theme
│   │   │   ├── Themes/Kingdom/              # Kingdom theme (live theme)
│   │   │   └── Plugins/                     # Runtime plugin output (build-generated)
│   │   └── Nop.Web.Framework/
│   ├── Plugins/
│   │   ├── Nop.Plugin.*                     # Stock nopCommerce plugins
│   │   └── SSI/                             # Integrated Select Systems International plugins
│   │       ├── Nop.Plugin.Apollo.Core/
│   │       ├── Nop.Plugin.Apollo.ClubSystem/
│   │       ├── Nop.Plugin.Apollo.OrderWorkFlow/
│   │       ├── Nop.Plugin.Apollo.POS/
│   │       ├── Nop.Plugin.Apollo.Reservation/
│   │       ├── Nop.Plugin.Editor.CKEditor/
│   │       ├── Nop.Plugin.Misc.ImportExportManager/
│   │       ├── Nop.Plugin.Misc.MyRewardsPointsProgram/
│   │       ├── Nop.Plugin.MultiFactorAuth.GoogleAuthenticator/
│   │       └── Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator/
│   └── Tests/Nop.Tests/
├── documentation/
│   ├── ARCHITECTURE.md                      # This document
│   └── PLUGIN_REGISTRY.md                   # Per-plugin versions and versioning rules
├── Dockerfile
├── docker-compose.yml
├── mysql-docker-compose.yml
└── postgresql-docker-compose.yml
```

`src/Presentation/Nop.Web/Plugins/` is generated at build time and is not committed. Each SSI project sets its `OutputPath` to `src/Presentation/Nop.Web/Plugins/SSI.{SystemName}/`, so the compiled assembly, `plugin.json`, views and content assets are copied there automatically.

## 3. Naming Conventions

| Element | Convention | Example |
|---|---|---|
| Repository and project | `Nop.Plugin.{Category}.{Name}` | `Nop.Plugin.Apollo.ClubSystem` |
| `plugin.json` `SystemName` | `{Category}.{Name}` (no `Nop.Plugin.` prefix) | `Apollo.ClubSystem` |
| Runtime plugin folder | `SSI.{SystemName}` | `SSI.Apollo.ClubSystem` |
| Core libraries | `Nop.Core`, `Nop.Data`, `Nop.Services` | — |
| Apollo (customer-specific) plugins | `Apollo` category | `Nop.Plugin.Apollo.POS` |
| Generic extensions | `Misc`, `Editor`, `MultiFactorAuth`, `Payments`, `Shipping` | `Nop.Plugin.Misc.ImportExportManager` |

The `SSI.` prefix on the runtime folder separates Select Systems International plugins from third-party plugins and is assumed by the custom view engine. Do not rename a plugin's output folder without updating `CustomViewEngine` in `Nop.Plugin.Apollo.Core`.

### View resolution

`Nop.Plugin.Apollo.Core/ViewEngine/CustomViewEngine.cs` implements `IViewLocationExpander`. For front-end requests it resolves views from `~/Plugins/SSI.{plugin.SystemName}/Views/FrontView/Shared/Themes/{Theme}/...`. This is how the Kingdom-specific login, account, order, cart and product-template views are delivered without modifying `Nop.Web`. Admin views are resolved from `~/Plugins/SSI.{plugin.SystemName}/Areas/Admin/Views/...`.

## 4. Dependency Graph & Injection Flow

```
Nop.Web
 ├─ discovers → SSI.Apollo.ClubSystem
 ├─ discovers → SSI.Apollo.POS
 ├─ discovers → SSI.Apollo.Reservation
 ├─ discovers → SSI.Apollo.OrderWorkflow
 ├─ discovers → SSI.Misc.ImportExportManager
 └─ discovers → other integrated plugins
        │
        ▼ (project reference and plugin dependency)
   SSI.Apollo.Core  (SystemName: Apollo.Core)
        │
        ▼
   Nop.Core / Nop.Data / Nop.Services
```

`Apollo.ClubSystem`, `Apollo.POS`, `Apollo.Reservation`, `Apollo.OrderWorkflow` and `Misc.ImportExportManager` declare `"DependsOnSystemNames": ["Apollo.Core"]` in `plugin.json`. Apollo.Core has no plugin dependency and is installed first (DisplayOrder 1).

### Key components

| Component | Version | Responsibility |
|---|---|---|
| `Nop.Web` | 4.90.8 | ASP.NET Core host; discovers and loads plugins; serves the Kingdom theme. |
| `Nop.Plugin.Apollo.Core` | 4.90.8.25 | Shared kernel: base domain types, common services, settings, custom view engine, licensing. Required by all Apollo plugins. |
| `Nop.Plugin.Apollo.ClubSystem` | 4.90.8.26 | Club services, systems and functions (membership and club operations). |
| `Nop.Plugin.Apollo.POS` | 4.90.6.1 | Member point-of-sale terminal and order processing. |
| `Nop.Plugin.Apollo.Reservation` | 4.90.4.35 | Appointments, accommodation, event bookings and rental products. |
| `Nop.Plugin.Apollo.OrderWorkFlow` | 4.90.6.12 | Order workflow management. |
| `Nop.Plugin.Misc.ImportExportManager` | 4.90.4.12 | Extended product, category, customer and order import/export (member Excel imports). |
| `Nop.Plugin.Misc.MyRewardsPointsProgram` | 4.90.4.7 | Extended reward points functionality. |
| `Nop.Plugin.Editor.CKEditor` | 4.90.4.10 | CKEditor as the default admin rich-text editor. |
| `Nop.Plugin.MultiFactorAuth.GoogleAuthenticator` | 4.90.4.2 | Google Authenticator MFA provider. |
| `Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator` | 4.90.4.4 | Microsoft Authenticator MFA provider. |
| Kingdom theme | 4.90 | Premium presentation layer; front-end views customised through Apollo.Core. |

The authoritative per-plugin version table is maintained in [PLUGIN_REGISTRY.md](./PLUGIN_REGISTRY.md).

## 5. Development Workflow

1. **Clone the solution:** `git clone https://github.com/staffclubsystem/StaffClubWebsiteProduction.git`
2. **Clone the plugin source repository** under `SelectSystemsInternational` when a plugin change is required, or work directly in `src/Plugins/SSI/{Plugin}` for integration-only fixes.
3. **Make the change** in the plugin project and keep the four version fields aligned (section 6).
4. **Rebuild** `src/StaffClubProduction.sln` in Visual Studio. Each SSI project copies its output to `src/Presentation/Nop.Web/Plugins/SSI.{SystemName}/`.
5. **Test** against a development database and the Kingdom theme.
6. **Commit** the change to the plugin source repository (source of truth) and to this production repository (integration snapshot), keeping both in step.
7. **Deploy** by publishing `Nop.Web` in Release configuration, as described in `src/Deploying.Readme.txt`. The Docker and docker-compose files support containerised hosting.

## 6. Versioning Policy

Every SSI plugin carries its version in four places, which must always match:

| Location | Field |
|---|---|
| `Nop.Plugin.*.csproj` | `<Version>` |
| `Nop.Plugin.*.csproj` | `<AssemblyVersion>` |
| `Nop.Plugin.*.csproj` | `<FileVersion>` |
| `plugin.json` | `"Version"` |

The `.csproj` values are the source of truth because they are stamped into the compiled assembly. `plugin.json` must mirror them: nopCommerce displays that value in the admin plugin list and compares it during upgrade checks. All four values are bumped together for each release, and `SupportedVersions` remains `["4.90"]` for the 4.90.x line. Update [PLUGIN_REGISTRY.md](./PLUGIN_REGISTRY.md) in the same commit.

## 7. References

- [1] [nopCommerce Official Documentation](https://docs.nopcommerce.com/) — platform and developer guides.
- [2] [nopCommerce Plugin Development Guide (4.90)](https://docs.nopcommerce.com/en/developer/plugins/how-to-write-plugin-4.90.html) — plugin standards for this version.
- [3] [Select Systems International plugin library](https://github.com/orgs/SelectSystemsInternational/repositories) — source repositories for the integrated plugins.
- [4] [Nop.Plugin.Apollo.Core](https://github.com/SelectSystemsInternational/Nop.Plugin.Apollo.Core) — shared kernel repository.
- [5] [Nop.Plugin.Apollo.ClubSystem](https://github.com/SelectSystemsInternational/Nop.Plugin.Apollo.ClubSystem) — Club System repository.
- [6] [StaffClubWebsiteSystem project hub](https://github.com/staffclubsystem/StaffClubWebsiteSystem) — project status, phase tracking and decisions log.

---

*Document maintained by Manus AI for Staff Club Systems and Select Systems International.*
