using Microsoft.AspNetCore.Mvc;

using Nop.Web.Factories;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Apollo.POS.Components;

public partial class AdminSelectedCheckoutAttributesViewComponent : NopViewComponent
{
    protected readonly IShoppingCartModelFactory _shoppingCartModelFactory;

    public AdminSelectedCheckoutAttributesViewComponent(IShoppingCartModelFactory shoppingCartModelFactory)
    {
        _shoppingCartModelFactory = shoppingCartModelFactory;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var attributes = await _shoppingCartModelFactory.FormatSelectedCheckoutAttributesAsync();
        return View(null, attributes);
    }
}