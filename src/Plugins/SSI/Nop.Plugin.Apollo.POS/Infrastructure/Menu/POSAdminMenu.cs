using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.WebUtilities;

using Nop.Core;
using Nop.Core.Events;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Menu;

using Nop.Plugin.Apollo.POS.Infrastructure;
using Nop.Plugin.Apollo.POS.Settings;

namespace Nop.Plugin.Apollo.POS.Menu;

/// <summary>
/// Admin menu
/// </summary>
public partial class POSAdminMenu : IPOSAdminMenu
{

    #region Fields

    protected POSAdminMenuItem _baseRootMenuItem;
    protected POSAdminMenuItem _rootItem;

    protected readonly IActionContextAccessor _actionContextAccessor;
    protected readonly IAdminMenu _adminMenu;
    protected readonly IEventPublisher _eventPublisher;
    protected readonly IPermissionService _permissionService;
    protected readonly IUrlHelperFactory _urlHelperFactory;
    protected readonly ApolloPOSSettings _apolloPOSSettings;

    #endregion

    #region Ctor

    /// <summary>
    /// Ctor
    /// </summary>
    public POSAdminMenu(IActionContextAccessor actionContextAccessor,
        IAdminMenu adminMenu,
        IEventPublisher eventPublisher,
        IPermissionService permissionService,
        IUrlHelperFactory urlHelperFactory,
        ApolloPOSSettings apolloPOSSettings)
    {
        _actionContextAccessor = actionContextAccessor;
        _adminMenu = adminMenu;
        _eventPublisher = eventPublisher;
        _permissionService = permissionService;
        _urlHelperFactory = urlHelperFactory;
        _apolloPOSSettings = apolloPOSSettings;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Adds the POS menu context to an internal menu URL.
    /// </summary>
    /// <param name="url">Menu item URL</param>
    /// <returns>The URL with POS menu context</returns>
    protected virtual string AddPOSMenuContext(string url)
    {
        if (string.IsNullOrWhiteSpace(url) ||
            url.StartsWith('#') ||
            Uri.TryCreate(url, UriKind.Absolute, out _) ||
            url.Contains($"{POSViewLocationExpander.POS_MENU_QUERY_PARAMETER}=", StringComparison.OrdinalIgnoreCase))
        {
            return url;
        }

        return QueryHelpers.AddQueryString(url,
            POSViewLocationExpander.POS_MENU_QUERY_PARAMETER,
            bool.TrueString.ToLowerInvariant());
    }

    /// <summary>
    /// Clones a nopCommerce admin menu item into the POS menu model
    /// </summary>
    /// <param name="source">The source admin menu item</param>
    /// <param name="includeChildren">Whether to clone child items recursively</param>
    /// <returns>The cloned POS menu item</returns>
    protected virtual POSAdminMenuItem CloneMenuItem(AdminMenuItem source, bool includeChildren = true)
    {
        return new POSAdminMenuItem
        {
            PermissionNames = source.PermissionNames.ToList(),
            ChildNodes = includeChildren
                ? source.ChildNodes.Select(child => CloneMenuItem(child)).ToList()
                : new List<POSAdminMenuItem>(),
            IconClass = source.IconClass,
            Visible = source.Visible,
            OpenUrlInNewTab = source.OpenUrlInNewTab,
            SystemName = source.SystemName,
            Title = source.Title,
            Url = source.Url
        };
    }

    /// <summary>
    /// Fills the base root menu item from selected items in the nopCommerce admin menu
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task FillBaseRootAsync()
    {
        if (_baseRootMenuItem != null)
            return;

        var adminRoot = await _adminMenu.GetRootNodeAsync();
        var childNodes = new List<POSAdminMenuItem>();

        var dashboard = adminRoot.GetItemBySystemName("Dashboard");
        if (dashboard != null)
        {
            dashboard.Visible = true;
            childNodes.Add(CloneMenuItem(dashboard));
        }

        var posMenu = adminRoot.GetItemBySystemName("Nop.Plugin.Apollo.POS.Desktop");
        if (posMenu != null)
        {
            posMenu.Visible = true;
            childNodes.Add(CloneMenuItem(posMenu));
        }

        var reservedSystemNames = new HashSet<string>(StringComparer.Ordinal)
        {
            adminRoot.SystemName,
            "Dashboard",
            "Reports",
            "Help",
            "Nop.Plugin.Apollo.POS.Menu"
        };

        foreach (var import in POSMenuImportSerializer.Deserialize(
                     string.IsNullOrWhiteSpace(_apolloPOSSettings.ImportedAdminMenuItemsJson)
                         ? ApolloPOSSettings.DefaultImportedAdminMenuItemsJson
                         : _apolloPOSSettings.ImportedAdminMenuItemsJson))
        {
            if (reservedSystemNames.Contains(import.MenuSystemName))
                continue;

            var importedMenu = adminRoot.GetItemBySystemName(import.MenuSystemName);
            if (importedMenu == null || childNodes.Any(node => node.ContainsSystemName(importedMenu.SystemName)))
                continue;

            childNodes.Add(CloneMenuItem(importedMenu, import.IncludeChildren));
        }

        _baseRootMenuItem = new POSAdminMenuItem
        {
            SystemName = adminRoot.SystemName,
            Title = adminRoot.Title,
            Url = adminRoot.Url,
            ChildNodes = childNodes
        };

        var reports = adminRoot.GetItemBySystemName("Reports");
        if (reports != null)
        {
            var posReports = CloneMenuItem(reports, includeChildren: false);

            foreach (var reportSystemName in new[] { "Sales summary", "Low stock" })
            {
                var report = reports.GetItemBySystemName(reportSystemName);
                if (report != null)
                    posReports.ChildNodes.Add(CloneMenuItem(report));
            }

            if (posReports.ChildNodes.Any())
                childNodes.Add(posReports);
        }

        var help = adminRoot.GetItemBySystemName("Help");
        if (help != null)
            childNodes.Add(CloneMenuItem(help));
    }

    /// <summary>
    /// Loads admin menu
    /// </summary>
    /// <param name="showHidden">A value indicating whether to show hidden records (Visible == false)</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the root menu item for admin menu
    /// </returns>
    protected virtual async Task<POSAdminMenuItem> LoadMenuAsync(bool showHidden)
    {
        await FillBaseRootAsync();

        POSAdminMenuItem cloneMenuItem(POSAdminMenuItem item)
        {
            return new POSAdminMenuItem
            {
                PermissionNames = item.PermissionNames,
                ChildNodes = item.ChildNodes.Select(cloneMenuItem).ToList(),
                IconClass = item.IconClass,
                Visible = item.Visible,
                OpenUrlInNewTab = item.OpenUrlInNewTab,
                SystemName = item.SystemName,
                Title = item.Title,
                Url = item.Url
            };
        }

        var root = cloneMenuItem(_baseRootMenuItem);

        await _eventPublisher.PublishAsync(new POSAdminMenuCreatedEvent(this, root));

        async ValueTask<bool> authorizePermission(string permissionName) => await _permissionService.AuthorizeAsync(permissionName.Trim());

        async Task checkPermissions(POSAdminMenuItem menuItem, POSAdminMenuItem rootItem = null)
        {
            var permissions = (menuItem.PermissionNames.Any() ? menuItem.PermissionNames : (rootItem?.PermissionNames ?? new List<string>())).Distinct().Where(p => !string.IsNullOrEmpty(p)).ToList();

            if (permissions.Any())
                menuItem.Visible = menuItem.ChildNodes.Any() ? await permissions.AnyAwaitAsync(authorizePermission) : await permissions.AllAwaitAsync(authorizePermission);

            foreach (var childNode in menuItem.ChildNodes)
                await checkPermissions(childNode, menuItem);
        }

        await checkPermissions(root);

        if (showHidden)
            return root;

        void checkVisible(POSAdminMenuItem menuItem)
        {
            if (!menuItem.ChildNodes.Any())
            {
                menuItem.Visible = menuItem.Visible && !string.IsNullOrEmpty(menuItem.Url);

                return;
            }

            foreach (var childNode in menuItem.ChildNodes)
                checkVisible(childNode);

            menuItem.Visible = menuItem.ChildNodes.Any(n => n.Visible);
        }

        checkVisible(root);

        return root;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets the root node
    /// </summary>
    /// <param name="showHidden">A value indicating whether to show hidden records (Visible == false)</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the root menu item
    /// </returns>
    public async Task<POSAdminMenuItem> GetRootNodeAsync(bool showHidden = false)
    {
        if (_rootItem != null)
            return _rootItem;

        _rootItem = await LoadMenuAsync(showHidden);

        var urlHelper = _urlHelperFactory.GetUrlHelper(_actionContextAccessor.ActionContext ?? throw new ArgumentNullException(nameof(_actionContextAccessor.ActionContext)));

        void transformUrl(POSAdminMenuItem node)
        {
            if (node.Url?.StartsWith("~/", StringComparison.Ordinal) ?? false)
                node.Url = urlHelper.Content(node.Url);

            //Dashboard intentionally opens in the standard nopCommerce admin menu
            if (!node.SystemName.Equals("Dashboard", StringComparison.Ordinal))
                node.Url = AddPOSMenuContext(node.Url);

            foreach (var childNode in node.ChildNodes)
                transformUrl(childNode);
        }

        transformUrl(_rootItem);

        return _rootItem;
    }

    /// <summary>
    /// Generates an admin menu item URL 
    /// </summary>
    /// <param name="controllerName">The name of the controller</param>
    /// <param name="actionName">The name of the action method</param>
    /// <returns>Menu item URL</returns>
    public string GetMenuItemUrl(string controllerName, string actionName)
    {
        if (string.IsNullOrEmpty(controllerName) || string.IsNullOrEmpty(actionName))
            return null;

        var urlHelper = _urlHelperFactory.GetUrlHelper(_actionContextAccessor.ActionContext ?? throw new ArgumentNullException(nameof(_actionContextAccessor.ActionContext)));

        return urlHelper.Action(actionName, controllerName, new RouteValueDictionary { { "area", AreaNames.ADMIN } }, null, null);
    }

    #endregion

}