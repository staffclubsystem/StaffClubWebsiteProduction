using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Apollo.ClubSystem.Models;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Catalog;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Apollo.ClubSystem.Components;

public class CustomerRecentOrdersViewComponent : NopViewComponent
{
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly ILocalizationService _localizationService;
    protected readonly IOrderProcessingService _orderProcessingService;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly IWorkContext _workContext;
    protected readonly OrderSettings _orderSettings;

    public CustomerRecentOrdersViewComponent(
        IApolloCoreService apolloCoreService,
        IDateTimeHelper dateTimeHelper,
        ILocalizationService localizationService,
        IOrderProcessingService orderProcessingService,
        IPriceFormatter priceFormatter,
        IWorkContext workContext,
        OrderSettings orderSettings)
    {
        _apolloCoreService = apolloCoreService;
        _dateTimeHelper = dateTimeHelper;
        _localizationService = localizationService;
        _orderProcessingService = orderProcessingService;
        _priceFormatter = priceFormatter;
        _workContext = workContext;
        _orderSettings = orderSettings;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var orders = await _apolloCoreService.GetCustomerRecentOrdersAsync(customer);
        var model = new List<CustomerRecentOrderModel>();

        foreach (var order in orders)
        {
            model.Add(new CustomerRecentOrderModel
            {
                Id = order.Id,
                CustomOrderNumber = order.CustomOrderNumber,
                OrderStatus = await _localizationService.GetLocalizedEnumAsync(order.OrderStatus),
                OrderTotal = await _priceFormatter.FormatPriceAsync(order.OrderTotal, true, false),
                CreatedOn = await _dateTimeHelper.ConvertToUserTimeAsync(order.CreatedOnUtc, DateTimeKind.Utc),
                CanCancelOrder = _orderSettings.AllowCustomersCancelOrders
                    && await _apolloCoreService.CanCustomerCancelOrderAsync(order),
                CanMakePayment = await _apolloCoreService.CanCustomerMakePaymentAsync(order)
            });
        }

        return View("~/Plugins/SSI.Apollo.ClubSystem/Views/FrontView/Shared/Components/CustomerRecentOrders/Default.cshtml", model);
    }
}
