# Nop.Plugin.Apollo.OrderWorkFlow

`Nop.Plugin.Apollo.OrderWorkFlow` is a standalone **Apollo System** plugin for managing order workflow operations in nopCommerce 4.90. It is not coupled to the Staff Club customer project.

## Compatibility and dependencies

| Item | Requirement |
|---|---|
| Target framework | .NET 9.0 |
| nopCommerce compatibility | 4.90, validated against release 4.90.4 |
| Required Apollo plugin | `Apollo.Core` |
| Plugin system name | `Apollo.OrderWorkflow` |
| Packaged assembly | `Nop.Plugin.Apollo.OrderWorkflow.dll` |
| Plugin output directory | `Presentation/Nop.Web/Plugins/SSI.Apollo.OrderWorkflow/` |

The plugin declares `Apollo.Core` in `DependsOnSystemNames`. Build Apollo Core before building OrderWorkflow, so `Nop.Plugin.Apollo.Core.dll` is available in the nopCommerce plugin output directory.

## Standalone source layout

Place the repositories in the following locations under a nopCommerce 4.90.4 checkout:

```text
src/
├── Presentation/
│   ├── Nop.Web/
│   └── Plugins/
│       ├── SSI.Apollo.Core/
│       └── SSI.Apollo.OrderWorkFlow/
└── NopCommerce.sln
```

Build with the nopCommerce solution directory explicitly set when compiling the plugin project directly:

```bash
dotnet build src/Presentation/Plugins/SSI.Apollo.Core/Nop.Plugin.Apollo.Core.csproj \
  -p:SolutionDir=/path/to/nopCommerce/src/

dotnet build src/Presentation/Plugins/SSI.Apollo.OrderWorkFlow/Nop.Plugin.Apollo.OrderWorkFlow.csproj \
  -p:SolutionDir=/path/to/nopCommerce/src/
```

## Workflow contract

The operational workflow uses the following stages and permitted transitions.

| Stage | Eligible state | Actions | Result |
|---|---|---|---|
| Sales | Pending workflow order | **Mark paid**; **approve** | Paid orders can be approved; approval moves the order to Processing / Not Yet Shipped. |
| Family Events Sales | Pending order item whose product has a `FamilyEvents` configuration | **Mark paid**; **approve** | Uses the isolated Family Events selector, exports, reports, and transitions; it does not admit ordinary Sales items. |
| Process | Processing, paid or authorized, Not Yet Shipped | **Return to check**; **mark processed** | Return moves the order back to Pending. Processing moves it to Partially Shipped and creates or updates its shipment record. |
| Delivery | Processing, paid or authorized, Partially Shipped | **Return to process**; **mark in transit** | Return resets the order to Not Yet Shipped. In transit sets the shipping status to Shipped. |

Transition endpoints validate submitted order-item identifiers, ensure items belong to the active workflow stage, deduplicate orders, and enforce both nopCommerce order-view permission and Apollo workflow operation access. This prevents a manually crafted request from changing an unrelated order.

## Shared selection architecture

Sales, Processing, and Delivery now use `IWorkflowOrderItemSelectionService` rather than separate candidate-ID routines. The service composes the stage eligibility predicate, vendor restriction, payment method, payment status, date, product, name-search, ordering, and paging filters before materializing a page. The grid receives joined order, product, parent-product, and billing-address data from that one selection path.

| Element | Responsibility |
|---|---|
| `OrderWorkflowStage` | Identifies the operational stage: Sales, Processing, or Delivery. |
| `WorkflowOrderItemSearchCriteria` | Carries shared filters and paging values. |
| `WorkflowOrderItemSelectionService` | Applies the stage predicate and all supported filters as a database-composed query. |
| `WorkflowOrderItemSelection` | Supplies the joined data needed by grids and selected-item validation. |

To add another fixed stage, add an `OrderWorkflowStage` value, add its eligibility branch to `BuildStageQuery`, connect the relevant controller view/actions to that stage, and add transition tests. This replaces the former pattern of copying `GetAll...Items`, list, export, and selected-item routines for each stage.

For independently configurable business workflows, introduce persisted workflow definitions and per-order workflow state in a later schema-focused change. The current architecture is intended for reusable fixed stages in the existing OrderWorkflow process.

## Family Events Sales workflow

The `FamilyEventsSales` route and its separate `OrderFamilyEventsSales.cshtml` view are a Sales-style workflow dedicated to products carrying an Apollo Product Type Extension configuration of `CoreSystemHelper.SystemMode.FamilyEvents`. Grouped-product and associated-product search selectors use the same type. The Family Events grid, exports, PDF reports, selected-item validation, payment, and approval actions all use `OrderWorkflowStage.FamilyEventsSales`, which prevents a standard Sales request from acting on Family Events orders and vice versa.

> The deployed Apollo Core dependency must provide `CoreSystemHelper.SystemMode.FamilyEvents` before the OrderWorkflow 4.90.4.6 plugin is built or loaded.

## Stage Product Extension Type configuration

The plugin configuration page now provides a separate multi-select list for **Sales**, **Processing**, and **Delivery**. Each list is populated from Apollo Core’s supported Product Extension Types, including `Calendar`, `Appointment`, `OrderWorkflow`, and the other configured Apollo modes. The stage selector requires an order item’s product to have a matching Apollo Product Type Extension configuration record before it can appear in that stage.

| Stage setting | Example selected types | Effect |
|---|---|---|
| Sales Product Extension Types | `OrderWorkflow`, `Calendar`, `Appointment` | Pending orders for products with any selected type appear in Sales. |
| Processing Product Extension Types | `Calendar`, `Appointment` | Eligible Processing / Not Yet Shipped orders appear only for those types. |
| Delivery Product Extension Types | `OrderWorkflow`, `Appointment` | Eligible Processing / Partially Shipped orders appear only for those types. |
| Family Events Sales Product Extension Types | `FamilyEvents`, `Appointment` | Pending orders appear in the Family Events Sales workflow only when their product has one of these types. |
| Reservation Sales Product Extension Types | `Calendar`, `Appointment` | Pending orders appear in the Reservation Sales workflow only when their product has one of these types. |

The Sales, Processing, and Delivery settings default to `OrderWorkflow`; the Family Events Sales setting defaults to `FamilyEvents`; and the Reservation Sales setting defaults to `Calendar` to preserve each workflow's dedicated selection on upgrade. The lists are saved as store-overridable settings; an empty saved list intentionally displays no products for that stage. Changing a list affects grids, bulk commands, Excel exports, and PDF reports because they all use the shared selector.

For the standard Sales workflow, **Order Not Paid** (`IsPaid`) is a two-state payment filter: when unchecked, it displays paid orders only; when checked, it displays only orders whose payment status is not `Paid`. This behaviour is intentionally limited to standard Sales; the other workflow views retain their existing `IsPaid` behaviour.
Selecting `AccessAll` in any stage list takes precedence over the other selected types and includes all product orders that meet that stage's normal order-status rules, even when a product has no Product Extension Type record. It does not bypass vendor restrictions or administrator-selected payment, date, group-product, associated-product, or product-name filters.

## Reservation Sales workflow

Reservation Sales is available at `Admin/OrderWorkflow/ReservationSales`. Its group-product and associated-product search options use `CoreSystemHelper.SystemMode.Calendar`; its grid, reports, exports, and bulk actions use the separate `ReservationSales` selector stage and its configurable Product Extension Type list.

## Scope boundary

This repository remains a reusable plugin in the Select Systems International plugin library. It is not yet included in the Staff Club platform or project hub.

## References

[1] [nopCommerce release 4.90.4](https://github.com/nopSolutions/nopCommerce/releases/tag/release-4.90.4)
[2] [nopCommerce plugin development documentation](https://docs.nopcommerce.com/en/developer/plugins/how-to-write-plugin-4.90.html)
