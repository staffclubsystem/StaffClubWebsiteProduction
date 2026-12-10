using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Factories;
using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class EVoucherController : BasePluginController
{
    private readonly IEVoucherModelFactory _modelFactory;
    private readonly ITicketService _ticketService;
    private readonly IEVoucherImportService _importService;
    private readonly EVoucherOrderEventConsumer _orderEventConsumer;
    private readonly IOrderService _orderService;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly IPermissionService _permissionService;

    public EVoucherController(
        IEVoucherModelFactory modelFactory,
        ITicketService ticketService,
        IEVoucherImportService importService,
        EVoucherOrderEventConsumer orderEventConsumer,
        IOrderService orderService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        IPermissionService permissionService)
    {
        _modelFactory = modelFactory;
        _ticketService = ticketService;
        _importService = importService;
        _orderEventConsumer = orderEventConsumer;
        _orderService = orderService;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _permissionService = permissionService;
    }

    public async Task<IActionResult> List()
    {
        if (!await _permissionService.AuthorizeAsync(EVoucherDefaults.ManageEVouchersPermission))
            return AccessDeniedView();

        var model = await _modelFactory.PreparePageModelAsync(new EVoucherSearchModel());
        return View("~/Plugins/SSI.Apollo.ClubSystem/Areas/Admin/Views/EVoucher/List.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> List(EVoucherSearchModel searchModel)
    {
        if (!await _permissionService.AuthorizeAsync(EVoucherDefaults.ManageEVouchersPermission))
            return await AccessDeniedJsonAsync();

        var model = await _modelFactory.PrepareListModelAsync(searchModel);
        return Json(model);
    }

    [HttpPost]
    public async Task<IActionResult> UpdateSelected([FromBody] IList<EVoucherUpdateModel> models)
    {
        if (!await _permissionService.AuthorizeAsync(EVoucherDefaults.ManageEVouchersPermission))
            return await AccessDeniedJsonAsync();

        if (models == null || models.Count == 0)
            return ErrorJson(await _localizationService.GetResourceAsync("Admin.EVoucher.Update.NothingSelected"));

        var completedOrderIds = new HashSet<int>();

        foreach (var model in models)
        {
            var ticket = await _ticketService.GetTicketByIdAsync(model.Id);
            if (ticket == null)
                continue;

            if (model.Selected && !string.IsNullOrWhiteSpace(model.Link) && string.IsNullOrEmpty(ticket.Link))
            {
                if (!await _ticketService.IsLinkUniqueAsync(model.Link, ticket.Id))
                {
                    return ErrorJson(string.Format(
                        await _localizationService.GetResourceAsync("Admin.EVoucher.Update.DuplicateLink"),
                        ticket.BarCode));
                }

                await _ticketService.UpdateTicketLinkAsync(ticket.Id, model.Link.Trim());
                ticket.Link = model.Link.Trim();
            }

            // OrderId assign requires Selected (checkbox) — same as "Update selected" wording
            if (model.Selected && model.OrderId > 0 && ticket.OrderId == 0
                && ticket.StatusId == (int)TicketStatus.Available
                && !string.IsNullOrEmpty(ticket.Link))
            {
                await _ticketService.AssignTicketToOrderAsync(ticket.Id, model.OrderId);
                completedOrderIds.Add(model.OrderId);
            }
        }

        foreach (var orderId in completedOrderIds)
        {
            var order = await _orderService.GetOrderByIdAsync(orderId);
            if (order != null)
                await _orderEventConsumer.SendCompletedEmailIfNeededAsync(order);
        }

        return new NullJsonResult();
    }

    [HttpPost]
    public async Task<IActionResult> ImportFromXls(IFormFile importexcelfile)
    {
        if (!await _permissionService.AuthorizeAsync(EVoucherDefaults.ManageEVouchersPermission))
            return AccessDeniedView();

        try
        {
            if (importexcelfile != null && importexcelfile.Length > 0)
            {
                await using var stream = importexcelfile.OpenReadStream();
                await _importService.ImportTicketsFromXlsxAsync(stream);
                _notificationService.SuccessNotification(
                    await _localizationService.GetResourceAsync("Admin.EVoucher.Import.Completed"));
            }
            else
            {
                _notificationService.ErrorNotification(
                    await _localizationService.GetResourceAsync("Admin.EVoucher.Import.NoFile"));
            }
        }
        catch (Exception ex)
        {
            await _notificationService.ErrorNotificationAsync(ex);
        }

        return RedirectToAction(nameof(List));
    }
}
