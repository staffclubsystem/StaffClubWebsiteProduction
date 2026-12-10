# Apollo Reservation Process Flows

## Purpose

This document describes the main user and system process flows for `Nop.Plugin.Apollo.Reservation`.

The process flows are intended to help developers, testers and future maintainers understand how reservation products move from setup through customer selection, cart processing, checkout and administration.

## 1. Plugin Installation Flow

```text
Administrator installs plugin
        │
        ▼
ApolloReservationPlugin.InstallAsync()
        │
        ├── Load current store
        ├── Create default settings
        ├── Save reservation settings
        ├── Save status colour settings
        ├── Save access settings
        ├── Save product default settings
        ├── Add localisation resources
        ├── Install common configuration
        ├── Install permissions
        ├── Install localisation support
        └── Install scheduled tasks
        │
        ▼
Plugin available in nopCommerce admin
```

## 2. Configuration Flow

```text
Administrator opens plugin configuration
        │
        ▼
Admin/ApolloReservation/Configure
        │
        ▼
ApolloReservationController
        │
        ├── Load reservation settings
        ├── Load Apollo Core settings
        ├── Load access settings
        ├── Display enabled reservation modes
        └── Save changed configuration
```

Configuration controls the availability of:

- Accommodation mode
- Booking mode
- Appointment mode
- Rental mode
- URL patterns
- Display options
- Reminder settings
- Report options
- Theme support

## 3. Reservation Product Setup Flow

```text
Administrator creates or edits product
        │
        ▼
Configure Apollo product settings
        │
        ├── Select product reservation mode
        ├── Configure product attributes
        ├── Configure calendar behaviour
        ├── Configure availability defaults
        └── Save product setup
        │
        ▼
Product becomes available for reservation flow
```

## 4. Customer Accommodation Search Flow

```text
Customer opens accommodation/search page
        │
        ▼
AccommodationSearchController
        │
        ▼
AccommodationSearchModelFactory
        │
        ├── Build search model
        ├── Apply date/search criteria
        ├── Check product availability
        └── Return matching products/options
        │
        ▼
Customer selects option
```

## 5. Customer Booking Selection Flow

```text
Customer opens reservation product
        │
        ▼
Reservation-specific product display
        │
        ├── Show calendar or selection options
        ├── Show available dates/times
        ├── Show remaining availability
        └── Capture customer selection
        │
        ▼
Customer submits add-to-cart request
```

## 6. Reservation Add-to-Cart Flow

```text
Customer submits booking form
        │
        ▼
ReservationShoppingCartController
        │
        ├── Read selected date/time/options
        ├── Read additional product selections
        ├── Validate selected availability
        ├── Prepare reservation attributes
        ├── Add product to shopping cart
        └── Apply reservation-specific cart behaviour
        │
        ▼
Customer continues shopping or views cart
```

## 7. Checkout and Order Flow

```text
Customer proceeds to checkout
        │
        ▼
Standard nopCommerce checkout
        │
        ▼
Order created
        │
        ▼
Reservation order mapping created/used
        │
        ├── Link order item to product
        ├── Link order item to availability
        └── Preserve booking context
        │
        ▼
Reservation available for administration and reporting
```

## 8. Reminder Flow

```text
Scheduled task starts
        │
        ▼
Reservation service checks reminder settings
        │
        ▼
Query paid, non-cancelled reservation orders
        │
        ▼
Filter by availability date and reminder window
        │
        ▼
Prepare/send reminder messages where enabled
```

## 9. PDF / Report Flow

```text
Administrator requests reservation report/output
        │
        ▼
ReservationPdfService or export/import manager
        │
        ├── Load order/reservation data
        ├── Apply report settings
        ├── Format output
        └── Generate file/report
```

## 10. Uninstall Flow

```text
Administrator uninstalls plugin
        │
        ▼
ApolloReservationPlugin.UninstallAsync()
        │
        ├── Check delete configuration setting
        ├── Remove mode-specific products/configuration if enabled
        ├── Remove common configuration if enabled
        ├── Remove permissions if enabled
        ├── Remove scheduled tasks if enabled
        ├── Remove localisation resources if enabled
        └── Remove settings if enabled
```

## 11. Testing Checklist

| Process | Test Scenario |
|---|---|
| Installation | Plugin installs and appears in admin |
| Configuration | Settings save and reload correctly |
| Accommodation | Accommodation products can be searched and booked |
| Booking | Booking products show available dates/times |
| Appointment | Appointment products allow date/time selection |
| Rental | Rental products respect hire duration settings |
| Cart | Reservation details carry into cart correctly |
| Checkout | Reservation order completes successfully |
| Mapping | Order item links to reservation availability |
| Reminder | Reminder query selects the correct orders |
| PDF/report | Report output generates without error |
| Theme | Public views render in supported themes |
| Multi-store | Store-specific behaviour works correctly |
| Uninstall | Data retention/deletion follows settings |
