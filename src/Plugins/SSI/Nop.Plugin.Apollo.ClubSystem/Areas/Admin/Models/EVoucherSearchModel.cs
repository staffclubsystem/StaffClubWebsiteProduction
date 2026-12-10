using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models;

public partial record EVoucherSearchModel : BaseSearchModel
{
    public EVoucherSearchModel()
    {
        AvailableSkus = new List<SelectListItem>();
        AvailableStatuses = new List<SelectListItem>();
        SearchStatusId = 0; // All
    }

    [NopResourceDisplayName("Admin.EVoucher.Search.Sku")]
    public string SearchSku { get; set; }

    [NopResourceDisplayName("Admin.EVoucher.Search.BarCode")]
    public string SearchBarCode { get; set; }

    [NopResourceDisplayName("Admin.EVoucher.Search.OrderId")]
    public int? SearchOrderId { get; set; }

    /// <summary>
    /// 0 = All (default), 1 = Available, 2 = Used.
    /// </summary>
    [NopResourceDisplayName("Admin.EVoucher.Search.Status")]
    public int SearchStatusId { get; set; }

    public bool NeedsLinkMode { get; set; }

    public IList<SelectListItem> AvailableSkus { get; set; }

    public IList<SelectListItem> AvailableStatuses { get; set; }
}
