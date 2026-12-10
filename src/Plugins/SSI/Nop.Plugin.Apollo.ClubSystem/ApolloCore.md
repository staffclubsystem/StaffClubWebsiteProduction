# Nop.Plugin.Apollo.Core — Plugin Reference

## Repository Details

| Property | Value |
|---|---|
| **Repository** | `SelectSystemsInternational/Nop.Plugin.Apollo.Core` |
| **Visibility** | Private |
| **Organisation** | Select Systems International |
| **Default Branch** | `main` |
| **Version** | `4.90.4.1` |
| **nopCommerce Target** | `4.90` (nopCommerce v4.9) |
| **Target Framework** | `net9.0` |
| **Plugin Output Directory** | `Presentation\Nop.Web\Plugins\SSI.Apollo.Core\` |
| **Created** | 2 June 2026 |
| **Last Push** | 6 June 2026 |
| **Total Files** | 2,642 |

---

## Purpose

`Nop.Plugin.Apollo.Core` is the **foundational plugin** for the Apollo plugin suite. It provides shared infrastructure, services, and utilities consumed by other Apollo plugins and Customer Project solutions. It is a **required dependency** for all other Apollo System plugins. The `IApolloCorePlugin` interface (defined in `Infrastructure/`) is the contract that all dependent Apollo plugins implement.

---

## Source Code Structure

The plugin follows standard nopCommerce plugin architecture with the following top-level namespaces and folders:

| Folder | Contents |
|---|---|
| `Components/` | `CustomCustomerNavigation.cs`, `CustomerCalendarViewComponent.cs` — view components for front-end rendering |
| `Controllers/` | Admin and front-end MVC controllers |
| `Data/` | Entity mappings, schema migrations, and record builders |
| `Domain/` | Domain entities: `ProductAvailability`, `ProductAvailabilityStatus`, `ProductOrderMapping`, `ProductTypeExtension` |
| `Factories/` | Model factories including custom overrides for customer, order, product, and shopping cart models |
| `Filters/` | `ApolloFilters.cs` — action filters |
| `Infrastructure/` | Plugin manager, settings, system helper, `IApolloCorePlugin` interface, startup registration, and route provider |
| `Models/` | View models for configuration, management, locale resources, calendar, and product type extensions |
| `Services/` | Core business logic (see below) |
| `Tasks/` | `ApolloTask.cs` — scheduled task support |
| `ViewEngine/` | `CustomViewEngine.cs` — theme-aware view resolution |
| `Views/` | Razor views for admin configuration, management, locale resources, and multi-theme front-end overrides |

---

## Key Services

The `Services/` folder contains both Apollo-specific services and nopCommerce service overrides.

### Apollo-Specific Services

| Service | Interface | Purpose |
|---|---|---|
| `ApolloCoreService` | `IApolloCoreService` | Core shared service logic |
| `ApolloInstallService` | `IApolloInstallService` | Plugin install/uninstall data management |
| `ApolloMessageService` | `IApolloMessageService` | Messaging and notification support |
| `ApolloPdfService` | `IApolloPdfService` | PDF document generation |
| `ProductAvailabilityService` | `IProductAvailabilityService` | Booking/rental availability management |
| `ProductOrderMappingService` | `IProductOrderMappingService` | Maps products to orders for booking workflows |
| `ProductTypeExtensionsService` | `IProductTypeExtensionsService` | Extended product type configuration |
| `CoreMenuEventConsumer` | — | Admin menu event integration |

### nopCommerce Service Overrides

| Override Class | Replaces |
|---|---|
| `CustomCheckoutAttributeFormatter` | `ICheckoutAttributeFormatter` |
| `CustomOrderProcessingService` | `IOrderProcessingService` |
| `CustomOrderReportService` | `IOrderReportService` |
| `CustomPriceCalculationService` | `IPriceCalculationService` |
| `CustomPriceFormatter` | `IPriceFormatter` |
| `CustomProductAttributeFormatter` | `IProductAttributeFormatter` |
| `CustomProductAttributeParser` | `IProductAttributeParser` |
| `CustomProductService` | `IProductService` |
| `CustomShoppingCartService` | `IShoppingCartService` |
| `CustomWorkflowMessageService` | `IWorkflowMessageService` |

---

## NuGet Dependencies

| Package | Version | Purpose |
|---|---|---|
| `iTextSharp.LGPLv2.Core` | 3.7.4 | PDF generation |
| `QRCoder` | 1.4.1 | QR code generation |
| `System.Drawing.Common` | 4.7.0 | Image and graphics support |

---

## Front-End Theme Support

The `Views/FrontView/` folder contains theme-specific view overrides for multiple nopCommerce themes. Each theme has overrides for the `_AddToCart`, `_AddToWishlist`, `_ProductBox`, and `OrderSummary` components.

**Supported themes:**

- Kingdom
- Brooklyn
- DefaultClean
- Emporium
- Motion
- Pacific
- Prisma

---

## Content Assets

The `Content/` folder bundles the following third-party and static assets:

| Asset | Details |
|---|---|
| **FullCalendar v6.1.20** | Calendar UI library for booking/appointment views |
| **Kendo UI 2020.1.406** | UI components including culture files and JavaScript |
| **Custom CSS** | Booking forms, appointment forms, calendar, and sales views across all supported themes |
| **Calibri font family** | TTF font files (Regular, Bold, Italic, Light variants) for PDF generation |
| **FreeSerif font** | Fallback font for PDF generation |
| **Sample images** | Product and category images for development and demo purposes |

---

## Configuration Settings (`ApolloCoreSettings`)

Key configurable settings exposed through the nopCommerce admin panel:

| Setting | Type | Description |
|---|---|---|
| `Enabled` | `bool` | Activates the plugin |
| `TestMode` | `bool` | Enables test/sandbox mode |
| `SupportedStoreThemes` | `string` | Comma-separated list of active themes |
| `PublicKey` / `PrivateKey` | `string` | API key pair for integrations |
| `DisplayCustomerCalendar` | `bool` | Shows the customer-facing booking calendar |
| `SeparateProductBookings` | `bool` | Isolates bookings per product |
| `OnlyBookOneProductType` | `bool` | Restricts cart to a single product type |
| `DisplayCartAfterAddingProduct` | `bool` | Redirects to cart on add-to-cart |
| `AutomaticallyCancelOrders` | `bool` | Enables scheduled order cancellation |
| `DeleteTablesOnUninstall` | `bool` | Drops plugin database tables on uninstall |
| `DeleteConfigurationDataOnUninstall` | `bool` | Removes configuration data on uninstall |
| `FontFileName` | `string` | Font file used for PDF output |
| `ReportType` | `string` | Report output format |
| `AttachFileLocation` | `string` | Path for email attachment files |

---

## Plugin Metadata (`plugin.json`)

```json
{
  "Group": "Apollo System",
  "FriendlyName": "Apollo Core",
  "SystemName": "Apollo.Core",
  "Version": "4.90.4.34",
  "SupportedVersions": [ "4.90" ],
  "Author": "Select Systems International - www.SelectSystems.com.au",
  "DisplayOrder": 1,
  "FileName": "Nop.Plugin.Apollo.Core.dll",
  "Description": "This plugin is the Core Plugin required for other Apollo System Plugins",
  "DependsOnSystemNames": null
}
```

---

## Licence

Private — Select Systems International. All rights reserved.
