# POS application-boundary modernization

## Purpose

This branch introduces the first narrow application boundary for Apollo POS checkout work, removes the global public `CustomerController` replacement, and reduces the copied nopCommerce order-processing surface. It is a `LOCAL-FIX` modernization change, not an upstream synchronization.

## Implemented changes

| Area | Change | Architectural result |
|---|---|---|
| Checkout boundary | Added `IPosOrderWorkflowService` and `PosOrderWorkflowService`. | Admin member checkout actions now depend on a two-operation POS workflow contract rather than directly on the broad legacy order-processing service. |
| Controller resilience | Added explicit failure handling before dereferencing a pending-order result. | A failed pending-order result returns the member edit page with notifications instead of assuming `PlacedOrder` is non-null. |
| Public account controller | Removed `CustomCustomerController`, its explicit project inclusion, and the DI registration that replaced `Nop.Web.Controllers.CustomerController`. | Apollo uses the supported nopCommerce public account controller rather than carrying a broad global fork. |
| Order-processing surface | Narrowed `IApolloPOSOrderProcessingService` to pending-order creation and payment application; removed unused copied lifecycle methods from the legacy service tail. | The plugin no longer exposes unused copies of standard delete, cancel, paid-state, totals, validation, and recurring-payment behavior. |
| Payment data boundary | Prevented full card number, CVV, expiry, card type, and cardholder-name persistence in the custom POS payment path. | Only a masked card reference and provider transaction metadata are retained. |
| Upgrade governance | Added `docs/compatibility/CORE_FORK_LEDGER.md`. | Future nopCommerce upgrades have a version-controlled reconciliation record and commit-classification policy. |

## Behavior impact

The retired `CustomCustomerController` contained a broad copied implementation of nopCommerce public account actions. Its principal Apollo-specific behavior redirected an impersonation logout to `Admin/Member/Edit`. With the global replacement removed, public customer/account actions—including impersonated logout—now follow the current nopCommerce core controller behavior. This is intentional because retaining that one redirect did not justify replacing the complete core customer controller.

Any future Apollo-specific public account outcome must be implemented as a narrow plugin route, policy, event consumer, or other supported extension seam. A global replacement of a core controller requires an ADR, explicit expiration date, and approval under the core-fork ledger.

## Validation performed

The branch was built against the nopCommerce 4.90 source with .NET SDK 9.0.100. The validation confirmed a successful compile, a generated plugin DLL and `plugin.json`, the absence of the retired customer-controller source and registration, and the absence of the previously removed iTextSharp binary. Static checks confirmed that full card/CVV/expiry encryption assignments and unused legacy order-lifecycle method declarations are no longer present.

The repository does not currently contain an automated test project. Before modifying checkout semantics further, implement the unit, integration, and upgrade test workstream defined in the modernization roadmap.

## Follow-up work

The remaining `ApolloPOSOrderProcessingService` still contains custom pending-order and payment-application logic. The next refactoring slice should extract its cart/order/payment interactions behind focused nopCommerce gateway interfaces and characterize current behavior with automated tests before each extraction.
