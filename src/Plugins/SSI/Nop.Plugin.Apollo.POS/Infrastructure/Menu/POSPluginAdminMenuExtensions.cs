using Nop.Services.Plugins;

namespace Nop.Plugin.Apollo.POS.Menu;

public static partial class PluginAdminMenuExtensions
{
    public static POSAdminMenuItem GetAdminMenuItem(this IPlugin plugin, string iconClass = "far fa-dot-circle")
    {
        if (plugin != null)
        {
            var description = plugin.PluginDescriptor;

            if (description == null)
                return new POSAdminMenuItem { Visible = false };

            var url = plugin.GetConfigurationPageUrl();
            if (url == null)
                return new POSAdminMenuItem { Visible = false };

            return new POSAdminMenuItem
            {
                SystemName = description.SystemName,
                Title = description.FriendlyName,
                IconClass = iconClass,
                Url = url
            };
        }

        return new POSAdminMenuItem { Visible = false };
    }
}
