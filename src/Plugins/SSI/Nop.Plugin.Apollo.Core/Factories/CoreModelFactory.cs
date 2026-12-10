using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Vendors;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Discounts;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Seo;
using Nop.Web.Framework.Factories;
using Nop.Web.Areas.Admin.Factories;

using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Core.Models;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.Core.Factories;

public partial class CoreModelFactory : ICoreModelFactory
{

    #region Fields

    protected readonly IWorkContext _workContext;
    protected readonly CatalogSettings _catalogSettings;
    protected readonly IAclSupportedModelFactory _aclSupportedModelFactory;
    protected readonly ICategoryService _categoryService;
    protected readonly IDiscountService _discountService;
    protected readonly IDiscountSupportedModelFactory _discountSupportedModelFactory;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILocalizedModelFactory _localizedModelFactory;
    protected readonly IProductService _productService;
    protected readonly IStoreMappingSupportedModelFactory _storeMappingSupportedModelFactory;
    protected readonly IUrlRecordService _urlRecordService;
    protected readonly IStoreContext _storeContext;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly ISettingService _settingService;
    protected readonly INotificationService _notificationService;
    protected readonly VendorSettings _vendorSettings;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IProductTypeExtensionsFactory _productTypeExtensionsFactory;

    #endregion

    #region Ctor

    public CoreModelFactory(IWorkContext workContext,
        CatalogSettings catalogSettings,
        IAclSupportedModelFactory aclSupportedModelFactory,
        ICategoryService categoryService,
        IDiscountService discountService,
        IDiscountSupportedModelFactory discountSupportedModelFactory,
        ILocalizationService localizationService,
        ILocalizedModelFactory localizedModelFactory,
        IProductService productService,
        IStoreMappingSupportedModelFactory storeMappingSupportedModelFactory,
        IUrlRecordService urlRecordService,
        IStoreContext storeContext,
        IProductAttributeService productAttributeService,
        ISettingService settingService,
        INotificationService notificationService,
        VendorSettings vendorSettings,
        IApolloCoreService apolloCoreService,
        IProductAvailabilityService productAvailabilityService,
        IProductTypeExtensionsFactory productTypeExtensionsFactory)
    {
        _workContext = workContext;
        _catalogSettings = catalogSettings;
        _aclSupportedModelFactory = aclSupportedModelFactory;
        _categoryService = categoryService;
        _discountService = discountService;
        _discountSupportedModelFactory = discountSupportedModelFactory;
        _localizationService = localizationService;
        _localizedModelFactory = localizedModelFactory;
        _productService = productService;
        _storeMappingSupportedModelFactory = storeMappingSupportedModelFactory;
        _urlRecordService = urlRecordService;
        _storeContext = storeContext;
        _productAttributeService = productAttributeService;
        _settingService = settingService;
        _notificationService = notificationService;
        _vendorSettings = vendorSettings;
        _apolloCoreService = apolloCoreService;
        _productAvailabilityService = productAvailabilityService;
        _productTypeExtensionsFactory = productTypeExtensionsFactory;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    /// <summary>
    /// Prepare Configuration model
    /// </summary>
    /// <param name="configModel">Accommodation model</param>
    /// <returns>Accommodation model</returns>
    public async Task<ConfigureModel> PrepareConfigurationModel(ConfigureModel model)
    {

        ArgumentNullException.ThrowIfNull(model);

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();         
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(storeScope);

        bool access = await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Configure, apolloConfigSettings.PublicKey, apolloConfigSettings.PrivateKey);

        model.Enabled = apolloConfigSettings.Enabled;
        if (model.Enabled)
        {
            if (!access)
                model.Enabled = false;
        }

        model.PublicKey = apolloConfigSettings.PublicKey;
        model.PrivateKey = apolloConfigSettings.PrivateKey;
        
        model.ActiveStoreScopeConfiguration = storeScope;
        
        if (!String.IsNullOrEmpty(apolloConfigSettings.ProductAttributeIds))
            model.ProductAttributeIds = apolloConfigSettings.ProductAttributeIds.Split(',').Select(int.Parse).ToList();
        
        model.DeleteTablesOnUninstall = apolloConfigSettings.DeleteTablesOnUninstall;
        model.DeleteConfigurationDataOnUninstall = apolloConfigSettings.DeleteConfigurationDataOnUninstall;
        model.TestMode = apolloConfigSettings.TestMode;
        model.AttachFileLocation = apolloConfigSettings.AttachFileLocation;
        model.UseCustomTemplatesAjaxCart = apolloConfigSettings.UseCustomTemplatesAjaxCart;
        model.OnlyBookOneProductType = apolloConfigSettings.OnlyBookOneProductType;
        model.SeparateProductBookings = apolloConfigSettings.SeparateProductBookings;
        model.DisplayQuantityEntry = apolloConfigSettings.DisplayQuantityEntry;
        model.DisplayCustomerCalendar = apolloConfigSettings.DisplayCustomerCalendar;
        model.DisplayCartAfterAddingProduct = apolloConfigSettings.DisplayCartAfterAddingProduct;
        model.AutomaticallyCancelOrders = apolloConfigSettings.AutomaticallyCancelOrders;
        model.SendOrderReminders = apolloConfigSettings.SendOrderReminders;
        model.OrderReminderDays = apolloConfigSettings.OrderReminderDays;
        model.ReminderCheckTime = apolloConfigSettings.ReminderCheckTime;
        model.GroupPriceDoNotDisplayZero = apolloConfigSettings.GroupPriceDoNotDisplayZero;
        model.ProductsAllowMultipleAttributes = apolloConfigSettings.ProductsAllowMultipleAttributes;
        model.BeforeEndBookings = apolloConfigSettings.BeforeEndBookings;
        model.UseDateSelector = apolloConfigSettings.UseDateSelector;
        model.DefaultStartLeadtime = apolloConfigSettings.DefaultStartLeadtime;
        model.DefaultEndLeadtime = apolloConfigSettings.DefaultEndLeadtime;
        model.DefaultLookaheadDays = apolloConfigSettings.DefaultLookaheadDays;
        model.AssociateMembershipProductId = apolloConfigSettings.AssociateMembershipProductId;
        model.AssociateInvoiceLeadPeriodDays = apolloConfigSettings.AssociateInvoiceLeadPeriodDays > 0
            ? apolloConfigSettings.AssociateInvoiceLeadPeriodDays
            : 14;
        model.CampaignCss = apolloConfigSettings.CampaignCss ?? string.Empty;

        // Prepare available product attributes
        model.AvailableProductAttributes = (await _productAttributeService.GetAllProductAttributesAsync()).Select(productAttribute => new SelectListItem
        {
            Text = productAttribute.Name,
            Value = productAttribute.Id.ToString()
        }).ToList();
        
        var notUsed = new SelectListItem
        {
            Text = "Not Used",
            Value = "0"
        };
        model.AvailableProductAttributes.Add(notUsed);

        // Prepare room type product attributes
        model.AvailableOptionTypes = (await _productAttributeService.GetAllProductAttributesAsync()).Select(productAttribute => new SelectListItem
        {
            Text = productAttribute.Name,
            Value = productAttribute.Id.ToString()
        }).ToList();

        model.ActiveStoreScopeConfiguration = storeScope;
        if (storeScope > 0)
        {
            model.Enabled_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.Enabled, storeScope);
            model.ProductAttributeId_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.ProductAttributeIds, storeScope);
            model.AttachFileLocation_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.AttachFileLocation, storeScope);
            model.OnlyBookOneProductType_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.OnlyBookOneProductType, storeScope);
            model.SeparateProductBookings_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.SeparateProductBookings, storeScope);
            model.DisplayQuantityEntry_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DisplayQuantityEntry, storeScope);
            model.DisplayCustomerCalendar_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DisplayCustomerCalendar, storeScope);
            model.DisplayCartAfterAddingProduct_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DisplayCartAfterAddingProduct, storeScope);
            model.AutomaticallyCancelOrders_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.AutomaticallyCancelOrders, storeScope);
            model.SendOrderReminders_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.SendOrderReminders, storeScope);
            model.OrderReminderDays_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.OrderReminderDays, storeScope);
            model.GroupPriceDoNotDisplayZero_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.GroupPriceDoNotDisplayZero, storeScope);
            model.ReminderCheckTime_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.ReminderCheckTime, storeScope);
            model.ProductsAllowMultipleAttributes_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.ProductsAllowMultipleAttributes, storeScope);
            model.UseDateSelector_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.UseDateSelector, storeScope);
            model.DefaultStartLeadtime_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DefaultStartLeadtime, storeScope);
            model.DefaultEndLeadtime_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DefaultEndLeadtime, storeScope);
            model.DefaultLookaheadDays_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DefaultLookaheadDays, storeScope);
        }

        if (!access)
        {
            string notification = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Configure.DemoVersion");
            _notificationService.ErrorNotification(notification);
        }

        return model;
    }

    /// <summary>
    /// Prepare Management model
    /// </summary>
    /// <param name="Management">Management model</param>
    /// <returns>Management model</returns>
    public async Task<ManagementModel> PrepareManagementModel(ManagementModel model)
    {

        ArgumentNullException.ThrowIfNull(model);

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(storeScope);

        return model;
    }

    #endregion

}
