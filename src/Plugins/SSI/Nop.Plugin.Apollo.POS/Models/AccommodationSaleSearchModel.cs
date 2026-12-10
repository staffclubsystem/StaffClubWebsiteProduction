using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.POS.Models;

public partial record ApolloSalesSearchModel : BaseSearchModel
{
    public ApolloSalesSearchModel()
    {
        AvailableGroupProducts = new List<SelectListItem>();
        AvailableAssociatedProducts = new List<SelectListItem>();
        AvailablePaymentMethods = new List<SelectListItem>();
        AvailableAccommodationAvailabilities = new List<SelectListItem>();
        PaymentMethod = "";
    }

    [DataType(DataType.Date)]
    [NopResourceDisplayName("Plugin.Apollo.POS.Sales.Fields.FromDate")]
    public DateTime? FromDate { get; set; }

    public DateTime? FDate { get; set; }

    [DataType(DataType.Date)]
    [NopResourceDisplayName("Plugin.Apollo.POS.Sales.Fields.ToDate")]

    public DateTime? ToDate { get; set; }

    public DateTime? TDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Sales.Fields.IsPay")]
    public bool Ispay { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Sales.Fields.OrderbyName")]
    public bool OrderbyName { get; set; }

    public IList<SelectListItem> AvailableAssociatedProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Sales.Fields.PaymentMethod")]
    public string PaymentMethod { get; set; }

    public List<SelectListItem> AvailablePaymentMethods { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Sales.Fields.CustomerName")]
    public string? CustomerName { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.GroupProductId")]
    public int GroupProductId { get; set; }

    public IList<SelectListItem> AvailableGroupProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.AssociatedProductId")]
    public int AssociatedProductId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.AccommodationAvailabilityId")]
    public int AccommodationAvailabilityId { get; set; }

    public IList<SelectListItem> AvailableAccommodationAvailabilities { get; set; }
}
