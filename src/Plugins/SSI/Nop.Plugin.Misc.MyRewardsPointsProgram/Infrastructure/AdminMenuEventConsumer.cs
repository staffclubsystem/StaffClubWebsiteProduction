using Microsoft.AspNetCore.Http;

using Nop.Core;
using Nop.Plugin.Misc.MyRewardsPointsProgram.Services;
using Nop.Services.Common;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram;

/// <summary>
/// Represents the plugin event consumer
/// </summary>
public class AdminMenuEventConsumer :
    BaseAdminMenuCreatedEventConsumer
{

    #region Fields

    protected readonly IAdminMenu _adminMenu;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly ILocalizationService _localizationService;
    protected readonly IShipmentService _shipmentService;
    protected readonly IPermissionService _permissionService;
    protected readonly IWorkContext _workContext;
    protected readonly IMyRewardsPointsProgramService _myRewardsPointsProgramService;
    protected readonly MyRewardsPointsProgramSettings _myRewardsPointsProgramSettings;

    #endregion

    #region Ctor

    public AdminMenuEventConsumer(IAdminMenu adminMenu,
        IGenericAttributeService genericAttributeService,
        IHttpContextAccessor httpContextAccessor,
        ILocalizationService localizationService,
        IShipmentService shipmentService,
        IPermissionService permissionService,
        IPluginManager<IPlugin> pluginManager,
        IWorkContext workContext,
        IMyRewardsPointsProgramService myRewardsPointsProgramService,
        MyRewardsPointsProgramSettings myRewardsPointsProgramSettings) : base(pluginManager)
    {
        _adminMenu = adminMenu;
        _genericAttributeService = genericAttributeService;
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _shipmentService = shipmentService;
        _permissionService = permissionService;
        _workContext = workContext;
        _myRewardsPointsProgramService = myRewardsPointsProgramService;
        _myRewardsPointsProgramSettings = myRewardsPointsProgramSettings;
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
        return await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PAYMENT_METHODS);
    }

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
        AdminMenuItem mainMenuItem = new AdminMenuItem();
        AdminMenuItem configureSystem = new AdminMenuItem();
        AdminMenuItem manageSystem = new AdminMenuItem();

        var vendor = await _workContext.GetCurrentVendorAsync();

        var lrs = await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.Menu");
        if (lrs != null)
        {
            mainMenuItem = new AdminMenuItem()
            {
                SystemName = "Nop.Plugins.Misc.MyRewardsPointsProgram.Menu",
                Title = lrs,
                IconClass = "fas fa-award",
                Visible = true
            };
        }

        if (_myRewardsPointsProgramSettings.Enabled && await _myRewardsPointsProgramService.AuthorizeAsync(SystemHelper.AccessMode.ManageMyRewards))
        {
            lrs = await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.Manage");
            if (lrs != null)
            {
                manageSystem = new AdminMenuItem()
                {
                    SystemName = "Nop.Plugins.Misc.MyRewardsPointsProgram.Manage",
                    Title = lrs,
                    Url = _adminMenu.GetMenuItemUrl("MyRewardsPointsProgram", "ManageMyRewards"),
                    Visible = true,
                    IconClass = "far fa-dot-circle",
                };
            }

            if (mainMenuItem != null && manageSystem != null)
                mainMenuItem.ChildNodes.Add(manageSystem);
        }


        if (await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS) && vendor == null)
        {
            lrs = await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.Configure");
            if (lrs != null)
            {
                configureSystem = new AdminMenuItem()
                {
                    SystemName = "Nop.Plugins.Misc.MyRewardsPointsProgram.Configure",
                    Title = lrs,
                    Url = _adminMenu.GetMenuItemUrl("MyRewardsPointsProgram", "Configure"),
                    Visible = true,
                    IconClass = "far fa-dot-circle",
                };
            }

            if (mainMenuItem != null && configureSystem != null)
                mainMenuItem.ChildNodes.Add(configureSystem);
        }

        return mainMenuItem;

    }

    #endregion

    #region Methods

    #endregion

    #region Properties

    /// <summary>
    /// Gets the plugin system name
    /// </summary>
    protected override string PluginSystemName => "Misc.MyRewardsPointsProgram";

    /// <summary>
    /// Menu item insertion type
    /// </summary>
    protected override MenuItemInsertType InsertType => MenuItemInsertType.TryAfterThanBefore;

    /// <summary>
    /// The system name of the menu item after with need to insert the current one
    /// </summary>
    protected override string AfterMenuSystemName => "Plugin.Apollo.OrderWorkflow.Menu";

    /// <summary>
    /// The system name of the menu item before with need to insert the current one
    /// </summary>
    protected override string BeforeMenuSystemName => "Help";

    #endregion
}