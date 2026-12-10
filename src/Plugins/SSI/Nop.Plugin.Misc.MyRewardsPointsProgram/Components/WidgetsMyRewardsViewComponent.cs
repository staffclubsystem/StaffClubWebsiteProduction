using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Services.Configuration;
using Nop.Services.Media;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Components
{
    [ViewComponent(Name = "WidgetsMyRewardsPointsProgram")]
    public class WidgetsMyRewardsPointsProgramViewComponent : NopViewComponent
    {
        protected readonly IStoreContext _storeContext;
        protected readonly IStaticCacheManager _cacheManager;
        protected readonly ISettingService _settingService;
        protected readonly IPictureService _pictureService;
        protected readonly IWebHelper _webHelper;

        public WidgetsMyRewardsPointsProgramViewComponent(IStoreContext storeContext, 
            IStaticCacheManager cacheManager, 
            ISettingService settingService, 
            IPictureService pictureService,
            IWebHelper webHelper)
        {
            _storeContext = storeContext;
            _cacheManager = cacheManager;
            _settingService = settingService;
            _pictureService = pictureService;
            _webHelper = webHelper;
        }

        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
        {
            var store = await _storeContext.GetCurrentStoreAsync();

            if (widgetZone == PublicWidgetZones.Footer)
                return View("~/Plugins/SSI.Misc.MyRewardsPointsProgram/Views/PromotionLogos.cshtml");

            return Content("");
        }

    }
}
