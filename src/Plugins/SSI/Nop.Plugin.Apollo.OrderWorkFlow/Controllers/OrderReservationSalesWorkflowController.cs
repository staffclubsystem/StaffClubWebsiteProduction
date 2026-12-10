using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Models.Extensions;

using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

using Nop.Web.Areas.Admin.Models.Payments;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.OrderWorkflow.Models;
using Nop.Plugin.Apollo.OrderWorkflow.Services;

namespace Nop.Plugin.Apollo.OrderWorkflow.Controllers;

public partial class OrderWorkflowController : BasePluginController
{

    #region Order sales

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual async Task<IActionResult> ReservationSales()
    {
        if (!await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
            return AccessDeniedView();

        //prepare model
        var model = await PrepareReservationSalesSearchModelAsync(new OrderWorkflowSalesSearchModel());

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/OrderReservationSales.cshtml", model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual async Task<ActionResult> ReservationSalesListUpdateAsync()
    {
        var orderWorkflowOrder = new List<OrderItem>();
        foreach (var item in orderWorkflowOrder)
        {
            var order = await _orderService.GetOrderItemByIdAsync(item.OrderId);
        }

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/OrderReservationSales.cshtml");
    }

    private async Task<OrderWorkflowSalesSearchModel> PrepareReservationSalesSearchModelAsync(OrderWorkflowSalesSearchModel searchModel)
    {
        var methodsModel = new PaymentMethodRestrictionModel();
        var paymentService = await _paymentModelFactory.PreparePaymentMethodRestrictionModelAsync(methodsModel);
        searchModel.AvailablePaymentMethods.Add(new SelectListItem()
        {
            Text = "All"
        });

        int vendorId = 0;
        if (await _workContext.GetCurrentVendorAsync() != null)
            vendorId = (await _workContext.GetCurrentVendorAsync()).Id;

        if (_orderWorkflowSettings.UseGroupProducts)
        {
            var groupedProducts = _orderWorkflowService.GetAllGroupProducts(CoreSystemHelper.SystemMode.Calendar, CoreSystemHelper.RecordType.Configuration, vendorId);

            if (groupedProducts != null)
            {
                searchModel.AvailableGroupProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.SelectGroupProduct") });
                foreach (var gp in groupedProducts)
                {
                    searchModel.AvailableGroupProducts.Add(new SelectListItem { Value = gp.Id.ToString(), Text = gp.Name });
                }

                searchModel.AvailableAssociatedProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.SelectAssociatedProduct") });
            }
        }
        else if (_orderWorkflowSettings.UseAssociatedProducts)
        {
            var associatedProducts = _orderWorkflowService.GetAllAssociatedProducts(CoreSystemHelper.SystemMode.Calendar, CoreSystemHelper.RecordType.Configuration, vendorId);
            searchModel.AvailableAssociatedProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.SelectAssociatedProduct") });
            foreach (var ap in associatedProducts)
            {
                searchModel.AvailableAssociatedProducts.Add(new SelectListItem { Value = ap.Id.ToString(), Text = ap.Name });
            }
        }
        else
        {
            searchModel.SearchProductName = string.Empty;
        }

        foreach (var method in paymentService.AvailablePaymentMethods)
        {
            searchModel.AvailablePaymentMethods.Add(new SelectListItem()
            {
                Text = method.FriendlyName,
                Value = method.SystemName
            });
        }

        //prepare page parameters
        searchModel.SetGridPageSize();

        return searchModel;
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual async Task<IActionResult> ReservationSalesListAsync(OrderWorkflowSalesSearchModel searchModel)
    {
        //prepare model
        var model = await PrepareReservationSalesListModelAsync(searchModel);

        return Json(model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual ActionResult ReservationSalesListDelete(OrderWorkflowSalesModel model)
    {
        return new NullJsonResult();
    }

    public virtual async Task<OrderWorkflowSalesListModel> PrepareReservationSalesListModelAsync(OrderWorkflowSalesSearchModel searchModel)
    {

        var selections = await _workflowOrderItemSelectionService.SearchAsync(
            OrderWorkflowStage.ReservationSales,
            new WorkflowOrderItemSearchCriteria
            {
                PaymentMethod = searchModel.PaymentMethod,
                FromDate = searchModel.FDate,
                ToDate = searchModel.TDate,
                OnlyUnpaid = searchModel.IsPaid,
                OrderByCustomerName = searchModel.OrderbyName,
                GroupProductId = searchModel.GroupProductId,
                AssociatedProductId = searchModel.AssociatedProductId,
                SearchProductName = searchModel.SearchProductName,
                PageIndex = searchModel.Page - 1,
                PageSize = searchModel.PageSize
            });

        var model = await new OrderWorkflowSalesListModel().PrepareToGridAsync(searchModel, selections, () =>
        {
            var orderWorkflowList = selections.SelectAwait(async selection =>
            {
                var orderItem = selection.OrderItem;
                var order = selection.Order;
                var product = selection.Product;
                var paymentMethod = string.IsNullOrEmpty(order.PaymentMethodSystemName)
                    ? null
                    : await _paymentPluginManager.LoadPluginBySystemNameAsync(order.PaymentMethodSystemName);
                var paymentMethodFriendlyName = paymentMethod != null
                    ? await _localizationService.GetLocalizedFriendlyNameAsync(paymentMethod, (await _workContext.GetWorkingLanguageAsync()).Id)
                    : order.PaymentMethodSystemName;
                var shippingMethod = await _shippingPluginManager.LoadPluginBySystemNameAsync(order.ShippingRateComputationMethodSystemName);
                var shippingMethodFriendlyName = shippingMethod != null
                    ? await _localizationService.GetLocalizedFriendlyNameAsync(shippingMethod, (await _workContext.GetWorkingLanguageAsync()).Id)
                    : order.ShippingRateComputationMethodSystemName;
                var paymentDate = "Not Paid";

                if (order.PaidDateUtc.HasValue)
                {
                    var paidDate = await _dateTimeHelper.ConvertToUserTimeAsync(order.PaidDateUtc.Value, DateTimeKind.Utc);
                    paymentDate = paidDate.ToString(await _orderWorkflowService.GetLocalisedDisplayShortDateFormatAsync());
                }

                return new OrderWorkflowSalesModel
                {
                    Id = orderItem.Id,
                    OrderItemId = orderItem.Id,
                    ProductId = orderItem.ProductId,
                    Name = product.Name,
                    ParentProduct = (selection.ParentProduct?.Name ?? string.Empty) + " (" + product.Name + " )",
                    AttributeDescription = orderItem.AttributeDescription,
                    CustomerEmail = GetCustomerEmailDetails(selection.BillingAddress),
                    CustomerFullName = GetCustomerFullNameDetails(selection.BillingAddress),
                    OrderId = orderItem.OrderId,
                    PaymentStatus = await _localizationService.GetLocalizedEnumAsync(order.PaymentStatus),
                    PaymentDate = paymentDate,
                    Quantity = orderItem.Quantity,
                    Price = await _priceFormatter.FormatPriceAsync(orderItem.PriceInclTax, true, false),
                    TotalPrice = await _priceFormatter.FormatPriceAsync(orderItem.PriceInclTax, true, false),
                    PaymentMethodSystemName = paymentMethodFriendlyName,
                    ShippingMethodSystemName = shippingMethodFriendlyName,
                    DisplayUrl = GetReservationEditOrderPageUrl(orderItem.OrderId),
                    Warehouse = string.Join(",", (await _orderWorkflowService.GetOrderItemShippingDetailsAsync(orderItem)).Select(item => item.Name)),
                    ShipmentUrl = Url.Action("AddShipment", "Order", new { id = order.Id })
                };
            });

            return orderWorkflowList;
        });

        return model;
    }

    public string GetReservationEditOrderPageUrl(int orderId)
    {
        return _webHelper.GetStoreLocation() + "Admin/Order/Edit/" + orderId.ToString();
    }

    public async Task<string> GetReservationEditShipmentPageUrlAsync(int orderId)
    {
        var shipment = await _shipmentService.GetShipmentsByOrderIdAsync(orderId);
        if (shipment != null && shipment.Count != 0)
            return _webHelper.GetStoreLocation() + "Admin/Order/ShipmentDetails/" + shipment.FirstOrDefault().Id.ToString();
        else
            return _webHelper.GetStoreLocation() + "Admin/Order/ShipmentList/";
    }

    #endregion

    #region Sales Export 

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("ReservationSales")]
    [FormValueRequired("exportexcel-all-family-events-sales")]
    public virtual async Task<IActionResult> ExportReservationSalesExcelAll(OrderWorkflowSalesModel model)
    {

        var ordersFound = await _workflowOrderItemSelectionService.GetOrdersAsync(
            OrderWorkflowStage.ReservationSales,
            CreateWorkflowOrderItemSearchCriteria(
                model.PaymentMethod,
                model.FromDate,
                model.ToDate,
                model.IsPaid,
                model.OrderbyName,
                model.GroupProductId,
                model.AssociatedProductId));

        //ensure that we at least one order found
        if (!ordersFound.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.NoOrders"));
            return RedirectToAction("ReservationSales");
        }

        try
        {
            var bytes = await _exportImportManager.ExportOrderWorkflowOrderItemToXlsxAsync(ordersFound);
            return File(bytes, MimeTypes.TextXlsx, "Reservation_Sales_" + DateTime.Now.ToShortDateString() + ".xlsx");
        }
        catch (Exception exc)
        {
            //ErrorNotification(exc);
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("ReservationSales");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> ExportReservationSalesExcelSelected(string selectedIds)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        var orderList = await GetSelectedWorkflowOrdersAsync(selectedIds, OrderWorkflowStage.ReservationSales);

        try
        {
            var bytes = await _exportImportManager.ExportOrderWorkflowOrderItemToXlsxAsync(orderList);
            return File(bytes, MimeTypes.TextXlsx, "Reservation_Sales_" + DateTime.Now.ToShortDateString() + ".xlsx");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("ReservationSales");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> PdfReservationSalesReportSelected(string selectedIds)
    {
        var orderItems = await GetSelectedWorkflowOrderItemsAsync(selectedIds, OrderWorkflowStage.ReservationSales);

        var vendorId = 0;
        if (await _workContext.GetCurrentVendorAsync() != null)
            vendorId = (await _workContext.GetCurrentVendorAsync()).Id;

        //ensure that we at least one order selected
        if (!orderItems.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.NoOrders"));
            return RedirectToAction("ReservationSales");
        }

        byte[] bytes;
        using (var stream = new MemoryStream())
        {
            await _orderItemPdfService.PrintOrdersToPdfAsync(stream, orderItems,
                _orderSettings.GeneratePdfInvoiceInCustomerLanguage ? 0 : (await _workContext.GetWorkingLanguageAsync()).Id, vendorId);
            bytes = stream.ToArray();
        }

        return File(bytes, MimeTypes.ApplicationPdf, "OrderItems_" + DateTime.Now.ToShortDateString() + ".pdf");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("ReservationSales")]
    [FormValueRequired("pdf-report-all-family-events-sales")]
    public virtual async Task<IActionResult> PdfReservationSalesReportAll(OrderWorkflowSalesModel model)
    {
        var orderItems = await _workflowOrderItemSelectionService.GetOrderItemsAsync(
            OrderWorkflowStage.ReservationSales,
            CreateWorkflowOrderItemSearchCriteria(
                model.PaymentMethod,
                model.FromDate,
                model.ToDate,
                model.IsPaid,
                model.OrderbyName,
                model.GroupProductId,
                model.AssociatedProductId));

        var vendorId = 0;
        if (await _workContext.GetCurrentVendorAsync() != null)
        {
            vendorId = (await _workContext.GetCurrentVendorAsync()).Id;
        }

        //ensure that we at least one order selected
        if (!orderItems.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.NoOrders"));
            return RedirectToAction("ReservationSales");
        }

        try
        {
            byte[] bytes;
            using (var stream = new MemoryStream())
            {
                await _orderItemPdfService.PrintOrdersToPdfAsync(stream, orderItems,
                    _orderSettings.GeneratePdfInvoiceInCustomerLanguage ? 0 : (await _workContext.GetWorkingLanguageAsync()).Id, vendorId);
                bytes = stream.ToArray();
            }
            return File(bytes, MimeTypes.ApplicationPdf, "OrderItems_" + DateTime.Now.ToShortDateString() + ".pdf");

        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("ReservationSales");
        }

    }

    #endregion

    #region Reservation Sales Actions

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> MarkReservationOrderAsPaid(string selectedIds)
    {
        if (!await CanOperateWorkflowAsync())
            return AccessDeniedView();

        var orders = await GetSelectedWorkflowOrdersAsync(
            selectedIds,
            OrderWorkflowStage.ReservationSales);

        foreach (var order in orders)
        {
            try
            {
                if (order.PaymentStatus != PaymentStatus.Paid)
                {
                    await _orderProcessingService.MarkOrderAsPaidAsync(order);
                    await LogEditOrderAsync(order.Id);
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc, false);
                return RedirectToAction("ReservationSales");
            }
        }

        return RedirectToAction("ReservationSales");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> MarkReservationOrderAsApproved(string selectedIds)
    {
        if (!await CanOperateWorkflowAsync())
            return AccessDeniedView();

        var orders = await GetSelectedWorkflowOrdersAsync(
            selectedIds,
            OrderWorkflowStage.ReservationSales);

        foreach (var order in orders)
        {
            try
            {
                if (await _orderWorkflowService.CanMarkOrderAsApprovedAsync(order))
                {
                    await _orderWorkflowService.MarkOrderAsApprovedAsync(order);
                    await LogEditOrderAsync(order.Id);
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc, false);
                return RedirectToAction("ReservationSales");
            }
        }

        return RedirectToAction("ReservationSales");
    }

    #endregion

}