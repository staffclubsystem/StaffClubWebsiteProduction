using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class CustomerRoleMailingLabelController : BasePluginController
{
    private readonly ICustomerRoleMailingLabelService _customerRoleMailingLabelService;
    private readonly IMailingLabelPdfService _mailingLabelPdfService;
    private readonly IPermissionService _permissionService;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;

    public CustomerRoleMailingLabelController(
        ICustomerRoleMailingLabelService customerRoleMailingLabelService,
        IMailingLabelPdfService mailingLabelPdfService,
        IPermissionService permissionService,
        ILocalizationService localizationService,
        INotificationService notificationService)
    {
        _customerRoleMailingLabelService = customerRoleMailingLabelService;
        _mailingLabelPdfService = mailingLabelPdfService;
        _permissionService = permissionService;
        _localizationService = localizationService;
        _notificationService = notificationService;
    }

    [HttpGet]
    public virtual async Task<IActionResult> PrintRoleMailingLabels(int customerRoleId)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Customers.CUSTOMER_ROLES_VIEW))
            return AccessDeniedView();

        var customers = await _customerRoleMailingLabelService.GetMailingLabelCustomersByRoleIdAsync(customerRoleId);
        if (customers == null || customers.Count == 0)
        {
            _notificationService.ErrorNotification(
                await _localizationService.GetResourceAsync("Plugin.Apollo.ClubSystem.MailingLabels.NoLabels"));
            return RedirectToAction("Edit", "CustomerRole", new { id = customerRoleId });
        }

        byte[] bytes;
        await using (var stream = new MemoryStream())
        {
            var wrote = await _mailingLabelPdfService.PrintCustomerMailingLabelsToPdfAsync(stream, customers);
            if (!wrote)
            {
                _notificationService.ErrorNotification(
                    await _localizationService.GetResourceAsync("Plugin.Apollo.ClubSystem.MailingLabels.NoLabels"));
                return RedirectToAction("Edit", "CustomerRole", new { id = customerRoleId });
            }

            bytes = stream.ToArray();
        }

        return File(bytes, MimeTypes.ApplicationPdf, _mailingLabelPdfService.BuildFileName("mailinglabels"));
    }
}
