# SSI Plugin Registry

**Solution:** `src/StaffClubProduction.sln`
**Core platform:** nopCommerce v4.90.8 (.NET 9.0)
**Last aligned:** 11 December 2026

This registry lists every Select Systems International plugin integrated in the production solution, its `plugin.json` system name, its current version and its build output folder. It is the single reference for plugin versions in this repository.

## Current versions

| # | Project (`src/Plugins/SSI/`) | `plugin.json` SystemName | Version | Runtime folder | Depends on |
|---|---|---|---|---|---|
| 1 | `Nop.Plugin.Apollo.Core` | `Apollo.Core` | 4.90.8.25 | `SSI.Apollo.Core` | — |
| 2 | `Nop.Plugin.Apollo.ClubSystem` | `Apollo.ClubSystem` | 4.90.8.26 | `SSI.Apollo.ClubSystem` | `Apollo.Core` |
| 3 | `Nop.Plugin.Apollo.OrderWorkFlow` | `Apollo.OrderWorkflow` | 4.90.6.12 | `SSI.Apollo.OrderWorkflow` | `Apollo.Core` |
| 4 | `Nop.Plugin.Apollo.POS` | `Apollo.POS` | 4.90.6.1 | `SSI.Apollo.POS` | `Apollo.Core` |
| 5 | `Nop.Plugin.Apollo.Reservation` | `Apollo.Reservation` | 4.90.4.35 | `SSI.Apollo.Reservation` | `Apollo.Core` |
| 6 | `Nop.Plugin.Editor.CKEditor` | `Editor.CKEditor` | 4.90.4.10 | `SSI.Editor.CKEditor` | — |
| 7 | `Nop.Plugin.Misc.ImportExportManager` | `Misc.ImportExportManager` | 4.90.4.12 | `SSI.Misc.ImportExportManager` | `Apollo.Core` |
| 8 | `Nop.Plugin.Misc.MyRewardsPointsProgram` | `Misc.MyRewardsPointsProgram` | 4.90.4.7 | `SSI.Misc.MyRewardsPointsProgram` | — |
| 9 | `Nop.Plugin.MultiFactorAuth.GoogleAuthenticator` | `MultiFactorAuth.GoogleAuthenticator` | 4.90.4.2 | `SSI.MultiFactorAuth.GoogleAuthenticator` | — |
| 10 | `Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator` | `MultiFactorAuth.MicrosoftAuthenticator` | 4.90.4.4 | `SSI.MultiFactorAuth.MicrosoftAuthenticator` | — |

## Versioning rules

1. The four version fields of each plugin must be identical:
   - `<Version>` in the `.csproj`
   - `<AssemblyVersion>` in the `.csproj`
   - `<FileVersion>` in the `.csproj`
   - `"Version"` in `plugin.json`
2. The `.csproj` values are the source of truth because they are stamped into the compiled assembly. `plugin.json` mirrors them for nopCommerce's plugin list and upgrade checks.
3. Bump all four values together for every release and update this registry in the same commit.
4. `SupportedVersions` stays `["4.90"]` for the whole 4.90.x line; only the four-part build number changes.
5. Plugin versions are independent: a change to one plugin does not require bumping the others.

## Alignment history

| Date | Change |
|---|---|
| 11 Dec 2026 | Aligned `plugin.json` with the assembly versions: `Apollo.Core` 4.90.8.26 → 4.90.8.25; `Apollo.ClubSystem` 4.90.4.24 → 4.90.8.26; `Apollo.POS` 4.90.6.3 → 4.90.6.1. All other plugins already matched. |
