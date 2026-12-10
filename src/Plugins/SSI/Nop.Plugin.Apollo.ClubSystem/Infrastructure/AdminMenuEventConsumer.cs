using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;

using Nop.Core;
using Nop.Services.Common;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.ClubSystem.Settings;

namespace Nop.Plugin.Apollo.ClubSystem.Infrastructure;

/// <summary>
/// Represents the plugin event consumer
/// </summary>
public class AdminMenuEventConsumer : BaseAdminMenuCreatedEventConsumer
{

    #region Fields

    protected readonly IAdminMenu _adminMenu;
    protected readonly IActionContextAccessor _actionContextAccessor;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly ILocalizationService _localizationService;
    protected readonly IShipmentService _shipmentService;
    protected readonly IPermissionService _permissionService;
    protected readonly IWorkContext _workContext;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly ApolloClubSystemSettings _apolloClubSystemSettings;

    #endregion

    #region Ctor

    public AdminMenuEventConsumer(IAdminMenu adminMenu,
        IActionContextAccessor actionContextAccessor,
        IGenericAttributeService genericAttributeService,
        IHttpContextAccessor httpContextAccessor,
        ILocalizationService localizationService,
        IShipmentService shipmentService,
        IPermissionService permissionService,
        IPluginManager<IPlugin> pluginManager,
        IWorkContext workContext,
        IApolloCoreService apolloCoreService,
        ApolloClubSystemSettings apolloClubSystemSettings) : base(pluginManager)
    {
        _adminMenu = adminMenu;
        _actionContextAccessor = actionContextAccessor;
        _genericAttributeService = genericAttributeService;
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _shipmentService = shipmentService;
        _permissionService = permissionService;
        _workContext = workContext;
        _apolloCoreService = apolloCoreService;
        _apolloClubSystemSettings = apolloClubSystemSettings;
    }

    #endregion

    #region Utitites

    /// <summary>
    /// Checks is the current customer has rights to access this menu item
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the true if access is granted, otherwise false
    /// </returns>
    protected override async Task<bool> CheckAccessAsync()
    {
        var vendor = await _workContext.GetCurrentVendorAsync();
        return await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS) && vendor == null;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets the menu item
    /// </summary>
    /// <param name="plugin">The instance of <see cref="IPlugin"/> interface</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the instance of <see cref="AdminMenuItem"/>
    /// </returns>
    protected override async Task<AdminMenuItem> GetAdminMenuItemAsync(IPlugin plugin)
    {
        var descriptor = plugin.PluginDescriptor;

        ApolloCoreAdminMenuItem mainMenuItem = new ApolloCoreAdminMenuItem();
        ApolloCoreAdminMenuItem manageSystem = new ApolloCoreAdminMenuItem();
        ApolloCoreAdminMenuItem configureSystem = new ApolloCoreAdminMenuItem();

        var vendor = await _workContext.GetCurrentVendorAsync();

        var lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.ClubSystem.Menu");
        if (lrs != null)
        {
            mainMenuItem = new ApolloCoreAdminMenuItem()
            {
                SystemName = "Nop.Plugin.Apollo.ClubSystem.Menu",
                Title = lrs,
                IconClass = "fas fa-cube",
                Visible = true
            };
        }

        if (_apolloClubSystemSettings.Enabled && await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
        {
            if (await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
            {
                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.ClubSystem.Manage");
                if (lrs != null)
                {
                    manageSystem = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.ClubSystem.Manage",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("ApolloClubSystem", "Manage"),
                        Visible = true,
                        IconClass = "fa fa-genderless",
                    };
                }
            }

            if (manageSystem != null)
                mainMenuItem.ChildNodes.Add(manageSystem);

        }

        if (await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS) && vendor == null)
        {
            lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.ClubSystem.Configure");
            if (lrs != null)
            {
                configureSystem = new ApolloCoreAdminMenuItem()
                {
                    SystemName = "Nop.Plugin.Apollo.ClubSystem.Configure",
                    Title = lrs,
                    Url = _adminMenu.GetMenuItemUrl("ApolloClubSystem", "Configure"),
                    Visible = true,
                    IconClass = "fa fa-genderless",
                };
            }

            if (configureSystem != null)
                mainMenuItem.ChildNodes.Add(configureSystem);
        }

        return mainMenuItem;
    }

    public class ReportsMenuEventConsumer : IConsumer<AdminMenuCreatedEvent>
    {
        private readonly ILocalizationService _localizationService;
        private readonly IPluginService _pluginService;
        private readonly ApolloClubSystemSettings _apolloClubSystemSettings;

        public ReportsMenuEventConsumer(
            ILocalizationService localizationService,
            IPluginService pluginService,
            ApolloClubSystemSettings apolloClubSystemSettings)
        {
            _localizationService = localizationService;
            _pluginService = pluginService;
            _apolloClubSystemSettings = apolloClubSystemSettings;
        }

        public async Task HandleEventAsync(AdminMenuCreatedEvent eventMessage)
        {
            var plugin = await _pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Apollo.ClubSystem");
            if (plugin == null || !_apolloClubSystemSettings.Enabled)
                return;

            var reportsMenu = eventMessage.RootMenuItem.GetItemBySystemName("Reports");
            if (reportsMenu == null)
                return;

            reportsMenu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                SystemName = ClubReportDefaults.OfficePaymentsMenuSystemName,
                Title = await _localizationService.GetResourceAsync("Admin.ClubSystem.Reports.OfficePayments.Menu"),
                Url = eventMessage.GetMenuItemUrl("OfficePaymentsReport", "List"),
                IconClass = "far fa-dot-circle",
                PermissionNames = new List<string> { ClubReportDefaults.ManageOfficePaymentsPermission }
            });

            reportsMenu.ChildNodes.Add(new AdminMenuItem
            {
                Visible = true,
                SystemName = ClubReportDefaults.AccountsReportMenuSystemName,
                Title = await _localizationService.GetResourceAsync("Admin.ClubSystem.Reports.Accounts.Menu"),
                Url = eventMessage.GetMenuItemUrl("AccountsReport", "List"),
                IconClass = "far fa-dot-circle",
                PermissionNames = new List<string> { ClubReportDefaults.ManageAccountsReportPermission }
            });
        }
    }

    #endregion

    #region Properties

    /// <summary>
    /// Gets the plugin system name
    /// </summary>
    protected override string PluginSystemName => CoreSystemHelper.ApolloDefaults.SystemName;

    /// <summary>
    /// Menu item insertion type
    /// </summary>
    protected override MenuItemInsertType InsertType => MenuItemInsertType.TryAfterThanBefore;

    /// <summary>
    /// The system name of the menu item after with need to insert the current one
    /// </summary>
    protected override string AfterMenuSystemName => CoreSystemHelper.ApolloMenuSystem.SecondMenu;

    /// <summary>
    /// The system name of the menu item before with need to insert the current one
    /// </summary>
    protected override string BeforeMenuSystemName => CoreSystemHelper.ApolloMenuSystem.BaseBeforeMenu;

    #endregion

}