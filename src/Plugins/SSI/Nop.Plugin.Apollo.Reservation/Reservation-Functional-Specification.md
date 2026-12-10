# Apollo Reservation Functional Specification

## 1. Overview

`Nop.Plugin.Apollo.Reservation` extends nopCommerce with reservation-based product functionality. It allows standard nopCommerce products to support booking, appointment, accommodation and rental workflows.

The module is designed to operate as part of the Apollo framework and depends on `Nop.Plugin.Apollo.Core` for shared services and common infrastructure.

## 2. Business Purpose

The plugin supports businesses that need to sell or manage time, date or availability-based products through nopCommerce.

Typical use cases include:

- Accommodation reservations
- Room or space bookings
- Event bookings
- Appointment scheduling
- Equipment or product rentals
- Calendar-based booking workflows

## 3. Supported Reservation Modes

### 3.1 Accommodation

Accommodation mode supports reservation products where customers select dates, room types or availability periods.

Typical examples:

- Hotel rooms
- Holiday accommodation
- Campsites
- Venue rooms
- Shared facilities

### 3.2 Booking

Booking mode supports event or calendar booking products.

Typical examples:

- Classes
- Tours
- Events
- Sessions
- Group bookings

### 3.3 Appointment

Appointment mode supports scheduled appointment products.

Typical examples:

- Consultations
- Service appointments
- Professional bookings
- Time-slot based services

### 3.4 Rental

Rental mode supports products hired or rented for a defined period.

Typical examples:

- Equipment hire
- Vehicle hire
- Tool rental
- Short-term product rental

Rental products can use a standard period hire duration by setting `RentalPriceLength` on the product to a non-zero value.

## 4. High-Level User Flow

```text
Customer browses product
        │
        ▼
Customer selects reservation date / period / option
        │
        ▼
System checks product availability
        │
        ▼
Customer adds reservation product to cart
        │
        ▼
Reservation details are stored against cart/order data
        │
        ▼
Customer completes checkout
        │
        ▼
Reservation is linked to order and order item
        │
        ▼
Administration can review booking, order and availability data
```

## 5. Administration Functions

The administration area supports configuration and management of reservation functionality.

Key administration areas include:

- Plugin configuration
- Enabling or disabling reservation modes
- Accommodation configuration
- Booking configuration
- Appointment configuration
- Rental configuration
- Product reservation settings
- Product availability settings
- Sales/reporting views
- Import/export support
- PDF/report generation

## 6. Customer-Facing Functions

Customer-facing functions include:

- Accommodation search
- Availability display
- Date or time selection
- Booking form display
- Reservation-aware add-to-cart processing
- Reservation cart handling
- Customer calendar display, where enabled

## 7. Configuration Settings

The plugin stores settings through nopCommerce settings infrastructure.

Important configuration options include:

| Setting Area | Purpose |
|---|---|
| Plugin Enabled | Controls whether the plugin is active |
| Accommodation Enabled | Enables accommodation/calendar mode |
| Booking Enabled | Enables calendar booking mode |
| Appointment Enabled | Enables appointment mode |
| Rental Enabled | Enables rental mode |
| URL Patterns | Defines route tokens such as accommodation, booking, appointment and rental |
| Maximum Number of Nights | Limits the length of accommodation bookings |
| Display Quantity Entry | Controls whether quantity entry is shown |
| Display Customer Calendar | Controls account/calendar display |
| Display Cart After Adding Product | Controls post-add-to-cart navigation |
| Automatically Cancel Orders | Enables cancellation logic for unpaid Apollo orders |
| Send Order Reminders | Enables reminder processing |
| Order Reminder Days | Sets the reminder lead time |
| Attachment File Location | Defines export/report file location |
| Supported Store Themes | Controls supported theme list |

## 8. Access and Licensing Behaviour

The plugin includes an access model through `ApolloAccessSettings`.

Access can be controlled for:

- System access
- Accommodation access
- Booking access
- Rental access
- Appointment access

The access flags are derived from the reservation plugin key and saved into settings.

## 9. Order and Cart Behaviour

The plugin integrates with nopCommerce cart and order systems.

Key concepts include:

- Reservation products remain nopCommerce products.
- Availability and reservation metadata are linked to cart/order behaviour.
- Orders can be mapped to reservation availability records.
- Paid orders can be used for reminder and reporting processes.
- Reservation cart processing is handled through reservation-specific cart services and public controllers.

## 10. Reporting and Output

The plugin includes support for:

- PDF generation
- Reservation sales views
- Export/import functions
- Report attribute mapping for participant/customer details

## 11. Installation Behaviour

During installation, the plugin creates or configures:

- Default plugin settings
- Default access settings
- Status colour settings
- Product default availability settings
- Localisation resources
- Permissions
- Common reservation data
- Scheduled tasks

Configuration data is retained on uninstall unless delete settings are enabled.

## 12. Functional Risks and Considerations

| Area | Consideration |
|---|---|
| Configuration | Multiple reservation modes increase configuration complexity |
| Product setup | Reservation products depend on correct product attributes and availability setup |
| Order integrity | Reservation/order mappings must remain consistent with order items |
| Theme support | Custom views may need checking across supported themes |
| Licensing/access | Access flags must match the customer licence/key model |
| Upgradeability | Deep integration with nopCommerce cart/order/product services requires regression testing during upgrades |

## 13. Recommended Test Areas

- Plugin install/uninstall
- Enabling each reservation mode
- Accommodation product setup
- Booking product setup
- Appointment product setup
- Rental product setup
- Availability display
- Add-to-cart behaviour
- Checkout completion
- Reservation to order mapping
- Paid order reminder selection
- PDF/report output
- Import/export processing
- Theme rendering
- Multi-store behaviour
