using Microsoft.AspNetCore.Http;

using Nop.Core;
using Nop.Services.Common;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;
using Nop.Plugin.Apollo.OrderWorkflow.Services;

using static Nop.Plugin.Apollo.OrderWorkflow.SystemHelper;

namespace Nop.Plugin.Apollo.OrderWorkflow.Infrastructure;

/// <summary>
/// Represents the plugin event consumer
/// </summary>
public class AdminMenuEventConsumer : BaseAdminMenuCreatedEventConsumer
{

    #region Fields

    protected readonly IAdminMenu _adminMenu;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly ILocalizationService _localizationService;
    protected readonly IShipmentService _shipmentService;
    protected readonly IPermissionService _permissionService;
    protected readonly IWorkContext _workContext;
    protected readonly IOrderWorkflowService _orderWorkflowService;
    protected readonly OrderWorkflowSettings _orderWorkflowSettings;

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
        IOrderWorkflowService orderWorkflowService,
        OrderWorkflowSettings orderWorkflowSettings) : base(pluginManager)
    {
        _adminMenu = adminMenu;
        _genericAttributeService = genericAttributeService;
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _shipmentService = shipmentService;
        _permissionService = permissionService;
        _workContext = workContext;
        _orderWorkflowService = orderWorkflowService;
        _orderWorkflowSettings = orderWorkflowSettings;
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
        return await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate) || 
               await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage);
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
    // In method GetAdminMenuItemAsync, ensure a non-null AdminMenuItem is always returned
    protected override async Task<AdminMenuItem> GetAdminMenuItemAsync(IPlugin plugin)
    {
        var descriptor = plugin.PluginDescriptor;

        var mainMenuItem = new ApolloCoreAdminMenuItem();
        ApolloCoreAdminMenuItem orderWorkflowSales = null;
        ApolloCoreAdminMenuItem familyEventsSales = null;
        ApolloCoreAdminMenuItem reservationSales = null;
        ApolloCoreAdminMenuItem orderWorkflowProcess = null;
        ApolloCoreAdminMenuItem orderWorkflowDelivery = null;
        ApolloCoreAdminMenuItem configureSystem = null;
        ApolloCoreAdminMenuItem manageSystem = null;

        var vendor = await _workContext.GetCurrentVendorAsync();

        var lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Menu");
        if (lrs != null)
        {
            mainMenuItem.SystemName = "Nop.Plugin.Apollo.OrderWorkflow.Menu";
            mainMenuItem.Title = lrs;
            mainMenuItem.IconClass = "far fa-calendar-days";
            mainMenuItem.Visible = true;

            if (_orderWorkflowSettings.Enabled && await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
            {
                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.OrderWorkflowSales");
                if (lrs != null)
                {
                    orderWorkflowSales = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.OrderWorkflow.OrderWorkflowSales",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("OrderWorkflow", "OrderWorkflowSales"),
                        Visible = true,
                        IconClass = "fa fa-genderless",
                    };
                }

                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.FamilyEventsSales");
                if (lrs != null)
                {
                    familyEventsSales = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.OrderWorkflow.FamilyEventsSales",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("OrderWorkflow", "FamilyEventsSales"),
                        Visible = true,
                        IconClass = "fa fa-genderless",
                    };
                }

                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.ReservationSales");
                if (lrs != null)
                {
                    reservationSales = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.OrderWorkflow.ReservationSales",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("OrderWorkflow", "ReservationSales"),
                        Visible = true,
                        IconClass = "fa fa-genderless",
                    };
                }

                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.OrderWorkflowProcess");
                if (lrs != null)
                {
                    orderWorkflowProcess = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.OrderWorkflow.OrderWorkflowProcess",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("OrderWorkflow", "OrderWorkflowProcess"),
                        Visible = true,
                        IconClass = "fa fa-genderless",
                    };
                }

                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.OrderWorkflowDelivery");
                if (lrs != null)
                {
                    orderWorkflowDelivery = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.OrderWorkflow.OrderWorkflowDelivery",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("OrderWorkflow", "OrderWorkflowDelivery"),
                        Visible = true,
                        IconClass = "fa fa-genderless",
                    };
                }

                if (await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
                {
                    lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Manage");
                    if (lrs != null)
                    {
                        manageSystem = new ApolloCoreAdminMenuItem()
                        {
                            SystemName = "Nop.Plugin.Apollo.OrderWorkflow.Manage",
                            Title = lrs,
                            Url = _adminMenu.GetMenuItemUrl("OrderWorkflow", "OrderWorkflowManage"),
                            Visible = true,
                            IconClass = "fa fa-genderless",
                        };
                    }
                }

                if (orderWorkflowSales != null)
                    mainMenuItem.ChildNodes.Add(orderWorkflowSales);

                if (familyEventsSales != null)
                    mainMenuItem.ChildNodes.Add(familyEventsSales);

                if (reservationSales != null)
                    mainMenuItem.ChildNodes.Add(reservationSales);

                if (orderWorkflowProcess != null)
                    mainMenuItem.ChildNodes.Add(orderWorkflowProcess);

                if (orderWorkflowDelivery != null)
                    mainMenuItem.ChildNodes.Add(orderWorkflowDelivery);

                if (manageSystem != null)
                    mainMenuItem.ChildNodes.Add(manageSystem);
            }

            if (await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS) && vendor == null)
            {
                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Configure");
                if (lrs != null)
                {
                    configureSystem = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.OrderWorkflow.Configure",
                        Title = lrs,
                        Url = _adminMenu.GetMenuItemUrl("OrderWorkflow", "Configure"),
                        Visible = true,
                        IconClass = "fa fa-genderless",
                    };
                }

                if (configureSystem != null)
                    mainMenuItem.ChildNodes.Add(configureSystem);
            }
        }

        // Ensure a non-null AdminMenuItem is always returned
        return mainMenuItem;
    }    /// <summary>

    #endregion

    #region Properties

    /// <summary>
    /// Gets the plugin system name
    /// </summary>
    protected override string PluginSystemName => OrderWorkflowDefaults.SystemName;

    /// <summary>
    /// Menu item insertion type
    /// </summary>
    protected override MenuItemInsertType InsertType => MenuItemInsertType.TryAfterThanBefore;

    /// <summary>
    /// The system name of the menu item after with need to insert the current one
    /// </summary>
    protected override string AfterMenuSystemName => CoreSystemHelper.ApolloMenuSystem.FirstMenu;

    /// <summary>
    /// The system name of the menu item before with need to insert the current one
    /// </summary>
    protected override string BeforeMenuSystemName => CoreSystemHelper.ApolloMenuSystem.BaseBeforeMenu;

    #endregion

}