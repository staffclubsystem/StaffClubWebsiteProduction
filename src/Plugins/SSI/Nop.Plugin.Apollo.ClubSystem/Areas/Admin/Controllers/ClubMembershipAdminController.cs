using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Factories;
using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class ClubMembershipAdminController : BasePluginController
{
    private readonly IClubMembershipModelFactory _modelFactory;
    private readonly IClubMembershipService _clubMembershipService;
    private readonly IClubMembershipHrImportService _clubMembershipHrImportService;
    private readonly ICustomerService _customerService;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly ICustomerActivityService _customerActivityService;
    private readonly IWorkContext _workContext;
    private readonly IPermissionService _permissionService;

    public ClubMembershipAdminController(
        IClubMembershipModelFactory modelFactory,
        IClubMembershipService clubMembershipService,
        IClubMembershipHrImportService clubMembershipHrImportService,
        ICustomerService customerService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        ICustomerActivityService customerActivityService,
        IWorkContext workContext,
        IPermissionService permissionService)
    {
        _modelFactory = modelFactory;
        _clubMembershipService = clubMembershipService;
        _clubMembershipHrImportService = clubMembershipHrImportService;
        _customerService = customerService;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _customerActivityService = customerActivityService;
        _workContext = workContext;
        _permissionService = permissionService;
    }

    public async Task<IActionResult> List()
    {
        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return AccessDeniedView();

        var model = await _modelFactory.PrepareListModelAsync(new ClubMembershipSearchModel());
        return View("~/Plugins/SSI.Apollo.ClubSystem/Areas/Admin/Views/ClubMembership/List.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> RequestList(ClubMembershipSearchModel searchModel)
    {
        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return await AccessDeniedJsonAsync();

        var model = await _modelFactory.PrepareRequestListModelAsync(searchModel);
        return Json(model);
    }

    [HttpPost]
    public async Task<IActionResult> InactiveList(ClubMembershipSearchModel searchModel)
    {
        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return await AccessDeniedJsonAsync();

        var model = await _modelFactory.PrepareInactiveListModelAsync(searchModel);
        return Json(model);
    }

    [HttpPost]
    public async Task<IActionResult> ActiveList(ClubMembershipSearchModel searchModel)
    {
        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return await AccessDeniedJsonAsync();

        var model = await _modelFactory.PrepareActiveListModelAsync(searchModel);
        return Json(model);
    }

    [HttpPost]
    public async Task<IActionResult> MakeMember(int id)
    {
        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return await AccessDeniedJsonAsync();
        var customer = await _customerService.GetCustomerByIdAsync(id);
        if (customer == null || customer.Deleted)
            return ErrorJson(await _localizationService.GetResourceAsync("Admin.ClubMembership.CustomerNotFound"));

        var language = await _workContext.GetWorkingLanguageAsync();
        await _clubMembershipService.ActivateAsync(customer, sendWelcome: true, language.Id);

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.ClubMembership.MakeMember.Success"));
        return new NullJsonResult();
    }

    [HttpPost]
    public async Task<IActionResult> MakeAssociate(int id)
    {
        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return await AccessDeniedJsonAsync();
        var customer = await _customerService.GetCustomerByIdAsync(id);
        if (customer == null || customer.Deleted)
            return ErrorJson(await _localizationService.GetResourceAsync("Admin.ClubMembership.CustomerNotFound"));

        var language = await _workContext.GetWorkingLanguageAsync();
        await _clubMembershipService.MakeAssociateAsync(customer, sendWelcome: true, language.Id);

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.ClubMembership.MakeAssociate.Success"));
        return new NullJsonResult();
    }

    [HttpPost]
    public async Task<IActionResult> ResolveMember(int? requestId, int targetId, string emailOverride)
    {
        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return await AccessDeniedJsonAsync();

        try
        {
            await ValidatePairingTargetAsync(targetId, active: true, requireDateOfBirth: null);
            if (requestId.HasValue)
                await ValidateMembershipRequestAsync(requestId.Value);

            var language = await _workContext.GetWorkingLanguageAsync();
            await _clubMembershipService.ResolveAndActivateAsync(requestId, targetId, emailOverride, language.Id);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.ClubMembership.ResolveMember.Success"));
        }
        catch (Exception exc)
        {
            return ErrorJson(exc.Message);
        }

        return new NullJsonResult();
    }

    [HttpPost]
    public async Task<IActionResult> ResolveAssociate(int? requestId, int targetId, string emailOverride)
    {
        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return await AccessDeniedJsonAsync();

        try
        {
            await ValidatePairingTargetAsync(targetId, active: false, requireDateOfBirth: true);
            if (requestId.HasValue)
                await ValidateMembershipRequestAsync(requestId.Value);

            var language = await _workContext.GetWorkingLanguageAsync();
            await _clubMembershipService.ResolveAndMakeAssociateAsync(requestId, targetId, emailOverride, language.Id);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.ClubMembership.ResolveAssociate.Success"));
        }
        catch (Exception exc)
        {
            return ErrorJson(exc.Message);
        }

        return new NullJsonResult();
    }

    [HttpPost]
    public async Task<IActionResult> DeleteRequest(int id)
    {
        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return await AccessDeniedJsonAsync();
        var customer = await _customerService.GetCustomerByIdAsync(id);
        if (customer == null || customer.Deleted)
            return ErrorJson(await _localizationService.GetResourceAsync("Admin.ClubMembership.CustomerNotFound"));

        await _customerService.DeleteCustomerAsync(customer);
        await _customerActivityService.InsertActivityAsync("DeleteCustomer",
            await _localizationService.GetResourceAsync("ActivityLog.DeleteCustomer"), customer);

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.ClubMembership.DeleteRequest.Success"));
        return new NullJsonResult();
    }

    [HttpPost]
    public async Task<IActionResult> ImportHrActivity(IFormFile importexcelfile, bool importCustomerDetails = false)
    {
        if (!await _permissionService.AuthorizeAsync(ClubMembershipDefaults.ManageClubMembershipPermission))
            return AccessDeniedView();

        try
        {
            if (importexcelfile == null || importexcelfile.Length == 0)
            {
                _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.UploadFile"));
                return RedirectToAction(nameof(List));
            }

            await using var stream = importexcelfile.OpenReadStream();
            await _clubMembershipHrImportService.ImportFromXlsxAsync(stream, importCustomerDetails);

            _notificationService.SuccessNotification(
                await _localizationService.GetResourceAsync("Plugin.Apollo.ClubSystem.HrImport.Success"));
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
        }

        return RedirectToAction(nameof(List));
    }

    protected virtual async Task ValidateMembershipRequestAsync(int requestId)
    {
        var request = await _customerService.GetCustomerByIdAsync(requestId);
        if (request == null || request.Deleted || request.Active || request.DateOfBirth.HasValue)
            throw new NopException(await _localizationService.GetResourceAsync("Admin.ClubMembership.InvalidRequest"));
    }

    protected virtual async Task ValidatePairingTargetAsync(int targetId, bool active, bool? requireDateOfBirth)
    {
        var target = await _customerService.GetCustomerByIdAsync(targetId);
        if (target == null || target.Deleted)
            throw new NopException(await _localizationService.GetResourceAsync("Admin.ClubMembership.CustomerNotFound"));

        if (target.Active != active)
            throw new NopException(await _localizationService.GetResourceAsync("Admin.ClubMembership.InvalidTarget"));

        if (requireDateOfBirth == true && !target.DateOfBirth.HasValue)
            throw new NopException(await _localizationService.GetResourceAsync("Admin.ClubMembership.InvalidTarget"));

        if (requireDateOfBirth == false && target.DateOfBirth.HasValue)
            throw new NopException(await _localizationService.GetResourceAsync("Admin.ClubMembership.InvalidTarget"));
    }
}
