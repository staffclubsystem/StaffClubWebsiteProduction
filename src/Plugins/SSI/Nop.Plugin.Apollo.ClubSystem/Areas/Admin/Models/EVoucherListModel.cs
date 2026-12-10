using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models;

public partial record EVoucherListModel : BasePagedListModel<EVoucherModel>
{
}

public partial record EVoucherPageModel : BaseNopModel
{
    public EVoucherSearchModel SearchModel { get; set; } = new();

    public bool HasTicketsNeedingLink { get; set; }

    public string SkuTotalsText { get; set; }
}
