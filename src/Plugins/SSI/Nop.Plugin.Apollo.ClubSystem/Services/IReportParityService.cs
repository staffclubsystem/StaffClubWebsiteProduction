using ClosedXML.Excel;
using Nop.Core.Domain.Orders;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public interface IReportParityService
{
    Task<IList<OfficePaymentsReportRow>> SearchOfficePaymentsAsync(
        DateTime? paidFromLocal,
        DateTime? paidToLocal,
        int storeId,
        string paymentFilter);

    Task<IList<AccountsReportRow>> SearchAccountsReportAsync(
        DateTime? fromLocal,
        DateTime? toLocal,
        int storeId,
        IList<int> productIds);

    decimal CalculateOfficePaymentsTotal(IList<OfficePaymentsReportRow> rows, IList<int>? selectedOrderIds = null);

    byte[] ExportOfficePaymentsToXlsx(IList<OfficePaymentsReportRow> rows);

    byte[] ExportAccountsReportToXlsx(IList<AccountsReportRow> rows);
}

public record OfficePaymentsReportRow : BaseNopEntityModel
{
    public int OrderId { get; init; }
    public string OrderCustomNumber { get; init; } = string.Empty;
    public string CustomerFullName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public string PaymentMethod { get; init; } = string.Empty;
    public DateTime? PaidDateLocal { get; init; }
    public decimal OrderTotal { get; init; }
}

public record AccountsReportRow : BaseNopEntityModel
{
    public int ProductId { get; init; }
    public string ProductName { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public int OrdersCount { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal AvgUnitAmount { get; init; }
}
