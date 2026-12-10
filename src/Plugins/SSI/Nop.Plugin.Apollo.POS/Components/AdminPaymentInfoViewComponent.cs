using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Web.Areas.Admin.Models.Customers;
using Nop.Web.Framework.Components;

using Nop.Plugin.Apollo.POS.Models;
using Nop.Plugin.Apollo.POS.Services;

namespace Nop.Plugin.Apollo.POS.Components;

public partial class AdminPaymentInfoViewComponent : NopViewComponent
{

    #region Fields

    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;
    protected readonly ICustomerService _customerService;
    protected readonly ICategoryService _categoryService;
    protected readonly IProductService _productService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IApolloPOSService _apolloPOSService;


    #endregion

    #region Ctor

    public AdminPaymentInfoViewComponent(IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        IWorkContext workContext,
        ICustomerService customerService,
        ICategoryService categoryService,
        IProductService productService,
        ILocalizationService localizationService,
        IGenericAttributeService genericAttributeService,
        IApolloPOSService apolloPOSService)
    {
        _shoppingCartService = shoppingCartService;
        _storeContext = storeContext;
        _workContext = workContext;
        _customerService = customerService;
        _categoryService = categoryService;
        _productService = productService;
        _localizationService = localizationService;
        _genericAttributeService = genericAttributeService;
        _apolloPOSService = apolloPOSService;
    }

    #endregion

    public async Task<IViewComponentResult> InvokeAsync(CustomerModel overriddenModel)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(overriddenModel.Id);

        var model = new POSShoppingCartModel();
        model.Customer = customer;

        var categoryList = await _categoryService.GetAllCategoriesAsync();
        if (categoryList != null && categoryList.Count > 0)
        {
            categoryList = categoryList.OrderBy(x => x.Name).ToList();

            model.CategoryId = await _apolloPOSService.GetSelectedShoppingCartCategoryId(customer);

            model.AvailableCategories.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.Category") });

            foreach (var category in categoryList)
                model.AvailableCategories.Add(new SelectListItem { Value = category.Id.ToString(), Text = category.Name, Selected = category.Id == model.CategoryId });
        }

        var productList = await _apolloPOSService.GetAllProducts();
        if (model.CategoryId != 0)
            productList = await _apolloPOSService.GetAllProducts(categoryId: model.CategoryId, showHidden: false);

        if (productList != null && productList.Count > 0)
        {
            model.ProductId = await _apolloPOSService.GetSelectedShoppingCartProductId(customer);

            var selectedProduct = await _productService.GetProductByIdAsync(model.ProductId);
            if (selectedProduct == null || !selectedProduct.Published || selectedProduct.Deleted)
            {
                await _apolloPOSService.SaveSelectedShoppingCartProductId(customer);
                model.ProductId = 0;
                model.Quantity = 0;
                model.Price = 0;
            }
            else
            {
                model.Quantity = selectedProduct.OrderMinimumQuantity;
                model.Price = selectedProduct.Price;
            }

            model.AvailableProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.Product") });

            foreach (var product in productList)
                model.AvailableProducts.Add(new SelectListItem { Value = product.Id.ToString(), Text = product.Name, Selected = product.Id == model.ProductId });

            var productVariants = await _apolloPOSService.GetAllProductVariants(productId: model.ProductId, showHidden: false);

            if (productVariants.Any())
            {
                model.ProductVariantId = await _apolloPOSService.GetSelectedShoppingCartProductVariantId(customer);

                var selectedProductVariant = await _productService.GetProductByIdAsync(model.ProductVariantId);
                if (selectedProductVariant == null || !selectedProductVariant.Published || selectedProductVariant.Deleted)
                {
                    await _apolloPOSService.SaveSelectedShoppingCartProductVariantId(customer);
                    model.ProductVariantId = 0;
                    model.Quantity = 0;
                    model.Price = 0;
                }
                else
                {
                    model.Quantity = selectedProductVariant.OrderMinimumQuantity;
                    model.Price = selectedProductVariant.Price;
                }

                model.AvailableProductVariants.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.ProductVariant") });

                foreach (var productVariant in productVariants)
                    model.AvailableProductVariants.Add(new SelectListItem { Value = productVariant.Id.ToString(), Text = productVariant.Name, Selected = productVariant.Id == model.ProductVariantId });
            }
            else
            {
                model.AvailableProductVariants.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.NoProductVariant") });
            }
        }

        return View("~/Plugins/SSI.Apollo.POS/Views/Checkout/PaymentInfo.cshtml", model);
    }
}
