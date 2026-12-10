using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Services.Customers;
using Nop.Services.Orders;
using Nop.Web.Framework.Components;

using Nop.Plugin.Apollo.POS.Models;
using Nop.Plugin.Apollo.POS.Factories;

namespace Nop.Plugin.Apollo.POS.Components;

/// <summary>
/// Represents a estimate shipping view component on shopping cart page
/// </summary>
public partial class AdminShoppingCartEstimateShippingViewComponent : NopViewComponent
{
    protected readonly IMemberModelFactory _memberModelFactory;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;
    protected readonly ICustomerService _customerService;
    protected readonly ShippingSettings _shippingSettings;

    public AdminShoppingCartEstimateShippingViewComponent(IMemberModelFactory memberModelFactory,
        IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        IWorkContext workContext,
        ICustomerService customerService,
        ShippingSettings shippingSettings)
    {
        _memberModelFactory = memberModelFactory;
        _shoppingCartService = shoppingCartService;
        _storeContext = storeContext;
        _workContext = workContext;
        _customerService = customerService;
        _shippingSettings = shippingSettings;
    }

    public async Task<IViewComponentResult> InvokeAsync(bool? prepareAndDisplayOrderReviewData, POSShoppingCartModel overriddenModel)
    {
        if (!_shippingSettings.EstimateShippingCartPageEnabled)
            return Content(string.Empty);

        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(overriddenModel.Customer.Id);
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        var model = await _memberModelFactory.PrepareEstimateShippingModelAsync(customer, cart);
        if (!model.Enabled)
            return Content(string.Empty);

        return View("~/Plugins/SSI.Apollo.POS/Views/Checkout/ShoppingCartEstimateShipping.cshtml", model);
    }
}