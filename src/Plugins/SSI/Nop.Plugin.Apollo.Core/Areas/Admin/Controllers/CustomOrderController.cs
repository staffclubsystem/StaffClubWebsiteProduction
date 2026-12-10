using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.ExportImport;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Models.Orders;
using Nop.Web.Framework.Controllers;
using Nop.Web.Areas.Admin.Controllers;

using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Core.Events;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Common;

namespace Nop.Plugin.Apollo.Core.Controllers
{
    public partial class CustomOrderController : OrderController
    {

        #region Fields

        protected readonly ICustomNumberFormatter _customNumberFormatter;
        protected readonly IApolloCoreService _apolloCoreService;

        #endregion

        #region Ctor

        public CustomOrderController(IAttributeParser<AddressAttribute, AddressAttributeValue> addressAttributeParser,
            IAddressService addressService,
            ICustomerActivityService customerActivityService,
            ICustomerService customerService,
            IDateTimeHelper dateTimeHelper,
            IDownloadService downloadService,
            IEncryptionService encryptionService,
            IExportManager exportManager,
            IEventPublisher eventPublisher,
            IGiftCardService giftCardService,
            IImportManager importManager,
            ILocalizationService localizationService,
            INotificationService notificationService,
            IOrderModelFactory orderModelFactory,
            IOrderProcessingService orderProcessingService,
            IOrderService orderService,
            IPaymentService paymentService,
            IPdfService pdfService,
            IPermissionService permissionService,
            IPriceCalculationService priceCalculationService,
            IProductAttributeFormatter productAttributeFormatter,
            IProductAttributeParser productAttributeParser,
            IProductAttributeService productAttributeService,
            IProductService productService,
            IShipmentService shipmentService,
            IShippingService shippingService,
            IShoppingCartService shoppingCartService,
            IWorkContext workContext,
            IStoreContext storeContext,
            IWorkflowMessageService workflowMessageService,
            OrderSettings orderSettings,
            ICustomNumberFormatter customNumberFormatter,
            IApolloCoreService apolloCoreService) : base(addressService,
                addressAttributeParser,
                customerActivityService,
                customerService,
                dateTimeHelper,
                encryptionService,
                eventPublisher,
                exportManager,
                giftCardService,
                importManager,
                localizationService,
                notificationService,
                orderModelFactory,
                orderProcessingService,
                orderService,
                paymentService,
                pdfService,
                permissionService,
                priceCalculationService,
                productAttributeFormatter,
                productAttributeParser,
                productAttributeService,
                productService,
                shipmentService,
                shippingService,
                shoppingCartService,
                storeContext,
                workContext,
                workflowMessageService,
                orderSettings)
        {
            _customNumberFormatter = customNumberFormatter;
            _apolloCoreService = apolloCoreService;
        }

        #endregion

        #region Utilities

        #endregion

        #region Order list

        /// <returns>A task that represents the asynchronous operation</returns>
        public override async Task<IActionResult> List(List<int> orderStatuses = null, List<int> paymentStatuses = null, List<int> shippingStatuses = null)
        {
            if (!await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
                return AccessDeniedView();

            //prepare model
            var model = await _orderModelFactory.PrepareOrderSearchModelAsync(new OrderSearchModel
            {
                OrderStatusIds = orderStatuses,
                PaymentStatusIds = paymentStatuses,
                ShippingStatusIds = shippingStatuses
            });

            return View(model);
        }

        #endregion

        #region Export / Import

        #endregion

        #region Order details

        [HttpPost, ActionName("Edit")]
        [FormValueRequired(FormValueRequirement.StartsWith, "btnBackorder")]
        public virtual async Task<IActionResult> EditBackorder(int id, IFormCollection form)
        {
            if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
                return AccessDeniedView();

            var order = await _orderService.GetOrderByIdAsync(id);
            if (order != null)
            {

                if (order.PaymentStatus == PaymentStatus.Paid || order.OrderStatus == OrderStatus.Complete)
                {
                    _notificationService.WarningNotification(await _localizationService.GetResourceAsync("Plugins.Apollo.Core.Orders.Backorder.Paid"));
                    return RedirectToAction("Edit", new { id = id });
                }

                //get order item identifier
                var orderItemId = 0;
                bool createBackOrder = false;

                var newOrder = CopyOrder(order);

                var orderitems = await _orderService.GetOrderItemsAsync(id);
                foreach (var orderItem in orderitems)
                {
                    orderItemId = orderItem.Id;

                    if (!int.TryParse(form["pvBackorder" + orderItemId], out var backorderQuantity))
                        backorderQuantity = 0;

                    if (backorderQuantity != 0)
                        createBackOrder = true;
                }

                if (createBackOrder)
                {
                    await _orderService.InsertOrderAsync(newOrder);

                    // if (!use split backorder number)
                    //  newOrder.CustomOrderNumber = _customNumberFormatter.GenerateOrderCustomNumber(newOrder);

                    var split = newOrder.CustomOrderNumber.Split("-");
                    if (split.Length == 1)
                        newOrder.CustomOrderNumber = order.CustomOrderNumber + "-1";
                    else if (split.Length == 2)
                        newOrder.CustomOrderNumber = split[0] + "-" + (int.Parse(split[1]) + 1);

                    newOrder.OrderStatusId = (int)CustomOrderStatus.NewBackorder;
                    newOrder.ShippingStatusId = (int)ShippingStatus.NotYetShipped;
                    newOrder.PaymentStatusId = (int)PaymentStatus.Pending;
                    newOrder.CreatedOnUtc = DateTime.UtcNow;

                    await _orderService.UpdateOrderAsync(newOrder);

                    foreach (var orderItem in orderitems)
                    {
                        if (!int.TryParse(form["pvQuantity" + orderItem.Id], out var quantity))
                            quantity = orderItem.Quantity;

                        if (!int.TryParse(form["pvBackorder" + orderItem.Id], out var backorderQuantity))
                            backorderQuantity = 0;

                        var product = await _productService.GetProductByIdAsync(orderItem.ProductId);

                        var orderQuantity = orderItem.Quantity;

                        decimal backorderUnitPriceInclTax = orderItem.UnitPriceInclTax;
                        decimal backorderUnitPriceExclTax = orderItem.UnitPriceExclTax;
                        decimal backorderDiscountAmountInclTax = orderItem.DiscountAmountInclTax;
                        decimal backorderDiscountAmountExclTax = orderItem.DiscountAmountExclTax;
                        decimal backorderPriceInclTax = orderItem.PriceInclTax;
                        decimal backorderPriceExclTax = orderItem.PriceExclTax;

                        int orderItemQuantity = orderQuantity - backorderQuantity;

                        if (orderItemQuantity > 0)
                        {
                            decimal ratio = (decimal)orderItemQuantity / (decimal)orderQuantity;

                            decimal orderUnitPriceInclTax = orderItem.UnitPriceInclTax;
                            backorderUnitPriceInclTax = orderItem.UnitPriceInclTax;

                            decimal orderUnitPriceExclTax = orderItem.UnitPriceExclTax;
                            backorderUnitPriceExclTax = orderItem.UnitPriceExclTax;

                            decimal orderDiscountAmountInclTax = orderItem.DiscountAmountInclTax * ratio;
                            backorderDiscountAmountInclTax = orderItem.DiscountAmountInclTax - orderDiscountAmountInclTax;

                            decimal orderDiscountAmountExclTax = orderItem.DiscountAmountExclTax * ratio;
                            backorderDiscountAmountExclTax = orderItem.DiscountAmountExclTax - orderDiscountAmountExclTax;

                            decimal orderPriceInclTax = orderItem.PriceInclTax * ratio;
                            backorderPriceInclTax = orderItem.PriceInclTax - orderPriceInclTax;

                            decimal orderPriceExclTax = orderItem.PriceExclTax * ratio;                        
                            backorderPriceExclTax = orderItem.PriceExclTax - orderPriceExclTax;

                            orderItem.Quantity = orderItemQuantity;
                            orderItem.UnitPriceInclTax = orderUnitPriceInclTax;
                            orderItem.UnitPriceExclTax = orderUnitPriceExclTax;
                            orderItem.DiscountAmountInclTax = orderDiscountAmountInclTax;
                            orderItem.DiscountAmountExclTax = orderDiscountAmountExclTax;
                            orderItem.PriceInclTax = orderPriceInclTax;
                            orderItem.PriceExclTax = orderPriceExclTax;

                            await _orderService.UpdateOrderItemAsync(orderItem);

                            //adjust inventory
                            await _productService.AdjustInventoryAsync(product, backorderQuantity, orderItem.AttributesXml,
                                string.Format(await _localizationService.GetResourceAsync("Plugins.Apollo.Core.Orders.Backorder.InventoryNote"), order.Id));

                            //update order totals
                            var updateOrderParameters = new UpdateOrderParameters(order, orderItem)
                            {
                                PriceInclTax = orderItem.PriceInclTax,
                                PriceExclTax = orderItem.PriceExclTax,
                                DiscountAmountInclTax = orderItem.DiscountAmountInclTax,
                                DiscountAmountExclTax = orderItem.DiscountAmountExclTax,
                                SubTotalInclTax = orderItem.PriceInclTax,
                                SubTotalExclTax = orderItem.PriceExclTax,
                                Quantity = quantity
                            };

                            await _orderProcessingService.UpdateOrderTotalsAsync(updateOrderParameters);
                        }
                        else
                        {
                            // All on back order 

                            //adjust inventory
                            await _productService.AdjustInventoryAsync(product, orderItem.Quantity, orderItem.AttributesXml,
                                string.Format(await _localizationService.GetResourceAsync("Admin.StockQuantityHistory.Messages.DeleteOrderItem"), order.Id));

                            //delete item
                            await _orderService.DeleteOrderItemAsync(orderItem);
                        }

                        if (backorderQuantity > 0)
                        {
                            var newOrderItem = CopyOrderItem(orderItem);

                            newOrderItem.OrderId = newOrder.Id;
                            newOrderItem.Quantity = backorderQuantity;
                            newOrderItem.UnitPriceInclTax = backorderUnitPriceInclTax;
                            newOrderItem.UnitPriceExclTax = backorderUnitPriceExclTax;
                            newOrderItem.DiscountAmountInclTax = backorderDiscountAmountInclTax;
                            newOrderItem.DiscountAmountExclTax = backorderDiscountAmountExclTax;
                            newOrderItem.PriceInclTax = backorderPriceInclTax;
                            newOrderItem.PriceExclTax = backorderPriceExclTax;

                            await _orderService.InsertOrderItemAsync(newOrderItem);

                            //adjust inventory
                            await _productService.AdjustInventoryAsync(product, -backorderQuantity, orderItem.AttributesXml,
                                string.Format(await _localizationService.GetResourceAsync("Plugins.Apollo.Core.Orders.Backorder.InventoryNote"), newOrder.Id));

                            //update order totals
                            var updateBackorderParameters = new UpdateOrderParameters(newOrder, newOrderItem)
                            {
                                PriceInclTax = orderItem.PriceInclTax,
                                PriceExclTax = orderItem.PriceExclTax,
                                DiscountAmountInclTax = orderItem.DiscountAmountInclTax,
                                DiscountAmountExclTax = orderItem.DiscountAmountExclTax,
                                SubTotalInclTax = orderItem.PriceInclTax,
                                SubTotalExclTax = orderItem.PriceExclTax,
                                Quantity = quantity
                            };

                            await _orderProcessingService.UpdateOrderTotalsAsync(updateBackorderParameters);

                            string note = string.Format(await _localizationService.GetResourceAsync("Plugins.Apollo.Core.Orders.Backorder.ToNote"),
                                product.Name, backorderQuantity, newOrder.Id);

                            //add a note
                            await _orderService.InsertOrderNoteAsync(new OrderNote
                            {
                                OrderId = order.Id,
                                Note = note,
                                DisplayToCustomer = false,
                                CreatedOnUtc = DateTime.UtcNow
                            });

                            await LogEditOrderAsync(order.Id);

                            note = string.Format(await _localizationService.GetResourceAsync("Plugins.Apollo.Core.Orders.Backorder.FromNote"),
                                product.Name, backorderQuantity, order.Id);

                            //add a note
                            await _orderService.InsertOrderNoteAsync(new OrderNote
                            {
                                OrderId = newOrder.Id,
                                Note = note,
                                DisplayToCustomer = false,
                                CreatedOnUtc = DateTime.UtcNow
                            });

                            await LogEditOrderAsync(newOrder.Id);
                        }

                    }
                }
            }

            return RedirectToAction("Edit", new { id = id });
        }

        protected virtual Order CopyOrder(Order order)
        {
            var newOrder = new Order()
            {
                OrderGuid = Guid.NewGuid(),
                StoreId = order.StoreId,
                CustomerId = order.CustomerId,
                BillingAddressId = order.BillingAddressId,
                ShippingAddressId = order.ShippingAddressId,
                PickupAddressId = order.PickupAddressId,
                PickupInStore = order.PickupInStore,
                OrderStatusId = order.OrderStatusId,
                ShippingStatusId = order.ShippingStatusId,
                PaymentStatusId = order.PaymentStatusId,
                PaymentMethodSystemName = order.PaymentMethodSystemName,
                CustomerCurrencyCode = order.CustomerCurrencyCode,
                CurrencyRate = order.CurrencyRate,
                CustomerTaxDisplayTypeId = order.CustomerTaxDisplayTypeId,
                VatNumber = order.VatNumber,
                OrderSubtotalInclTax = order.OrderSubtotalInclTax,
                OrderSubtotalExclTax = order.OrderSubtotalExclTax,
                OrderSubTotalDiscountInclTax = order.OrderSubTotalDiscountInclTax,
                OrderSubTotalDiscountExclTax = order.OrderSubTotalDiscountExclTax,
                OrderShippingInclTax = order.OrderShippingInclTax,
                OrderShippingExclTax = order.OrderShippingExclTax,
                PaymentMethodAdditionalFeeInclTax = order.PaymentMethodAdditionalFeeInclTax,
                PaymentMethodAdditionalFeeExclTax = order.PaymentMethodAdditionalFeeExclTax,
                TaxRates = order.TaxRates,
                OrderTax = order.OrderTax,
                OrderDiscount = order.OrderDiscount,
                OrderTotal = order.OrderTotal,
                RefundedAmount = order.RefundedAmount,
                CheckoutAttributeDescription = order.CheckoutAttributeDescription,
                CheckoutAttributesXml = order.CheckoutAttributesXml,
                CustomerLanguageId = order.CustomerLanguageId,
                AffiliateId = order.AffiliateId,
                CustomerIp = order.CustomerIp,
                AllowStoringCreditCardNumber = order.AllowStoringCreditCardNumber,
                CardType = order.CardType,
                CardName = order.CardName,
                CardNumber = order.CardNumber,
                MaskedCreditCardNumber = order.MaskedCreditCardNumber,
                CardCvv2 = order.CardCvv2,
                CardExpirationMonth = order.CardExpirationMonth,
                CardExpirationYear = order.CardExpirationYear,
                AuthorizationTransactionId = order.AuthorizationTransactionId,
                AuthorizationTransactionCode = order.AuthorizationTransactionCode,
                AuthorizationTransactionResult = order.AuthorizationTransactionResult,
                CaptureTransactionId = order.CaptureTransactionId,
                CaptureTransactionResult = order.CaptureTransactionResult,
                SubscriptionTransactionId = order.SubscriptionTransactionId,
                ShippingMethod = order.ShippingMethod,
                ShippingRateComputationMethodSystemName = order.ShippingRateComputationMethodSystemName,
                CustomValuesXml = order.CustomValuesXml,
                Deleted = order.Deleted,                            
                RedeemedRewardPointsEntryId = order.RedeemedRewardPointsEntryId,
                CreatedOnUtc = DateTime.UtcNow,
                CustomOrderNumber = order.CustomOrderNumber
            };

            return newOrder;
        }

        protected virtual OrderItem CopyOrderItem(OrderItem orderItem)
        {
            var newOrderItem = new OrderItem()
            {
                OrderItemGuid = orderItem.OrderItemGuid,
                OrderId = orderItem.OrderId,
                ProductId = orderItem.ProductId,
                Quantity = orderItem.Quantity,
                UnitPriceInclTax = orderItem.UnitPriceInclTax,
                UnitPriceExclTax = orderItem.UnitPriceExclTax,
                PriceInclTax = orderItem.PriceInclTax,
                PriceExclTax = orderItem.PriceExclTax,
                DiscountAmountInclTax = orderItem.DiscountAmountInclTax,
                DiscountAmountExclTax = orderItem.DiscountAmountExclTax,
                OriginalProductCost = orderItem.OriginalProductCost,
                AttributeDescription = orderItem.AttributeDescription,
                AttributesXml = orderItem.AttributesXml,
                DownloadCount = orderItem.DownloadCount,
                IsDownloadActivated = orderItem.IsDownloadActivated,
                LicenseDownloadId = orderItem.LicenseDownloadId,
                ItemWeight = orderItem.ItemWeight,
                RentalStartDateUtc = orderItem.RentalStartDateUtc,
                RentalEndDateUtc = orderItem.RentalEndDateUtc
            };

            return newOrderItem;

        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public virtual async Task<IActionResult> PreviousStatus(int orderId)
        {
            if (!await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
                return AccessDeniedView();

            var order = await _orderService.GetOrderByIdAsync(orderId);
            if (order == null || !await HasAccessToOrderAsync(order))
                return AccessDeniedView();

            await _apolloCoreService.CheckOrderStatusAsync(order, false);
            await _orderProcessingService.CheckOrderStatusAsync(order);

            return RedirectToAction("Edit", "Order", new { id = orderId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public virtual async Task<IActionResult> NextStatus(int orderId)
        {
            if (!await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
                return AccessDeniedView();

            var order = await _orderService.GetOrderByIdAsync(orderId);
            if (order == null || !await HasAccessToOrderAsync(order))
                return AccessDeniedView();

            await _apolloCoreService.CheckOrderStatusAsync(order, true);
            await _orderProcessingService.CheckOrderStatusAsync(order);

            return RedirectToAction("Edit", "Order", new { id = orderId });
        }

        #region Payments and other order workflow

        [HttpPost]
        [ValidateAntiForgeryToken]
        public virtual async Task<IActionResult> SavePaymentFields(int id, string paymentMethodSystemName, string paymentAuthorizationTransactionId, int paymentStatusId, string paymentDate,
            [FromServices] IPaymentPluginManager paymentPluginManager)
        {
            if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_CREATE_EDIT_DELETE))
                return AccessDeniedView();

            var order = await _orderService.GetOrderByIdAsync(id);
            if (order == null || !await HasAccessToOrderAsync(order))
                return AccessDeniedView();

            if (await _workContext.GetCurrentVendorAsync() != null)
                return AccessDeniedView();

            var activeMethods = await paymentPluginManager.LoadActivePluginsAsync();
            if (string.IsNullOrWhiteSpace(paymentMethodSystemName) ||
                (!activeMethods.Any(p => p.PluginDescriptor.SystemName == paymentMethodSystemName) &&
                 paymentMethodSystemName != order.PaymentMethodSystemName))
            {
                _notificationService.ErrorNotification("Select a valid payment method.");
                return RedirectToAction("Edit", "Order", new { id });
            }

            if (!Enum.IsDefined(typeof(PaymentStatus), paymentStatusId))
            {
                _notificationService.ErrorNotification("Select a valid payment status.");
                return RedirectToAction("Edit", "Order", new { id });
            }

            DateTime? paidDateUtc = order.PaidDateUtc;
            if ((PaymentStatus)paymentStatusId == PaymentStatus.Paid)
            {
                if (!string.IsNullOrWhiteSpace(paymentDate))
                {
                    if (!DateTime.TryParseExact(paymentDate, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                            DateTimeStyles.None, out var parsedDate))
                    {
                        _notificationService.ErrorNotification("Enter a valid payment date.");
                        return RedirectToAction("Edit", "Order", new { id });
                    }

                    if (order.PaidDateUtc?.Date != parsedDate.Date)
                        paidDateUtc = DateTime.SpecifyKind(parsedDate.Date, DateTimeKind.Utc);
                }
                else if (!paidDateUtc.HasValue)
                    paidDateUtc = DateTime.UtcNow;
            }

            var previousPaidDateUtc = order.PaidDateUtc;
            var previousMethod = order.PaymentMethodSystemName;
            var previousTransactionId = order.AuthorizationTransactionId;
            var previousStatus = order.PaymentStatus;

            order.PaymentMethodSystemName = paymentMethodSystemName;
            order.AuthorizationTransactionId = paymentAuthorizationTransactionId?.Trim();
            order.PaymentStatusId = paymentStatusId;
            order.PaidDateUtc = paidDateUtc;
            await _orderService.UpdateOrderAsync(order);

            if (previousMethod != order.PaymentMethodSystemName ||
                previousTransactionId != order.AuthorizationTransactionId ||
                previousStatus != order.PaymentStatus ||
                previousPaidDateUtc != order.PaidDateUtc)
            {
                await _orderService.InsertOrderNoteAsync(new OrderNote
                {
                    OrderId = order.Id,
                    Note = $"Payment fields edited by an administrator. Method: {previousMethod} → {order.PaymentMethodSystemName}; " +
                           $"authorization transaction ID: {previousTransactionId} → {order.AuthorizationTransactionId}; " +
                           $"status: {previousStatus} → {order.PaymentStatus}; " +
                           $"payment date (UTC): {previousPaidDateUtc:yyyy-MM-dd} → {order.PaidDateUtc:yyyy-MM-dd}.",
                    DisplayToCustomer = false,
                    CreatedOnUtc = DateTime.UtcNow
                });
                await LogEditOrderAsync(order.Id);
            }
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Orders.Updated"));
            return RedirectToAction("Edit", "Order", new { id });
        }

        #endregion

        #region Edit, delete

        [HttpPost]
        public override async Task<IActionResult> Delete(int id)
        {
            if (!await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
                return AccessDeniedView();

            //try to get an order with the specified id
            var order = await _orderService.GetOrderByIdAsync(id);
            if (order == null)
                return RedirectToAction("List");
            if (!await HasAccessToOrderAsync(order))
                return AccessDeniedView();

            //a vendor does not have access to this functionality
            if (await _workContext.GetCurrentVendorAsync() != null)
                return RedirectToAction("Edit", "Order", new { id });

            await _orderProcessingService.DeleteOrderAsync(order);

            //activity log
            await _customerActivityService.InsertActivityAsync("DeleteOrder",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.DeleteOrder"), order.Id), order);

            return RedirectToAction("List");
        }

        public override async Task<IActionResult> PdfInvoice(int orderId)
        {
            if (!await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
                return AccessDeniedView();

            //a vendor should have access only to his products
            var currentVendor = await _workContext.GetCurrentVendorAsync();

            var order = await _orderService.GetOrderByIdAsync(orderId);
            if (order == null || !await HasAccessToOrderAsync(order))
                return AccessDeniedView();

            var orders = new List<Order>
            {
                order
            };

            byte[] bytes;
            await using (var stream = new MemoryStream())
            {
                await _pdfService.PrintOrdersToPdfAsync(stream, orders, _orderSettings.GeneratePdfInvoiceInCustomerLanguage ? null : await _workContext.GetWorkingLanguageAsync(), currentVendor);
                bytes = stream.ToArray();
            }

            return File(bytes, MimeTypes.ApplicationPdf, $"order_{order.CustomOrderNumber}.pdf");
        }

        [HttpPost]
        /// <returns>A task that represents the asynchronous operation</returns>
        public virtual async Task<IActionResult> PreviousStatusSelected(string selectedIds)
        {
            if (!await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
                return AccessDeniedView();

            var orders = new List<Order>();
            if (selectedIds != null)
            {
                var ids = selectedIds
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => Convert.ToInt32(x))
                    .ToArray();
                var requestedOrders = (await _orderService.GetOrdersByIdsAsync(ids)).ToList();
                if (requestedOrders.Count != ids.Length)
                    return AccessDeniedView();
                foreach (var order in requestedOrders)
                    if (!await HasAccessToOrderAsync(order))
                        return AccessDeniedView();
                orders.AddRange(requestedOrders);
            }

            try
            {
                foreach (var order in orders)
                {
                    await _apolloCoreService.CheckOrderStatusAsync(order, false);
                    await _orderProcessingService.CheckOrderStatusAsync(order);
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc);
            }

            return RedirectToAction("List");
        }

        [HttpPost]
        /// <returns>A task that represents the asynchronous operation</returns>
        public virtual async Task<IActionResult> NextStatusSelected(string selectedIds)
        {
            if (!await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
                return AccessDeniedView();

            var orders = new List<Order>();
            if (selectedIds != null)
            {
                var ids = selectedIds
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(x => Convert.ToInt32(x))
                    .ToArray();
                var requestedOrders = (await _orderService.GetOrdersByIdsAsync(ids)).ToList();
                if (requestedOrders.Count != ids.Length)
                    return AccessDeniedView();
                foreach (var order in requestedOrders)
                    if (!await HasAccessToOrderAsync(order))
                        return AccessDeniedView();
                orders.AddRange(requestedOrders);
            }

            try
            {
                foreach(var order in orders)
                {
                    await _apolloCoreService.CheckOrderStatusAsync(order, true);
                    await _orderProcessingService.CheckOrderStatusAsync(order);
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc);
            }

            return RedirectToAction("List");
        }

        #endregion

        #endregion

        #region Addresses

        #endregion

        #region Shipments

        #endregion

        #region Order notes

        #endregion

        #region Reports

        #endregion

    }
}
