using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Vendors;
using Nop.Plugin.Apollo.POS.Models;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Discounts;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Seo;
using Nop.Web.Framework.Factories;
using Nop.Web.Framework.Menu;
using Nop.Web.Areas.Admin.Factories;

using Nop.Plugin.Apollo.POS.Settings;
using Nop.Plugin.Apollo.POS.Menu;

namespace Nop.Plugin.Apollo.POS.Factories;

public partial class POSModelFactory : IPOSModelFactory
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
    protected readonly IAdminMenu _adminMenu;

    #endregion

    #region Ctor

    public POSModelFactory(IWorkContext workContext,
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
        IAdminMenu adminMenu)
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
        _adminMenu = adminMenu;
    }

    #endregion

    #region Utilities

    protected virtual void AddAvailableAdminMenuItems(AdminMenuItem parent,
        ISet<string> selectedSystemNames,
        IList<POSMenuOptionModel> availableItems,
        int depth = 0)
    {
        var reservedSystemNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Dashboard",
            "Reports",
            "Help",
            "Nop.Plugin.Apollo.POS.Menu"
        };

        foreach (var item in parent.ChildNodes)
        {
            if (!item.Visible || reservedSystemNames.Contains(item.SystemName))
                continue;

            if (!string.IsNullOrWhiteSpace(item.SystemName))
            {
                availableItems.Add(new POSMenuOptionModel
                {
                    SystemName = item.SystemName,
                    Title = string.IsNullOrWhiteSpace(item.Title) ? item.SystemName : item.Title,
                    IconClass = item.IconClass ?? string.Empty,
                    Depth = depth,
                    Selected = selectedSystemNames.Contains(item.SystemName),
                    Available = true,
                    HasChildren = item.ChildNodes.Any(child => child.Visible)
                });
            }

            AddAvailableAdminMenuItems(item, selectedSystemNames, availableItems, depth + 1);
        }
    }

    #endregion

    #region Methods

    /// <summary>
    /// Prepare Configration model
    /// </summary>
    /// <param name="configModel">Accommodation model</param>
    /// <returns>Accommodation model</returns>
    public async Task<ConfigureModel> PrepareConfigurationModel(ConfigureModel model)
    {

        ArgumentNullException.ThrowIfNull(model);

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();         
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloPOSSettings>(storeScope);

        var imports = POSMenuImportSerializer.Deserialize(
            string.IsNullOrWhiteSpace(apolloConfigSettings.ImportedAdminMenuItemsJson)
                ? ApolloPOSSettings.DefaultImportedAdminMenuItemsJson
                : apolloConfigSettings.ImportedAdminMenuItemsJson);
        model.SelectedAdminMenuSystemNames = imports
            .Select(item => item.MenuSystemName)
            .ToList();

        var selectedSystemNames = model.SelectedAdminMenuSystemNames.ToHashSet(StringComparer.Ordinal);
        var adminRoot = await _adminMenu.GetRootNodeAsync();
        AddAvailableAdminMenuItems(adminRoot, selectedSystemNames, model.AvailableAdminMenuItems);

        foreach (var unavailableSystemName in selectedSystemNames
                     .Where(systemName => model.AvailableAdminMenuItems.All(item =>
                         !string.Equals(item.SystemName, systemName, StringComparison.Ordinal))))
        {
            model.AvailableAdminMenuItems.Add(new POSMenuOptionModel
            {
                SystemName = unavailableSystemName,
                Title = unavailableSystemName,
                Selected = true,
                Available = false
            });
        }

        bool access = true;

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
        model.AttachFileLocation = apolloConfigSettings.AttachFileLocation;

        model.ActiveStoreScopeConfiguration = storeScope;
        if (storeScope > 0)
        {
            model.Enabled_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.Enabled, storeScope);
        }

        if (!access)
        {
            string notification = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Configure.DemoVersion");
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
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloPOSSettings>(storeScope);

        return model;
    }

    #endregion

}
