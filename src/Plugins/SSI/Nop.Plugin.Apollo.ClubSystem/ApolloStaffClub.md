# Apollo Staff Club Plugin Reference

**Document Version:** 1.0.0  
**Author:** Select Systems International  
**Target Platform:** nopCommerce v4.90 (.NET 9.0)  
**Base Package:** `Nop.Plugin.Apollo.ClubSystem`  

---

## 1. Executive Summary

This document provides a comprehensive technical reference for the **Apollo Staff Club Plugin** (`Nop.Plugin.Apollo.ClubSystem`) [1]. This plugin is a customer-specific module designed to manage Club Services, Systems, and Functions, layering over the standard nopCommerce e-commerce platform to deliver specialized portal capabilities for Staff Club Systems.

---

## 2. Plugin Architecture & Directory Structure

The plugin is structured as a standard Microsoft .NET Sdk project targeting `net9.0` [2]. It integrates seamlessly into the nopCommerce runtime discovery engine by adhering to the standard directory conventions [3]:

```
Nop.Plugin.Apollo.ClubSystem/
├── ApolloClubSystemPlugin.cs             # Main plugin lifecycle and menu registration
├── Nop.Plugin.Apollo.ClubSystem.csproj   # Visual Studio project file
├── plugin.json                           # nopCommerce plugin descriptor
├── logo.jpg                              # Plugin logo for admin panel
├── Controllers/
│   └── ApolloClubSystemController.cs     # Configuration and operations endpoints
├── Data/
│   └── SchemaMigration.cs                # Database migration and setup definitions
├── Factories/
│   ├── IClubSystemModelFactory.cs        # Factory interface for preparing models
│   └── ClubSystemModelFactory.cs         # Implementation of the model factory
├── Infrastructure/
│   ├── ApolloClubSystemSettings.cs       # Plugin configuration settings model
│   ├── NopStartup.cs                     # Dependency injection registration
│   ├── RouteProvider.cs                  # Custom routing definitions
│   └── SystemHelper.cs                   # Shared utilities, extensions, and constants
├── Models/
│   ├── ConfigureModel.cs                 # Configuration view model
│   └── ManagementModel.cs                # Management view model
├── Services/
│   ├── IClubSystemInstallService.cs      # Installation service interface
│   ├── ClubSystemInstallService.cs       # Installation logic (demo data, resources)
│   ├── IClubSystemService.cs             # Core business logic service interface
│   ├── ClubSystemService.cs              # Core business logic implementation
│   └── ClubSystemMenuEventConsumer.cs    # Admin menu event consumer
├── ViewEngine/
│   └── CustomViewEngine.cs               # View engine for custom theme views
└── Views/
    ├── Configure.cshtml                  # Plugin configuration view
    ├── Manage/
    │   └── Manage.cshtml                 # Club management dashboard view
    └── _ViewImports.cshtml               # Shared Razor directives
```

---

## 3. Dependency Model

The plugin depends on both core nopCommerce libraries and the shared Apollo infrastructure [4]. The dependencies are specified in `plugin.json` and `Nop.Plugin.Apollo.ClubSystem.csproj` [1] [2]:

```
┌────────────────────────────────────────────────────────┐
│             Nop.Plugin.Apollo.ClubSystem               │
└───────────┬───────────────────────────────┬────────────┘
            │                               │
            │ (Depends On)                  │ (References)
            ▼                               ▼
┌────────────────────────────────────────────────────────┐
│             Nop.Plugin.Apollo.Core                     │
└───────────────────────────┬────────────────────────────┘
                            │
                            │ (Depends On)
                            ▼
┌────────────────────────────────────────────────────────┐
│              nopCommerce v4.90 Core                    │
└────────────────────────────────────────────────────────┘
```

### External Dependencies
- **`iTextSharp.LGPLv2.Core` (v3.7.4):** Used for PDF document generation (e.g., ticket exports or receipts).

---

## 4. Settings and Configuration

The plugin settings are managed via the `ApolloClubSystemSettings` class, which implements `ISettings` and is stored in the standard nopCommerce settings table [1] [3]:

| Setting Property | Type | Default Value | Description |
|---|---|---|---|
| `SupportedStoreThemes` | `string` | `""` | Semi-colon delimited list of themes supported by the plugin. |
| `PublicKey` | `string` | `""` | The license key supplied after plugin purchase. |
| `PrivateKey` | `string` | `""` | The private license key supplied via email after purchase. |
| `Enabled` | `bool` | `false` | Master toggle to enable or disable the Staff Club System. |
| `TestMode` | `bool` | `false` | Enables test mode and verbose message logging. |
| `DeleteTablesOnUninstall` | `bool` | `false` | If true, database tables are dropped when the plugin is uninstalled. |
| `DeleteConfigurationDataOnUninstall` | `bool` | `false` | If true, settings and template data are deleted upon uninstallation. |

---

## 5. View Engine and Theme Support

The plugin includes a custom view engine, `CustomViewEngine`, which allows the plugin to override default views or load views from custom themes (such as the "Kingdom" theme) [1]:

- **Class:** `Nop.Plugin.Apollo.ClubSystem.ViewEngine.CustomViewEngine`
- **Purpose:** Expands view locations to look inside custom theme directories before falling back to the default plugin view locations. This enables seamless visual integration with the master website theme.

---

## 6. Lifecycle Management & Installation

The main plugin class `ApolloClubSystemPlugin` manages the lifecycle of the plugin, including installation, uninstallation, and administrative menu integration [1] [3]:

### Installation Flow
During installation, the plugin performs the following tasks via `IClubSystemInstallService`:
1. **Settings Initialisation:** Saves default settings if not already present.
2. **Localisation Resources:** Registers locale resources prefixed with `Plugin.Apollo.ClubSystem`.
3. **Common Assets:** Sets up standard system configurations.
4. **Permissions:** Configures ACL permissions required to manage the club system.
5. **Scheduled Tasks:** Registers any background worker tasks.

### Uninstallation Flow
During uninstallation, if `DeleteConfigurationDataOnUninstall` is enabled:
1. Removes registered localization resources.
2. Deletes permission records and background tasks.
3. Clears saved settings.

---

## 7. Administrative Menu Integration

The plugin integrates into the nopCommerce admin sidebar using the `ClubSystemMenuEventConsumer` class, which listens for the `AdminMenuPreparedEvent` [1] [3]:

- **Menu Title:** Apollo Club System
- **Menu Structure:**
  - **Manage:** Links to `Manage` dashboard (accessible to authorized administrators and vendors).
  - **Configure:** Links to `Configure` settings page (accessible to administrators with plugin management permissions).
- **Positioning:** Inserted after the **Help** menu and before the **Local plugins** menu.

---

## 8. References

- [1] [Apollo Club System Repository](https://github.com/staffclubsystem/Nop.Plugin.Apollo.ClubSystem) - Source code and assets for the Club System plugin.
- [2] [Microsoft MSBuild Project SDKs](https://learn.microsoft.com/en-us/dotnet/core/project-sdk/overview) - Technical specification for modern .NET SDK project files.
- [3] [nopCommerce Developer Guide](https://docs.nopcommerce.com/en/developer/plugins/how-to-write-plugin-4.90.html) - Official standards for building plugins on v4.90.
- [4] [Select Systems International Apollo Core](https://github.com/SelectSystemsInternational/Nop.Plugin.Apollo.Core) - Shared kernel infrastructure repository.

---

*Link back to **[README.md](README.md)**.*
