using Microsoft.AspNetCore.Mvc.Razor;

using Nop.Core;
using Nop.Core.Infrastructure;
using Nop.Services.Plugins;
using Nop.Services.Configuration;

using Nop.Web.Framework.Themes;

using Nop.Plugin.Apollo.OrderWorkflow.Settings;
using Nop.Plugin.Apollo.OrderWorkflow.Services;

namespace Nop.Plugin.Apollo.OrderWorkflow.ViewEngine;

public class CustomViewEngine : IViewLocationExpander
{
    public string StoreTheme = "DefaultClean";

    public void PopulateValues(ViewLocationExpanderContext context)
    {
        if (context.AreaName?.Equals("Admin") ?? false) return;

        var settingService = EngineContext.Current.Resolve<ISettingService>();
        var storeContext = EngineContext.Current.Resolve<IStoreContext>();

        StoreTheme = settingService.GetSettingByKeyAsync("storeinformationsettings.defaultstoretheme", "DefaultClean", storeContext.GetCurrentStore().Id, true).Result;

        var themeContext = (IThemeContext)context.ActionContext.HttpContext.RequestServices.GetService(typeof(IThemeContext));
        if (themeContext != null)
            context.Values[StoreTheme] = themeContext.GetWorkingThemeNameAsync().ConfigureAwait(false).ToString();
    }

    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<string> viewLocations)
    {

        var pluginService = EngineContext.Current.Resolve<IPluginService>();
        var orderWorkflowSettings = EngineContext.Current.Resolve<OrderWorkflowSettings>();
        var apolloService = EngineContext.Current.Resolve<IOrderWorkflowService>();

        var plugin = pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>(SystemHelper.OrderWorkflowDefaults.SystemName, LoadPluginsMode.InstalledOnly).Result;
        if (plugin != null)
        {
            if (context.AreaName == "Admin")
            {
                if (context.ControllerName == "Apollo")
                {
                    viewLocations = new[] {
                            $"~/Plugins/SSI.{plugin.SystemName}/Views/{context.ControllerName}/{context.ViewName}.cshtml",
                            $"~/Plugins/SSI.{plugin.SystemName}/Views/{context.ViewName}.cshtml",
                            $"~/Areas/Admin/Views/Product/{context.ViewName}.cshtml",
                            $"~/Areas/Admin/Views/Shared/{context.ViewName}.cshtml"
                        }.Concat(viewLocations);
                }
            }
            else if (context.AreaName == null)
            {
                if (context.ViewName == "_AdminPopupLayout" || context.ViewName == "_AdminScripts")
                {
                    viewLocations = new[] {
                            $"~/Areas/Admin/Views/Shared/{context.ViewName}.cshtml"
                        }.Concat(viewLocations);
                }
                else if (plugin.SystemName == SystemHelper.OrderWorkflowDefaults.SystemName && orderWorkflowSettings.Enabled)
                {
                    if (context.AreaName == null)
                    {
                        #region public side

                        if (!context.Values.TryGetValue(StoreTheme, out string theme))
                            return viewLocations;
                        
                        if (context.ControllerName == "OrderWorkflow" && context.ViewName == "Confirm")
                        {
                            viewLocations = new[] { $"~/Areas/Admin/Views/Shared/Confirm.cshtml" }.Concat(viewLocations);
                        }
                        else if (orderWorkflowSettings.UseCheckoutAttributes &&context.ViewName == "_CheckoutAttributes")
                        {
                            viewLocations = new[] { $"/Plugins/SSI.Apollo.OrderWorkflow/Views/Shared/_CheckoutAttributes.cshtml" }.Concat(viewLocations);
                        }
                        //if (context.ControllerName == "OrderWorkflow" && context.ViewName != string.Empty)
                        //{
                        //    var newViewLocations = new[]
                        //    {
                        //        $"~/Views/Shared/" + context.ViewName + ".cshtml",
                        //        $"~/Views/Product/" + context.ViewName + ".cshtml",
                        //    };

                        //    viewLocations = viewLocations.Concat(newViewLocations);
                        //}

                        #endregion
                    }

                }
            }
        }

        return viewLocations;
    }
}