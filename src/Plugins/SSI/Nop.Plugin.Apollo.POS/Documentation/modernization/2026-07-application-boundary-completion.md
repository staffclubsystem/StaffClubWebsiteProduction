# Apollo POS application-boundary completion

## Outcome

The monolithic `ApolloPOSOrderProcessingService` and its public legacy interface have been removed. The member checkout controllers continue to depend only on `IPosOrderWorkflowService`, while the workflow delegates the two POS transitions to focused application and infrastructure components.

## Final dependency direction

```text
Member checkout controllers
    -> IPosOrderWorkflowService
        -> IPosOrderExecutionGateway
            -> IPosOrderPreparationGateway
            -> IPosPendingOrderGateway
            -> IPosPaymentProcessorGateway
            -> IPosPaymentOrderGateway
            -> IPosOrderLifecycleWorkflow
                -> nopCommerce services and events
```

| Component | Responsibility |
|---|---|
| `PosOrderContext` | Explicit validated checkout state shared between preparation, persistence, payment, and lifecycle work. |
| `NopPosOrderPreparationGateway` | Customer, cart, address, shipping, checkout-attribute, total, tax, affiliate, and recurring-cart preparation. |
| `NopPosPendingOrderGateway` | Pending-order persistence, order-item conversion, discount and gift-card usage history, and first recurring payment creation. |
| `NopPosPaymentProcessorGateway` | Provider selection, activation validation, standard payment execution, and recurring-payment dispatch. |
| `NopPosPaymentOrderGateway` | Payment-result persistence with masked-card-only storage and provider transaction metadata. |
| `PosOrderLifecycleWorkflow` | Order-created notifications, checkout reset, activity and event publication, paid-order notifications, and purchased-product role assignment. |
| `NopPosOrderExecutionGateway` | Narrow composition root for pending-order creation and payment application, including the retained nopCommerce-compatible duplicate-order lock. |

## Removed boundaries

The following legacy implementation has been removed:

| Removed component | Replacement |
|---|---|
| `Services/IApolloPOSOrderProcessingService.cs` | `IPosOrderExecutionGateway` |
| `Services/ApolloPOSOrderProcessingService.cs` | `NopPosOrderExecutionGateway` plus focused preparation, pending-order, payment, and lifecycle components |
| Nested `PlaceOrderContainer` | `Application/PosOrderContext.cs` |

## Concurrency note

The named mutex and cache-backed minimum-order-placement interval are retained in `NopPosOrderExecutionGateway`. This follows nopCommerce's cross-process duplicate-order protection pattern. Because a named mutex cannot be safely held across an `await`, the gateway deliberately bridges the contained operation synchronously only inside that narrow lock scope. All normal, unlocked execution remains asynchronous.

## Validation commands

The production plugin and direct test project must be run against the supported nopCommerce source root. The following commands describe the expected validation sequence:

```bash
DOTNET_ROOT=/path/to/dotnet PATH=/path/to/dotnet:$PATH \
  dotnet build Nop.Plugin.Apollo.POS.csproj \
  -p:SolutionDir=/path/to/nopCommerce/src/

DOTNET_ROOT=/path/to/dotnet PATH=/path/to/dotnet:$PATH \
  dotnet test Tests/Nop.Plugin.Apollo.POS.Tests/Nop.Plugin.Apollo.POS.Tests.csproj \
  -p:SolutionDir=/path/to/nopCommerce/src/
```

The initial automated characterization suite validates masked-card persistence and missing-order rejection in `NopPosPaymentOrderGateway`. Follow-on tests should cover the full member-to-pending-order-to-payment journey, payment-provider failures, recurring carts, impersonated checkout, and the named-lock interval path.

## Upgrade rule

New presentation code must depend on application contracts, not on nopCommerce order-processing implementation types or infrastructure gateways. A future nopCommerce upgrade must reconcile each focused gateway against the target core tag and record the evidence in `CORE_FORK_LEDGER.md`.
