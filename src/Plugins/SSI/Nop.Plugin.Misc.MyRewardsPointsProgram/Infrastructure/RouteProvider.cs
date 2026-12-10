using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram
{
    /// <summary>
    /// Represents route provider for my rewards points program
    /// </summary>
    public class RouteProvider : IRouteProvider
    {
        public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
        {
            endpointRouteBuilder.MapControllerRoute("Plugin.Misc.MyRewardsPointsProgram.RewardPointsOnDateCreateOrUpdate",
                "Plugins/MyRewardsPointsProgram/RewardPointsOnDateCreateOrUpdate",
                new { controller = "MyRewardsPointsProgram", action = "RewardPointsOnDateCreateOrUpdate" });
        }

        public int Priority
        {
            get { return 0; }
        }
    }
}
