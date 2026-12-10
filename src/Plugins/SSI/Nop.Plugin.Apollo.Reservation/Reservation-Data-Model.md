# Apollo Reservation Data Model

## Purpose

This document describes the main data concepts used by `Nop.Plugin.Apollo.Reservation`.

The plugin builds on nopCommerce product, cart, order, customer and store data, and extends those concepts with Apollo reservation-specific availability and order mapping records.

## Core nopCommerce Entities Used

| nopCommerce Entity | Usage |
|---|---|
| `Product` | Reservation, accommodation, booking, appointment and rental products |
| `ProductAttribute` | Date, time, option and display configuration |
| `ProductAttributeMapping` | Product-specific reservation attribute setup |
| `ShoppingCartItem` | Temporary cart record before checkout |
| `Order` | Completed customer order |
| `OrderItem` | Purchased reservation product line |
| `Customer` | Customer making the reservation |
| `Store` | Store context for multi-store operation |
| `UrlRecord` | SEO and routing support |
| `Category` | Reservation product grouping |
| `ProductCategory` | Product/category relationship |
| `ProductTemplate` | Template support for Apollo product display |
| `LocaleStringResource` | Plugin localisation text |

## Apollo Core Data Concepts Used

| Apollo Core Concept | Usage |
|---|---|
| `ProductTypeExtension` | Extends product behaviour for Apollo product modes |
| `ProductOrderMapping` | Links products/order items to Apollo availability or reservation records |
| Apollo settings | Shared configuration and access behaviour |
| Apollo logging | Centralised logging through Apollo Core |
| Product type extension services | Product mode and product behaviour support |

## Reservation-Specific Data Concepts

### Product Availability

`ProductAvailability` represents date, time and quantity availability for reservation products.

It is used to determine what can be selected or booked by the customer.

Typical availability concepts include:

- Product reference
- Related date
- Start and end time or period
- Quantity available
- Remaining availability
- Reservation mode or product type context

### Product Order Mapping

`ProductOrderMapping` links a nopCommerce `OrderItem` back to reservation availability data.

This is important because nopCommerce orders describe what was purchased, while a reservation system also needs to know when the booking applies and which availability record was consumed.

```text
Product
   │
   ▼
ProductAvailability
   │
   ▼
ProductOrderMapping
   │
   ▼
OrderItem
   │
   ▼
Order
```

## High-Level Entity Relationship

```text
Customer
   │
   ▼
ShoppingCartItem
   │
   ▼
Order ─── OrderItem
             │
             ▼
      ProductOrderMapping
             │
             ▼
      ProductAvailability
             │
             ▼
          Product
```

## Product Attribute Usage

The plugin uses nopCommerce product attributes to store or drive reservation behaviour.

| Attribute Concept | Purpose |
|---|---|
| Calendar First Day | Controls first day shown in calendar display |
| Calendar Multiselect | Controls whether multiple selections are allowed |
| Calendar Title | Controls display title mapping for calendar items |
| Start Date | Captures reservation start date |
| End Date | Captures reservation end date |
| Appointment Time | Captures selected appointment time |
| Room Type / Option | Captures selected accommodation or booking option |

## Settings Data

The plugin relies on several settings classes:

| Setting Class | Purpose |
|---|---|
| `ApolloReservationSettings` | Main plugin configuration |
| `ApolloAccessSettings` | Module access flags by reservation mode |
| `ApolloStatusColorSettings` | Status colour display defaults |
| `ProductDefaultSettings` | Default availability/product configuration values |

## Order Reminder Data Flow

Reminder processing uses paid, non-cancelled orders linked to reservation availability records.

```text
Order
   │ paid and not cancelled
   ▼
OrderItem
   │
   ▼
ProductOrderMapping
   │
   ▼
ProductAvailability.RelatedDate
   │
   ▼
Reminder selection window
```

## Data Integrity Considerations

| Area | Consideration |
|---|---|
| Product attributes | Incorrect attribute mapping may affect booking forms or calendar display |
| Availability records | Availability quantity and remaining quantity must be kept consistent |
| Order mapping | Completed reservation order items should map to the relevant availability record |
| Store context | Multi-store product and availability behaviour should be tested carefully |
| Uninstall behaviour | Configuration and data deletion depends on plugin delete settings |
| Reporting | Report attribute IDs must match actual product attributes |

## Recommended Future Detail

The next level of documentation should extract the exact domain classes and table mappings from the source code and produce:

- Table list
- Field list
- Primary keys
- Relationship summary
- Migration summary
- Example records for each reservation mode
