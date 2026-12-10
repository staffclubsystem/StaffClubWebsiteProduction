using Microsoft.AspNetCore.Mvc;

using Nop.Web.Framework.Components;

namespace Nop.Plugin.Apollo.Core.Components;

public class CustomerCalendarViewComponent : NopViewComponent
{
    public IViewComponentResult Invoke()
    {
        return View("~/Plugins/SSI.Apollo.Core/Views/FrontView/CustomerCalendar.cshtml");
    }
}
