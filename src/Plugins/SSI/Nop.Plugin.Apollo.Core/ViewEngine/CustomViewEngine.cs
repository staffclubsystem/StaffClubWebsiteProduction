using Microsoft.AspNetCore.Mvc.Razor;

using Nop.Core;
using Nop.Core.Infrastructure;
using Nop.Services.Plugins;
using Nop.Services.Configuration;
using Nop.Web.Framework;
using Nop.Web.Framework.Themes;

using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Core.ViewEngine;

public class CustomViewEngine : IViewLocationExpander
{
    private const string StoreThemeKey = "Apollo.Core.StoreTheme";
    private const string WorkingThemeKey = "Apollo.Core.WorkingTheme";

    public void PopulateValues(ViewLocationExpanderContext context)
    {
        //no need to add the themeable view locations at all as the administration should not be themeable anyway
        if (context.AreaName?.Equals(AreaNames.ADMIN) ?? false)
            return;

        var settingService = EngineContext.Current.Resolve<ISettingService>();
        var storeContext = EngineContext.Current.Resolve<IStoreContext>();

        var storeTheme = settingService
            .GetSettingByKeyAsync("storeinformationsettings.defaultstoretheme", "DefaultClean", storeContext.GetCurrentStore().Id, true)
            .Result;
        var workingTheme = EngineContext.Current.Resolve<IThemeContext>().GetWorkingThemeNameAsync().Result;

        context.Values[StoreThemeKey] = NormalizeTheme(storeTheme, "DefaultClean");
        context.Values[WorkingThemeKey] = NormalizeTheme(workingTheme, context.Values[StoreThemeKey]);
    }

    public IEnumerable<string> ExpandViewLocations(ViewLocationExpanderContext context, IEnumerable<string> viewLocations)
    {

        var pluginService = EngineContext.Current.Resolve<IPluginService>();
        var apolloCoreSettings = EngineContext.Current.Resolve<ApolloCoreSettings>();
        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        var plugin = pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Apollo.Core", LoadPluginsMode.InstalledOnly).Result;
        if (plugin != null)
        {
            if (plugin.SystemName == "Apollo.Core" && apolloCoreSettings.Enabled)
            {
                //if (apolloCoreSettings.TestMode)
                //{
                //    string fullMessage = "Area Name: " + context.AreaName + " Controller Name: " + context.ControllerName + " View Name: " + context.ViewName;
                //    apolloCoreService.ApolloLogAsync(LogLevel.Debug, "Apollo View Expander Actioned", fullMessage).GetAwaiter().GetResult();
                //}

                var supportedStoreTheme = apolloCoreService.GetSupportedStoreTheme().GetAwaiter().GetResult();

                if (context.AreaName == "Admin")
                {
                    if (context.ControllerName == "ApolloCore" || context.ControllerName == "ProductTypeExtensionSettingsController" || 
                        context.ControllerName == "Product" || context.ControllerName == "Order" || 
                        context.ControllerName == "RecurringPayment" || context.ControllerName == "CustomerRole" ||
                        context.ControllerName == "ApolloCustomerRole" || context.ControllerName == "CustomOrder" || 
                        context.ControllerName == "Campaign" || context.ControllerName == "QueuedEmail")
                    {
                        if (context.ControllerName == "CustomOrder")
                        {
                            viewLocations = new[] {
                                $"~/Plugins/SSI.{plugin.SystemName}/Areas/Admin/Views/Order/{context.ViewName}.cshtml",
                                $"~/Plugins/SSI.{plugin.SystemName}/Areas/Admin/Views/{context.ViewName}.cshtml",
                                $"~/Plugins/SSI.{plugin.SystemName}/Views/{context.ControllerName}/{context.ViewName}.cshtml",
                                $"~/Plugins/SSI.{plugin.SystemName}/Views/{context.ViewName}.cshtml",
                                $"~/Areas/Admin/Views/{context.ControllerName}/{context.ViewName}.cshtml",
                                $"~/Areas/Admin/Views/Shared/{context.ViewName}.cshtml"
                            }.Concat(viewLocations);
                        }
                        else
                        {
                            viewLocations = new[] {
                                $"~/Plugins/SSI.{plugin.SystemName}/Areas/Admin/Views/{context.ControllerName}/{context.ViewName}.cshtml",
                                $"~/Plugins/SSI.{plugin.SystemName}/Areas/Admin/Views/{context.ViewName}.cshtml",
                                $"~/Plugins/SSI.{plugin.SystemName}/Views/{context.ControllerName}/{context.ViewName}.cshtml",
                                $"~/Plugins/SSI.{plugin.SystemName}/Views/{context.ViewName}.cshtml",
                                $"~/Areas/Admin/Views/{context.ControllerName}/{context.ViewName}.cshtml",
                                $"~/Areas/Admin/Views/Shared/{context.ViewName}.cshtml"
                            }.Concat(viewLocations);
                        }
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

                    context.Values.TryGetValue(WorkingThemeKey, out var theme);
                    context.Values.TryGetValue(StoreThemeKey, out var configuredStoreTheme);

                    theme = NormalizeTheme(theme, string.Empty);
                    configuredStoreTheme = NormalizeTheme(configuredStoreTheme, supportedStoreTheme);

                    if (context.ControllerName == "CustomShoppingCart" && context.ViewName == "_CheckoutAttributes")
                    {
                        viewLocations = new[] { $"/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/_CheckoutAttributes.cshtml" }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "Cart")
                    {
                        var cartTheme = theme;
                        if (string.IsNullOrEmpty(cartTheme))
                            cartTheme = supportedStoreTheme;

                        viewLocations = new[]
                        {
                            $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/{cartTheme}/ShoppingCart/Cart.cshtml"
                        }.Concat(viewLocations);
                    }
                    else if ((context.ControllerName == "Order" || context.ControllerName == "CustomOrder") &&
                             context.ViewName == "CustomerOrders")
                    {
                        var ordersTheme = theme;
                        if (string.IsNullOrEmpty(ordersTheme))
                            ordersTheme = supportedStoreTheme;

                        viewLocations = new[]
                        {
                            $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/{ordersTheme}/Order/CustomerOrders.cshtml"
                        }.Concat(viewLocations);
                    }
                    else if (context.ControllerName == "Order" && context.ViewName == "Details")
                    {
                        var detailsTheme = theme;
                        if (string.IsNullOrEmpty(detailsTheme))
                            detailsTheme = supportedStoreTheme;

                        viewLocations = new[]
                        {
                            $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/{detailsTheme}/Order/Details.cshtml"
                        }.Concat(viewLocations);
                    }
                    else if ((context.ControllerName == "Customer" || context.ControllerName == "ClubCustomer") &&
                        (context.ViewName == "Login" || context.ViewName == "PasswordRecovery" || 
                         context.ViewName == "PasswordRecoveryConfirm" || context.ViewName == "AccountActivation" || 
                         context.ViewName == "Info" || context.ViewName == "MultiFactorAuthentication"))
                    {
                        var clubPlugin = pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Apollo.ClubSystem", LoadPluginsMode.InstalledOnly).Result;
                        var clubSettingService = EngineContext.Current.Resolve<ISettingService>();
                        var clubStoreContext = EngineContext.Current.Resolve<IStoreContext>();
                        var clubEnabled = clubSettingService.GetSettingByKeyAsync("apolloclubsystemsettings.enabled", false, clubStoreContext.GetCurrentStore().Id, true).Result;
                        if (clubPlugin != null && clubEnabled)
                        {
                            viewLocations = new[]
                            {
                                $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/{supportedStoreTheme}/Customer/{context.ViewName}.cshtml"
                            }.Concat(viewLocations);
                        }
                    }
                    else if (context.ViewName == "_GiftCardBox")
                    {
                        viewLocations = new[] { $"/Views/ShoppingCart/_GiftCardBox.cshtml" }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "Components/OrderSummary/Default")
                    {
                        var orderSummaryTheme = theme;
                        if (string.IsNullOrEmpty(orderSummaryTheme))
                            orderSummaryTheme = supportedStoreTheme;

                        viewLocations = new[]
                        {
                            $"/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Components/OrderSummary/Themes/{orderSummaryTheme}/Default.cshtml"
                        }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "Components/AdvanceCartFlyoutShoppingCart/Default")
                    {
                        var flyoutTheme = theme;
                        if (string.IsNullOrEmpty(flyoutTheme))
                            flyoutTheme = supportedStoreTheme;

                        var pluginViewPath = $"/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Components/AdvanceCartFlyoutShoppingCart/Themes/{flyoutTheme}/Default.cshtml";

                        viewLocations = new[] { pluginViewPath }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "Components/CustomerNavigation/Default" && 
                        (context.ControllerName == "Customer" || context.ControllerName == "Product" ||
                        context.ControllerName == "BackInStockSubscription" || context.ControllerName == "Order" ||
                        context.ControllerName == "HelpDesk"))
                    {
                        viewLocations = new[] { $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Components/CustomCustomerNavigation/Default.cshtml" }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "_ProductAttributes" &&
                                (context.ControllerName == "Product" ||
                                 context.ControllerName == "ApolloReservation" ||
                                 context.ControllerName == "CustomShoppingCart" ||
                                 context.ControllerName == "AccommodationSearch"))
                    {
                        viewLocations = new[] { $"/Plugins/SSI.Apollo.Core/Views/FrontView/_ProductAttributes.cshtml" }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "_RentalInfo" &&
                                (context.ControllerName == "Product" ||
                                 context.ControllerName == "ApolloReservation" ||
                                 context.ControllerName == "CustomShoppingCart" ||
                                 context.ControllerName == "AccommodationSearch"))
                    {
                        viewLocations = new[] { $"/Plugins/SSI.Apollo.Core/Views/FrontView/_RentalInfo.cshtml" }.Concat(viewLocations);
                    }
                    else if (apolloCoreSettings.UseCustomTemplatesAjaxCart && context.ViewName == "_ProductBox") //Todo Add to Integrator
                    {
                        viewLocations = new[] { $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/" + supportedStoreTheme + "/_ProductBox.cshtml" }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "_AddToCart" &&
                                (context.ControllerName == "Product" ||
                                 context.ControllerName == "ApolloReservation" ||
                                 context.ControllerName == "CustomShoppingCart" ||
                                 context.ControllerName == "AccommodationSearch"))
                    {
                        viewLocations = new[] { $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/" + supportedStoreTheme + "/_AddToCart.cshtml" }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "_AddToWishlist" &&
                                (context.ControllerName == "Product" ||
                                 context.ControllerName == "ApolloReservation" ||
                                 context.ControllerName == "CustomShoppingCart" ||
                                 context.ControllerName == "AccommodationSearch"))
                    {
                        viewLocations = new[] { $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/" + supportedStoreTheme + "/_AddToWishlist.cshtml" }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "_ProductPrice" &&
                                (context.ControllerName == "Product" ||
                                 context.ControllerName == "ApolloReservation" ||
                                 context.ControllerName == "CustomShoppingCart" ||
                                 context.ControllerName == "AccommodationSearch"))
                    {
                        viewLocations = new[] { $"/Plugins/SSI.Apollo.Core/Views/FrontView/_ProductPrice.cshtml" }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "ProductTemplate.VariantsInGridOrMultiTicket"
                             || context.ViewName == "ProductTemplate.FamilyEvent"
                             || context.ViewName == "_MultiVariantSelect"
                             || context.ViewName == "_MultiVariantQuantity"
                             || context.ViewName == "_MultiVariantAddToCart")
                    {
                        viewLocations = new[] { $"~/Plugins/SSI.Apollo.Core/Views/FrontView/Shared/Themes/" + supportedStoreTheme + $"/{context.ViewName}.cshtml" }.Concat(viewLocations);
                    }
                    else if (context.ViewName == "_GroupedSimple")
                    {
                        viewLocations = new[] { $"/Plugins/SSI.Apollo.Core/Views/FrontView/_GroupedSimple.cshtml" }.Concat(viewLocations);
                    }
                    else if ((context.ControllerName == "ApolloReservation" || context.ControllerName == "AccommodationSearch") && context.ViewName != "")
                    {
                        var newViewLocations = new[]
                        {
                            $"~/Themes/" + configuredStoreTheme + "/Views/Shared/" + context.ViewName + ".cshtml",
                            $"~/Themes/" + configuredStoreTheme + "/Views/Product/" + context.ViewName + ".cshtml",
                            $"~/Views/Shared/" + context.ViewName + ".cshtml",
                            $"~/Views/Product/" + context.ViewName + ".cshtml",
                        };

                        viewLocations = viewLocations.Concat(newViewLocations);
                    }
                }
            }
        }

        return viewLocations;
    }

    private static string NormalizeTheme(string? theme, string fallbackTheme)
    {
        if (string.IsNullOrWhiteSpace(theme))
            return fallbackTheme;

        // Guard against async type names accidentally flowing into path interpolation.
        if (theme.Contains("System.Runtime.CompilerServices", StringComparison.OrdinalIgnoreCase) ||
            theme.Contains("ConfiguredTaskAwaitable", StringComparison.OrdinalIgnoreCase) ||
            theme.Contains('`'))
            return fallbackTheme;

        return theme;
    }
}
