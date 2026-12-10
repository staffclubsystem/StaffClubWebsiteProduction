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
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.Reservation.Factories;
using Nop.Plugin.Apollo.Reservation.Models;
using Nop.Plugin.Apollo.Reservation.Services;

namespace Nop.Plugin.Apollo.Reservation.Controllers;

public class GeneralEventProductSettingsController : BasePluginController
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
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly IPermissionService _permissionService;
    protected readonly INotificationService _notificationService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IStaticCacheManager _cacheManager;
    protected readonly IRepository<Product> _productRepository;
    protected readonly IProductService _productService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IReservationAvailabilityService _reservationAvailabilityService;
    protected readonly IAccommodationModelFactory _accommodationModelFactory;    

    #endregion

    #region Ctor

    public GeneralEventProductSettingsController(IWorkContext workContext, 
        ICustomerService customerService,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        ISettingService settingService,
        IStoreService storeService,
        IStoreContext storeContext,
        IProductTypeExtensionsService productTypeExtensionsService,
        IPermissionService permissionService,
        INotificationService notificationService,
        IDateTimeHelper dateTimeHelper,
        IStaticCacheManager cacheManager,
        IRepository<Product> productRepository,
        IProductService productService,
        IApolloCoreService apolloCoreService,
        IReservationAvailabilityService reservationAvailabilityService,
        IAccommodationModelFactory accommodationModelFactory)
    {
        _workContext = workContext;
        _customerService = customerService;
        _languageService = languageService;
        _localizationService = localizationService;
        _localizedEntityService = localizedEntityService;
        _settingService = settingService;
        _storeService = storeService;
        _storeContext = storeContext;
        _productTypeExtensionsService = productTypeExtensionsService;
        _permissionService = permissionService;
        _notificationService = notificationService;
        _dateTimeHelper = dateTimeHelper;
        _cacheManager = cacheManager;
        _productRepository = productRepository;
        _productService = productService;
        _apolloCoreService = apolloCoreService;
        _reservationAvailabilityService = reservationAvailabilityService;
        _accommodationModelFactory = accommodationModelFactory;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    #region General Event Product Default

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> GeneralEventProductDefaultSettings()
    {
        var model = new Models.ManagementModel();

        model = await _accommodationModelFactory.PrepareManagementModel(model);

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Manage/Manage.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> GeneralEventProductDefaultSettings(GeneralEventProductDefaultSettingsModel model)
    {
        if (!ModelState.IsValid)
            return View();

        var vendor = await _workContext.GetCurrentVendorAsync();

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();

        var generalEventProductDefaultSettings = _apolloCoreService.GetProductDefaultSettings(CoreSystemHelper.SystemMode.GeneralEvent);

        var generalEventAvailabilityStartDate = DateTime.Parse(model.GeneralEventAvailabilityStartDate);
        var generalEventAvailabilityEndDate = DateTime.Parse(model.GeneralEventAvailabilityEndDate);

        if (generalEventAvailabilityEndDate <= generalEventAvailabilityStartDate)
        {
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Fields.DateError"));
            return await GeneralEventProductDefaultSettings();
        }
        else if (model.GeneralEventDuration <= 0)
        {
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Fields.DurationError"));
            return await GeneralEventProductDefaultSettings();
        }
        else if (model.GeneralEventQuantity <= 0)
        {
            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Fields.QuantityError"));
            return await GeneralEventProductDefaultSettings();
        }

        generalEventProductDefaultSettings.AvailabilityStartDate = generalEventAvailabilityStartDate;
        generalEventProductDefaultSettings.AvailabilityEndDate = generalEventAvailabilityEndDate;
        generalEventProductDefaultSettings.AvailabilityDuration = model.GeneralEventDuration;
        generalEventProductDefaultSettings.Quantity = model.GeneralEventQuantity;

        await _apolloCoreService.SetProductDefaultSettings(CoreSystemHelper.SystemMode.GeneralEvent, generalEventProductDefaultSettings);

        //now clear settings cache
        await _settingService.ClearCacheAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await GeneralEventProductDefaultSettings();
    }

    #endregion

    #region General Event Product Settings

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> GeneralEventProductSettingsList(GeneralEventProductSettingsSearchModel searchModel)
    {
        //prepare model
        var model = await PrepareGeneralEventProductSettingsListModel(searchModel);

        return Json(model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<GeneralEventProductSettingsListModel> PrepareGeneralEventProductSettingsListModel(GeneralEventProductSettingsSearchModel searchModel)
    {
        var allProductTypeExtensions = await _productTypeExtensionsService.GetAllProductTypeExtensions(0,
            CoreSystemHelper.SystemMode.GeneralEvent, CoreSystemHelper.RecordType.Setting,
            pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);

        var model = await new GeneralEventProductSettingsListModel().PrepareToGridAsync(searchModel, allProductTypeExtensions, () =>
        {
            //fill in model values from the entity

            return allProductTypeExtensions.SelectAwait(async productTypeExtension =>
            {
                //prepare common settings
                return new GeneralEventProductTypeExtensionModel()
                {
                    Id = productTypeExtension.Id,
                    ProductId = productTypeExtension.ProductId,
                    ProductTypeId = productTypeExtension.ProductTypeId,
                    RecordTypeId = CoreSystemHelper.RecordType.Setting,
                    ProductName = productTypeExtension.ProductId != 0 ? (await _productService.GetProductByIdAsync(productTypeExtension.ProductId)).Name : "",
                    AvailabilityStartDate = productTypeExtension.AvailabilityStartDate.ToShortTimeString(),
                    AvailabilityEndDate = productTypeExtension.AvailabilityEndDate.ToShortTimeString(),
                    AvailabilityDuration = productTypeExtension.AvailabilityDuration,
                    Quantity = productTypeExtension.Quantity
                };
            });
        });

        return model;
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> GeneralEventProductSettingsCreateOrUpdate(int id)
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        var model = new GeneralEventProductSettingsModel();
        var productTypeExtension = await _productTypeExtensionsService.GetProductTypeExtensionById(id);

        if (productTypeExtension != null)
        {
            model.ProductTypeExtension.ProductId = productTypeExtension.ProductId;
            model.ProductTypeExtension.ProductTypeId = productTypeExtension.ProductTypeId;
            model.ProductTypeExtension.RecordTypeId = CoreSystemHelper.RecordType.Setting;
            model.ProductTypeExtension.AvailabilityStartDate = productTypeExtension.AvailabilityStartDate.ToShortTimeString();
            model.ProductTypeExtension.AvailabilityEndDate = productTypeExtension.AvailabilityEndDate.ToShortTimeString();
            model.ProductTypeExtension.AvailabilityDuration = productTypeExtension.AvailabilityDuration;
            model.ProductTypeExtension.Quantity = productTypeExtension.Quantity;
        }
        else
        {
            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var productDefaultSettings = _apolloCoreService.GetProductDefaultSettings(CoreSystemHelper.SystemMode.GeneralEvent);

            model.ProductTypeExtension.ProductId = 0;
            model.ProductTypeExtension.ProductTypeId = CoreSystemHelper.SystemMode.GeneralEvent;
            model.ProductTypeExtension.AvailabilityStartDate = productDefaultSettings.AvailabilityStartDate.ToShortTimeString();
            model.ProductTypeExtension.AvailabilityEndDate = productDefaultSettings.AvailabilityEndDate.ToShortTimeString();
            model.ProductTypeExtension.AvailabilityDuration = productDefaultSettings.AvailabilityDuration;
            model.ProductTypeExtension.Quantity = productDefaultSettings.Quantity;
        }

        model.AvailableProducts.Add(new SelectListItem
        {
            Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.GeneralEventProductSettings.SelectProduct"),
            Value = "0"
        });

        foreach (var product in _apolloCoreService.GetAllAssociatedProducts(CoreSystemHelper.SystemMode.GeneralEvent, CoreSystemHelper.RecordType.Configuration, vendorId))
        {
            //is this one an associated products?
            var parentGroupedProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentGroupedProduct != null)
            {
                string name = parentGroupedProduct.Name + " - " + product.Name;
                model.AvailableProducts.Add(new SelectListItem { Text = name, Value = product.Id.ToString() });
            }
        }

        foreach (var product in _apolloCoreService.GetAllAssociatedProducts(CoreSystemHelper.SystemMode.OptionBooking, CoreSystemHelper.RecordType.Configuration, vendorId))
        {
            //is this one an associated products?
            var parentGroupedProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentGroupedProduct != null)
            {
                string name = parentGroupedProduct.Name + " - " + product.Name;
                model.AvailableProducts.Add(new SelectListItem { Text = name, Value = product.Id.ToString() });
            }
        }

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Manage/CreateOrUpdateProductGeneralEventSettings.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> GeneralEventProductSettingsCreateOrUpdate(string btnId, GeneralEventProductSettingsModel model)
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        DateTime startDate = DateTime.Parse(model.ProductTypeExtension.AvailabilityStartDate);
        DateTime endDate = DateTime.Parse(model.ProductTypeExtension.AvailabilityEndDate);

        if (model.ProductTypeExtension.ProductId == 0 || endDate < startDate)
        {
            if (endDate < startDate)
            {
                var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
                var productDefaultSettings = _apolloCoreService.GetProductDefaultSettings(CoreSystemHelper.SystemMode.GeneralEvent);
                model.ProductTypeExtension.AvailabilityStartDate = productDefaultSettings.AvailabilityStartDate.ToShortTimeString();
                model.ProductTypeExtension.AvailabilityEndDate = productDefaultSettings.AvailabilityEndDate.ToShortTimeString();
            }

            model.AvailableProducts.Add(new SelectListItem
            {
                Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.GeneralEventProductSettings.SelectProduct"),
                Value = "0"
            });

            foreach (var product in _apolloCoreService.GetAllAssociatedProducts(CoreSystemHelper.SystemMode.GeneralEvent, CoreSystemHelper.RecordType.Configuration, vendorId))
                model.AvailableProducts.Add(new SelectListItem { Text = product.Name, Value = product.Id.ToString() });

            return View("~/Plugins/SSI.Apollo.Reservation/Views/Manage/CreateOrUpdateProductGeneralEventSettings.cshtml", model);
        }

        var productTypeExtension = await _productTypeExtensionsService.GetProductTypeExtensionById(model.Id);
        if (productTypeExtension != null)
        {
            productTypeExtension.ProductId = model.ProductTypeExtension.ProductId;
            productTypeExtension.ProductTypeId = CoreSystemHelper.SystemMode.GeneralEvent;
            productTypeExtension.RecordTypeId = CoreSystemHelper.RecordType.Setting;
            productTypeExtension.AvailabilityStartDate = DateTime.Parse(model.ProductTypeExtension.AvailabilityStartDate);
            productTypeExtension.AvailabilityEndDate = DateTime.Parse(model.ProductTypeExtension.AvailabilityEndDate);
            productTypeExtension.AvailabilityDuration = model.ProductTypeExtension.AvailabilityDuration;
            productTypeExtension.Quantity = model.ProductTypeExtension.Quantity;
            await _productTypeExtensionsService.UpdateProductTypeExtension(productTypeExtension);
        }
        else
        {
            productTypeExtension = new ProductTypeExtension();
            productTypeExtension.ProductId = model.ProductTypeExtension.ProductId;
            productTypeExtension.ProductTypeId = CoreSystemHelper.SystemMode.GeneralEvent;
            productTypeExtension.RecordTypeId = CoreSystemHelper.RecordType.Setting;
            productTypeExtension.AvailabilityStartDate = DateTime.Parse(model.ProductTypeExtension.AvailabilityStartDate);
            productTypeExtension.AvailabilityEndDate = DateTime.Parse(model.ProductTypeExtension.AvailabilityEndDate);
            productTypeExtension.AvailabilityDuration = model.ProductTypeExtension.AvailabilityDuration;
            productTypeExtension.Quantity = model.ProductTypeExtension.Quantity;

            await _productTypeExtensionsService.InsertProductTypeExtension(productTypeExtension);
        }

        ViewBag.RefreshPage = true;
        ViewBag.btnId = btnId;

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Manage/CreateOrUpdateProductGeneralEventSettings.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> GeneralEventProductSettingsDelete(int id)
    {
        var productTypeExtension = await _productTypeExtensionsService.GetProductTypeExtensionById(id);
        if (productTypeExtension != null)
            await _productTypeExtensionsService.DeleteProductTypeExtension(productTypeExtension);

        return new NullJsonResult();
    }

    #endregion

    #endregion

}