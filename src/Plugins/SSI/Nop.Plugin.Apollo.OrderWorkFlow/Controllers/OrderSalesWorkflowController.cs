using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Models.Extensions;

using Nop.Core;
using Nop.Core.Domain.Orders;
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
    public virtual async Task<IActionResult> OrderWorkflowSales()
    {
        if (!await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
            return AccessDeniedView();

        //prepare model
        var model = await PrepareOrderWorkflowSalesSearchModelAsync(new OrderWorkflowSalesSearchModel());

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/OrderWorkflowSales.cshtml", model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual async Task<ActionResult> OrderWorkflowSalesListUpdateAsync()
    {
        var orderWorkflowOrder = new List<OrderItem>();
        foreach (var item in orderWorkflowOrder)
        {
            var order = await _orderService.GetOrderItemByIdAsync(item.OrderId);
        }

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/OrderWorkflowSales.cshtml");
    }

    private async Task<OrderWorkflowSalesSearchModel> PrepareOrderWorkflowSalesSearchModelAsync(OrderWorkflowSalesSearchModel searchModel)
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
            var groupedProducts = _orderWorkflowService.GetAllGroupProducts(CoreSystemHelper.SystemMode.OrderWorkflow, CoreSystemHelper.RecordType.Configuration, vendorId);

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
            var associatedProducts = _orderWorkflowService.GetAllAssociatedProducts(CoreSystemHelper.SystemMode.OrderWorkflow, CoreSystemHelper.RecordType.Configuration, vendorId);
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

        var customer = await _workContext.GetCurrentCustomerAsync();
        searchModel.IsPaid = await _genericAttributeService.GetAttributeAsync<bool>(customer, SystemHelper.OrderWorkflowSalesIsPaid);

        return searchModel;
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual async Task<IActionResult> OrderWorkflowSalesListAsync(OrderWorkflowSalesSearchModel searchModel)
    {
        //prepare model
        var model = await PrepareOrderWorkflowSalesListModelAsync(searchModel);

        return Json(model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual ActionResult OrderWorkflowSalesListDelete(OrderWorkflowSalesModel model)
    {
        return new NullJsonResult();
    }

    public virtual async Task<OrderWorkflowSalesListModel> PrepareOrderWorkflowSalesListModelAsync(OrderWorkflowSalesSearchModel searchModel)
    {

        var customer = await _workContext.GetCurrentCustomerAsync();
        await _genericAttributeService.SaveAttributeAsync(customer, SystemHelper.OrderWorkflowSalesIsPaid, searchModel.IsPaid);

        var selections = await _workflowOrderItemSelectionService.SearchAsync(
            OrderWorkflowStage.Sales,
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
                    DisplayUrl = GetEditOrderPageUrl(orderItem.OrderId),
                    Warehouse = string.Join(",", (await _orderWorkflowService.GetOrderItemShippingDetailsAsync(orderItem)).Select(item => item.Name)),
                    ShipmentUrl = Url.Action("AddShipment", "Order", new { id = order.Id })
                };
            });

            return orderWorkflowList;
        });

        return model;
    }

    public string GetEditOrderPageUrl(int orderId)
    {
        return _webHelper.GetStoreLocation() + "Admin/Order/Edit/" + orderId.ToString();
    }

    public async Task<string> GetEditShipmentPageUrlAsync(int orderId)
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
    [HttpPost, ActionName("OrderWorkflowSales")]
    [FormValueRequired("exportexcel-all-sales")]
    public virtual async Task<IActionResult> ExportExcelAll(OrderWorkflowSalesModel model)
    {

        var ordersFound = await _workflowOrderItemSelectionService.GetOrdersAsync(
            OrderWorkflowStage.Sales,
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
            return RedirectToAction("OrderWorkflowSales");
        }

        try
        {
            var bytes = await _exportImportManager.ExportOrderWorkflowOrderItemToXlsxAsync(ordersFound);
            return File(bytes, MimeTypes.TextXlsx, "OrderWorkflow_Sales_" + DateTime.Now.ToShortDateString() + ".xlsx");
        }
        catch (Exception exc)
        {
            //ErrorNotification(exc);
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("OrderWorkflowSales");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> ExportSalesExcelSelected(string selectedIds)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        var orderList = await GetSelectedWorkflowOrdersAsync(selectedIds, OrderWorkflowStage.Sales);

        try
        {
            var bytes = await _exportImportManager.ExportOrderWorkflowOrderItemToXlsxAsync(orderList);
            return File(bytes, MimeTypes.TextXlsx, "OrderWorkflow_Sales_" + DateTime.Now.ToShortDateString() + ".xlsx");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("OrderWorkflowSales");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> PdfSalesReportSelected(string selectedIds)
    {
        var orderItems = await GetSelectedWorkflowOrderItemsAsync(selectedIds, OrderWorkflowStage.Sales);

        var vendorId = 0;
        if (await _workContext.GetCurrentVendorAsync() != null)
            vendorId = (await _workContext.GetCurrentVendorAsync()).Id;

        //ensure that we at least one order selected
        if (!orderItems.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.NoOrders"));
            return RedirectToAction("OrderWorkflowSales");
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
    [HttpPost, ActionName("OrderWorkflowSales")]
    [FormValueRequired("pdf-report-all-sales")]
    public virtual async Task<IActionResult> PdfReportAll(OrderWorkflowSalesModel model)
    {
        var orderItems = await _workflowOrderItemSelectionService.GetOrderItemsAsync(
            OrderWorkflowStage.Sales,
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
            return RedirectToAction("OrderWorkflowSales");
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
            return RedirectToAction("OrderWorkflowSales");
        }

    }

    #endregion

}