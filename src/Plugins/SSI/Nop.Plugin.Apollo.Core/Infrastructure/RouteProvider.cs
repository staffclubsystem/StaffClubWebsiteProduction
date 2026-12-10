using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Core;
using Nop.Core.Http;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Configuration;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Web.Infrastructure;

namespace Nop.Plugin.Apollo.Core;

public partial class RouteProvider : BaseRouteProvider, IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        //get language pattern
        //it's not needed to use language pattern in AJAX requests and for actions returning the result directly (e.g. file to download),
        //use it only for URLs of pages that the user can go to
        var lang = GetLanguageRoutePattern();

        var settingService = EngineContext.Current.Resolve<ISettingService>();
        var storeContext = EngineContext.Current.Resolve<IStoreContext>();

        var storeScope =  storeContext.GetCurrentStore().Id;         
        var apolloCoreSettings = settingService.LoadSettingAsync<ApolloCoreSettings>(storeScope).GetAwaiter().GetResult();

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.ConvertCurrencyToCurrentStore", 
            "ConvertCurrencyToCurrentStore",
            new { controller = "ApolloCore", action = "ConvertCurrencyToCurrentStore" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.FormatCurrencyForCurrentStore", 
            "FormatCurrencyForCurrentStore",
            new { controller = "ApolloCore", action = "FormatCurrencyForCurrentStore" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.CustomerCalendar", 
            "Plugins/Apollo/CustomerCalendar",
            new { controller = "CustomCustomer", action = "CustomerCalendar" });

        endpointRouteBuilder.MapControllerRoute(name: "Nop.Plugin.Apollo.Core.CustomerCalendar",
            pattern: $"{lang}/Plugins/Apollo/CustomerCalendar",
            defaults: new { controller = "CustomCustomer", action = "CustomerCalendar" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.GoToCustomerOrder", 
            "CustomCustomer/GoToCustomerOrder",
            new { controller = "CustomCustomer", action = "GoToCustomerOrder" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.GetCustomerCalendarLocale", 
            "GetCustomerCalendarLocale",
            new { controller = "CustomCustomer", action = "GetCustomerCalendarLocale" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.ShoppingCart", 
            "cart/",
            new { controller = "CustomShoppingCart", action = "Cart" });

        endpointRouteBuilder.MapControllerRoute("AddAssociatedProductsToCart",
            "addassociatedproductstocart/details/{productId:min(0)}/{shoppingCartTypeId:min(0)}",
            new { controller = "CustomShoppingCart", action = "AddAssociatedProductsToCart" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.ProductTypeExtensionSettingsCreateOrUpdate",
            "Plugins/ProductTypeExtensionSettings/ProductTypeExtensionSettingsCreateOrUpdate",
            new { controller = "ProductTypeExtensionSettings", action = "ProductTypeExtensionSettingsCreateOrUpdate", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.Campaign.LoadTemplate",
            "Admin/Campaign/LoadTemplate",
            new { controller = "CustomCampaign", action = "LoadTemplate", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.Campaign.Build",
            "Admin/Campaign/Build",
            new { controller = "CustomCampaign", action = "Build", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.Campaign.SendTestEmail",
            "Admin/Campaign/SendTestEmail",
            new { controller = "CustomCampaign", action = "SendTestEmail", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.Campaign.SendMassEmail",
            "Admin/Campaign/SendMassEmail",
            new { controller = "CustomCampaign", action = "SendMassEmail", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.Campaign.Display",
            "Admin/Campaign/Display/{id:int}",
            new { controller = "CustomCampaign", action = "Display", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.Campaign.DisplayContent",
            "Admin/Campaign/DisplayContent/{id:int}",
            new { controller = "CustomCampaign", action = "DisplayContent", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.QueuedEmail.Display",
            "Admin/QueuedEmail/Display/{id:int}",
            new { controller = "QueuedEmailPreview", action = "Display", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.QueuedEmail.DisplayContent",
            "Admin/QueuedEmail/DisplayContent/{id:int}",
            new { controller = "QueuedEmailPreview", action = "DisplayContent", area = AreaNames.ADMIN });

        // Override Nop CancelOrder (non-virtual): redirect after soft-delete must not go to deleted order details.
        endpointRouteBuilder.MapControllerRoute(name: NopRouteNames.Standard.CANCEL_ORDER,
            pattern: $"{lang}/orderdetails/cancelorder/{{orderId}}",
            defaults: new { controller = "CustomOrder", action = "CancelOrder" });
    }

    public int Priority
    {
        get { return -1; }
    }
}
