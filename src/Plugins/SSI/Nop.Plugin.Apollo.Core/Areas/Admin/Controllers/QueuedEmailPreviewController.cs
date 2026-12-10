using System.Text;
using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Apollo.Core.Areas.Admin.Models;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.Core.Areas.Admin.Controllers;

[Area("Admin")]
public class QueuedEmailPreviewController : BasePluginController
{
    private readonly IQueuedEmailService _queuedEmailService;

    public QueuedEmailPreviewController(IQueuedEmailService queuedEmailService)
    {
        _queuedEmailService = queuedEmailService;
    }

    [HttpGet]
    [CheckPermission(StandardPermission.System.MANAGE_MESSAGE_QUEUE)]
    public async Task<IActionResult> Display(int id)
    {
        var email = await _queuedEmailService.GetQueuedEmailByIdAsync(id);
        if (email == null)
            return RedirectToAction("List", "QueuedEmail");

        var model = new QueuedEmailPreviewModel
        {
            Id = email.Id,
            Subject = email.Subject ?? string.Empty,
            From = email.From ?? string.Empty,
            To = email.To ?? string.Empty
        };

        return View("~/Plugins/SSI.Apollo.Core/Areas/Admin/Views/QueuedEmail/Display.cshtml", model);
    }

    [HttpGet]
    [CheckPermission(StandardPermission.System.MANAGE_MESSAGE_QUEUE)]
    public async Task<IActionResult> DisplayContent(int id)
    {
        var email = await _queuedEmailService.GetQueuedEmailByIdAsync(id);
        if (email == null)
            return NotFound();

        // The stored body already contains its final layout and inline email styles.
        // Do not wrap it or reapply Campaign CSS.
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; img-src https: http: data:; style-src 'unsafe-inline'; font-src https: data:; base-uri 'none'; form-action 'none'; frame-ancestors 'self'";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return Content(email.Body ?? string.Empty, "text/html", Encoding.UTF8);
    }
}
