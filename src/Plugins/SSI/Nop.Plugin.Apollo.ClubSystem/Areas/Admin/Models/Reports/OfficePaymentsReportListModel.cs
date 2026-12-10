using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models.Reports;

public record OfficePaymentsReportListModel : BasePagedListModel<OfficePaymentsReportModel>
{
}

public record OfficePaymentsReportPageModel : BaseNopModel
{
    public OfficePaymentsReportSearchModel SearchModel { get; set; } = new();
}

public record OfficePaymentsReportModel : BaseNopEntityModel
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerFullName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime? PaidDate { get; set; }
    public decimal OrderTotal { get; set; }
}
