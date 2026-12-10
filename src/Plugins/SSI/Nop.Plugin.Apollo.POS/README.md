# Nop.Plugin.Apollo.POS

Apollo POS is a nopCommerce 4.90 admin plugin for building a member cart, creating a pending order, and collecting payment without impersonating the member.

## Requirements

- nopCommerce 4.90 source
- .NET 9 SDK
- Apollo Core installed as `SSI.Apollo.Core`
- a database supported by the parent nopCommerce application

The project is designed to build inside a nopCommerce source checkout. It is not a standalone application.

## Build

From the plugin repository, provide the nopCommerce `src` directory through `SolutionDir`:

```bash
dotnet build Nop.Plugin.Apollo.POS.csproj \
  -p:SolutionDir=/absolute/path/to/nopCommerce/src/
```

The plugin output is written to:

```text
<nopCommerce-source>/Presentation/Nop.Web/Plugins/SSI.Apollo.POS
```

Run the focused tests with the same source root:

```bash
dotnet test Tests/Nop.Plugin.Apollo.POS.Tests/Nop.Plugin.Apollo.POS.Tests.csproj \
  -p:SolutionDir=/absolute/path/to/nopCommerce/src/
```

## Installation

1. Build the plugin against the supported nopCommerce source version.
2. Copy or deploy the generated `SSI.Apollo.POS` output directory.
3. Install and configure Apollo Core first.
4. Install Apollo POS through **Administration → Configuration → Local plugins**.
5. Configure the POS payment and shipping methods before enabling it for operators.

## POS sidebar menu

The POS sidebar is built from the live nopCommerce admin menu, so titles, URLs, visibility, permissions, and menu entries contributed by installed plugins stay aligned with the current application.

The following entries are included automatically:

- **Dashboard**, which intentionally opens with the standard nopCommerce admin sidebar;
- **Reports**, limited to **Sales summary** and **Low stock**;
- **Help** and its visible child entries.

Additional menu branches can be selected under **Apollo POS configuration → Additional POS Menu Items**. The selector shows entries currently available from the main admin menu, including entries contributed by active plugins. Selected branches are stored in the nopCommerce settings database rather than in `plugins.json`.

The Apollo Order Workflow menu is selected by default when available. Optional plugin entries are skipped safely when their plugin is not installed, active, visible, or authorized for the current operator. Imported admin pages retain the POS sidebar during POS navigation; no changes are required in the imported plugin controllers or views.

After deploying changes to menu integration or selection behavior, rebuild the plugin and restart nopCommerce because the POS menu and Razor view resolver are initialized by the application.

## Order and payment flow

1. An operator selects a member and builds the member's POS cart.
2. Complex products temporarily use the current operator's storefront cart so the standard product UI can collect attributes without member impersonation.
3. The temporary rows are tracked by ID and removed after the payment UI is rendered, including partial-failure cleanup.
4. Apollo creates a pending order through `IPosOrderWorkflowService`.
5. Payment-provider results are persisted without full card data.
6. Paid transitions are delegated to nopCommerce's canonical `IOrderProcessingService.MarkOrderAsPaidAsync` lifecycle.

## Operational checks

Before a release, verify:

- distinct operator and member accounts;
- pre-existing operator cart rows remain untouched;
- temporary payment rows are removed after success and failure;
- invalid, deleted, and cross-store orders are rejected;
- repeated payment callbacks do not duplicate paid notifications;
- redirection and non-redirection payment methods;
- shipping, pickup, taxes, discounts, gift cards, rentals, and complex-product attributes;
- no PAN, CVV, or other sensitive payment data is persisted or logged.

## Upgrade and release

Reconcile [the core-fork compatibility ledger](Documentation/compatibility/CORE_FORK_LEDGER.md) against the target nopCommerce tag. Build the plugin, run its tests, exercise the payment flows above, and inspect the packaged output before deployment.

Order creation is serialized by store and member so the minimum-placement interval covers distinct order GUIDs. Payment is serialized more narrowly by store, member, and order GUID. Process-local keyed locks are removed when their last holder or waiter exits. The minimum-order interval still uses nopCommerce's cache abstraction; multi-node deployments must use a shared cache and verify concurrent payment behavior under the target topology.

## Security and licensing

Do not commit credentials, payment secrets, PAN/CVV values, or private license material. Review bundled third-party binaries and browser assets before distribution and retain the license/provenance records required by their respective licensors.

## Support

Repository: <https://github.com/SelectSystemsInternational/Nop.Plugin.Apollo.POS>
