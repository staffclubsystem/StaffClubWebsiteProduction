using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.Core.Areas.Admin.Models;

public partial record PurchaseLimitAdminModel : BaseNopModel
{
    public const string ViewDataKey = "PurchaseLimits";

    public int ProductId { get; set; }

    [Range(0, 99999)]
    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Quantity")]
    public int QuantityPurchaseLimit { get; set; }

    [Range(0, 99999)]
    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Daily")]
    public int DailyPurchaseLimit { get; set; }

    [Range(0, 99999)]
    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Weekly")]
    public int WeeklyPurchaseLimit { get; set; }

    [Range(0, 99999)]
    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Monthly")]
    public int MonthlyPurchaseLimit { get; set; }

    [Range(0, 99999)]
    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Yearly")]
    public int YearlyPurchaseLimit { get; set; }
}
