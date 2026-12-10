using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Core.Http;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Web.Controllers;
using Nop.Web.Factories;

using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Core.Controllers.Public;

public partial class CustomOrderController : OrderController
{

    #region Fields

    protected readonly IUrlRecordService _urlRecordService;
    protected readonly IProductService _productService;
    protected readonly IApolloCoreService _apolloCoreService;

    #endregion

    #region Ctor

    public CustomOrderController(ICustomerService customerService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        IOrderModelFactory orderModelFactory,
        IOrderProcessingService orderProcessingService, 
        IOrderService orderService, 
        IPaymentService paymentService, 
        IPdfService pdfService,
        IShipmentService shipmentService, 
        IWebHelper webHelper,
        IWorkContext workContext,
        OrderSettings orderSettings,
        RewardPointsSettings rewardPointsSettings,
        IUrlRecordService urlRecordService,
        IProductService productService,
        IApolloCoreService apolloCoreService) : base(customerService,
            localizationService,
            notificationService,
            orderModelFactory,
            orderProcessingService,
            orderService,
            paymentService,
            pdfService,
            shipmentService,
            webHelper,
            workContext,
            orderSettings,
            rewardPointsSettings)
    {
        _urlRecordService = urlRecordService;
        _productService = productService;
        _apolloCoreService = apolloCoreService;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Customer cancel: soft-delete runs in CustomOrderProcessingService; redirect away from deleted order details.
    /// </summary>
    public async Task<IActionResult> CancelOrder(int orderId)
    {
        if (!_orderSettings.AllowCustomersCancelOrders)
            return RedirectToRoute(NopRouteNames.General.CUSTOMER_ORDERS);

        var order = await _orderService.GetOrderByIdAsync(orderId);
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (order == null || order.Deleted || customer.Id != order.CustomerId)
            return Challenge();

        try
        {
            if (await _apolloCoreService.CanCustomerCancelOrderAsync(order))
                await _orderProcessingService.CancelOrderAsync(order, false);
        }
        catch
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Order.Cancel.Failed"));
            return RedirectToRoute(NopRouteNames.General.CUSTOMER_ORDERS);
        }

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Order.Cancelled"));

        var referer = _webHelper.GetUrlReferrer();
        if (!string.IsNullOrEmpty(referer) &&
            (referer.Contains("/cart", StringComparison.OrdinalIgnoreCase) ||
             referer.Contains("shoppingcart", StringComparison.OrdinalIgnoreCase)))
        {
            return RedirectToRoute(NopRouteNames.General.CART);
        }

        return RedirectToRoute(NopRouteNames.General.CUSTOMER_ORDERS);
    }

    /// <summary>
    /// Deleted orders (storefront soft-delete) must not Challenge to login from order details URL.
    /// </summary>
    public override async Task<IActionResult> Details(int orderId)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId);
        var customer = await _workContext.GetCurrentCustomerAsync();

        if (order == null || customer.Id != order.CustomerId)
            return Challenge();

        if (order.Deleted)
            return RedirectToRoute(NopRouteNames.General.CUSTOMER_ORDERS);

        return await base.Details(orderId);
    }

    //My account / Order details page / re-order
    public override async Task<IActionResult> ReOrder(int orderId)
    {
        string url = _webHelper.GetStoreLocation();

        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (order == null || order.Deleted || (await _workContext.GetCurrentCustomerAsync()).Id != order.CustomerId)
            return Challenge();

        var orderItem = (await _orderService.GetOrderItemsAsync(order.Id)).FirstOrDefault();

        if (orderItem != null)
        {
            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            if (product != null)
            {
                var seName = await _urlRecordService.GetSeNameAsync(product);
                url = _webHelper.GetStoreLocation() + seName;
                if (_apolloCoreService.IsAccommodation(product) || 
                    _apolloCoreService.IsCalendarRental(product) ||
                    _apolloCoreService.IsReservationSite(product))
                {
                    return RedirectToRoute("Nop.Plugin.Apollo.Front.Accommodation", new { SeName = seName });
                }
                else if (_apolloCoreService.IsAccommodationOptions(product))
                {
                    return RedirectToRoute("Nop.Plugin.Apollo.Front.AccommodationOptions", new { SeName = seName });
                }
                else if (_apolloCoreService.IsBooking(product))
                {
                    return RedirectToRoute("Nop.Plugin.Apollo.Front.Booking", new { SeName = seName });
                }
                else if (_apolloCoreService.IsAppointment(product) || 
                         _apolloCoreService.IsAppointmentEvent(product) || 
                         _apolloCoreService.IsOptionBooking(product) ||
                         _apolloCoreService.IsGeneralEvent(product))
                {
                    return RedirectToRoute("Nop.Plugin.Apollo.Front.Appointment", new { SeName = seName });
                }
                else if (_apolloCoreService.IsRental(product))
                {
                    return RedirectToRoute("Nop.Plugin.Apollo.Front.Rental", new { SeName = seName });
                }
                else
                {
                    var warnings = await _orderProcessingService.ReOrderAsync(order);
                    foreach (var warning in warnings
                        .Where(warning => !string.IsNullOrWhiteSpace(warning))
                        .Distinct())
                    {
                        _notificationService.WarningNotification(warning);
                    }

                    return RedirectToRoute(NopRouteNames.General.CART);
                }
            }
        }
        
        return RedirectToRoute(url);
    }
    
    #endregion

}
