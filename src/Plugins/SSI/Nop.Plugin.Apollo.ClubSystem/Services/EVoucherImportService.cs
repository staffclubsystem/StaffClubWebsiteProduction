using ClosedXML.Excel;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Configuration;
using Nop.Services.Logging;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class EVoucherImportService : IEVoucherImportService
{
    private readonly ITicketService _ticketService;
    private readonly ISettingService _settingService;
    private readonly ILogger _logger;

    public EVoucherImportService(
        ITicketService ticketService,
        ISettingService settingService,
        ILogger logger)
    {
        _ticketService = ticketService;
        _settingService = settingService;
        _logger = logger;
    }

    public virtual async Task ImportTicketsFromXlsxAsync(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var settings = await _settingService.LoadSettingAsync<EVoucherSettings>();
        var skus = (settings.SkuList ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        using var workbook = new XLWorkbook(stream);

        foreach (var sku in skus)
        {
            var worksheet = workbook.Worksheets
                .FirstOrDefault(ws => string.Equals(ws.Name, sku, StringComparison.OrdinalIgnoreCase));

            if (worksheet == null)
            {
                await _logger.WarningAsync($"eVoucher import: worksheet '{sku}' not found.");
                continue;
            }

            var headerRow = worksheet.FirstRowUsed();
            if (headerRow == null)
                continue;

            var columnMap = BuildColumnMap(headerRow);

            foreach (var row in worksheet.RowsUsed().Skip(1))
            {
                if (sku.Contains("EVT", StringComparison.OrdinalIgnoreCase))
                    await ImportEvtRowAsync(sku, row, columnMap);
                else if (sku.Contains("HOY", StringComparison.OrdinalIgnoreCase))
                    await ImportHoyRowAsync(sku, row, columnMap);
            }
        }
    }

    protected virtual async Task ImportEvtRowAsync(string sku, IXLRow row, IDictionary<string, int> columnMap)
    {
        var supplierOrder = GetCellString(row, columnMap, "Order");
        var message = GetCellString(row, columnMap, "Message");
        var from = GetCellString(row, columnMap, "From");
        var to = GetCellString(row, columnMap, "To");
        var email = GetCellString(row, columnMap, "Email");
        var sent = GetCellInt(row, columnMap, "sent");
        var barCode = GetCellString(row, columnMap, "Barcode");
        var linkUrl = GetCellString(row, columnMap, "Link");

        if (string.IsNullOrWhiteSpace(barCode))
            return;

        var existing = await _ticketService.GetTicketByBarCodeAsync(barCode);
        if (existing != null)
        {
            // Upsert by BarCode; keep OrderId, StatusId, existing Link
            existing.SupplierOrder = supplierOrder;
            existing.Sku = sku;
            existing.Message = message;
            existing.From = from;
            existing.To = to;
            existing.Email = email;
            existing.Sent = sent;
            existing.BarCode = barCode;
            existing.Deleted = false;
            await _ticketService.UpdateTicketAsync(existing);
            return;
        }

        await _ticketService.InsertTicketAsync(new Ticket
        {
            SupplierOrder = supplierOrder,
            OrderId = 0,
            Sku = sku,
            StatusId = (int)TicketStatus.Available,
            Message = message,
            From = from,
            To = to,
            Email = email,
            Sent = sent,
            BarCode = barCode,
            Link = string.IsNullOrWhiteSpace(linkUrl) ? null : linkUrl,
            Deleted = false,
            CreatedOnUtc = DateTime.UtcNow
        });
    }

    protected virtual async Task ImportHoyRowAsync(string sku, IXLRow row, IDictionary<string, int> columnMap)
    {
        var supplierOrder = GetCellString(row, columnMap, "Order");
        var sent = GetCellInt(row, columnMap, "sent");
        var linkUrl = GetCellString(row, columnMap, "link");

        if (string.IsNullOrWhiteSpace(linkUrl))
            return;

        var existing = await _ticketService.GetTicketByLinkAsync(linkUrl);
        if (existing != null)
        {
            existing.SupplierOrder = supplierOrder;
            existing.Sku = sku;
            existing.Message = "Hoyts Ticket";
            existing.From = string.Empty;
            existing.To = string.Empty;
            existing.Email = "sales@ausgridstaffclub.org.au";
            existing.Sent = sent;
            existing.BarCode = string.Format("1{0:000000000}", existing.Id);
            existing.Deleted = false;
            await _ticketService.UpdateTicketAsync(existing);
            return;
        }

        var ticket = new Ticket
        {
            SupplierOrder = supplierOrder,
            OrderId = 0,
            Sku = sku,
            StatusId = (int)TicketStatus.Available,
            Message = string.Empty,
            From = string.Empty,
            To = string.Empty,
            Email = string.Empty,
            Sent = sent,
            BarCode = string.Empty,
            Link = linkUrl,
            Deleted = false,
            CreatedOnUtc = DateTime.UtcNow
        };

        await _ticketService.InsertTicketAsync(ticket);

        ticket.BarCode = string.Format("H1{0:00000000}", ticket.Id);
        ticket.Message = "Hoyts Ticket";
        ticket.Email = "sales@ausgridstaffclub.org.au";
        await _ticketService.UpdateTicketAsync(ticket);
    }

    protected static IDictionary<string, int> BuildColumnMap(IXLRow headerRow)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in headerRow.CellsUsed())
        {
            var name = cell.GetString()?.Trim();
            if (!string.IsNullOrEmpty(name) && !map.ContainsKey(name))
                map[name] = cell.Address.ColumnNumber;
        }

        return map;
    }

    protected static string GetCellString(IXLRow row, IDictionary<string, int> columnMap, string columnName)
    {
        if (!columnMap.TryGetValue(columnName, out var col))
            return string.Empty;

        return row.Cell(col).GetString()?.Trim() ?? string.Empty;
    }

    protected static int GetCellInt(IXLRow row, IDictionary<string, int> columnMap, string columnName)
    {
        var value = GetCellString(row, columnMap, columnName);
        return int.TryParse(value, out var result) ? result : 0;
    }
}
