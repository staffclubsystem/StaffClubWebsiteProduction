using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Apollo.POS.Menu;

/// <summary>
/// Represents an event that occurs after admin menu created
/// </summary>
public partial class POSAdminMenuCreatedEvent : BasePOSMenuItemCreatedEvent
{
    #region Ctor

    /// <summary>
    /// Ctor
    /// </summary>
    /// <param name="adminMenu">Admin menu</param>
    /// <param name="rootMenuItem">Root menu item</param>
    public POSAdminMenuCreatedEvent(IPOSAdminMenu adminMenu, POSAdminMenuItem rootMenuItem) : base(adminMenu)
    {
        RootMenuItem = rootMenuItem;
    }

    #endregion

    #region Properties

    /// <summary>
    /// Gets a root menu item
    /// </summary>
    public POSAdminMenuItem RootMenuItem { get; protected set; }

    #endregion
}