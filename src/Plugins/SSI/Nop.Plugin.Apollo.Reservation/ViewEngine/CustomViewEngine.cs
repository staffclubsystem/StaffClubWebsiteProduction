using Microsoft.AspNetCore.Mvc.Razor;

using Nop.Core;
using Nop.Core.Infrastructure;
using Nop.Services.Plugins;
using Nop.Services.Configuration;
using Nop.Web.Framework;
using Nop.Web.Framework.Themes;

using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.ViewEngine;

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
        var apolloReservationSettings = EngineContext.Current.Resolve<ApolloReservationSettings>();
        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        var plugin = pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Apollo.Reservation", LoadPluginsMode.InstalledOnly).Result;
        if (plugin != null)
        {
            //if (ApolloReservationSettings.TestMode)
            //{
            //    string fullMessage = "Area Name: " + context.AreaName + " Controller Name: " + context.ControllerName + " View Name: " + context.ViewName;
            //    apolloCoreService.ApolloLogAsync(LogLevel.Debug, "Apollo View Expander Actioned", fullMessage).GetAwaiter().GetResult();
            //}

            if (plugin.SystemName == "Apollo.Reservation" && apolloReservationSettings.Enabled)
            {
                if (context.AreaName == "Admin")
                {
                    if (context.ControllerName == "ApolloReservation" || 
                        context.ControllerName == "AppointmentProductSettingsController" ||
                        context.ControllerName == "AppointmentProductSettingsController")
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
                    if (context.ViewName == "_DisplayApolloProduct" &&
                                (context.ControllerName == "Product" ||
                                 context.ControllerName == "ApolloReservation" ||
                                 context.ControllerName == "ReservationShoppingCart" ||
                                 context.ControllerName == "AccommodationSearch"))
                    {
                        viewLocations = new[] { $"/Plugins/SSI.Apollo.Reservation/Views/FrontView/_DisplayApolloProduct.cshtml" }.Concat(viewLocations);
                    }
                    else if (context.ControllerName == "ReservationShoppingCart" && context.ViewName == "_BookingProducts")
                    {
                        viewLocations = new[] { $"~/Plugins/SSI.Apollo.Reservation/Views/FrontView/_BookingProducts.cshtml" }.Concat(viewLocations);
                    }

                    //if (context.ViewName == "_AdminPopupLayout" || context.ViewName == "_AdminScripts")
                    //{
                    //    viewLocations = new[] {
                    //                $"~/Areas/Admin/Views/Shared/{context.ViewName}.cshtml"
                    //            }.Concat(viewLocations);
                    //}

                    //if (!context.Values.TryGetValue(StoreTheme, out string? theme))
                    //    return viewLocations;

                    //if (context.ViewName == "Cart")
                    //{
                    //    viewLocations = new[] { $"/Views/ShoppingCart/Cart.cshtml" }.Concat(viewLocations);
                    //}
                    //else if (context.ViewName == "_GiftCardBox")
                    //{
                    //    viewLocations = new[] { $"/Views/ShoppingCart/_GiftCardBox.cshtml" }.Concat(viewLocations);
                    //}
                    //else if (context.ControllerName == "ReservationShoppingCart" && context.ViewName == "Components/OrderSummary/Default")
                    //{
                    //    var supportedStoreTheme = apolloCoreService.GetSupportedStoreTheme().GetAwaiter().GetResult();
                    //    viewLocations = new[] { $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Components/OrderSummary/Themes/" + supportedStoreTheme + "/Default.cshtml" }.Concat(viewLocations);
                    //}
                    //else if (context.ViewName == "Components/CustomerNavigation/Default" &&
                    //    (context.ControllerName == "Customer" || context.ControllerName == "Product" ||
                    //    context.ControllerName == "BackInStockSubscription" || context.ControllerName == "Order" ||
                    //    context.ControllerName == "HelpDesk"))
                    //{
                    //    viewLocations = new[] { $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Components/CustomCustomerNavigation/Default.cshtml" }.Concat(viewLocations);
                    //}
                    //else if (context.ViewName == "_ProductAttributes" &&
                    //            (context.ControllerName == "Product" ||
                    //             context.ControllerName == "ApolloReservation" ||
                    //             context.ControllerName == "ReservationShoppingCart" ||
                    //             context.ControllerName == "AccommodationSearch"))
                    //{
                    //    viewLocations = new[] { $"/Plugins/SSI.Apollo.Core/Views/FrontView/_ProductAttributes.cshtml" }.Concat(viewLocations);
                    //}
                    //else if (context.ViewName == "_RentalInfo" &&
                    //            (context.ControllerName == "Product" ||
                    //             context.ControllerName == "ApolloReservation" ||
                    //             context.ControllerName == "CustomShoppingCart" ||
                    //             context.ControllerName == "AccommodationSearch"))
                    //{
                    //    viewLocations = new[] { $"/Plugins/SSI.Apollo.Core/Views/FrontView/_RentalInfo.cshtml" }.Concat(viewLocations);
                    //}
                    //else if (apolloReservationSettings.UseCustomTemplatesAjaxCart && context.ViewName == "_ProductBox") //Todo Add to Integrator
                    //{
                    //    var supportedStoreTheme = apolloCoreService.GetSupportedStoreTheme().GetAwaiter().GetResult();
                    //    viewLocations = new[] { $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/" + supportedStoreTheme + "/_ProductBox.cshtml" }.Concat(viewLocations);
                    //}
                    //else if (context.ViewName == "_AddToCart" &&
                    //            (context.ControllerName == "Product" ||
                    //             context.ControllerName == "ApolloReservation" ||
                    //             context.ControllerName == "CustomShoppingCart" ||
                    //             context.ControllerName == "AccommodationSearch"))
                    //{
                    //    var supportedStoreTheme = apolloCoreService.GetSupportedStoreTheme().GetAwaiter().GetResult();
                    //    viewLocations = new[] { $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/" + supportedStoreTheme + "/_AddToCart.cshtml" }.Concat(viewLocations);
                    //}
                    //else if (context.ViewName == "_AddToWishlist" &&
                    //            (context.ControllerName == "Product" ||
                    //             context.ControllerName == "ApolloReservation" ||
                    //             context.ControllerName == "CustomShoppingCart" ||
                    //             context.ControllerName == "AccommodationSearch"))
                    //{
                    //    var supportedStoreTheme = apolloCoreService.GetSupportedStoreTheme().GetAwaiter().GetResult();
                    //    viewLocations = new[] { $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/" + supportedStoreTheme + "/_AddToWishlist.cshtml" }.Concat(viewLocations);
                    //}
                    //else if (context.ViewName == "_ProductPrice" &&
                    //            (context.ControllerName == "Product" ||
                    //             context.ControllerName == "ApolloReservation" ||
                    //             context.ControllerName == "CustomShoppingCart" ||
                    //             context.ControllerName == "AccommodationSearch"))
                    //{
                    //    viewLocations = new[] { $"/Plugins/SSI.Apollo.Core/Views/FrontView/_ProductPrice.cshtml" }.Concat(viewLocations);
                    //}
                    //else if (context.ViewName == "_GroupedSimple")
                    //{
                    //    viewLocations = new[] { $"/Plugins/SSI.Apollo.Core/Views/FrontView/_GroupedSimple.cshtml" }.Concat(viewLocations);
                    //}
                    //else if ((context.ControllerName == "ApolloReservation" || context.ControllerName == "AccommodationSearch") && context.ViewName != "")
                    //{
                    //    var newViewLocations = new[]
                    //    {
                    //        $"~/Themes/" + StoreTheme + "/Views/Shared/" + context.ViewName + ".cshtml",
                    //        $"~/Themes/" + StoreTheme + "/Views/Product/" + context.ViewName + ".cshtml",
                    //        $"~/Views/Shared/" + context.ViewName + ".cshtml",
                    //        $"~/Views/Product/" + context.ViewName + ".cshtml",
                    //    };

                    //    viewLocations = viewLocations.Concat(newViewLocations);
                    //}
                }
            }
        }

        return viewLocations;
    }
}