using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.Core.Areas.Admin.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class MailingLabelController : BasePluginController
{
    private readonly IOrderService _orderService;
    private readonly IMailingLabelPdfService _mailingLabelPdfService;
    private readonly IPermissionService _permissionService;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;

    public MailingLabelController(
        IOrderService orderService,
        IMailingLabelPdfService mailingLabelPdfService,
        IPermissionService permissionService,
        ILocalizationService localizationService,
        INotificationService notificationService)
    {
        _orderService = orderService;
        _mailingLabelPdfService = mailingLabelPdfService;
        _permissionService = permissionService;
        _localizationService = localizationService;
        _notificationService = notificationService;
    }

    [HttpGet]
    public virtual async Task<IActionResult> PrintOrderMailingLabel(int orderId)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (order == null || order.Deleted)
            return RedirectToAction("List", "Order");

        if (order.ShippingStatus == ShippingStatus.ShippingNotRequired)
        {
            _notificationService.ErrorNotification(
                await _localizationService.GetResourceAsync("Plugin.Apollo.Core.MailingLabels.ShippingNotRequired"));
            return RedirectToAction("Edit", "Order", new { id = orderId });
        }

        byte[] bytes;
        await using (var stream = new MemoryStream())
        {
            var wrote = await _mailingLabelPdfService.PrintOrderMailingLabelsToPdfAsync(stream, new List<Order> { order });
            if (!wrote)
            {
                _notificationService.ErrorNotification(
                    await _localizationService.GetResourceAsync("Plugin.Apollo.Core.MailingLabels.NoLabels"));
                return RedirectToAction("Edit", "Order", new { id = orderId });
            }

            bytes = stream.ToArray();
        }

        return File(bytes, MimeTypes.ApplicationPdf, _mailingLabelPdfService.BuildFileName("mailinglabels"));
    }
}
