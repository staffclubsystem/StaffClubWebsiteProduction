using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models.Reports;

public record OfficePaymentsReportSearchModel : BaseSearchModel
{
    public OfficePaymentsReportSearchModel()
    {
        AvailableStores = new List<SelectListItem>();
        AvailablePaymentFilters = new List<SelectListItem>();
    }

    [NopResourceDisplayName("Admin.ClubSystem.Reports.OfficePayments.Search.FromDate")]
    public DateTime? SearchFromDate { get; set; }

    [NopResourceDisplayName("Admin.ClubSystem.Reports.OfficePayments.Search.ToDate")]
    public DateTime? SearchToDate { get; set; }

    [NopResourceDisplayName("Admin.ClubSystem.Reports.OfficePayments.Search.Store")]
    public int SearchStoreId { get; set; }

    [NopResourceDisplayName("Admin.ClubSystem.Reports.OfficePayments.Search.PaymentFilter")]
    public string SearchPaymentFilter { get; set; } = "all";

    public IList<SelectListItem> AvailableStores { get; set; }
    public IList<SelectListItem> AvailablePaymentFilters { get; set; }
}
