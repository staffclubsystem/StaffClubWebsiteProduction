using ClosedXML.Excel;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Common;
using Nop.Services.Helpers;
using Nop.Services.Catalog;
using Nop.Services.Orders;
using Nop.Services.Stores;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class ReportParityService : IReportParityService
{
    private readonly IAddressService _addressService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly IOrderService _orderService;
    private readonly IProductService _productService;
    private readonly IStoreContext _storeContext;

    public ReportParityService(
        IAddressService addressService,
        IDateTimeHelper dateTimeHelper,
        IOrderService orderService,
        IProductService productService,
        IStoreContext storeContext)
    {
        _addressService = addressService;
        _dateTimeHelper = dateTimeHelper;
        _orderService = orderService;
        _productService = productService;
        _storeContext = storeContext;
    }

    public async Task<IList<OfficePaymentsReportRow>> SearchOfficePaymentsAsync(
        DateTime? paidFromLocal,
        DateTime? paidToLocal,
        int storeId,
        string paymentFilter)
    {
        var createdFromUtc = paidFromLocal.HasValue
            ? _dateTimeHelper.ConvertToUtcTime(paidFromLocal.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync())
            : (DateTime?)null;
        var createdToUtc = paidToLocal.HasValue
            ? _dateTimeHelper.ConvertToUtcTime(paidToLocal.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync())
            : (DateTime?)null;

        var effectiveStoreId = storeId > 0 ? storeId : (await _storeContext.GetCurrentStoreAsync()).Id;
        var allStores = storeId <= 0;

        var orders = await _orderService.SearchOrdersAsync(
            storeId: allStores ? 0 : effectiveStoreId,
            psIds: new List<int> { (int)PaymentStatus.Paid },
            createdFromUtc: createdFromUtc,
            createdToUtc: createdToUtc,
            pageIndex: 0,
            pageSize: int.MaxValue);

        var filteredOrders = orders
            .Where(o => o.OrderTotal > 0m)
            .Where(o => MatchesPaymentFamily(o.PaymentMethodSystemName, paymentFilter, allStores))
            .Where(o => !paidFromLocal.HasValue || (o.PaidDateUtc.HasValue && o.PaidDateUtc.Value.Date >= paidFromLocal.Value.Date))
            .Where(o => !paidToLocal.HasValue || (o.PaidDateUtc.HasValue && o.PaidDateUtc.Value.Date <= paidToLocal.Value.Date))
            .OrderByDescending(o => o.PaidDateUtc ?? o.CreatedOnUtc)
            .ToList();

        var rows = new List<OfficePaymentsReportRow>(filteredOrders.Count);
        foreach (var order in filteredOrders)
        {
            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
            var paidDateLocal = order.PaidDateUtc.HasValue
                ? await _dateTimeHelper.ConvertToUserTimeAsync(order.PaidDateUtc.Value, DateTimeKind.Utc)
                : (DateTime?)null;

            rows.Add(new OfficePaymentsReportRow
            {
                Id = order.Id,
                OrderId = order.Id,
                OrderCustomNumber = order.CustomOrderNumber ?? order.Id.ToString(),
                CustomerFullName = $"{billingAddress?.FirstName} {billingAddress?.LastName}".Trim(),
                CustomerEmail = billingAddress?.Email ?? string.Empty,
                PaymentMethod = order.PaymentMethodSystemName ?? string.Empty,
                PaidDateLocal = paidDateLocal,
                OrderTotal = order.OrderTotal
            });
        }

        return rows;
    }

    public async Task<IList<AccountsReportRow>> SearchAccountsReportAsync(
        DateTime? fromLocal,
        DateTime? toLocal,
        int storeId,
        IList<int> productIds)
    {
        var selectedProductIds = productIds?
            .Where(id => id > 0)
            .Distinct()
            .ToHashSet() ?? new HashSet<int>();
        var createdFromUtc = fromLocal.HasValue
            ? _dateTimeHelper.ConvertToUtcTime(fromLocal.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync())
            : (DateTime?)null;
        var createdToUtc = toLocal.HasValue
            ? _dateTimeHelper.ConvertToUtcTime(toLocal.Value, await _dateTimeHelper.GetCurrentTimeZoneAsync())
            : (DateTime?)null;

        var effectiveStoreId = storeId > 0 ? storeId : (await _storeContext.GetCurrentStoreAsync()).Id;
        var allStores = storeId <= 0;

        var orders = await _orderService.SearchOrdersAsync(
            storeId: allStores ? 0 : effectiveStoreId,
            psIds: new List<int> { (int)PaymentStatus.Paid },
            createdFromUtc: createdFromUtc,
            createdToUtc: createdToUtc,
            pageIndex: 0,
            pageSize: int.MaxValue);

        var groups = new Dictionary<int, AccountsReportRow>();

        foreach (var order in orders.Where(o => o.OrderTotal > 0m))
        {
            var items = await _orderService.GetOrderItemsAsync(order.Id);
            foreach (var item in items)
            {
                var product = await _productService.GetProductByIdAsync(item.ProductId);
                var pName = product?.Name ?? string.Empty;

                if (selectedProductIds.Count > 0 && !selectedProductIds.Contains(item.ProductId))
                    continue;

                if (!groups.TryGetValue(item.ProductId, out var current))
                {
                    current = new AccountsReportRow
                    {
                        Id = item.ProductId,
                        ProductId = item.ProductId,
                        ProductName = pName,
                        Quantity = 0,
                        OrdersCount = 0,
                        TotalAmount = 0m,
                        AvgUnitAmount = 0m
                    };
                }

                var rowTotal = item.PriceInclTax;
                groups[item.ProductId] = current with
                {
                    Quantity = current.Quantity + item.Quantity,
                    OrdersCount = current.OrdersCount + 1,
                    TotalAmount = current.TotalAmount + rowTotal
                };
            }
        }

        return groups.Values
            .Select(r => r with
            {
                AvgUnitAmount = r.Quantity > 0 ? Math.Round(r.TotalAmount / r.Quantity, 2) : 0m
            })
            .OrderBy(r => r.ProductName)
            .ToList();
    }

    public decimal CalculateOfficePaymentsTotal(IList<OfficePaymentsReportRow> rows, IList<int>? selectedOrderIds = null)
    {
        if (selectedOrderIds == null || selectedOrderIds.Count == 0)
            return rows.Sum(r => r.OrderTotal);

        var selected = new HashSet<int>(selectedOrderIds);
        return rows.Where(r => selected.Contains(r.OrderId)).Sum(r => r.OrderTotal);
    }

    public byte[] ExportOfficePaymentsToXlsx(IList<OfficePaymentsReportRow> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Office Payments");

        sheet.Cell(1, 1).Value = "Order ID";
        sheet.Cell(1, 2).Value = "Order Number";
        sheet.Cell(1, 3).Value = "Customer";
        sheet.Cell(1, 4).Value = "Email";
        sheet.Cell(1, 5).Value = "Payment Method";
        sheet.Cell(1, 6).Value = "Paid Date";
        sheet.Cell(1, 7).Value = "Total";

        var rowIndex = 2;
        foreach (var row in rows)
        {
            sheet.Cell(rowIndex, 1).Value = row.OrderId;
            sheet.Cell(rowIndex, 2).Value = row.OrderCustomNumber;
            sheet.Cell(rowIndex, 3).Value = row.CustomerFullName;
            sheet.Cell(rowIndex, 4).Value = row.CustomerEmail;
            sheet.Cell(rowIndex, 5).Value = row.PaymentMethod;
            sheet.Cell(rowIndex, 6).Value = row.PaidDateLocal;
            sheet.Cell(rowIndex, 7).Value = row.OrderTotal;
            rowIndex++;
        }

        sheet.Cell(rowIndex, 6).Value = "Total";
        sheet.Cell(rowIndex, 7).Value = rows.Sum(r => r.OrderTotal);
        sheet.Range(1, 1, 1, 7).Style.Font.Bold = true;
        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public byte[] ExportAccountsReportToXlsx(IList<AccountsReportRow> rows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Accounts");

        sheet.Cell(1, 1).Value = "Product ID";
        sheet.Cell(1, 2).Value = "Product";
        sheet.Cell(1, 3).Value = "Orders";
        sheet.Cell(1, 4).Value = "Quantity";
        sheet.Cell(1, 5).Value = "Total Amount";
        sheet.Cell(1, 6).Value = "Avg Unit Amount";

        var rowIndex = 2;
        foreach (var row in rows)
        {
            sheet.Cell(rowIndex, 1).Value = row.ProductId;
            sheet.Cell(rowIndex, 2).Value = row.ProductName;
            sheet.Cell(rowIndex, 3).Value = row.OrdersCount;
            sheet.Cell(rowIndex, 4).Value = row.Quantity;
            sheet.Cell(rowIndex, 5).Value = row.TotalAmount;
            sheet.Cell(rowIndex, 6).Value = row.AvgUnitAmount;
            rowIndex++;
        }

        sheet.Cell(rowIndex, 4).Value = "Totals";
        sheet.Cell(rowIndex, 5).Value = rows.Sum(r => r.TotalAmount);
        sheet.Range(1, 1, 1, 6).Style.Font.Bold = true;
        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static bool MatchesPaymentFamily(string paymentMethodSystemName, string paymentFilter, bool allStores)
    {
        if (string.IsNullOrWhiteSpace(paymentFilter) || paymentFilter.Equals("all", StringComparison.OrdinalIgnoreCase))
            return true;

        var method = (paymentMethodSystemName ?? string.Empty).ToLowerInvariant();
        if (paymentFilter.Equals("office", StringComparison.OrdinalIgnoreCase))
        {
            if (allStores)
                return method.Contains("cod") || method.Contains("eftpos") || method.Contains("cheque");

            return method.Contains("directdeposit")
                || method.Contains("commweb")
                || method.Contains("payatevent")
                || method.Contains("caretaker");
        }

        return method.Contains(paymentFilter.ToLowerInvariant());
    }
}
