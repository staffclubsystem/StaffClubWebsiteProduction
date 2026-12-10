using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Seo;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Services.Affiliates;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;
using IProductModelFactory = Nop.Web.Factories.IProductModelFactory;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.ClubSystem.Factories;
using Nop.Plugin.Apollo.ClubSystem.Models;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Plugin.Apollo.ClubSystem.Settings;

namespace Nop.Plugin.Apollo.ClubSystem.Controllers;

public class ApolloClubSystemController : BasePluginController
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
    protected readonly ICustomProductModelFactory _customProductModelFactory;
    protected readonly IRepository<LocaleStringResource> _lsrRepository;
    protected readonly IAffiliateService _affiliateService;
    protected readonly ApolloClubSystemSettings _apolloClubSystemSettings;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IClubSystemModelFactory _clubSystemModelFactory;
    protected readonly IClubSystemInstallService _clubSystemInstallService;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly IRepository<ProductOrderMapping> _productOrderMappingRepository;
    protected readonly IRepository<ProductAvailability> _productAvailabilityRepository;
    protected readonly IRepository<ProductTypeExtension> _productTypeExtensionRepository;

    #endregion

    #region Ctor

    public ApolloClubSystemController(IWorkContext workContext,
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
        INopFileProvider fileProvider,
        IProductAttributeParser productAttributeParser,
        ICustomProductModelFactory customProductModelFactory,
        IRepository<LocaleStringResource> lsrRepository,
        IAffiliateService affiliateService,
        ApolloClubSystemSettings apolloClubSystemSettings,
        IApolloCoreService apolloCoreService,
        IClubSystemModelFactory clubSystemModelFactory,
        IClubSystemInstallService clubSystemInstallService,
        IProductOrderMappingService productOrderMappingService,
        IProductTypeExtensionsService productTypeExtensionsService,
        IRepository<ProductOrderMapping> productOrderMappingRepository,
        IRepository<ProductAvailability> productAvailabilityRepository,    
        IRepository<ProductTypeExtension> productTypeExtensionRepository)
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
        _fileProvider = fileProvider;
        _productAttributeParser = productAttributeParser;
        _customProductModelFactory = customProductModelFactory;
        _lsrRepository = lsrRepository;
        _affiliateService = affiliateService;
        _apolloClubSystemSettings = apolloClubSystemSettings;
        _apolloCoreService = apolloCoreService;
        _clubSystemModelFactory = clubSystemModelFactory;
        _clubSystemInstallService = clubSystemInstallService;
        _productOrderMappingService = productOrderMappingService;
        _productTypeExtensionsService = productTypeExtensionsService;
        _productOrderMappingRepository = productOrderMappingRepository;
        _productAvailabilityRepository = productAvailabilityRepository;
        _productTypeExtensionRepository = productTypeExtensionRepository;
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
        ConfigureModel model = new ConfigureModel();

        model = await _clubSystemModelFactory.PrepareConfigurationModel(model);

        return View("~/Plugins/SSI.Apollo.ClubSystem/Views/Configure.cshtml", model);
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
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloClubSystemSettings>(storeScope);

        bool install = apolloConfigSettings.Enabled;
        bool enabled = model.Enabled;
        if (!enabled)
        {
            bool access = true; // await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Configure, model.PublicKey, model.PrivateKey);
            if (!access)
                model.Enabled = enabled = false;
        }
        else
        {
            //await _clubSystemInstallService.InstallTasksAsync(true);
        }

        bool modelEnabled = apolloConfigSettings.Enabled;

        apolloConfigSettings.PublicKey = model.PublicKey;

        apolloConfigSettings.Enabled = model.Enabled;

        apolloConfigSettings.DeleteTablesOnUninstall = model.DeleteTablesOnUninstall;
        apolloConfigSettings.DeleteConfigurationDataOnUninstall = model.DeleteConfigurationDataOnUninstall;
        apolloConfigSettings.TestMode = model.TestMode;

        // Default Store Settings
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.PublicKey, 0, false);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.DeleteTablesOnUninstall);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.DeleteConfigurationDataOnUninstall);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.TestMode);

        // Multi Store Settings
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.Enabled, model.Enabled_OverrideForStore, storeScope, false);

        var eVoucherSettings = await _settingService.LoadSettingAsync<EVoucherSettings>(storeScope);
        eVoucherSettings.AutoAllocate = model.AutoAllocate;

        var selectedSkus = new List<string>();
        if (model.EVoucherProductIds != null && model.EVoucherProductIds.Count > 0)
        {
            var selectedProducts = await _productService.GetProductsByIdsAsync(model.EVoucherProductIds.ToArray());
            foreach (var product in selectedProducts)
            {
                if (string.IsNullOrWhiteSpace(product.Sku))
                    continue;
                if (!selectedSkus.Contains(product.Sku, StringComparer.Ordinal))
                    selectedSkus.Add(product.Sku);
            }
        }

        foreach (var sku in (eVoucherSettings.SkuList ?? string.Empty)
                     .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var existing = await _productService.GetProductBySkuAsync(sku);
            if (existing == null && !selectedSkus.Contains(sku, StringComparer.Ordinal))
                selectedSkus.Add(sku);
        }

        eVoucherSettings.SkuList = string.Join(",", selectedSkus);

        await _settingService.SaveSettingOverridablePerStoreAsync(eVoucherSettings, x => x.AutoAllocate, model.AutoAllocate_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(eVoucherSettings, x => x.SkuList, model.EVoucherSkuList_OverrideForStore, storeScope, false);

        var familySettings = await _settingService.LoadSettingAsync<FamilyRegistrationSettings>();
        familySettings.ChildCutoffYears = model.FamilyChildCutoffYears > 0 ? model.FamilyChildCutoffYears : 11;
        familySettings.PartyCutOffDateUtc = model.FamilyPartyCutOffDate == default
            ? new DateTime(2026, 11, 13, 9, 0, 0, DateTimeKind.Utc)
            : DateTime.SpecifyKind(model.FamilyPartyCutOffDate, DateTimeKind.Utc);
        await _settingService.SaveSettingAsync(familySettings);

        if (storeScope == 0)
        {
            if (modelEnabled && !apolloConfigSettings.Enabled)
            {
                await _clubSystemInstallService.InstallProductsAsync(false);
                await _clubSystemInstallService.InstallProductsAsync(true);
            }
            else if (!modelEnabled && apolloConfigSettings.Enabled)
            {
                await _clubSystemInstallService.InstallLocalisationAsync(false);
                await _clubSystemInstallService.InstallLocalisationAsync(true);
            }
        }

        if (apolloConfigSettings.Enabled)
        {
            await _clubSystemInstallService.ConfigureMemberOnlyAccessAsync();
            await _clubSystemInstallService.ConfigureCustomerRegistrationSettingsAsync();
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
            var xml = await _apolloCoreService.ExportResourcesToXmlAsync(await _workContext.GetWorkingLanguageAsync(), "Plugin.Apollo.ClubSystem");
            return File(Encoding.UTF8.GetBytes(xml), "application/xml", "Apollo_language_pack.xml");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("Configure");
        }
    }

    #endregion

    #region Manage Methods

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Manage()
    {
        ManagementModel model = new ManagementModel();

        //var localResources = _apolloCorePlugin.GetPluginResources();
        //await _localizationService.AddOrUpdateLocaleResourceAsync(localResources);

        model = await _clubSystemModelFactory.PrepareManagementModel(model);

        return View("~/Plugins/SSI.Apollo.ClubSystem/Views/Manage/Manage.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Manage(ConfigureModel model)
    {

        if (await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
        {
            if (!ModelState.IsValid)
                return await Manage();

            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(storeScope);

        }

        return await Manage();
    }

    #endregion

}