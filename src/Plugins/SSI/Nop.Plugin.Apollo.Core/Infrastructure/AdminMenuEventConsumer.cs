using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;

using Nop.Core;
using Nop.Services.Common;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Core.Infrastructure;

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
    protected readonly ApolloCoreSettings _apolloCoreSettings;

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
        ApolloCoreSettings apolloCoreSettings) : base(pluginManager)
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
        _apolloCoreSettings = apolloCoreSettings;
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

        var mainMenuItem = new ApolloCoreAdminMenuItem();
        ApolloCoreAdminMenuItem? configureSystem = null;
        ApolloCoreAdminMenuItem? manageSystem = null;
        ApolloCoreAdminMenuItem? permissions = null;
        ApolloCoreAdminMenuItem? localeResources = null;
        ApolloCoreAdminMenuItem? genericAttributes = null;
        //ApolloCoreAdminMenuItem? assemblyInfo = null;

        var vendor = await _workContext.GetCurrentVendorAsync();

        var lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Menu");
        if (lrs != null)
        {
            mainMenuItem.SystemName = "Nop.Plugin.Apollo.Core.Menu";
            mainMenuItem.Title = lrs;
            mainMenuItem.IconClass = "fas fa-cube";
            mainMenuItem.Visible = true;

            if (_apolloCoreSettings.Enabled && await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
            {
                if (await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
                {
                    lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Manage");
                    if (lrs != null)
                    {
                        manageSystem = new ApolloCoreAdminMenuItem()
                        {
                            SystemName = "Nop.Plugin.Apollo.Core.Manage",
                            Title = lrs,
                            Url = _adminMenu.GetMenuItemUrl("ApolloCore", "Manage"),
                            Visible = true,
                            IconClass = "fa fa-genderless",
                        };
                    }
                }

                //lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Menu.AssemblyInfo");
                //if (lrs != null)
                //{
                //    assemblyInfo = new ApolloCoreAdminMenuItem()
                //    {
                //        SystemName = "Nop.Plugin.Apollo.Core.Menu.AssemblyInfo",
                //        Title = lrs,
                //        Visible = true,
                //        IconClass = "fa fa-genderless",
                //        Url = _adminMenu.GetMenuItemUrl("ApolloCore", "ApolloAssemblyInfo"),
                //    };
                //}

                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Menu.LocaleResources");
                if (lrs != null)
                {
                    localeResources = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.Core.Menu.LocaleResources",
                        Title = lrs,
                        Visible = true,
                        IconClass = "fa fa-genderless",
                        Url = _adminMenu.GetMenuItemUrl("ApolloCore", "ApolloLocaleResource"),
                    };
                }

                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Menu.GenericAttributes");
                if (lrs != null)
                {
                    genericAttributes = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.Core.Menu.GenericAttributes",
                        Title = lrs,
                        Visible = true,
                        IconClass = "fa fa-genderless",
                        Url = _adminMenu.GetMenuItemUrl("GenericAttribute", "List"),
                    };
                }

                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Menu.ACL");
                if (lrs != null)
                {
                    permissions = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.Core.Menu.ACL",
                        Title = lrs,
                        Visible = true,
                        IconClass = "fa fa-genderless",
                        Url = _adminMenu.GetMenuItemUrl("ApolloCore", "ApolloPermissions"),
                    };
                }

                //if (assemblyInfo != null)
                //    mainMenuItem.ChildNodes.Add(assemblyInfo);

                if (localeResources != null)
                    mainMenuItem.ChildNodes.Add(localeResources);

                if (permissions != null)
                    mainMenuItem.ChildNodes.Add(permissions);

                if (genericAttributes != null)
                    mainMenuItem.ChildNodes.Add(genericAttributes);

                if (manageSystem != null)
                    mainMenuItem.ChildNodes.Add(manageSystem);
            }

            if (await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS) && vendor == null)
            {
                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Configure");
                if (lrs != null)
                {
                    configureSystem = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.Core.Configure",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("ApolloCore", "Configure"),
                        Visible = true,
                        IconClass = "fa fa-genderless",
                    };
                }

                if (configureSystem != null)
                    mainMenuItem.ChildNodes.Add(configureSystem);
            }
        }

        return mainMenuItem;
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
    protected override string AfterMenuSystemName => CoreSystemHelper.ApolloMenuSystem.SixthMenu;

    /// <summary>
    /// The system name of the menu item before with need to insert the current one
    /// </summary>
    protected override string BeforeMenuSystemName => CoreSystemHelper.ApolloMenuSystem.BaseBeforeMenu;

    #endregion

}
