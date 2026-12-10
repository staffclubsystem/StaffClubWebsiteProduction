using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Services.Localization;
using Nop.Services.Customers;
using Nop.Services.Orders;
using Nop.Web.Factories;
using Nop.Web.Framework.Components;
using Nop.Web.Models.Catalog;

using Nop.Plugin.Apollo.POS.Services;
using Nop.Plugin.Apollo.POS.Factories;

namespace Nop.Plugin.Apollo.POS.Components;

public partial class AdminPOSDisplayProduct : NopViewComponent
{

    #region Fields

    protected readonly IShoppingCartModelFactory _shoppingCartModelFactory;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;
    protected readonly ICustomerService _customerService;
    protected readonly ICategoryService _categoryService;
    protected readonly IProductService _productService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IApolloPOSService _apolloPOSService;
    protected readonly ICustomProductModelFactory _customProductModelFactory;

    #endregion

    #region Ctor

    public AdminPOSDisplayProduct(IShoppingCartModelFactory shoppingCartModelFactory,
        IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        IWorkContext workContext,
        ICustomerService customerService,
        ICategoryService categoryService,
        IProductService productService,
        ILocalizationService localizationService,
        IApolloPOSService apolloPOSService,
        ICustomProductModelFactory customProductModelFactory)
    {
        _shoppingCartModelFactory = shoppingCartModelFactory;
        _shoppingCartService = shoppingCartService;
        _storeContext = storeContext;
        _workContext = workContext;
        _customerService = customerService;
        _categoryService = categoryService;
        _productService = productService;
        _localizationService = localizationService;
        _apolloPOSService = apolloPOSService;
        _customProductModelFactory = customProductModelFactory;
    }

    #endregion

    public async Task<IViewComponentResult> InvokeAsync(int productId, IList<string>? productWarnings = null)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var product = await _productService.GetProductByIdAsync(productId);

        var model = new ProductDetailsModel();

        model = await _customProductModelFactory.PrepareGroupedProductDetailsModelAsync(product, new List<Product>(), includeAssociatedProducts: false, includeAvailableProducts: true);

        if (productWarnings != null)
            ViewData["ProductWarnings"] = productWarnings;

        return View("~/Plugins/SSI.Apollo.POS/Views/Shared/_ProductAttributes.cshtml", model);
    }
}