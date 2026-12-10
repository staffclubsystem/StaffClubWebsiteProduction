# Apollo Special-Product Selection Workflow

## Objective

This Core-owned workflow allows any Apollo or third-party plugin to host a specialised product-selection journey while Apollo POS remains unaware of plugin-specific product types, routes, events, attributes, or cart persistence rules.

## Roles

| Component | Responsibility |
|---|---|
| Apollo POS | Requests a generic selection launch for a member, selected product or variant, initiating operator, store, and local return path. |
| Apollo Core | Resolves registered providers, persists an opaque handoff, validates its lifecycle, and returns a provider-owned launch URL. |
| Provider plugin | Claims products it owns, creates its launch route, validates the handoff during its UI journey, writes its cart data, and completes the handoff. |

## Public contract

Provider plugins implement `IComplexProductSelectionProvider` and register it in their startup class. The contract has two responsibilities:

1. `CanHandleAsync` determines whether the provider owns the requested product-selection experience.
2. `CreateLaunchUrlAsync` creates a provider-owned launch target for the persisted handoff.

Apollo Core evaluates providers by `Priority`, then `SystemName`. The first provider that claims the product owns the selection journey. If no provider claims it, POS continues its normal product or attribute workflow.

## Opaque handoff

The `ComplexProductSelectionHandoff` record persists only server-side data needed to complete the journey:

- provider system name;
- source system name;
- selected product and optional variant;
- member whose cart will receive the result;
- initiating operator;
- store;
- validated local return URL;
- expiry and completion/cancellation state.

The browser receives only a cryptographically random `handoff` token. It never receives the member identifier or raw return route as a query parameter.

## Completion rules

A provider must:

1. Load an active handoff using its own system name.
2. Confirm that each selected product is within the original product scope.
3. Confirm the initiating operator and store context where applicable.
4. Persist its specialised cart data against the stored member.
5. Call `CompleteAsync` only after persistence succeeds.
6. Redirect to the Core-stored local return URL.

Expired, cancelled, completed, mismatched-provider, or mismatched-product handoffs must be rejected. Normal storefront flows are unchanged when no handoff token is supplied.

## Adding a new provider

A future plugin—for example Appointments, Event Tickets, Rentals, or a membership entitlement selector—should add a provider class, register `IComplexProductSelectionProvider`, implement its selection UI, and complete the shared token after it updates the member cart. It should not require a POS code change unless the POS needs an unrelated UI enhancement.
