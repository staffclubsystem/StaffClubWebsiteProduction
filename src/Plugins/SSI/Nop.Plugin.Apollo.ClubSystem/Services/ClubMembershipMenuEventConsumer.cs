using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Plugin.Apollo.ClubSystem.Settings;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class ClubMembershipMenuEventConsumer : IConsumer<AdminMenuCreatedEvent>
{
    private readonly ILocalizationService _localizationService;
    private readonly IPluginService _pluginService;
    private readonly ApolloClubSystemSettings _apolloClubSystemSettings;

    public ClubMembershipMenuEventConsumer(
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

        var customersMenu = eventMessage.RootMenuItem.GetItemBySystemName("Customers");
        if (customersMenu == null)
            return;

        customersMenu.ChildNodes.Add(new AdminMenuItem
        {
            Visible = true,
            SystemName = "ClubMembership.Portal",
            Title = await _localizationService.GetResourceAsync("Admin.ClubMembership.Menu"),
            Url = eventMessage.GetMenuItemUrl("ClubMembershipAdmin", "List"),
            IconClass = "far fa-dot-circle",
            PermissionNames = new List<string> { ClubMembershipDefaults.ManageClubMembershipPermission }
        });
    }
}
