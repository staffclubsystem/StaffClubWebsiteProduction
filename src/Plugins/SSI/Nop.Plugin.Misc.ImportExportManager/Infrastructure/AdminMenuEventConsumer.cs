using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Misc.ImportExportManager.Settings;
using Nop.Services.Common;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Misc.ImportExportManager.Services;

/// <summary>
/// Represents the plugin event consumer
/// </summary>
public class AdminMenuEventConsumer : BaseAdminMenuCreatedEventConsumer
{
    #region Fields

    private readonly IAdminMenu _adminMenu;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILocalizationService _localizationService;
    private readonly IShipmentService _shipmentService;
    private readonly IPermissionService _permissionService;
    private readonly IWorkContext _workContext;
    private readonly IImportExportManagerService _importExportManagerService;
    private readonly ImportExportManagerSettings _importExportManagerSettings;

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
        IImportExportManagerService importExportManagerService,
        ImportExportManagerSettings importExportManagerSettings) : base(pluginManager)
    {
        _adminMenu = adminMenu;
        _genericAttributeService = genericAttributeService;
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _shipmentService = shipmentService;
        _permissionService = permissionService;
        _workContext = workContext;
        _importExportManagerService = importExportManagerService;
        _importExportManagerSettings = importExportManagerSettings;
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
        return await _importExportManagerService.AuthorizeAsync(SystemHelper.AccessMode.Operate) ||
               await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS);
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
        var descriptor = plugin.PluginDescriptor;

        AdminMenuItem mainMenuItem = new AdminMenuItem();
        AdminMenuItem configureSystem = new AdminMenuItem();
        AdminMenuItem manageSystem = new AdminMenuItem();

        var vendor = await _workContext.GetCurrentVendorAsync();

        var lrs = await _localizationService.GetResourceAsync("Plugins.Misc.ImportExportManager.Menu");
        if (lrs != null)
        {
            mainMenuItem = new AdminMenuItem()
            {
                SystemName = "Nop.Plugin.Misc.ImportExportManager.Menu",
                Title = lrs,
                IconClass = "far fa-calendar-days",
                Visible = true
            };
        }

        if (_importExportManagerSettings.Enabled && await _importExportManagerService.AuthorizeAsync(SystemHelper.AccessMode.Manage))
        {
            if (await _importExportManagerService.AuthorizeAsync(SystemHelper.AccessMode.Manage))
            {
                lrs = await _localizationService.GetResourceAsync("Plugins.Misc.ImportExportManager.Manage");
                if (lrs != null)
                {
                    manageSystem = new AdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Misc.ImportExportManager.Manage",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("ImportExportManager", "Manage"),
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
            lrs = await _localizationService.GetResourceAsync("Plugins.Misc.ImportExportManager.Configure");
            if (lrs != null)
            {
                configureSystem = new AdminMenuItem()
                {
                    SystemName = "Nop.Plugin.Misc.ImportExportManager.Configure",
                    Title = lrs,
                    Url = _adminMenu.GetMenuItemUrl("ImportExportManager", "Configure"),
                    Visible = true,
                    IconClass = "fa fa-genderless",
                };
            }

            if (configureSystem != null)
                mainMenuItem.ChildNodes.Add(configureSystem);
        }

        return mainMenuItem;
    }

    #endregion

    #region Properties

    /// <summary>
    /// Gets the plugin system name
    /// </summary>
    protected override string PluginSystemName => ImportExportManagerDefaults.SystemName;

    /// <summary>
    /// Menu item insertion type
    /// </summary>
    protected override MenuItemInsertType InsertType => MenuItemInsertType.TryAfterThanBefore;

    /// <summary>
    /// The system name of the menu item after with need to insert the current one
    /// </summary>
    protected override string AfterMenuSystemName => CoreSystemHelper.ApolloMenuSystem.FourthMenu;

    /// <summary>
    /// The system name of the menu item before with need to insert the current one
    /// </summary>
    protected override string BeforeMenuSystemName => CoreSystemHelper.ApolloMenuSystem.BaseBeforeMenu;

    #endregion
}