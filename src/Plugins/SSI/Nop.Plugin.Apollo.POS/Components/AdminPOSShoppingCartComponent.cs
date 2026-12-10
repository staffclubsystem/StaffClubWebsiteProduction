using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Domain.Catalog;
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

public partial class AdminPOSShoppingCartComponent : NopViewComponent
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

    public AdminPOSShoppingCartComponent(IShoppingCartService shoppingCartService,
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

    /// <summary>
    /// Gets the categories assigned to at least one visible product in the current store.
    /// </summary>
    private async Task<IList<Category>> GetCategoriesWithProductsAsync(int storeId)
    {
        var products = await _productService.SearchProductsAsync(
            storeId: storeId,
            showHidden: false,
            pageIndex: 0,
            pageSize: int.MaxValue);

        if (!products.Any())
            return new List<Category>();

        var categoryIdsByProduct = await _categoryService.GetProductCategoryIdsAsync(
            products.Select(product => product.Id).ToArray());

        var categoryIds = categoryIdsByProduct.Values
            .SelectMany(categoryIds => categoryIds)
            .Distinct()
            .ToHashSet();

        if (!categoryIds.Any())
            return new List<Category>();

        var categories = await _categoryService.GetAllCategoriesAsync();
        return categories
            .Where(category => categoryIds.Contains(category.Id))
            .OrderBy(category => category.Name)
            .ToList();
    }

    public async Task<IViewComponentResult> InvokeAsync(bool? prepareAndDisplayOrderReviewData, CustomerModel overriddenModel)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(overriddenModel.Id);

        var model = new POSShoppingCartModel();
        model.Customer = customer;

        var categoryList = await GetCategoriesWithProductsAsync(store.Id);
        if (categoryList.Count > 0)
        {

            model.CategoryId = await _apolloPOSService.GetSelectedShoppingCartCategoryId(customer);
            if (model.CategoryId > 0 && !categoryList.Any(category => category.Id == model.CategoryId))
            {
                await _apolloPOSService.SaveSelectedShoppingCartCategoryId(customer);
                model.CategoryId = 0;
            }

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

        return View("~/Plugins/SSI.Apollo.POS/Views/Checkout/POSShoppingCartDetails.cshtml", model);
    }
}