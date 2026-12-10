using Microsoft.AspNetCore.Mvc.Razor;

using Nop.Core;
using Nop.Core.Infrastructure;
using Nop.Services.Plugins;
using Nop.Services.Configuration;
using Nop.Web.Framework;
using Nop.Web.Framework.Themes;

using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.ClubSystem.Settings;

namespace Nop.Plugin.Apollo.ClubSystem.ViewEngine;

public class CustomViewEngine : IViewLocationExpander
{
    public string StoreTheme = "DefaultClean";

    public void PopulateValues(ViewLocationExpanderContext context)
    {
        //no need to add the themeable view locations at all as the administration should not be themeable anyway
        if (context.AreaName?.Equals(AreaNames.ADMIN) ?? false)
            return;

        var settingService = EngineContext.Current.Resolve<ISettingService>();
        var storeContext = EngineContext.Current.Resolve<IStoreContext>();

        StoreTheme = settingService.GetSettingByKeyAsync("storeinformationsettings.defaultstoretheme", "DefaultClean", storeContext.GetCurrentStore().Id, true).Result;

        context.Values[StoreTheme] = EngineContext.Current.Resolve<IThemeContext>().GetWorkingThemeNameAsync().Result;
    }

    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<string> viewLocations)
    {

        var pluginService = EngineContext.Current.Resolve<IPluginService>();
        var plugin = pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Apollo.ClubSystem", LoadPluginsMode.InstalledOnly).Result;
        if (plugin != null && plugin.SystemName == "Apollo.ClubSystem")
        {
            var apolloClubSystemSettings = EngineContext.Current.Resolve<ApolloClubSystemSettings>();
            var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

            //if (apolloClubSystemSettings.TestMode)
            //{
            //    string fullMessage = "Area Name: " + context.AreaName + " Controller Name: " + context.ControllerName + " View Name: " + context.ViewName;
            //    apolloCoreService.ApolloLogAsync(LogLevel.Debug, "Apollo View Expander Actioned", fullMessage).GetAwaiter().GetResult();
            //}

            if (apolloClubSystemSettings.Enabled)
            {
                if (context.AreaName == "Admin")
                {
                }
                else if (context.AreaName == null)
                {
                    // Storefront nopCommerce view overrides belong in Apollo Core
                    // (see PLUGIN-CODE-DECISION.md). Club-only views stay here.
                }
            }
        }

        return viewLocations;
    }
}