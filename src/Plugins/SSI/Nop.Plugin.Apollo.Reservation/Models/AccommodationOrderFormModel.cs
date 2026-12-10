using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core.Domain.Orders;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.Reservation.Models;

public record AccommodationOrderFormModel : OrderFormProductModel
{
    public AccommodationOrderFormModel()
    {
        ReservationProductDetailsModels = new List<OrderFormProductModel>();

        //ProductDetailsModels = new List<Nop.Web.Models.Catalog.ProductDetailsModel>();
        RequiredProductDetailsModels = new List<Nop.Web.Models.Catalog.ProductDetailsModel>();

        AvailableNumberOfNights = new List<SelectListItem>();
        AccommodationStartDate = string.Empty;
        AccommodationEndDate = string.Empty;
        Title = string.Empty;
        SeName = string.Empty;
    }

    public IList<OrderFormProductModel> ReservationProductDetailsModels { get; set; }

    //public IList<Nop.Web.Models.Catalog.ProductDetailsModel> ProductDetailsModels { get; set; }

    public IList<Nop.Web.Models.Catalog.ProductDetailsModel> RequiredProductDetailsModels { get; set; }

    public int EventId { get; set; }

    public DateTime SelectedStartDate { get; set; }

    public string AccommodationStartDate { get; set; }

    public string AccommodationEndDate { get; set; }

    public bool UseDateSelector { get; set; }

    public int GroupedProductId { get; set; }

    public string Title { get; set; }

    public int NightSpan { get; set; }

    public int NightsSpanId { get; set; }

    public IList<SelectListItem> AvailableNumberOfNights { get; set; }

    public int UpdatedShoppingCartItemId { get; set; }

    public ShoppingCartType? UpdateShoppingCartItemType { get; set; }

    public bool HasVisibleAttributes { get; set; }

    public string SeName { get; set; }

    public bool DisplayNumberOfNights { get; set; }

    public int MaxProductsToBook { get; set; }

    /// <summary>
    /// A Core-owned, provider-bound, short-lived token for a specialised POS selection journey.
    /// An empty value preserves the normal storefront cart workflow.
    /// </summary>
    public string HandoffToken { get; set; } = string.Empty;
}
