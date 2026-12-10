using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Services.Customers;
using Nop.Services.Orders;
using Nop.Web.Framework.Components;

using Nop.Plugin.Apollo.POS.Factories;
using Nop.Plugin.Apollo.POS.Models;

namespace Nop.Plugin.Apollo.POS.Components;

public partial class AdminOrderTotalsViewComponent : NopViewComponent
{
    protected readonly IMemberModelFactory _memberModelFactory;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;
    protected readonly ICustomerService _customerService;

    public AdminOrderTotalsViewComponent(IMemberModelFactory memberModelFactory,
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

    public async Task<IViewComponentResult> InvokeAsync(bool isEditable, POSShoppingCartModel overriddenModel)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var cart = await _shoppingCartService.GetShoppingCartAsync(overriddenModel.Customer, ShoppingCartType.ShoppingCart, store.Id);

        var model = await _memberModelFactory.PrepareOrderTotalsModelAsync(overriddenModel.Customer, cart, isEditable);

        return View("~/Plugins/SSI.Apollo.POS/Views/Checkout/OrderTotals.cshtml", model);
    }
}