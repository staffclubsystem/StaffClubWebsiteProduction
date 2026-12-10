using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Services.Customers;
using Nop.Services.Orders;
using Nop.Web.Framework.Components;
using Nop.Web.Areas.Admin.Models.Customers;

using Nop.Plugin.Apollo.POS.Factories;
using Nop.Plugin.Apollo.POS.Models;

namespace Nop.Plugin.Apollo.POS.Components;

public partial class AdminOrderSummaryViewComponent : NopViewComponent
{
    protected readonly IMemberModelFactory _memberModelFactory;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;
    protected readonly ICustomerService _customerService;

    public AdminOrderSummaryViewComponent(IMemberModelFactory memberModelFactory,
        IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        IWorkContext workContext,
        ICustomerService customerService)
    {
        _memberModelFactory = memberModelFactory;
        _shoppingCartService = shoppingCartService;
        _storeContext = storeContext;
        _workContext = workContext;
        _customerService = customerService;
    }

    public async Task<IViewComponentResult> InvokeAsync(bool? prepareAndDisplayOrderReviewData, CustomerModel overriddenModel)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(overriddenModel.Id);
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        var model = new POSShoppingCartModel();
        model.Customer = customer;
        model.ShoppingCartModel = await _memberModelFactory.PrepareShoppingCartModelAsync(customer, model.ShoppingCartModel, cart,
            isEditable: true,
            prepareAndDisplayOrderReviewData: prepareAndDisplayOrderReviewData.GetValueOrDefault());

        return View("~/Plugins/SSI.Apollo.POS/Views/Checkout/OrderSummary.cshtml", model);
    }
}