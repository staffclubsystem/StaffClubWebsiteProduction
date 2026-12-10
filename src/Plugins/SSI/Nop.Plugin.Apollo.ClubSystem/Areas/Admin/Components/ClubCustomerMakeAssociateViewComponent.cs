using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Services.Customers;
using Nop.Services.Security;
using Nop.Web.Areas.Admin.Models.Customers;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Components;

public class ClubCustomerMakeAssociateViewComponent : NopViewComponent
{
    private readonly IClubMembershipService _clubMembershipService;
    private readonly ICustomerService _customerService;
    private readonly IPermissionService _permissionService;

    public ClubCustomerMakeAssociateViewComponent(
        IClubMembershipService clubMembershipService,
        ICustomerService customerService,
        IPermissionService permissionService)
    {
        _clubMembershipService = clubMembershipService;
        _customerService = customerService;
        _permissionService = permissionService;
    }

    public async Task<IViewComponentResult> InvokeAsync(CustomerModel additionalData)
    {
        if (additionalData == null || additionalData.Id == 0)
            return Content(string.Empty);

        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return Content(string.Empty);

        var customer = await _customerService.GetCustomerByIdAsync(additionalData.Id);
        if (customer == null || customer.Deleted)
            return Content(string.Empty);

        if (await _clubMembershipService.IsAssociateMemberAsync(customer))
            return Content(string.Empty);

        return View("~/Plugins/SSI.Apollo.ClubSystem/Areas/Admin/Views/Shared/Components/ClubCustomerMakeAssociate/Default.cshtml", additionalData);
    }
}
