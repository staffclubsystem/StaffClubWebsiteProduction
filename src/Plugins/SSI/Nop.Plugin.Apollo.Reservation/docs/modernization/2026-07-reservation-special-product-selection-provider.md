# Reservation Special-Product Selection Provider

## Scope

Reservation is the first implementation of Apollo Core’s reusable special-product selection workflow. It currently claims **accommodation** and **calendar-rental** products. Other specialised product modes remain on their established paths until they receive their own provider implementation.

## Provider ownership

`ReservationComplexProductSelectionProvider` owns Reservation product classification and launch routing. Apollo POS does not know the Reservation route or product-type rules. When Core asks providers to handle a POS selection, Reservation claims an eligible product and returns its calendar launch URL with an opaque `handoff` token.

## Token propagation

`AccommodationFront`, both calendar templates, both accommodation order-form actions, date and span changes, and the accommodation add-to-cart request carry the same token. Direct `posCustomerId` and `returnUrl` browser parameters are no longer used.

## Cart completion

The accommodation cart endpoint resolves the Core handoff using the Reservation provider system name. For a token-backed request it verifies:

- the token is active, unexpired, and owned by Reservation;
- the source is Apollo POS;
- the current store and initiating operator match the stored handoff;
- the operator retains customer-impersonation permission;
- the stored member remains active and eligible;
- the selected event and every booked product remain within the original handoff product scope.

Only after all booking and cart mappings are saved does Reservation complete the token, end the matching member impersonation context, and redirect to the Core-stored local POS member screen. A normal storefront request without a token continues to add to the current customer cart and return to `/cart`.

## Deployment

Deploy Reservation with the corresponding Core and POS workflow versions. The new provider requires the Core selection service and persistent handoff migration; POS must use the generic launch contract.
