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

    #region Order Process

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual async Task<IActionResult> OrderWorkflowProcess()
    {
        if (!await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
            return AccessDeniedView();

        //prepare model
        var model = await PrepareOrderWorkflowProcessListModelAsync(new OrderWorkflowProcessSearchModel());

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/OrderWorkflowProcess.cshtml", model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual async Task<ActionResult> OrderWorkflowProcessListUpdate()
    {
        var orderWorkflowOrder = new List<OrderItem>();
        foreach (var item in orderWorkflowOrder)
        {
            var order = await _orderService.GetOrderItemByIdAsync(item.OrderId);
        }

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/OrderWorkflowProcess.cshtml");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual ActionResult OrderWorkflowProcessListDelete(OrderWorkflowProcessModel model)
    {
        return new NullJsonResult();
    }

    private async Task<OrderWorkflowProcessSearchModel> PrepareOrderWorkflowProcessListModelAsync(OrderWorkflowProcessSearchModel searchModel)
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

        var groupedProducts = _orderWorkflowService.GetAllGroupProducts(CoreSystemHelper.SystemMode.System, CoreSystemHelper.RecordType.Configuration, vendorId);

        if (groupedProducts != null)
        {
            searchModel.AvailableGroupProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.SelectGroupProduct") });
            foreach (var gp in groupedProducts)
            {
                searchModel.AvailableGroupProducts.Add(new SelectListItem { Value = gp.Id.ToString(), Text = gp.Name });
            }

            searchModel.AvailableAssociatedProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.SelectAssociatedProduct") });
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
    public virtual async Task<IActionResult> OrderWorkflowProcessList(OrderWorkflowProcessSearchModel searchModel)
    {
        //prepare model
        var model = await PrepareOrderWorkflowProcessListModel(searchModel);

        return Json(model);
    }

    public virtual async Task<OrderWorkflowProcessListModel> PrepareOrderWorkflowProcessListModel(OrderWorkflowProcessSearchModel searchModel)
    {

        var selections = await _workflowOrderItemSelectionService.SearchAsync(
            OrderWorkflowStage.Processing,
            new WorkflowOrderItemSearchCriteria
            {
                PaymentMethod = searchModel.PaymentMethod,
                FromDate = searchModel.FDate,
                ToDate = searchModel.TDate,
                OnlyUnpaid = searchModel.IsPaid,
                OrderByCustomerName = searchModel.OrderbyName,
                GroupProductId = searchModel.GroupProductId,
                AssociatedProductId = searchModel.AssociatedProductId,
                PageIndex = searchModel.Page - 1,
                PageSize = searchModel.PageSize
            });

        var model = await new OrderWorkflowProcessListModel().PrepareToGridAsync(searchModel, selections, () =>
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
                var paymentDate = "Not Paid";

                if (order.PaidDateUtc.HasValue)
                {
                    var paidDate = await _dateTimeHelper.ConvertToUserTimeAsync(order.PaidDateUtc.Value, DateTimeKind.Utc);
                    paymentDate = paidDate.ToString(await _orderWorkflowService.GetLocalisedDisplayShortDateFormatAsync());
                }

                return new OrderWorkflowProcessModel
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
                    DisplayUrl = GetEditOrderPageUrl(orderItem.OrderId)
                };
            });

            return orderWorkflowList;
        });

        return model;
    }

    #endregion

    #region Process Export 

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("OrderWorkflowProcess")]
    [FormValueRequired("exportexcel-all-process")]
    public virtual async Task<IActionResult> ExportExcelAll(OrderWorkflowProcessModel model)
    {

        var ordersFound = await _workflowOrderItemSelectionService.GetOrdersAsync(
            OrderWorkflowStage.Processing,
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
            return RedirectToAction("OrderWorkflowProcess");
        }

        try
        {
            var bytes = await _exportImportManager.ExportOrderWorkflowOrderItemToXlsxAsync(ordersFound);
            return File(bytes, MimeTypes.TextXlsx, "OrderWorkflow_Process_" + DateTime.Now.ToShortDateString() + ".xlsx");
        }
        catch (Exception exc)
        {
            //ErrorNotification(exc);
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("OrderWorkflowProcess");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> ExportProcessExcelSelected(string selectedIds)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        var orderList = await GetSelectedWorkflowOrdersAsync(selectedIds, OrderWorkflowStage.Processing);

        try
        {
            var bytes = await _exportImportManager.ExportOrderWorkflowOrderItemToXlsxAsync(orderList);
            return File(bytes, MimeTypes.TextXlsx, "OrderWorkflow_Process_" + DateTime.Now.ToShortDateString() + ".xlsx");
        }
        catch (Exception exc)
        {
            //ErrorNotification(exc);
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("OrderWorkflowProcess");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> PdfProcessReportSelected(string selectedIds)
    {
        var orderItems = await GetSelectedWorkflowOrderItemsAsync(selectedIds, OrderWorkflowStage.Processing);

        var vendorId = 0;
        if (await _workContext.GetCurrentVendorAsync() != null)
        {
            vendorId = (await _workContext.GetCurrentVendorAsync()).Id;
        }

        //ensure that we at least one order selected
        if (!orderItems.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.NoOrders"));
            return RedirectToAction("OrderWorkflowProcess");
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
    [HttpPost, ActionName("OrderWorkflowProcess")]
    [FormValueRequired("pdf-report-all-process")]
    public virtual async Task<IActionResult> PdfReportAll(OrderWorkflowProcessModel model)
    {
        var orderItems = await _workflowOrderItemSelectionService.GetOrderItemsAsync(
            OrderWorkflowStage.Processing,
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
            //ErrorNotification(await _localizationService.GetResourceAsync("Admin.Orders.PdfInvoice.NoOrders"));
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.NoOrders"));
            return RedirectToAction("OrderWorkflowProcess");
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
            //ErrorNotification(exc);
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("OrderWorkflowProcess");
        }

    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("OrderWorkflowProcess")]
    [FormValueRequired("mailinglabels-all-process")]
    public virtual async Task<IActionResult> PrintMailingLabelsMain(OrderWorkflowProcessModel model)
    {
        return await PrintMailingLabelsInternalAsync(model, MailingLabelOrderSet.Main, "mailinglabels");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("OrderWorkflowProcess")]
    [FormValueRequired("purchasemailinglabels-all-process")]
    public virtual async Task<IActionResult> PrintMailingLabelsOrderIn(OrderWorkflowProcessModel model)
    {
        return await PrintMailingLabelsInternalAsync(model, MailingLabelOrderSet.OrderIn, "purchasemailinglabels");
    }

    private async Task<IActionResult> PrintMailingLabelsInternalAsync(OrderWorkflowProcessModel model,
        MailingLabelOrderSet orderSet,
        string filePrefix)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        var orders = await _workflowOrderItemSelectionService.GetMailingLabelOrdersAsync(
            OrderWorkflowStage.Processing,
            CreateWorkflowOrderItemSearchCriteria(
                model.PaymentMethod,
                model.FromDate,
                model.ToDate,
                model.IsPaid,
                model.OrderbyName,
                model.GroupProductId,
                model.AssociatedProductId),
            orderSet);

        if (!orders.Any())
        {
            _notificationService.ErrorNotification(
                await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.MailingLabels.NoLabels"));
            return RedirectToAction("OrderWorkflowProcess");
        }

        try
        {
            byte[] bytes;
            await using (var stream = new MemoryStream())
            {
                var wrote = await _mailingLabelPdfService.PrintOrderMailingLabelsToPdfAsync(stream, orders);
                if (!wrote)
                {
                    _notificationService.ErrorNotification(
                        await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.MailingLabels.NoLabels"));
                    return RedirectToAction("OrderWorkflowProcess");
                }

                bytes = stream.ToArray();
            }

            return File(bytes, MimeTypes.ApplicationPdf, _mailingLabelPdfService.BuildFileName(filePrefix));
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("OrderWorkflowProcess");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> OrderWorkflowProcessOrderInList(OrderWorkflowProcessSearchModel searchModel)
    {
        var model = await PrepareOrderWorkflowProcessOrderInListModel(searchModel);
        return Json(model);
    }

    public virtual async Task<OrderWorkflowProcessListModel> PrepareOrderWorkflowProcessOrderInListModel(
        OrderWorkflowProcessSearchModel searchModel)
    {
        var selections = await _workflowOrderItemSelectionService.SearchMailingLabelAsync(
            OrderWorkflowStage.Processing,
            new WorkflowOrderItemSearchCriteria
            {
                PaymentMethod = searchModel.PaymentMethod,
                FromDate = searchModel.FDate,
                ToDate = searchModel.TDate,
                OnlyUnpaid = searchModel.IsPaid,
                OrderByCustomerName = searchModel.OrderbyName,
                GroupProductId = searchModel.GroupProductId,
                AssociatedProductId = searchModel.AssociatedProductId,
                PageIndex = searchModel.Page - 1,
                PageSize = searchModel.PageSize
            },
            MailingLabelOrderSet.OrderIn);

        var model = await new OrderWorkflowProcessListModel().PrepareToGridAsync(searchModel, selections, () =>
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
                var paymentDate = "Not Paid";

                if (order.PaidDateUtc.HasValue)
                {
                    var paidDate = await _dateTimeHelper.ConvertToUserTimeAsync(order.PaidDateUtc.Value, DateTimeKind.Utc);
                    paymentDate = paidDate.ToString(await _orderWorkflowService.GetLocalisedDisplayShortDateFormatAsync());
                }

                return new OrderWorkflowProcessModel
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
                    DisplayUrl = GetEditOrderPageUrl(orderItem.OrderId)
                };
            });

            return orderWorkflowList;
        });

        return model;
    }

    #endregion

}