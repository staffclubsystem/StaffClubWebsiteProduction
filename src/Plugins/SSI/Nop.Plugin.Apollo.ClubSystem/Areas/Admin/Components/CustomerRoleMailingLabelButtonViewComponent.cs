using Microsoft.AspNetCore.Mvc;
using Nop.Services.Security;
using Nop.Web.Areas.Admin.Models.Customers;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Components;

public class CustomerRoleMailingLabelButtonViewComponent : NopViewComponent
{
    private readonly IPermissionService _permissionService;

    public CustomerRoleMailingLabelButtonViewComponent(IPermissionService permissionService)
    {
        _permissionService = permissionService;
    }

    public async Task<IViewComponentResult> InvokeAsync(CustomerRoleModel additionalData)
    {
        if (additionalData == null || additionalData.Id == 0)
            return Content(string.Empty);

        if (!await _permissionService.AuthorizeAsync(StandardPermission.Customers.CUSTOMER_ROLES_VIEW))
            return Content(string.Empty);

        return View(
            "~/Plugins/SSI.Apollo.ClubSystem/Areas/Admin/Views/Shared/Components/CustomerRoleMailingLabelButton/Default.cshtml",
            additionalData.Id);
    }
}
