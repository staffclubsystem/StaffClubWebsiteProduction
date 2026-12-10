using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.POS.Services;
using Nop.Plugin.Apollo.POS.Settings;
using Nop.Services.Common;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Web.Areas.Admin.Models.Common;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Apollo.POS;

/// <summary>
/// Represents the plugin event consumer
/// </summary>
public class AdminMenuEventConsumer :
    BaseAdminMenuCreatedEventConsumer,
    IConsumer<SystemWarningCreatedEvent>
{

    #region Fields

    protected readonly IAdminMenu _adminMenu;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly ILocalizationService _localizationService;
    protected readonly IShipmentService _shipmentService;
    protected readonly IPermissionService _permissionService;
    protected readonly IWorkContext _workContext;
    protected readonly IApolloPOSService _apolloPOSService;
    protected readonly ApolloPOSSettings _apolloPOSSettings;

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
        IApolloPOSService apolloPOSService,
        ApolloPOSSettings apolloPOSSettings) : base(pluginManager)
    {
        _adminMenu = adminMenu;
        _genericAttributeService = genericAttributeService;
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _shipmentService = shipmentService;
        _permissionService = permissionService;
        _workContext = workContext;
        _apolloPOSService = apolloPOSService;
        _apolloPOSSettings = apolloPOSSettings;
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
        return await _apolloPOSService.AuthorizeAsync(SystemHelper.AccessMode.Manage) ||
               await _apolloPOSService.AuthorizeAsync(SystemHelper.AccessMode.Operate);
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
        var mainMenuItem = new ApolloCoreAdminMenuItem();
        ApolloCoreAdminMenuItem? apolloPOSDesktop = new ApolloCoreAdminMenuItem();
        ApolloCoreAdminMenuItem? configureSystem = new ApolloCoreAdminMenuItem();
        ApolloCoreAdminMenuItem? manageSystem = new ApolloCoreAdminMenuItem();

        var vendor = await _workContext.GetCurrentVendorAsync();

        var lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Menu");
        if (lrs != null)
        {
            mainMenuItem.SystemName = "Nop.Plugin.Apollo.POS.Menu";
            mainMenuItem.Title = lrs;
            mainMenuItem.IconClass = "far fa-calendar-days";
            mainMenuItem.Visible = true;

            if (_apolloPOSSettings.Enabled && await _apolloPOSService.AuthorizeAsync(SystemHelper.AccessMode.Operate))
            {
                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Desktop");
                if (lrs != null)
                {
                    apolloPOSDesktop = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.POS.Desktop",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("Member", "List"),
                        Visible = true,
                        IconClass = "fa fa-genderless",
                    };
                }

                if (apolloPOSDesktop != null)
                    mainMenuItem.ChildNodes.Add(apolloPOSDesktop);
            }

            if (await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS) && vendor == null)
            {
                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Configure");
                if (lrs != null)
                {
                    configureSystem = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.POS.Configure",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("ApolloPOS", "Configure"),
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

    /// <summary>
    /// Handle system warning created event
    /// </summary>
    /// <param name="eventMessage">Event message</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public Task HandleEventAsync(SystemWarningCreatedEvent eventMessage)
    {
        //if (!_settings.MerchantIdRequired)
        //    return Task.CompletedTask;

        ////the plugin was updated, but no merchant ID was specified
        //var warning = _settings.SetCredentialsManually
        //    ? "PayPal Commerce plugin. Merchant ID is required for payments, please specify it on the plugin configuration page"
        //    : "PayPal Commerce plugin. PayPal account ID of the merchant was not set correctly when updating the plugin. " +
        //        "You should either complete onboarding process again on the plugin configuration page or " +
        //        "set the ID yourself on the All Settings page (you can find this ID in your PayPal account)";
        //eventMessage.SystemWarnings.Add(new() { Level = SystemWarningLevel.Warning, DontEncode = false, Text = warning });

        return Task.CompletedTask;
    }

    #endregion

    #region Properties

    /// <summary>
    /// Gets the plugin system name
    /// </summary>
    protected override string PluginSystemName => ApolloPOSDefaults.SystemName;

    /// <summary>
    /// Menu item insertion type
    /// </summary>
    protected override MenuItemInsertType InsertType => MenuItemInsertType.TryAfterThanBefore;

    /// <summary>
    /// The system name of the menu item after with need to insert the current one
    /// </summary>
    protected override string AfterMenuSystemName => CoreSystemHelper.ApolloMenuSystem.BaseAfterMenu;

    /// <summary>
    /// The system name of the menu item before with need to insert the current one
    /// </summary>
    protected override string BeforeMenuSystemName => CoreSystemHelper.ApolloMenuSystem.BaseBeforeMenu;

    #endregion

}