using Nop.Plugin.Apollo.ClubSystem.Settings;
using Nop.Plugin.Apollo.Core.Infrastructure;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class EVoucherMenuEventConsumer : IConsumer<AdminMenuCreatedEvent>
{
    private readonly ILocalizationService _localizationService;
    private readonly IPluginService _pluginService;
    private readonly ApolloClubSystemSettings _apolloClubSystemSettings;

    public EVoucherMenuEventConsumer(
        ILocalizationService localizationService,
        IPluginService pluginService,
        ApolloClubSystemSettings apolloClubSystemSettings)
    {
        _localizationService = localizationService;
        _pluginService = pluginService;
        _apolloClubSystemSettings = apolloClubSystemSettings;
    }

    public async Task HandleEventAsync(AdminMenuCreatedEvent eventMessage)
    {
        var plugin = await _pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Apollo.ClubSystem");
        if (plugin == null || !_apolloClubSystemSettings.Enabled)
            return;

        var catalogMenu = eventMessage.RootMenuItem.GetItemBySystemName("Catalog");
        if (catalogMenu == null)
            return;

        catalogMenu.ChildNodes.Add(new AdminMenuItem
        {
            Visible = true,
            SystemName = EVoucherDefaults.MenuSystemName,
            Title = await _localizationService.GetResourceAsync("Admin.EVoucher.Menu"),
            Url = eventMessage.GetMenuItemUrl("EVoucher", "List"),
            IconClass = "far fa-dot-circle",
            PermissionNames = new List<string> { EVoucherDefaults.ManageEVouchersPermission }
        });
    }
}
