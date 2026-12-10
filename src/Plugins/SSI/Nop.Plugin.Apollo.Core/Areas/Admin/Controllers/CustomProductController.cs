using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Vendors;
using Nop.Core.Events;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Areas.Admin.Factories;
using Nop.Plugin.Apollo.Core.Areas.Admin.Models;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.ArtificialIntelligence;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.ExportImport;
using Nop.Services.FilterLevels;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Models.Catalog;
using Nop.Web.Framework.Factories;
using Nop.Web.Framework.Mvc.Filters;
using Nop.Web.Areas.Admin.Controllers;

namespace Nop.Plugin.Apollo.Core.Areas.Admin.Controllers;

public class CustomProductController : ProductController
{
    private readonly IPurchaseLimitAdminModelFactory _purchaseLimitAdminModelFactory;
    private readonly IPurchaseLimitPersistence _purchaseLimitPersistence;

    public CustomProductController(AdminAreaSettings adminAreaSettings,
        CustomerSettings customerSettings,
        IAclService aclService,
        IArtificialIntelligenceService artificialIntelligenceService,
        IBackInStockSubscriptionService backInStockSubscriptionService,
        IBaseAdminModelFactory baseAdminModelFactory,
        ICategoryService categoryService,
        ICopyProductService copyProductService,
        ICurrencyService currencyService,
        ICustomerActivityService customerActivityService,
        IDiscountService discountService,
        IDownloadService downloadService,
        IEventPublisher eventPublisher,
        IExportManager exportManager,
        IFilterLevelValueModelFactory filterLevelValueModelFactory,
        IFilterLevelValueService filterLevelValueService,
        IHttpClientFactory httpClientFactory,
        IImportManager importManager,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        IManufacturerService manufacturerService,
        INopFileProvider fileProvider,
        INotificationService notificationService,
        IPdfService pdfService,
        IPermissionService permissionService,
        IPictureService pictureService,
        IProductAttributeFormatter productAttributeFormatter,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IProductModelFactory productModelFactory,
        IProductService productService,
        IProductTagService productTagService,
        ISettingService settingService,
        IShoppingCartService shoppingCartService,
        ISpecificationAttributeService specificationAttributeService,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        ITranslationModelFactory translationModelFactory,
        IUrlRecordService urlRecordService,
        IVideoService videoService,
        IWarehouseService warehouseService,
        IWebHelper webHelper,
        IWorkContext workContext,
        CurrencySettings currencySettings,
        LocalizationSettings localizationSettings,
        TaxSettings taxSettings,
        VendorSettings vendorSettings,
        IPurchaseLimitAdminModelFactory purchaseLimitAdminModelFactory,
        IPurchaseLimitPersistence purchaseLimitPersistence) : base(adminAreaSettings,
            customerSettings,
            aclService,
            artificialIntelligenceService,
            backInStockSubscriptionService,
            baseAdminModelFactory,
            categoryService,
            copyProductService,
            currencyService,
            customerActivityService,
            discountService,
            downloadService,
            eventPublisher,
            exportManager,
            filterLevelValueModelFactory,
            filterLevelValueService,
            httpClientFactory,
            importManager,
            languageService,
            localizationService,
            localizedEntityService,
            manufacturerService,
            fileProvider,
            notificationService,
            pdfService,
            permissionService,
            pictureService,
            productAttributeFormatter,
            productAttributeParser,
            productAttributeService,
            productModelFactory,
            productService,
            productTagService,
            settingService,
            shoppingCartService,
            specificationAttributeService,
            storeContext,
            storeMappingService,
            translationModelFactory,
            urlRecordService,
            videoService,
            warehouseService,
            webHelper,
            workContext,
            currencySettings,
            localizationSettings,
            taxSettings,
            vendorSettings)
    {
        _purchaseLimitAdminModelFactory = purchaseLimitAdminModelFactory;
        _purchaseLimitPersistence = purchaseLimitPersistence;
    }

    public override async Task<IActionResult> Edit(int id)
    {
        var result = await base.Edit(id);

        if (result is ViewResult && ViewData.Model is ProductModel { Id: > 0 } productModel)
            ViewData[PurchaseLimitAdminModel.ViewDataKey] =
                await _purchaseLimitAdminModelFactory.PreparePurchaseLimitAdminModelAsync(productModel.Id);

        return result;
    }

    [HttpPost, ParameterBasedOnFormName("save-continue", "continueEditing")]
    [CheckPermission(StandardPermission.Catalog.PRODUCTS_CREATE_EDIT_DELETE)]
    public override async Task<IActionResult> Edit(ProductModel model, bool continueEditing)
    {
        var purchaseLimits = new PurchaseLimitAdminModel { ProductId = model.Id };
        await TryUpdateModelAsync(purchaseLimits);

        // Validate before base.Edit so invalid limits never leave the product half-saved.
        if (!TryValidatePurchaseLimits(purchaseLimits))
        {
            ModelState.AddModelError(string.Empty,
                await _localizationService.GetResourceAsync("Plugin.Apollo.ClubSystem.PurchaseLimits.InvalidRange"));
        }

        ViewData[PurchaseLimitAdminModel.ViewDataKey] = purchaseLimits;

        var result = await base.Edit(model, continueEditing);

        if (result is ViewResult)
            return result;

        if (model.Id <= 0 || result is not RedirectToActionResult || !ModelState.IsValid)
            return result;

        var product = await _productService.GetProductByIdAsync(model.Id);
        if (product == null || product.Deleted)
            return result;

        await _purchaseLimitPersistence.SaveLimitsAsync(product,
            NormalizePurchaseLimit(purchaseLimits.QuantityPurchaseLimit),
            NormalizePurchaseLimit(purchaseLimits.DailyPurchaseLimit),
            NormalizePurchaseLimit(purchaseLimits.WeeklyPurchaseLimit),
            NormalizePurchaseLimit(purchaseLimits.MonthlyPurchaseLimit),
            NormalizePurchaseLimit(purchaseLimits.YearlyPurchaseLimit));

        return result;
    }

    private static int NormalizePurchaseLimit(int limit)
    {
        return limit > 0 ? limit : 0;
    }

    private static bool TryValidatePurchaseLimits(PurchaseLimitAdminModel purchaseLimits)
    {
        var validationResults = new List<ValidationResult>();
        return Validator.TryValidateObject(purchaseLimits,
            new ValidationContext(purchaseLimits),
            validationResults,
            validateAllProperties: true);
    }
}
