using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Configuration;
using Nop.Services.Helpers;
using Nop.Web.Framework.Models.Extensions;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Factories;

public class EVoucherModelFactory : IEVoucherModelFactory
{
    private readonly ITicketService _ticketService;
    private readonly ISettingService _settingService;
    private readonly IDateTimeHelper _dateTimeHelper;

    public EVoucherModelFactory(
        ITicketService ticketService,
        ISettingService settingService,
        IDateTimeHelper dateTimeHelper)
    {
        _ticketService = ticketService;
        _settingService = settingService;
        _dateTimeHelper = dateTimeHelper;
    }

    public virtual async Task<EVoucherPageModel> PreparePageModelAsync(EVoucherSearchModel searchModel)
    {
        searchModel ??= new EVoucherSearchModel();

        var settings = await _settingService.LoadSettingAsync<EVoucherSettings>();
        var needsLink = await _ticketService.AnyTicketsNeedingLinkAsync();

        searchModel.NeedsLinkMode = needsLink;
        searchModel.SetGridPageSize();
        searchModel.AvailableSkus = BuildSkuList(settings.SkuList);
        searchModel.AvailableStatuses = BuildStatusList();

        var totals = string.Empty;
        if (!needsLink)
        {
            var available = await _ticketService.GetAvailableTicketsAsync();
            var skus = (settings.SkuList ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var parts = skus.Select(sku => $"{sku} {available.Count(t => t.Sku == sku)}");
            totals = string.Join(" / ", parts);
            if (available.Count != skus.Sum(sku => available.Count(t => t.Sku == sku)))
                totals += " + Unknown Item";
        }

        return new EVoucherPageModel
        {
            SearchModel = searchModel,
            HasTicketsNeedingLink = needsLink,
            SkuTotalsText = totals
        };
    }

    public virtual async Task<EVoucherListModel> PrepareListModelAsync(EVoucherSearchModel searchModel)
    {
        ArgumentNullException.ThrowIfNull(searchModel);

        var needsLink = searchModel.NeedsLinkMode || await _ticketService.AnyTicketsNeedingLinkAsync();

        // When searching by OrderId or Barcode, do not force Available-only (show Used/assigned).
        int? statusId = null;
        if (!needsLink)
        {
            var byOrder = searchModel.SearchOrderId.HasValue && searchModel.SearchOrderId.Value > 0;
            var byBarCode = !string.IsNullOrWhiteSpace(searchModel.SearchBarCode);
            if (!byOrder && !byBarCode)
                statusId = searchModel.SearchStatusId; // 0 = All, 1 = Available, 2 = Used
        }

        var tickets = await _ticketService.SearchTicketsAsync(
            sku: searchModel.SearchSku,
            barCode: searchModel.SearchBarCode,
            orderId: searchModel.SearchOrderId,
            needsLink: needsLink ? true : null,
            statusId: statusId,
            pageIndex: searchModel.Page - 1,
            pageSize: searchModel.PageSize);

        return await new EVoucherListModel().PrepareToGridAsync(searchModel, tickets, () =>
            tickets.SelectAwait(async ticket =>
            {
                var linkMissing = string.IsNullOrEmpty(ticket.Link);
                var orderIdEditable = !linkMissing && ticket.StatusId == (int)TicketStatus.Available;
                return new EVoucherModel
                {
                    Id = ticket.Id,
                    SupplierOrder = ticket.SupplierOrder,
                    StatusId = ticket.StatusId,
                    StatusName = ticket.StatusId == (int)TicketStatus.Available ? "Available"
                        : ticket.StatusId == (int)TicketStatus.Used ? "Used" : "Unknown",
                    Sku = ticket.Sku,
                    BarCode = ticket.BarCode,
                    Link = ticket.Link,
                    LinkEditable = linkMissing,
                    OrderId = ticket.OrderId,
                    OrderIdEditable = orderIdEditable,
                    Selectable = linkMissing || orderIdEditable,
                    CreatedOn = await _dateTimeHelper.ConvertToUserTimeAsync(ticket.CreatedOnUtc, DateTimeKind.Utc)
                };
            }));
    }

    protected static IList<SelectListItem> BuildSkuList(string skuList)
    {
        var items = new List<SelectListItem>
        {
            new() { Text = "All", Value = "0" }
        };

        foreach (var sku in (skuList ?? string.Empty)
                     .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            items.Add(new SelectListItem { Text = sku, Value = sku });
        }

        return items;
    }

    protected static IList<SelectListItem> BuildStatusList()
    {
        return new List<SelectListItem>
        {
            new() { Text = "All", Value = "0" },
            new() { Text = "Available", Value = ((int)TicketStatus.Available).ToString() },
            new() { Text = "Used", Value = ((int)TicketStatus.Used).ToString() }
        };
    }
}
