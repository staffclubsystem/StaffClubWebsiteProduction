# Apollo Staff Club Services Reference

**Document Version:** 1.0.0  
**Author:** Select Systems International  
**Target Platform:** nopCommerce v4.90 (.NET 9.0)  
**Base Package:** `Nop.Plugin.Apollo.ClubSystem.Services`  

---

## 1. Executive Summary

This document provides a detailed, class-by-class functional reference for all classes residing in the `Services/` folder of the **Apollo Staff Club Plugin** (`Nop.Plugin.Apollo.ClubSystem`) [1]. These services handle the core business logic, background events, and installation routines required for the Staff Club Website.

---

## 2. Service Architecture Overview

The plugin services are registered in the ASP.NET Core Dependency Injection container during application startup via the `NopStartup` class [2]:

| Service Interface | Implementation Class | Lifetime | Primary Responsibility |
|---|---|---|---|
| `IClubSystemService` | `ClubSystemService` | Scoped | Handles core operational logic, logging, and data retrieval. |
| `IClubSystemInstallService` | `ClubSystemInstallService` | Scoped | Handles installation, uninstallation, and demo data setup. |
| `IConsumer<AdminMenuPreparedEvent>` | `ClubSystemMenuEventConsumer` | Scoped | Listens for menu events to inject the Apollo admin menu. |

---

## 3. `IClubSystemService` & `ClubSystemService`

The `ClubSystemService` is the primary operational service of the plugin, coordinating data mapping, logging, and product-to-order associations [1].

### Dependency Injection
The constructor injects a wide array of core nopCommerce services and repositories, along with the shared `IApolloCoreService` [1] [3]:
- **Repositories:** `Order`, `OrderItem`, `Product`, `ShoppingCartItem`, `ProductCategory`, `ProductOrderMapping`, `ProductAvailability`, `ProductTypeExtension`.
- **Services:** `IOrderService`, `IProductService`, `IProductAttributeService`, `IProductTemplateService`, `IPermissionService`, `ILocalizationService`, `ICustomerService`, `IEncryptionService`, `IApolloCoreService`, `IProductOrderMappingService`, `IProductTypeExtensionsService`.
- **Contexts:** `IStoreContext`, `IWorkContext`.

### Method Reference

#### `ApolloLogAsync`
Places a diagnostic or operational log entry into the system log via the shared Apollo Core service.
```csharp
public Task ApolloLogAsync(
    LogLevel logLevel, 
    string shortMessage, 
    string fullMessage = "", 
    Customer? customer = null
)
```
- **Parameters:**
  - `logLevel`: Severity of the log (e.g., Information, Warning, Error).
  - `shortMessage`: Brief description of the event.
  - `fullMessage`: Detailed call stack or payload (optional).
  - `customer`: The customer associated with the event (optional).
- **Implementation:** Delegates directly to `_apolloCoreService.ApolloLogAsync` to ensure unified logging across all Apollo modules.

---

## 4. `IClubSystemInstallService` & `ClubSystemInstallService`

The `ClubSystemInstallService` inherits from `ApolloInstallService` and implements `IClubSystemInstallService`. It manages the database schema migrations, default settings, locale strings, and demonstration products [1] [3].

### Method Reference

#### `InstallProductsAsync`
Installs or uninstalls demonstration products and templates depending on the `install` parameter.
```csharp
public Task InstallProductsAsync(bool install)
```
- **Parameters:**
  - `install`: If `true`, installs demo data; if `false`, cleans up installed demo products.
- **Key Operations (Install):**
  - Configures standard tax categories and templates.
  - Creates a master grouping product named **"Template - Apollo Temp"** (SKU: `AT-T`).
  - Creates an associated simple product **"Template - Apollo Simple"** (SKU: `AT-T-1`) with a price of `$110.00` and an old price of `$140.00`.
  - Attaches the **"Custom Text"** product attribute as a required text box input on the template product.
- **Key Operations (Uninstall):**
  - Searches for and deletes any products named "Unit 1" or "Template - Apollo Temp".
  - Clears associated product tags.

#### `InstallLocalisationAsync`
Installs or deletes custom localization resources for the plugin.
```csharp
public Task InstallLocalisationAsync(bool install)
```
- **Parameters:**
  - `install`: `true` to register resources; `false` to delete them.

#### `InstallCommonAsync`
Handles general infrastructure setup (e.g., checking directory permissions, verifying sample paths).
```csharp
public Task InstallCommonAsync(bool install)
```

#### `InstallPermissionsAsync`
Registers or removes security permission records (ACL) used to secure the club system administration pages.
```csharp
public Task InstallPermissionsAsync(bool install)
```

#### `InstallTasksAsync`
Registers or unregisters the background scheduled tasks required by the plugin.
```csharp
public Task InstallTasksAsync(bool install)
```
- **Task Type:** `Nop.Plugin.Apollo.Core.Tasks.ApolloTask, Nop.Plugin.Apollo.Core` (uses the shared Apollo Core task runner).

---

## 5. `ClubSystemMenuEventConsumer`

This class is an event consumer that implements `IConsumer<AdminMenuPreparedEvent>` and `IConsumer<SystemWarningCreatedEvent>` [1] [3]. It dynamically modifies the admin navigation menu and raises warnings if the plugin is misconfigured.

### Menu Construction
- **Method:** `GetNodeAsync`
- **Logic:**
  1. Resolves localization resources for titles.
  2. Verifies permissions using `IPermissionService` to check if the current user has rights to configure plugins or manage the club system.
  3. Constructs an `ApolloCoreAdminMenuItem` containing child nodes for **Manage** and **Configure**.
  4. Inserts the menu after the **Help** menu and before the **Local plugins** menu.

### Warning Handler
- **Method:** `HandleEventAsync(SystemWarningCreatedEvent eventMessage)`
- **Logic:** Currently provides a placeholder for system configuration warnings (e.g., if a license key is missing or expired).

---

## 6. References

- [1] [Apollo Club System Repository](https://github.com/staffclubsystem/Nop.Plugin.Apollo.ClubSystem) - Source code and assets for the Club System plugin.
- [2] [https://docs.nopcommerce.com/en/developer/tutorials/inversion-of-control.html](https://docs.nopcommerce.com/en/developer/tutorials/inversion-of-control.html) - Official documentation on registering services in nopCommerce.
- [3] [Select Systems International Apollo Core](https://github.com/SelectSystemsInternational/Nop.Plugin.Apollo.Core) - Shared kernel infrastructure repository.

---

*Link back to **[README.md](README.md)**.*
