using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

using Nop.Data;
using Nop.Core.Infrastructure;
using Nop.Services.Catalog;
using Nop.Services.Plugins;
using Nop.Services.Seo;
using Nop.Web.Factories;

using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.ActionFilter;

public class ApolloActionFilter : IAsyncActionFilter
{
    public void OnActionExecuted(ActionExecutedContext filterContext)
    {

    }

    public async Task OnActionExecutionAsync(ActionExecutingContext filterContext, ActionExecutionDelegate next)
    {
        bool actioned = false;

        //Confirm database is installed
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        var pluginService = EngineContext.Current.Resolve<IPluginService>();
        var productModelFactory = EngineContext.Current.Resolve<IProductModelFactory>();
        var productService = EngineContext.Current.Resolve<IProductService>();
        var urlRecordService = EngineContext.Current.Resolve<IUrlRecordService>();
        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();
        var apolloReservationSettings = EngineContext.Current.Resolve<ApolloReservationSettings>();

        var plugin = await pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Apollo.Reservation", LoadPluginsMode.InstalledOnly);
        if (plugin != null)
        {
            if (plugin.SystemName == "Apollo.Reservation" && apolloReservationSettings.Enabled)
            {
                var actionDescriptor = filterContext.ActionDescriptor as ControllerActionDescriptor;
                var actionName = actionDescriptor?.ActionName;
                var controllerName = actionDescriptor?.ControllerName;

                if (filterContext.HttpContext.Request.Method == "GET")
                {
                    if (actionName == "ProductDetails" && controllerName == "Product")
                    {
                        var path = string.Empty;

                        if (filterContext.RouteData.Values.TryGetValue("productId", out var productIdObj) && productIdObj is not null)
                        {
                            string? productId = productIdObj.ToString();
                            if (!string.IsNullOrEmpty(productId) && int.TryParse(productId, out int pId) && pId != 0)
                            {
                                var product = await productService.GetProductByIdAsync(pId);
                                if (product != null)
                                {
                                    var seName = await urlRecordService.GetSeNameAsync(product);
                                    if (apolloCoreService.IsAccommodation(product) || 
                                        apolloCoreService.IsCalendarRental(product) || 
                                        apolloCoreService.IsReservationSite(product))
                                    {
                                        actioned = true;
                                        filterContext.Result = new RedirectToRouteResult("Nop.Plugin.Apollo.Front.Accommodation", new { SeName = seName });
                                    }
                                    else if (apolloCoreService.IsAccommodationOptions(product))
                                    {
                                        actioned = true;
                                        filterContext.Result = new RedirectToRouteResult("Nop.Plugin.Apollo.Front.AccommodationOptions", new { SeName = seName });
                                    }
                                    else if (apolloCoreService.IsBooking(product))
                                    {
                                        actioned = true; 
                                        filterContext.Result = new RedirectToRouteResult("Nop.Plugin.Apollo.Front.Booking", new { SeName = seName });
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        if (!actioned)
            await next();
    }

    public int Order => 100;
}

