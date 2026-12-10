using System.Text;
using System.Xml;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Seo;
using Nop.Services.Affiliates;
using Nop.Services.Configuration;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.ExportImport;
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
using Nop.Services.Logging;
using Nop.Services.Seo;

using Nop.Plugin.Apollo.POS.Services;
using Nop.Plugin.Apollo.POS.Settings;
using Nop.Plugin.Apollo.POS.Factories;
using Nop.Plugin.Apollo.POS.Models;
using Nop.Plugin.Apollo.POS.Menu;

namespace Nop.Plugin.Apollo.POS.Controllers;

public class ApolloPOSController : BasePluginController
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
    protected readonly INopFileProvider _fileProvider;
    protected readonly IProductAttributeParser _productAttributeParser;
    protected readonly IRepository<LocaleStringResource> _lsrRepository;
    protected readonly IAffiliateService _affiliateService;
    protected readonly IApolloPOSService _apolloPOSService;
    protected readonly IApolloPOSInstallService _apolloPOSInstallService;
    protected readonly ApolloPOSSettings _apolloPOSSettings;
    protected readonly IPOSModelFactory _posModelFactory;

    #endregion

    #region Ctor

    public ApolloPOSController(IWorkContext workContext,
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
        IApolloPOSInstallService apolloPOSInstallService,
        IStaticCacheManager cacheManager,
        IRecentlyViewedProductsService recentlyViewedProductsService,
        IRepository<UrlRecord> urlRecordRepository,
        INopFileProvider fileProvider,
        IProductAttributeParser productAttributeParser,
        IRepository<LocaleStringResource> lsrRepository,
        IAffiliateService affiliateService,
        IApolloPOSService apolloPOSService,
        ApolloPOSSettings apolloPOSSettings,
        IPOSModelFactory posModelFactory)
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
        _apolloPOSInstallService = apolloPOSInstallService;
        _cacheManager = cacheManager;
        _recentlyViewedProductsService = recentlyViewedProductsService;
        _urlRecordRepository = urlRecordRepository;
        _fileProvider = fileProvider;
        _productAttributeParser = productAttributeParser;
        _lsrRepository = lsrRepository;
        _affiliateService = affiliateService;
        _apolloPOSService = apolloPOSService;
        _apolloPOSSettings = apolloPOSSettings;
        _posModelFactory = posModelFactory;
    }

    #endregion

    #region Utility

    protected async Task LogEditOrder(int orderId)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId);

        await _customerActivityService.InsertActivityAsync("EditOrder",
            string.Format(await _localizationService.GetResourceAsync("ActivityLog.EditOrder"), order.CustomOrderNumber), order);
    }

    #endregion

    #region Configure Methods

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Configure()
    {
        var model = new ConfigureModel();

        model = await _posModelFactory.PrepareConfigurationModel(model);

        return View("~/Plugins/SSI.Apollo.POS/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<IActionResult> Configure(ConfigureModel model)
    {

        var errors = ModelState.Values.Where(v => v.Errors.Count > 0);

        if (!ModelState.IsValid)
            return await Configure();

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloPOSSettings>(storeScope);

        bool install = apolloConfigSettings.Enabled;
        bool enabled = model.Enabled;
        if (!enabled)
        {
            bool access = await _apolloPOSService.AuthorizeAsync(SystemHelper.AccessMode.Configure, model.PublicKey, model.PrivateKey);
            if (!access)
                model.Enabled = enabled = false;
        }
        else
        {
            await _apolloPOSInstallService.InstallTasksAsync(true);
        }

        bool modelEnabled = apolloConfigSettings.Enabled;
        apolloConfigSettings.PublicKey = model.PublicKey;
        apolloConfigSettings.Enabled = model.Enabled;
        apolloConfigSettings.DeleteTablesOnUninstall = model.DeleteTablesOnUninstall; 
        apolloConfigSettings.DeleteConfigurationDataOnUninstall = model.DeleteConfigurationDataOnUninstall;
        apolloConfigSettings.TestMode = model.TestMode;
        apolloConfigSettings.AttachFileLocation = model.AttachFileLocation;
        apolloConfigSettings.ImportedAdminMenuItemsJson =
            POSMenuImportSerializer.Serialize(model.SelectedAdminMenuSystemNames);

        // Default Store Settings
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.PublicKey, 0, false);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.DeleteTablesOnUninstall);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.DeleteConfigurationDataOnUninstall);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.TestMode);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.ImportedAdminMenuItemsJson);

        // Multi Store Settings
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.Enabled, model.Enabled_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.AttachFileLocation, model.AttachFileLocation_OverrideForStore, storeScope, false);

        // Only install sample data for Default Store

        if (storeScope == 0)
        {
            if (modelEnabled && !apolloConfigSettings.Enabled)
            {
                await _apolloPOSInstallService.InstallCommonAsync(false);
            }                  
            else if (!modelEnabled && apolloConfigSettings.Enabled)
            {
                await _apolloPOSInstallService.InstallLocalisationAsync(false);
                await _apolloPOSInstallService.InstallLocalisationAsync(true);
                await _apolloPOSInstallService.InstallCommonAsync(true);
            }                  

            if (apolloConfigSettings.Enabled)
            {

            }
        }

        //now clear settings cache
        await _cacheManager.ClearAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
        return await Configure();
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("Configure")]
    [FormValueRequired("Generate")]

    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<IActionResult> Generate(ConfigureModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_LANGUAGES))
            return AccessDeniedView();

        try
        {
            var xml = await ExportResourcesToXmlAsync(await _workContext.GetWorkingLanguageAsync());
            return File(Encoding.UTF8.GetBytes(xml), "application/xml", "Apollo_language_pack.xml");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("Configure");
        }
    }

    /// <summary>
    /// Export language resources to XML
    /// </summary>
    /// <param name="language">Language</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the result in XML format
    /// </returns>
    public virtual async Task<string> ExportResourcesToXmlAsync(Language language)
    {
        ArgumentNullException.ThrowIfNull(language);

        var settings = new XmlWriterSettings
        {
            Async = true,
            Encoding = Encoding.UTF8,
            ConformanceLevel = ConformanceLevel.Auto
        };

        await using var stream = new MemoryStream();
        await using var xmlWriter = XmlWriter.Create(stream, settings);

        await xmlWriter.WriteStartDocumentAsync();
        await xmlWriter.WriteStartElementAsync("Language");
        await xmlWriter.WriteAttributeStringAsync("Name", language.Name);
        await xmlWriter.WriteAttributeStringAsync("SupportedVersion", NopVersion.CURRENT_VERSION);

        var resources = await GetAllResourcesAsync(language.Id);
        foreach (var resource in resources)
        {
            await xmlWriter.WriteStartElementAsync("LocaleResource");
            await xmlWriter.WriteAttributeStringAsync("Name", resource.ResourceName);
            await xmlWriter.WriteElementStringAsync("Value", null, resource.ResourceValue);
            await xmlWriter.WriteEndElementAsync();
        }

        await xmlWriter.WriteEndElementAsync();
        await xmlWriter.WriteEndDocumentAsync();
        await xmlWriter.FlushAsync();

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    protected virtual async Task<IList<LocaleStringResource>> GetAllResourcesAsync(int languageId)
    {
        var locales = await _lsrRepository.GetAllAsync(query =>
        {
            return from l in query
                   orderby l.ResourceName
                   where l.LanguageId == languageId &&
                         l.ResourceName.Contains("Plugin.Apollo.POS")
                   select l;
        });

        return locales;
    }

    #endregion

    #region Admin Functions


    #endregion

    #region Mark Order as Paid


    #endregion

}