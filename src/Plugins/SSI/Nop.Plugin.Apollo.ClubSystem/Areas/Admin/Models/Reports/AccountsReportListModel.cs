using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models.Reports;

public record AccountsReportListModel : BasePagedListModel<AccountsReportModel>
{
}

public record AccountsReportPageModel : BaseNopModel
{
    public AccountsReportSearchModel SearchModel { get; set; } = new();
}

public record AccountsReportModel : BaseNopEntityModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int OrdersCount { get; set; }
    public int Quantity { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal AvgUnitAmount { get; set; }
}
