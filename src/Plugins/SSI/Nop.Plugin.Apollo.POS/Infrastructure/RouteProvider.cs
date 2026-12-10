using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

using Nop.Web.Infrastructure;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Apollo.POS;

public partial class RouteProvider : BaseRouteProvider, IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        //checkout attribute change (AJAX)
        endpointRouteBuilder.MapControllerRoute(name: "MemberCheckoutAttributeChange",
            pattern: "Admin/Member/checkoutattributechange/{isEditable}",
            defaults: new { area = AreaNames.ADMIN, controller = "Member", action = "CheckoutAttributeChange" });

        //checkout attribute change (AJAX)
        endpointRouteBuilder.MapControllerRoute(name: "AdminSelectShippingOption",
            pattern: "Admin/Member/selectshippingoption",
            defaults: new { area = AreaNames.ADMIN, controller = "Member", action = "SelectShippingOption" });

        //estimate shipping (AJAX)
        endpointRouteBuilder.MapControllerRoute(name: "MemberEstimateShipping",
            pattern: "Admin/Member/estimateshipping",
            defaults: new { area = AreaNames.ADMIN, controller = "Member", action = "GetEstimateShipping" });

        //Make Payment
        endpointRouteBuilder.MapControllerRoute(name: "MakePaymentFunction",
            pattern: "Admin/Member/MakePaymentFunction",
            defaults: new { area = AreaNames.ADMIN, controller = "Member", action = "MakePaymentFunction" });

    }

    public int Priority => 100;
}
