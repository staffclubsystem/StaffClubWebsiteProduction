# POS payment-gateway extraction

## Scope

This `LOCAL-FIX` branch continues the application-boundary modernization by extracting payment-provider execution and payment-result persistence from `ApolloPOSOrderProcessingService`. The scope is deliberately limited to one cohesive payment slice so that behavior remains reviewable without changing the member checkout contract.

## Architecture change

| Previous responsibility | New boundary | Implementation |
|---|---|---|
| Payment-provider selection, activation checks, standard payment execution, and recurring-payment dispatch. | `IPosPaymentProcessorGateway` | `NopPosPaymentProcessorGateway` |
| Loading the pending order, applying provider transaction metadata, enforcing masked-card-only storage, and updating the order. | `IPosPaymentOrderGateway` | `NopPosPaymentOrderGateway` |
| POS checkout orchestration. | `IPosOrderWorkflowService` and the retained legacy POS order service. | Existing workflow façade and `ApolloPOSOrderProcessingService` |

The legacy service now delegates provider execution and payment-result persistence through injected gateway interfaces. Its direct `IPaymentPluginManager` and `IEncryptionService` dependencies, along with the two superseded payment methods, have been removed.

## Preserved behavior

The provider selection and active-plugin validation semantics remain unchanged. Standard carts continue through `IPaymentService.ProcessPaymentAsync`; recurring carts continue through the recurring payment type dispatch. Payment-result persistence continues to store only a masked card reference and provider transaction metadata; it does not retain a full PAN, CVV, expiry, cardholder name, or card type.

## Validation

The branch was built successfully against nopCommerce 4.90 with .NET SDK 9.0.100. Validation confirmed the plugin DLL and `plugin.json` package output, zero compiler warning lines, zero errors, and removal of the two legacy payment method declarations and their direct payment-plugin/encryption dependencies.

The repository still has no automated test project. The next extraction should therefore remain incremental and should add characterization coverage before moving the larger pending-order preparation, pending-order persistence, or paid-order lifecycle sections.

## Next extraction candidates

| Candidate | Reason to defer from this branch |
|---|---|
| Pending-order preparation | It depends on the large internal `PlaceOrderContainer` and coordinates cart, address, shipping, tax, discounts, and checkout attributes. It needs a dedicated context model before extraction. |
| Pending-order persistence | It requires a stable DTO for the prepared order context, address persistence, custom order numbers, and reward-point history. |
| Paid-order lifecycle | It coordinates events, notifications, role assignment, vendors, affiliates, and order notes. It should become a separate tested lifecycle workflow. |
