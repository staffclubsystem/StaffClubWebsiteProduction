using Microsoft.AspNetCore.Mvc;

using Nop.Plugin.Apollo.Core.Factories;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Apollo.Core.Components;

public class CustomCustomerNavigationViewComponent : NopViewComponent
{
    protected readonly ICustomCustomerModelFactory _customCustomerModelFactory;

    public CustomCustomerNavigationViewComponent(ICustomCustomerModelFactory customCustomerModelFactory)
    {
        _customCustomerModelFactory = customCustomerModelFactory;
    }

    public IViewComponentResult Invoke(int selectedTabId = 0)
    {
        var model = _customCustomerModelFactory.PrepareCustomerNavigationModel(selectedTabId);
        return View(model);
    }
}
