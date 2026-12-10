using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models.Reports;

public record AccountsReportSearchModel : BaseSearchModel
{
    public AccountsReportSearchModel()
    {
        AvailableStores = new List<SelectListItem>();
        AvailableProducts = new List<SelectListItem>();
        SearchProductIds = new List<int>();
    }

    [NopResourceDisplayName("Admin.ClubSystem.Reports.Accounts.Search.FromDate")]
    public DateTime? SearchFromDate { get; set; }

    [NopResourceDisplayName("Admin.ClubSystem.Reports.Accounts.Search.ToDate")]
    public DateTime? SearchToDate { get; set; }

    [NopResourceDisplayName("Admin.ClubSystem.Reports.Accounts.Search.Store")]
    public int SearchStoreId { get; set; }

    [NopResourceDisplayName("Admin.ClubSystem.Reports.Accounts.Search.Products")]
    public IList<int> SearchProductIds { get; set; }

    public IList<SelectListItem> AvailableStores { get; set; }

    public IList<SelectListItem> AvailableProducts { get; set; }
}
