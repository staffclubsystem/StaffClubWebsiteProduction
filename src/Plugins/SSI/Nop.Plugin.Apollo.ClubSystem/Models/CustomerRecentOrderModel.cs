using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Models;

public partial record CustomerRecentOrderModel : BaseNopEntityModel
{
    public string CustomOrderNumber { get; set; } = string.Empty;

    public string OrderStatus { get; set; } = string.Empty;

    public string OrderTotal { get; set; } = string.Empty;

    public DateTime CreatedOn { get; set; }

    public bool CanCancelOrder { get; set; }

    public bool CanMakePayment { get; set; }
}
