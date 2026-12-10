using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Data;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Seo;
using Nop.Services.Configuration;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;
using Nop.Web.Areas.Admin.Factories;
using Nop.Services.Directory;
using Nop.Services.Orders;
using Nop.Services.Payments;
using IProductModelFactory = Nop.Web.Factories.IProductModelFactory;
using Nop.Services.Common;
using Nop.Services.ExportImport;
using Nop.Services.Logging;
using Nop.Services.Seo;

using Nop.Plugin.Misc.ImportExportManager.Factories;
using Nop.Plugin.Misc.ImportExportManager.ImportExport;
using Nop.Plugin.Misc.ImportExportManager.Settings;
using Nop.Plugin.Misc.ImportExportManager.Models;
using Nop.Plugin.Misc.ImportExportManager.Services;

namespace Nop.Plugin.Misc.ImportExportManager.Controllers;

public class ImportExportManagerController : BasePluginController
{

    #region Fields

    protected readonly IWorkContext _workContext;
    protected readonly IStoreService _storeService;
    protected readonly ICustomerService _customerService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IPermissionService _permissionService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;
    protected readonly IProductService _productService;
    protected readonly IProductModelFactory _productModelFactory;
    protected readonly HttpContext _context;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly ICurrencyService _currencyService;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly INopDataProvider _dataProvider;
    protected readonly IOrderService _orderService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IPaymentService _paymentService;
    protected readonly IPaymentModelFactory _paymentModelFactory;
    protected readonly ILogger _logger;
    protected readonly ICustomerActivityService _customerActivityService;
    protected readonly IOrderProcessingService _orderProcessingService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly OrderSettings _orderSettings;
    protected readonly IOrderModelFactory _orderModelFactory;
    protected readonly ShoppingCartSettings _shoppingCartSettings;
    protected readonly IUrlRecordService _urlRecordService;
    protected readonly IProductTemplateService _productTemplateService;
    protected readonly INotificationService _notificationService;
    protected readonly IPluginService _pluginService;
    protected readonly IPaymentPluginManager _paymentPluginManager;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly ICategoryService _categoryService;
    protected readonly IStaticCacheManager _cacheManager;
    protected readonly IRecentlyViewedProductsService _recentlyViewedProductsService;
    protected readonly IRepository<UrlRecord> _urlRecordRepository;
    protected readonly IImportExportManagerModelFactory _importExportManagerModelFactory;
    protected readonly IImportExportManagerService _importExportManagerService;
    protected readonly IImportExportManagerInstallService _importExportManagerInstallService;
    protected readonly IAddressService _addressService;
    protected readonly IRepository<Order> _orderRepository;
    protected readonly IImportManager _importManager;
    protected readonly IExportManager _exportManager;
    protected readonly CustomerImportManager _customerImportManager;
    protected readonly OrderImportManager _orderImportManager;

    #endregion

    #region Ctor

    public ImportExportManagerController(IWorkContext workContext,
        IStoreService storeService,
        ICustomerService customerService,
        ILocalizationService localizationService,
        IPermissionService permissionService,
        ISettingService settingService,
        IStoreContext storeContext,
        IProductService productService,
        IProductModelFactory productModelFactory,
        IHttpContextAccessor httpContextAccessor,
        IPriceFormatter priceFormatter,
        ICurrencyService currencyService,
        IProductAttributeService productAttributeService,
        INopDataProvider dataProvider,
        IDateTimeHelper dateTimeHelper,
        ILogger logger,
        ICustomerActivityService customerActivityService,
        IOrderProcessingService orderProcessingService,
        IOrderService orderService,
        IGenericAttributeService genericAttributeService,
        IPaymentService paymentService,
        IPaymentModelFactory paymentModelFactory,
        OrderSettings orderSettings,
        IOrderModelFactory orderModelFactory,
        ShoppingCartSettings shoppingCartSettings,
        IUrlRecordService urlRecordService,
        IProductTemplateService productTemplateService,
        INotificationService notificationService,
        IPluginService pluginService,
        IPaymentPluginManager paymentPluginManager,
        IShoppingCartService shoppingCartService,
        ICategoryService categoryService,
        IStaticCacheManager cacheManager,
        IRecentlyViewedProductsService recentlyViewedProductsService,
        IRepository<UrlRecord> urlRecordRepository,
        IImportExportManagerModelFactory importExportManagerModelFactory,
        IImportExportManagerService importExportManagerService,
        IImportExportManagerInstallService importExportManagerInstallService,
        IAddressService addressService,
        IRepository<Order> orderRepository,
        IImportManager importManager,
        IExportManager exportManager,
        CustomerImportManager customerImportManager,
        OrderImportManager orderImportManager)
    {
        _workContext = workContext;
        _storeService = storeService;
        _customerService = customerService;
        _localizationService = localizationService;
        _permissionService = permissionService;
        _settingService = settingService;
        _storeContext = storeContext;
        _productService = productService;
        _productModelFactory = productModelFactory;
        _httpContextAccessor = httpContextAccessor;
        _context = this._httpContextAccessor.HttpContext;
        _priceFormatter = priceFormatter;
        _currencyService = currencyService;
        _productAttributeService = productAttributeService;
        _dataProvider = dataProvider;
        _orderService = orderService;
        _paymentService = paymentService;
        _paymentModelFactory = paymentModelFactory;
        _dateTimeHelper = dateTimeHelper;
        _logger = logger;
        _customerActivityService = customerActivityService;
        _orderProcessingService = orderProcessingService;
        _genericAttributeService = genericAttributeService;
        _orderSettings = orderSettings;
        _orderModelFactory = orderModelFactory;
        _shoppingCartSettings = shoppingCartSettings;
        _urlRecordService = urlRecordService;
        _productTemplateService = productTemplateService;
        _notificationService = notificationService;
        _pluginService = pluginService;
        _paymentPluginManager = paymentPluginManager;
        _shoppingCartService = shoppingCartService;
        _categoryService = categoryService;
        _cacheManager = cacheManager;
        _recentlyViewedProductsService = recentlyViewedProductsService;
        _urlRecordRepository = urlRecordRepository;
        _importExportManagerModelFactory = importExportManagerModelFactory;
        _importExportManagerService = importExportManagerService;
        _importExportManagerInstallService = importExportManagerInstallService;
        _addressService = addressService;
        _orderRepository = orderRepository;
        _importManager = importManager;
        _exportManager = exportManager;
        _customerImportManager = customerImportManager;
        _orderImportManager = orderImportManager;
    }

    #endregion

    #region Methods

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Configure()
    {
        ConfigurationModel model = new ConfigurationModel();

        //load settings for a chosen store scope
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var configSettings = await _settingService.LoadSettingAsync<ImportExportManagerSettings>(storeScope);

        bool access = await _importExportManagerService.AuthorizeAsync(SystemHelper.AccessMode.Configure, configSettings.PublicKey, configSettings.PrivateKey);

        model.Enabled = configSettings.Enabled;
        model.TestMode = configSettings.TestMode;
        model.ShippingProductsList = configSettings.ShippingProductsList;
        model.PublicKey = configSettings.PublicKey;
        model.PrivateKey = configSettings.PrivateKey;

        if (model.Enabled)
        {
            if (!access)
                model.Enabled = false;
        }

        model.ActiveStoreScopeConfiguration = storeScope;
        if (storeScope > 0)
        {
            model.Enabled_OverrideForStore = await _settingService.SettingExistsAsync(configSettings, x => x.Enabled, storeScope);
            model.TestMode_OverrideForStore = await _settingService.SettingExistsAsync(configSettings, x => x.TestMode, storeScope);
            model.ShippingProductsList_OverrideForStore = await _settingService.SettingExistsAsync(configSettings, x => x.ShippingProductsList, storeScope);
        }

        if (!access)
            _notificationService.ErrorNotification("Demo Version has Expired - Please enter the Licence Key");

        return View("~/Plugins/SSI.Misc.ImportExportManager/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {

        if (!ModelState.IsValid)
            return await Configure();

        //load settings for a chosen store scope
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var configSettings = await _settingService.LoadSettingAsync<ImportExportManagerSettings>(storeScope);

        bool install = configSettings.Enabled;
        bool enabled = model.Enabled;
        if (!enabled)
        {
            bool access = await _importExportManagerService.AuthorizeAsync(SystemHelper.AccessMode.Configure, model.PublicKey, model.PrivateKey);
            if (!access)
                model.Enabled = enabled = false;
        }

        configSettings.Enabled = model.Enabled;
        configSettings.TestMode = model.TestMode;
        configSettings.ImportExportURLPattern = model.ImportExportURLPattern;
        configSettings.PublicKey = model.PublicKey;
        configSettings.ShippingProductsList = model.ShippingProductsList;

        await _settingService.SaveSettingAsync(configSettings, x => x.PublicKey, 0, false);
        await _settingService.SaveSettingAsync(configSettings, x => x.ImportExportURLPattern, 0, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(configSettings, x => x.Enabled, model.Enabled_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(configSettings, x => x.TestMode, model.TestMode_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(configSettings, x => x.ShippingProductsList, model.ShippingProductsList_OverrideForStore, storeScope, true);

        if (storeScope == 0)
        {
            if (install && !configSettings.Enabled)
                await _importExportManagerInstallService.InstallPermissionsAsync(false);
            else if (!install && configSettings.Enabled)
                await _importExportManagerInstallService.InstallPermissionsAsync(true);
        }

        //now clear settings cache
        await _cacheManager.ClearAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await Configure();
    }

    #endregion

    #region Manage

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public IActionResult Manage()
    {
        ManagementModel model = new ManagementModel();

        return View("~/Plugins/SSI.Misc.ImportExportManager/Views/Manage.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Manage(ConfigurationModel model)
    {

        if (await _importExportManagerService.AuthorizeAsync(SystemHelper.AccessMode.Manage))
        {
            if (!ModelState.IsValid)
                return Manage();

            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var importExportManagerSettings = await _settingService.LoadSettingAsync<ImportExportManagerSettings>(storeScope);
        }

        return Manage();
    }

    #endregion

    #region Import

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> ImportEntitiesFromExcel(IFormFile importexcelfile)
    {

        if (importexcelfile == null)
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.UploadFile"));
            return Manage();
        }
        else if (importexcelfile != null && importexcelfile.FileName.ToLower().Contains("order"))
        {

            //load orders count
            var allOrdersBefore = await _orderService.SearchOrdersAsync();

            try
            {
                if (importexcelfile != null && importexcelfile.Length > 0)
                {
                    await _orderImportManager.ImportOrdersFromXlsxAsync(importexcelfile.OpenReadStream());
                }
                else
                {
                    _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.UploadFile"));
                    return Manage();
                }

                //load orders count
                var allOrdersAfter = await _orderService.SearchOrdersAsync();

                int totalImported = allOrdersAfter.Count() - allOrdersBefore.Count();

                string lrs = await _localizationService.GetResourceAsync("Plugins.Misc.ImportExportManager.Orders.Imported");
                string message = string.Format(lrs, totalImported);
                _notificationService.SuccessNotification(message);

                return Manage();
            }
            catch (Exception exc)
            {
                //ErrorNotification(exc);
                await _notificationService.ErrorNotificationAsync(exc);
                return Manage();
            }
        }
        else if (importexcelfile != null && importexcelfile.FileName.ToLower().Contains("customer"))
        {
            //load customers count
            var allCustomersBefore = await _customerService.GetAllCustomersAsync();

            try
            {
                if (importexcelfile != null && importexcelfile.Length > 0)
                {
                    await _customerImportManager.ImportCustomersFromXlsxAsync(importexcelfile.OpenReadStream());
                }
                else
                {
                    _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.UploadFile"));
                    return Manage();
                }

                //load customers count
                var allCustomersAfter = await _customerService.GetAllCustomersAsync();

                int totalImported = allCustomersAfter.Count() - allCustomersBefore.Count();

                string lrs = await _localizationService.GetResourceAsync("Plugins.Misc.ImportExportManager.Customers.Imported");
                string message = string.Format(lrs, totalImported);
                _notificationService.SuccessNotification(message);

                return Manage();
            }
            catch (Exception exc)
            {
                //ErrorNotification(exc);
                await _notificationService.ErrorNotificationAsync(exc);
                return Manage();
            }
        }
        else if (importexcelfile != null && importexcelfile.FileName.ToLower().Contains("product"))
        {

            //load products count
            var allProductsBefore = await _productService.SearchProductsAsync();

            try
            {
                if (importexcelfile != null && importexcelfile.Length > 0)
                {
                    await _importManager.ImportProductsFromXlsxAsync(importexcelfile.OpenReadStream());
                }
                else
                {
                    _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.UploadFile"));
                    return Manage();
                }

                //load customers count
                var allProductsAfter = await _productService.SearchProductsAsync();

                int totalImported = allProductsAfter.Count() - allProductsBefore.Count();

                string lrs = await _localizationService.GetResourceAsync("Plugins.Misc.ImportExportManager.Products.Imported");
                string message = string.Format(lrs, totalImported);
                _notificationService.SuccessNotification(message);

                return Manage();
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc);
                return Manage();
            }
        }
        else if (importexcelfile != null && importexcelfile.FileName.ToLower().Contains("categor"))
        {

            //load categories count
            var allCategoriesBefore = (await _categoryService.GetAllCategoriesAsync());

            try
            {
                if (importexcelfile != null && importexcelfile.Length > 0)
                {
                    await _importManager.ImportCategoriesFromXlsxAsync(importexcelfile.OpenReadStream());
                }
                else
                {
                    _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.UploadFile"));
                    return Manage();
                }

                //load customers count
                var allCategoriesAfter = (await _categoryService.GetAllCategoriesAsync());

                int totalImported = allCategoriesAfter.Count() - allCategoriesBefore.Count();

                string lrs = await _localizationService.GetResourceAsync("Plugins.Misc.ImportExportManager.Categories.Imported");
                string message = string.Format(lrs, totalImported);
                _notificationService.SuccessNotification(message);

                return Manage();
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc);
                return Manage();
            }
        }
        return Manage();
    }

    #endregion

    #region Export

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("Manage")]
    [FormValueRequired("ExportCustomersToExcel")]
    public virtual async Task<IActionResult> ExportCustomersToExcel(Microsoft.AspNetCore.Http.IFormCollection fc)
    {
        if (!await _importExportManagerService.AuthorizeAsync(SystemHelper.AccessMode.Manage))
            return AccessDeniedView();

        var customers = await _customerService.GetAllCustomersAsync();

        try
        {
            var bytes = await _exportManager.ExportCustomersToXlsxAsync(customers);
            return File(bytes, MimeTypes.TextXlsx, "Customers.xlsx");
        }
        catch (Exception exc)
        {
            //ErrorNotification(exc);
            await _notificationService.ErrorNotificationAsync(exc);
            return Manage();
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("Manage")]
    [FormValueRequired("ExportOrdersToExcel")]
    public virtual async Task<IActionResult> ExportOrdersToExcel(Microsoft.AspNetCore.Http.IFormCollection fc)
    {

        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        int storeId = (await _storeContext.GetCurrentStoreAsync()).Id;

        //a vendor should have access only to his products
        int vendorId = 0;
        if (await _workContext.GetCurrentVendorAsync() != null)
            vendorId = (await _workContext.GetCurrentVendorAsync()).Id;

        //load orders
        var orders = await _orderService.SearchOrdersAsync(storeId: storeId,
            vendorId: vendorId);

        //ensure that we at least one order selected
        if (!orders.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Orders.NoOrders"));
            return RedirectToAction("Manage");
        }

        try
        {
            var bytes = await _exportManager.ExportOrdersToXlsxAsync(orders);
            return File(bytes, MimeTypes.TextXlsx, "Orders.xlsx");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("Manage");
        };
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("Manage")]
    [FormValueRequired("ExportProductsToExcel")]
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task<IActionResult> ExportProductsToExcel(Microsoft.AspNetCore.Http.IFormCollection fc)
    {
        int storeId = (await _storeContext.GetCurrentStoreAsync()).Id;

        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        var products = await _productService.SearchProductsAsync(0,
            storeId: storeId,
            vendorId: vendorId,
            showHidden: false,
            overridePublished: true);

        try
        {
            var bytes = await _exportManager.ExportProductsToXlsxAsync(products);

            return File(bytes, MimeTypes.TextXlsx, "Products.xlsx");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);

            return RedirectToAction("Manage");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("Manage")]
    [FormValueRequired("ExportCategoriesToExcel")]
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task<IActionResult> ExportCategoriesToExcel(Microsoft.AspNetCore.Http.IFormCollection fc)
    {
        int storeId = (await _storeContext.GetCurrentStoreAsync()).Id;

        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        var categories = await _categoryService.GetAllCategoriesAsync(showHidden: true);

        try
        {
            var bytes = await _exportManager.ExportCategoriesToXlsxAsync(categories);

            return File(bytes, MimeTypes.TextXlsx, "Categories.xlsx");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);

            return RedirectToAction("Manage");
        }
    }

    #endregion

}