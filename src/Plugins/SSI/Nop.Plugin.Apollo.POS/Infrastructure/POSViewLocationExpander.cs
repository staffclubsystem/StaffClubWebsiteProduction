using Microsoft.AspNetCore.Mvc.Razor;

namespace Nop.Plugin.Apollo.POS.Infrastructure;

/// <summary>
/// Resolves the POS menu partial for admin pages opened from the POS menu.
/// </summary>
public sealed class POSViewLocationExpander : IViewLocationExpander
{
    private const string POS_MENU_CONTEXT_KEY = "ApolloPOS.UsePOSMenu";
    private const string POS_MENU_VIEW_LOCATION = "/Plugins/SSI.Apollo.POS/Views/Shared/{0}.cshtml";

    /// <summary>
    /// Query string parameter used to keep navigation inside the POS menu.
    /// </summary>
    public const string POS_MENU_QUERY_PARAMETER = "apolloPosMenu";

    /// <inheritdoc />
    public void PopulateValues(ViewLocationExpanderContext context)
    {
        var queryValue = context.ActionContext.HttpContext.Request.Query[POS_MENU_QUERY_PARAMETER].ToString();
        var usePOSMenu = bool.TryParse(queryValue, out var parsedValue) && parsedValue;

        context.Values[POS_MENU_CONTEXT_KEY] = usePOSMenu.ToString();
    }

    /// <inheritdoc />
    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context,
        IEnumerable<string> viewLocations)
    {
        if (context.Values.TryGetValue(POS_MENU_CONTEXT_KEY, out var usePOSMenu) &&
            bool.TryParse(usePOSMenu, out var parsedValue) &&
            parsedValue &&
            string.Equals(context.ViewName, "Menu", StringComparison.OrdinalIgnoreCase))
        {
            return new[] { POS_MENU_VIEW_LOCATION }.Concat(viewLocations);
        }

        return viewLocations;
    }
}
