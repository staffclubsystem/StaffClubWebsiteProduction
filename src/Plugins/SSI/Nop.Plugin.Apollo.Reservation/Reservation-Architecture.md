# Apollo Reservation Architecture

## Purpose

`Nop.Plugin.Apollo.Reservation` is a business module in the Apollo plugin ecosystem. It extends nopCommerce with reservation, booking, appointment, accommodation and rental product capabilities.

The plugin is dependent on `Nop.Plugin.Apollo.Core`, which provides shared Apollo framework services, settings, infrastructure and common business components.

## Platform Relationship

```text
nopCommerce 4.9
    │
    ▼
Nop.Plugin.Apollo.Core
    │
    ▼
Nop.Plugin.Apollo.Reservation
```

## Plugin Identity

The plugin is registered with nopCommerce as:

| Field | Value |
|---|---|
| Group | Apollo System |
| Friendly Name | Apollo Reservations |
| System Name | Apollo.Reservation |
| Version | 4.90.4.35 |
| Supported nopCommerce Version | 4.90 |
| Dependency | Apollo.Core |

## Main Components

### Plugin Entry Point

`ApolloReservationPlugin.cs` is the plugin entry point. It handles:

- Plugin configuration URL registration
- Widget zone registration
- Install and uninstall processing
- Default reservation settings
- Default access settings
- Localisation resources
- Default product settings
- Installation of permissions, common data and scheduled tasks

### Startup and Dependency Injection

`Infrastructure/NopStartup.cs` registers reservation services and factories with nopCommerce dependency injection.

Registered services include:

- `IReservationCartService`
- `IReservationInstallService`
- `IReservationPdfService`
- `IReservationService`
- `IReservationAvailabilityService`
- `IReservationExportImportManager`
- `IAccommodationModelFactory`
- `IAccommodationSearchModelFactory`

The startup class also registers:

- `ApolloActionFilter`
- `CustomViewEngine`

### Admin Controller

`ApolloReservationController` provides administration and configuration functionality. It coordinates nopCommerce services, Apollo Core services, reservation services, order services, payment services, product services and model factories.

The controller acts as the main administration endpoint for the reservation module.

### Public Controllers

Public-facing functionality is handled through controllers such as:

- `AccommodationSearchController`
- `ReservationShoppingCartController`

These support customer-facing search, availability selection and shopping-cart integration.

### Services

The reservation services provide the main business logic:

| Service | Purpose |
|---|---|
| `ReservationService` | Main reservation business service |
| `ReservationAvailabilityService` | Availability lookup and availability handling |
| `ReservationCartService` | Cart-specific reservation behaviour |
| `ReservationInstallService` | Installation, setup and removal of configuration data |
| `ReservationPdfService` | PDF/report output for reservation records |
| `ReservationExportImportManager` | Import/export support |
| `ReservationMenuEventConsumer` | Admin menu integration |

### Factories

Factories prepare models for views and user interfaces.

| Factory | Purpose |
|---|---|
| `AccommodationModelFactory` | Prepares accommodation/reservation admin and display models |
| `AccommodationSearchModelFactory` | Prepares public search models |

## Key Dependencies

The plugin depends heavily on standard nopCommerce services including:

- Product service
- Product attribute service
- Shopping cart service
- Order service
- Order processing service
- Payment service
- Customer service
- Store context
- Store mapping
- ACL and permissions
- Localisation
- Logging
- Generic attributes
- URL records

It also depends on Apollo Core services including:

- `IApolloCoreService`
- Apollo Core settings
- Apollo access settings
- Apollo status colour settings
- Product type extension services
- Product order mapping services

## Main Functional Areas

The plugin supports four major reservation modes:

| Mode | Description |
|---|---|
| Accommodation | Date-based accommodation or room-style reservations |
| Booking | Event or calendar booking products |
| Appointment | Appointment scheduling products |
| Rental | Rental products with defined hire periods |

These modes can be enabled or disabled through plugin settings and licensing/access settings.

## Configuration Model

The plugin stores configuration through nopCommerce settings classes, including:

- `ApolloReservationSettings`
- `ApolloAccessSettings`
- `ApolloStatusColorSettings`
- `ProductDefaultSettings`

Key configuration areas include:

- Plugin enablement
- Accommodation enablement
- Booking enablement
- Appointment enablement
- Rental enablement
- URL pattern tokens
- Maximum number of nights/reservations
- Cart display behaviour
- Reminder settings
- Report settings
- Theme support
- Attachment file location
- Demo/test mode

## Installation Behaviour

On install, the plugin:

1. Generates default licence/access key values.
2. Saves default reservation settings.
3. Saves default status colour settings.
4. Saves default access settings.
5. Saves default product availability settings.
6. Adds localisation resources.
7. Installs common configuration data.
8. Installs permissions.
9. Installs localisation support.
10. Installs scheduled tasks.

On uninstall, configuration data is removed only if the relevant delete settings are enabled.

## Technical Observations

- The plugin is architecturally significant because it validates the Apollo Core framework model.
- It is not a simple isolated nopCommerce plugin; it is a business application module.
- It integrates deeply with nopCommerce product, order, cart, payment and customer services.
- It uses Apollo Core to avoid duplicating shared functionality.
- The dependency on Apollo Core is explicitly declared in `plugin.json`.

## Recommended Future Documentation

Recommended supporting documents:

- Reservation functional specification
- Reservation data model
- Reservation process flows
- Reservation installation and configuration guide
- Reservation testing checklist
