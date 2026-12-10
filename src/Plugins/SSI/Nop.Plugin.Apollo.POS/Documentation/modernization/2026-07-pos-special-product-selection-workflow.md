# POS Special-Product Selection Workflow

## Purpose

Apollo POS can now launch a specialised product-selection journey without knowing which plugin owns the product, what route it uses, or how it writes cart data. This replaces the former Reservation-specific accommodation launch logic.

Normal products and ordinary product-attribute entry remain in the standard POS workflow. A product is diverted only when an installed provider claims it through the Apollo Core selection-provider contract.

## POS responsibilities

POS supplies only the generic context required to start a selection:

| Value | Purpose |
|---|---|
| Selected product and optional variant | Lets Apollo Core ask registered providers whether one owns the selection experience. |
| Member customer | Identifies the cart that should ultimately receive the specialised selection. |
| Initiating operator | Binds the handoff to the staff user who started it. |
| Store and local member-screen return path | Establishes the trusted POS context server-side. |

Apollo Core returns either no launch target, which preserves the normal POS flow, or a provider-owned launch URL containing only an opaque `handoff` token. POS does not know the provider’s product classification, route, event identifiers, cart mappings, or page structure.

## Variant behaviour

Both `GetProductVariantsByProductId` and `SaveProductVariantId` ask Apollo Core to resolve a provider. Therefore a qualifying product or selected product variant redirects to the provider journey **before** normal product attributes are requested. Unclaimed variants continue to use the existing price, quantity, and attribute workflow.

## Security boundary

The browser receives an opaque token rather than a member ID or raw return URL. Apollo Core persists the provider, selected product scope, member, operator, store, expiry, and validated local return path. A provider must validate that token before using it and must complete it only after its cart update succeeds.

## Deployment and verification

Deploy compatible versions of all three plugins together:

1. `Nop.Plugin.Apollo.Core` — provider contract, token model, migration, and handoff service.
2. `Nop.Plugin.Apollo.POS` — generic launch request from product and variant selection.
3. The relevant provider plugin, initially `Nop.Plugin.Apollo.Reservation` — product ownership, selection UI, cart persistence, and completion.

Manual verification should cover an ordinary product, an ordinary product with attributes, a claimed special product, a claimed special variant, token expiry, invalid token access, a successful member-cart return, and a normal storefront selection with no token.
