using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Models;

using Nop.Plugin.Apollo.Core.Factories;

namespace Nop.Plugin.Apollo.Core.Controllers;

public class ProductTypeExtensionSettingsController : BasePluginController
{

    #region Fields

    protected readonly IWorkContext _workContext;
    protected readonly ICustomerService _customerService;
    protected readonly ILanguageService _languageService;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILocalizedEntityService _localizedEntityService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreService _storeService;
    protected readonly IStoreContext _storeContext;

    protected readonly IPermissionService _permissionService;
    protected readonly INotificationService _notificationService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IStaticCacheManager _cacheManager;
    protected readonly IRepository<Product> _productRepository;
    protected readonly IProductService _productService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly IProductTypeExtensionsFactory _productTypeExtensionsFactory;

    #endregion

    #region Ctor

    public ProductTypeExtensionSettingsController(IWorkContext workContext,
        ICustomerService customerService,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        ISettingService settingService,
        IStoreService storeService,
        IStoreContext storeContext,

        IPermissionService permissionService,
        INotificationService notificationService,
        IDateTimeHelper dateTimeHelper,
        IStaticCacheManager cacheManager,
        IRepository<Product> productRepository,
        IProductService productService,
        IApolloCoreService apolloCoreService,
        IProductTypeExtensionsService productTypeExtensionsService,
        IProductTypeExtensionsFactory productTypeExtensionsFactory) 
    {
        _workContext = workContext;
        _customerService = customerService;
        _languageService = languageService;
        _localizationService = localizationService;
        _localizedEntityService = localizedEntityService;
        _settingService = settingService;
        _storeService = storeService;
        _storeContext = storeContext;
        _permissionService = permissionService;
        _notificationService = notificationService;
        _dateTimeHelper = dateTimeHelper;
        _cacheManager = cacheManager;
        _productRepository = productRepository;
        _productService = productService;
        _apolloCoreService = apolloCoreService;
        _productTypeExtensionsService = productTypeExtensionsService;
        _productTypeExtensionsFactory = productTypeExtensionsFactory;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    #region Product Type Extension

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> ProductTypeExtensionSettingsList(ProductTypeExtensionSettingsSearchModel searchModel)
    {
        //prepare model
        var model = await _productTypeExtensionsFactory.PrepareProductTypeExtensionSettingsListModel(searchModel);

        return Json(model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> ProductTypeExtensionSettingsCreateOrUpdate(int id)
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        var model = new ProductTypeExtensionSettingsModel();
        var productTypeExtension = await _productTypeExtensionsService.GetProductTypeExtensionById(id);

        if (productTypeExtension != null)
        {
            model.ProductTypeExtension.ProductId = productTypeExtension.ProductId;
            model.ProductTypeExtension.ProductTypeId = productTypeExtension.ProductTypeId;
            model.ProductTypeExtension.RecordTypeId = CoreSystemHelper.RecordType.Configuration;
            model.ProductTypeExtension.AvailabilityStartDate = productTypeExtension.AvailabilityStartDate.ToShortTimeString();
            model.ProductTypeExtension.AvailabilityEndDate = productTypeExtension.AvailabilityEndDate.ToShortTimeString();
            model.ProductTypeExtension.AvailabilityDuration = 0;
            model.ProductTypeExtension.Quantity = 0;
        }
        else
        {
            model.ProductTypeExtension.ProductId = 0;
            model.ProductTypeExtension.ProductTypeId = 0;
            model.ProductTypeExtension.RecordTypeId = CoreSystemHelper.RecordType.Configuration;
            model.ProductTypeExtension.AvailabilityStartDate = DateTime.Now.ToShortTimeString();
            model.ProductTypeExtension.AvailabilityEndDate = DateTime.Now.ToShortTimeString();
            model.ProductTypeExtension.AvailabilityDuration = 0;
            model.ProductTypeExtension.Quantity = 0;
        }

        model.AvailableRecordTypes.Add(new SelectListItem
        {
            Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.ProductTypeExtensionSettings.SelectRecordType"),
            Value = "0"
        });

        foreach (var recordType in Enum.GetValues(typeof(CoreSystemHelper.RecordType)).OfType<CoreSystemHelper.RecordType>())
            model.AvailableRecordTypes.Add(new SelectListItem { Text = recordType.ToString(), Value = ((int)recordType).ToString() });

        model.AvailableProducts.Add(new SelectListItem
        {
            Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.ProductTypeExtensionSettings.SelectProduct"),
            Value = "0"
        });

        var products = _apolloCoreService.GetAllApolloProducts(CoreSystemHelper.SystemMode.System, vendorId);
        foreach (var p in products)
            model.AvailableProducts.Add(new SelectListItem { Text = p.Name, Value = p.Id.ToString() });

        model.AvailableProductTypes.Add(new SelectListItem
        {
            Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.ProductTypeExtensionSettings.SelectProductType"),
            Value = "0"
        });

        foreach (var productType in Enum.GetValues(typeof(CoreSystemHelper.SystemMode)).OfType<CoreSystemHelper.SystemMode>())
            model.AvailableProductTypes.Add(new SelectListItem { Text = productType.ToString(), Value = ((int)productType).ToString() });

        return View("~/Plugins/SSI.Apollo.Core/Views/Manage/CreateOrUpdateProductTypeExtensionSettings.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> ProductTypeExtensionSettingsCreateOrUpdate(string btnId, ProductTypeExtensionSettingsModel model)
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        if (model.ProductTypeExtension.ProductId == 0)
        {
            model.AvailableRecordTypes.Add(new SelectListItem
            {
                Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.ProductTypeExtensionSettings.SelectRecordType"),
                Value = "0"
            });

            foreach (var recordType in Enum.GetValues(typeof(CoreSystemHelper.RecordType)).OfType<CoreSystemHelper.RecordType>())
                model.AvailableRecordTypes.Add(new SelectListItem { Text = recordType.ToString(), Value = ((int)recordType).ToString() });

            model.AvailableProducts.Add(new SelectListItem
            {
                Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.ProductTypeExtensionSettings.SelectProduct"),
                Value = "0"
            });

            foreach (var product in _apolloCoreService.GetAllAssociatedProducts(CoreSystemHelper.SystemMode.System, CoreSystemHelper.RecordType.Configuration, vendorId))
                model.AvailableProducts.Add(new SelectListItem { Text = product.Name, Value = product.Id.ToString() });

            model.AvailableProductTypes.Add(new SelectListItem
            {
                Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.ProductTypeExtensionSettings.SelectProductType"),
                Value = "0"
            });

            new SelectList(Enum.GetValues(typeof(CoreSystemHelper.SystemMode)).Cast<CoreSystemHelper.SystemMode>().Select(v => new SelectListItem
            {
                Text = v.ToString(),
                Value = ((int)v).ToString()
            }).ToList(), "Value", "Text");

            return View("~/Plugins/SSI.Apollo.Core/Views/Manage/CreateOrUpdateProductTypeExtensionSettings.cshtml", model);
        }

        var productTypeExtension = await _productTypeExtensionsService.GetProductTypeExtensionById(model.Id);
        if (productTypeExtension != null)
        {
            productTypeExtension.ProductId = model.ProductTypeExtension.ProductId;
            productTypeExtension.ProductTypeId = model.ProductTypeExtension.ProductTypeId;
            productTypeExtension.RecordTypeId = model.ProductTypeExtension.RecordTypeId;
            productTypeExtension.AvailabilityStartDate = DateTime.Now;
            productTypeExtension.AvailabilityEndDate = DateTime.Now;
            productTypeExtension.AvailabilityDuration = 0;
            productTypeExtension.Quantity = 0;
            await _productTypeExtensionsService.UpdateProductTypeExtension(productTypeExtension);
        }
        else
        {
            productTypeExtension = new ProductTypeExtension();
            productTypeExtension.ProductId = model.ProductTypeExtension.ProductId;
            productTypeExtension.ProductTypeId = model.ProductTypeExtension.ProductTypeId;
            productTypeExtension.RecordTypeId = model.ProductTypeExtension.RecordTypeId;
            productTypeExtension.AvailabilityStartDate = DateTime.Now;
            productTypeExtension.AvailabilityEndDate = DateTime.Now;
            productTypeExtension.AvailabilityDuration = 0;
            productTypeExtension.Quantity = 0;
            await _productTypeExtensionsService.InsertProductTypeExtension(productTypeExtension);
        }

        ViewBag.RefreshPage = true;
        ViewBag.btnId = btnId;

        return View("~/Plugins/SSI.Apollo.Core/Views/Manage/CreateOrUpdateProductTypeExtensionSettings.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> ProductTypeExtensionSettingsDelete(int id)
    {
        var productTypeExtension = await _productTypeExtensionsService.GetProductTypeExtensionById(id);
        if (productTypeExtension != null)
            await _productTypeExtensionsService.DeleteProductTypeExtension(productTypeExtension);

        return new NullJsonResult();
    }

    #endregion

    #endregion

}