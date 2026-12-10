using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Web.Infrastructure;

namespace Nop.Plugin.Apollo.ClubSystem;

public partial class RouteProvider : BaseRouteProvider, IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        var lang = GetLanguageRoutePattern();

        endpointRouteBuilder.MapControllerRoute(
            name: ClubMembershipDefaults.MembershipRequestRouteName,
            pattern: $"{lang}membership-request/",
            defaults: new { controller = "ClubCustomer", action = "MembershipRequest" });

        endpointRouteBuilder.MapControllerRoute(
            name: ApolloClubSystemDefaults.MakePaymentRouteName,
            pattern: $"{lang}makepayment/{{orderId:int}}",
            defaults: new { controller = "MakePayment", action = "Index" });

        endpointRouteBuilder.MapControllerRoute(
            name: "Apollo.MakePayment.SelectMethod",
            pattern: $"{lang}makepayment/{{orderId:int}}/select",
            defaults: new { controller = "MakePayment", action = "SelectMethod" });

        endpointRouteBuilder.MapControllerRoute(
            name: "Apollo.MakePayment.Confirm",
            pattern: $"{lang}makepayment/{{orderId:int}}/confirm",
            defaults: new { controller = "MakePayment", action = "Confirm" });

        endpointRouteBuilder.MapControllerRoute(
            name: "Apollo.FamilyRegistration.AddChild",
            pattern: $"{lang}familyregistration/addchild",
            defaults: new { controller = "FamilyRegistration", action = "AddChild" });

        endpointRouteBuilder.MapControllerRoute(
            name: "Apollo.FamilyRegistration.AddMe",
            pattern: $"{lang}familyregistration/addme",
            defaults: new { controller = "FamilyRegistration", action = "AddMe" });
    }

    public int Priority => 100;
}
