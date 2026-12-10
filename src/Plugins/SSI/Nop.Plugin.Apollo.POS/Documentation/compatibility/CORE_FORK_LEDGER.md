# Apollo POS core-fork compatibility ledger

This ledger records every Apollo POS component that copies, replaces, or depends directly on nopCommerce core behavior. It is maintained to make each nopCommerce upgrade a deliberate reconciliation exercise rather than an ad hoc source diff.

## Operating rules

A retained entry must have a named owner, a business rationale, automated coverage or a documented gap, and a review date. Changes inherited from a nopCommerce upgrade are committed as `UPSTREAM-SYNC`. Apollo-specific behavior changes are committed as `LOCAL-FIX`. Removing a core-derived implementation is committed as `UPSTREAM-REMOVE`.

| Apollo component | Core relationship | Current disposition | Upgrade risk | Required evidence before a core upgrade |
|---|---|---|---|---|
| `Controllers/Public/CustomCustomerController.cs` | Replaced `Nop.Web.Controllers.CustomerController` globally through dependency injection. | **Removed** on `modernize/pos-application-boundary`. Apollo now uses the standard core customer controller. | Removed. The previous fork was approximately 1,047 changed lines and shadowed broad public account behavior. | Verify standard login, registration, password recovery, multi-factor authentication, and logout flows using nopCommerce integration tests. |
| `Services/ApolloPOSOrderProcessingService.cs` | Large fork of `Nop.Services.Orders.OrderProcessingService`. | **Removed** on `modernize/pos-application-boundary-complete`. Its remaining POS behavior is separated into `NopPosOrderExecutionGateway`, `NopPosOrderPreparationGateway`, `NopPosPendingOrderGateway`, payment gateways, and `PosOrderLifecycleWorkflow`. | Medium. Focused components still adapt nopCommerce checkout and order behavior, but no monolithic core-derived service or public legacy interface remains. | Run the direct test project, pending-order/payment smoke tests, and a target-core diff for each focused gateway during every upgrade. |
| `Controllers/Admin/MemberController.cs` and `MemberShoppingCart.cs` | Native Apollo admin/member flow using nopCommerce cart, payment, and order services. | **Application boundary completed** through `IPosOrderWorkflowService`, `IPosOrderExecutionGateway`, and focused preparation, pending-order, payment, and lifecycle components. Controllers do not reference legacy order-processing types. | Low-medium. Future controller changes should continue to depend only on application workflow contracts. | Test member lookup, cart edits, checkout attributes, payment selection, pending-order creation, payment completion, and impersonated checkout. |
| `Views/Shared/_AdminScripts.cshtml` | Previously copied core shared admin script view. | **Synchronized** to nopCommerce 4.90 in commit `af33327`. | Low if re-synchronized during each core upgrade. | Compare against the target core view and classify any change as `UPSTREAM-SYNC` or deliberate plugin-specific divergence. |
| `Views/Shared/_AdminLayout.cshtml` and `_AdminPOSLayout.cshtml` | Core-derived layout behavior. | **Retained temporarily.** Review whether required behavior can move to plugin-specific components or resource injection. | Medium. Layout changes can break across nopCommerce upgrades. | Diff against target core views, identify the minimal Apollo delta, and preserve it with view-level smoke tests. |

## Required reconciliation workflow

| Step | Activity | Required result |
|---:|---|---|
| 1 | Branch from a tagged Apollo release using `upgrade/nop-<target-version>`. | Upgrade scope is isolated from feature delivery. |
| 2 | Build Apollo against the exact target nopCommerce source tag. | Initial compile and package report is retained. |
| 3 | Reconcile every ledger entry against upstream. | Each diff is classified as `UPSTREAM-SYNC`, `LOCAL-FIX`, `UPSTREAM-REMOVE`, or an approved temporary exception. |
| 4 | Run checkout, payment, lifecycle, migration, and plugin-package validation. | Evidence is attached to the release checklist. |
| 5 | Review warning delta, migration ownership, and release notes. | No unexplained warning growth or undocumented schema/lifecycle change remains. |
