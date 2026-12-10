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
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Framework.Factories;

using Nop.Plugin.Apollo.ClubSystem.Models;
using Nop.Plugin.Apollo.ClubSystem.Settings;
using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.ClubSystem.Factories;

public partial class ClubSystemModelFactory : IClubSystemModelFactory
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
    protected readonly IProductTypeExtensionsFactory _productTypeExtensionsFactory;

    #endregion

    #region Ctor

    public ClubSystemModelFactory(IWorkContext workContext,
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
        _productTypeExtensionsFactory = productTypeExtensionsFactory;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    /// <summary>
    /// Prepare Configuration model
    /// </summary>
    /// <param name="configModel">Configure model</param>
    /// <returns>Configure model</returns>
    public async Task<ConfigureModel> PrepareConfigurationModel(ConfigureModel model)
    {

        ArgumentNullException.ThrowIfNull(model);

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();         
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloClubSystemSettings>(storeScope);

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
        
        
        model.DeleteTablesOnUninstall = apolloConfigSettings.DeleteTablesOnUninstall;
        model.DeleteConfigurationDataOnUninstall = apolloConfigSettings.DeleteConfigurationDataOnUninstall;
        model.TestMode = apolloConfigSettings.TestMode;

        var eVoucherSettings = await _settingService.LoadSettingAsync<EVoucherSettings>(storeScope);
        model.AutoAllocate = eVoucherSettings.AutoAllocate;

        var eVoucherProducts = await _productService.SearchProductsAsync(showHidden: true);
        model.AvailableEVoucherProducts = eVoucherProducts
            .Where(product => !product.Deleted && !string.IsNullOrWhiteSpace(product.Sku))
            .OrderBy(product => product.Name)
            .Select(product => new SelectListItem
            {
                Text = product.Name,
                Value = product.Id.ToString()
            })
            .ToList();

        var selectedProductIds = new List<int>();
        foreach (var sku in (eVoucherSettings.SkuList ?? string.Empty)
                     .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var product = await _productService.GetProductBySkuAsync(sku);
            if (product != null && !selectedProductIds.Contains(product.Id))
                selectedProductIds.Add(product.Id);
        }
        model.EVoucherProductIds = selectedProductIds;

        var familySettings = await _settingService.LoadSettingAsync<FamilyRegistrationSettings>();
        model.FamilyChildCutoffYears = familySettings.ChildCutoffYears;
        model.FamilyPartyCutOffDate = familySettings.PartyCutOffDateUtc;

        model.ActiveStoreScopeConfiguration = storeScope;
        if (storeScope > 0)
        {
            model.Enabled_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.Enabled, storeScope);
            model.AutoAllocate_OverrideForStore = await _settingService.SettingExistsAsync(eVoucherSettings, x => x.AutoAllocate, storeScope);
            model.EVoucherSkuList_OverrideForStore = await _settingService.SettingExistsAsync(eVoucherSettings, x => x.SkuList, storeScope);
        }

        if (!access)
        {
            string notification = await _localizationService.GetResourceAsync("Plugin.Apollo.ClubSystem.Configure.DemoVersion");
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
