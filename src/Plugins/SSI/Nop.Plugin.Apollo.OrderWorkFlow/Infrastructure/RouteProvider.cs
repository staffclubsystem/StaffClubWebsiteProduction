using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Core;
using Nop.Data;
using Nop.Core.Infrastructure;
using Nop.Services.Plugins;
using Nop.Services.Configuration;
using Nop.Web.Framework.Mvc.Routing;

using Nop.Plugin.Apollo.OrderWorkflow.Settings;
using Nop.Web.Infrastructure;

namespace Nop.Plugin.Apollo.OrderWorkflow;

public partial class RouteProvider : BaseRouteProvider, IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        //get language pattern
        //it's not needed to use language pattern in AJAX requests and for actions returning the result directly (e.g. file to download),
        //use it only for URLs of pages that the user can go to
        var lang = GetLanguageRoutePattern();

        string urlPattern = string.Empty;
        var settingService = EngineContext.Current.Resolve<ISettingService>();
        var storeContext = EngineContext.Current.Resolve<IStoreContext>();

        var storeScope = storeContext.GetCurrentStore().Id;
        var orderWorkflowSettings = settingService.LoadSettingAsync<OrderWorkflowSettings>(storeScope).GetAwaiter().GetResult();

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.OrderWorkflow.ProductTypeExtensionSettingsCreateOrUpdate",
            "Plugins/OrderWorkflowProductTypeExtensionSettings/ProductTypeExtensionSettingsCreateOrUpdate",
            new { controller = "OrderWorkflowProductTypeExtensionSettings", action = "ProductTypeExtensionSettingsCreateOrUpdate" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.OrderWorkflow.AddShipment",
            "Plugins/OrderWorkflow/AddShipment",
            new { controller = "OrderWorkflow", action = "AddShipment" });

        endpointRouteBuilder.MapControllerRoute("OrderShipmentDetails",
            "Plugins/OrderWorkflow/shipment/{shipmentId}",
            new { controller = "OrderWorkflow", action = "OrderShipmentDetails" });

    }

    public int Priority
    {
        get { return 100; }
    }
}
