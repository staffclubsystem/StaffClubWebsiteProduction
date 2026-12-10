# Nop.Plugin.Apollo.Reservation

**nopCommerce Version:** 4.9  
**Visibility:** Private  
**Organisation:** Select Systems International

## Overview

`Nop.Plugin.Apollo.Reservation` is the first business application built on the Apollo Framework.

The plugin extends nopCommerce with reservation, booking, appointment, accommodation, event and rental management capabilities while leveraging the shared infrastructure and services provided by `Nop.Plugin.Apollo.Core`.

## Relationship to Apollo Core

Apollo Reservation is dependent on Apollo Core.

```text
nopCommerce
    │
Apollo.Core
    │
Apollo.Reservation
```

Apollo Core provides:

- Shared services
- Common domain models
- Infrastructure and dependency registration
- Utility functions
- Configuration support
- Reusable business components

Apollo Reservation provides:

- Appointment booking
- Accommodation reservations
- Event bookings
- Rental product management
- Reservation workflows
- Customer and administration functions

## Key Features

- Appointment scheduling
- Accommodation booking management
- Event reservations
- Rental product support
- Reservation lifecycle management
- Integration with standard nopCommerce products and customers

### Rental Enhancements

- Rentals can be configured with a standard hire duration.
- Set `RentalPriceLength` on the product to a non-zero value to enable standard rental periods.

## Documentation

| Document | Purpose |
|---|---|
| [Reservation-Architecture.md](Reservation-Architecture.md) | Technical architecture, components, dependencies and plugin structure |
| [Reservation-Functional-Specification.md](Reservation-Functional-Specification.md) | Functional overview, supported modes, settings, risks and test areas |
| [Reservation-Data-Model.md](Reservation-Data-Model.md) | Main data concepts, entity relationships and data integrity considerations |
| [Reservation-Process-Flows.md](Reservation-Process-Flows.md) | Installation, configuration, customer, cart, order and reporting process flows |

## Architecture

Apollo Reservation is designed as a business module within the broader Apollo ecosystem.

Future Apollo modules may include:

- Company Management
- Materials Management
- Point of Sale
- Additional industry-specific applications

All modules share common functionality through Apollo Core.

## Dependencies

- nopCommerce 4.9
- Nop.Plugin.Apollo.Core
- .NET 9.0 (`net9.0`)

## Licence

Private — Select Systems International. All rights reserved.