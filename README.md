# Staff Club Website Production

**Customer:** Staff Club Systems
**Core Platform:** nopCommerce v4.90.8 (.NET 9.0)
**Solution:** `src/StaffClubProduction.sln`
**Project Hub:** [`staffclubsystem/StaffClubWebsiteSystem`](https://github.com/staffclubsystem/StaffClubWebsiteSystem) (private)
**Development Site:** [https://staffclubsystem.selectsystems.com.au/](https://staffclubsystem.selectsystems.com.au/)

---

## About This Repository

This is the assembled production solution for the **Staff Club Website Update**. It contains the nopCommerce v4.90.8 core platform, the Select Systems International (SSI) plugins integrated under `src/Plugins/SSI/`, and the Kingdom theme customisations used by the live member portal.

Unlike the individual plugin repositories in the `SelectSystemsInternational` library, this repository is built and deployed as a single unit: rebuild the solution, publish `Nop.Web`, and the plugin assemblies, views and content are copied into the runtime plugin folders automatically.

## Repository Layout

| Path | Contents |
|---|---|
| `src/StaffClubProduction.sln` | Visual Studio solution |
| `src/Libraries/` | `Nop.Core`, `Nop.Data`, `Nop.Services` |
| `src/Presentation/Nop.Web/` | Web host, themes and runtime plugin output |
| `src/Presentation/Nop.Web/Themes/Kingdom/` | Kingdom theme (the live theme; `DefaultClean` is also included) |
| `src/Plugins/` | Stock nopCommerce plugins |
| `src/Plugins/SSI/` | Select Systems International plugins (10 projects) |
| `documentation/` | Architecture and plugin registry |

## SSI Plugins

| Plugin | Version | Purpose |
|---|---|---|
| `Nop.Plugin.Apollo.Core` | 4.90.8.25 | Shared kernel required by all Apollo plugins |
| `Nop.Plugin.Apollo.ClubSystem` | 4.90.8.26 | Club services, systems and functions |
| `Nop.Plugin.Apollo.OrderWorkFlow` | 4.90.6.12 | Order workflow management |
| `Nop.Plugin.Apollo.POS` | 4.90.6.1 | Member point-of-sale |
| `Nop.Plugin.Apollo.Reservation` | 4.90.4.35 | Appointments, accommodation, events and rentals |
| `Nop.Plugin.Editor.CKEditor` | 4.90.4.10 | Admin rich-text editor |
| `Nop.Plugin.Misc.ImportExportManager` | 4.90.4.12 | Extended import/export (member Excel imports) |
| `Nop.Plugin.Misc.MyRewardsPointsProgram` | 4.90.4.7 | Rewards points extensions |
| `Nop.Plugin.MultiFactorAuth.GoogleAuthenticator` | 4.90.4.2 | Google Authenticator MFA |
| `Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator` | 4.90.4.4 | Microsoft Authenticator MFA |

The authoritative version table and the versioning rules are in [PLUGIN_REGISTRY.md](documentation/PLUGIN_REGISTRY.md).

## Documentation

| Document | Purpose |
|---|---|
| [ARCHITECTURE.md](documentation/ARCHITECTURE.md) | Directory structure, naming conventions, dependency flow, development workflow and versioning policy |
| [PLUGIN_REGISTRY.md](documentation/PLUGIN_REGISTRY.md) | Per-plugin versions, runtime folders and dependencies |

Project status, phase tracking, the repository registry and the decisions log live in the private project hub: `staffclubsystem/StaffClubWebsiteSystem` → `documentation/PROJECT_STATUS.md`.

## Build & Deployment

**Prerequisites:** .NET 9 SDK (9.0.100 or later), Visual Studio 2022 (or later) with the ASP.NET and web development workload, Node.js for the standard nopCommerce front-end asset pipeline.

1. Clone the repository and open `src/StaffClubProduction.sln` in Visual Studio.
2. Rebuild the entire solution. Each SSI project copies its output to `src/Presentation/Nop.Web/Plugins/SSI.{SystemName}/`.
3. Publish the `Nop.Web` project in **Release** configuration (see `src/Deploying.Readme.txt`).
4. For containerised hosting, use `docker-compose.yml`, `mysql-docker-compose.yml` or `postgresql-docker-compose.yml`.

```bash
git clone https://github.com/staffclubsystem/StaffClubWebsiteProduction.git
cd StaffClubWebsiteProduction/src
```

---

*Maintained by Manus AI for Staff Club Systems and Select Systems International.*
