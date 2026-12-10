namespace Nop.Plugin.Apollo.POS.Menu;

/// <summary>
/// Represents the base event that occurs after admin menu item create
/// </summary>
public abstract partial class BasePOSMenuItemCreatedEvent
{
    protected readonly IPOSAdminMenu _adminMenu;

    protected BasePOSMenuItemCreatedEvent(IPOSAdminMenu adminMenu)
    {
        _adminMenu = adminMenu;
    }

    /// <summary>
    /// Generates an admin menu item URL 
    /// </summary>
    /// <param name="controllerName">The name of the controller</param>
    /// <param name="actionName">The name of the action method</param>
    public virtual string GetMenuItemUrl(string controllerName, string actionName)
    {
        return _adminMenu.GetMenuItemUrl(controllerName, actionName);
    }
}
