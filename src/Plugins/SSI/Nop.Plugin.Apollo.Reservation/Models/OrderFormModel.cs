using Nop.Core.Domain.Orders;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.Reservation.Models;

public record OrderFormProductModel : BaseNopEntityModel
{
    public OrderFormProductModel()
    {
        ProductDetailsModel = new Nop.Web.Models.Catalog.ProductDetailsModel();
    }

    public Web.Models.Catalog.ProductDetailsModel ProductDetailsModel { get; set; }

    public int Remaining { get; set; }

    public int CanBook { get; set; }
}

public record BookingOrderFormModel : BaseNopModel
{
    public BookingOrderFormModel()
    {
        BookingProductDetailsModels = new List<OrderFormProductModel>();
        RequiredProductDetailsModels = new List<Web.Models.Catalog.ProductDetailsModel>();

        AccommodationStartDate = "";
        Title = "";
        SeName = "";
    }

    public IList<OrderFormProductModel> BookingProductDetailsModels { get; set; }

    public IList<Web.Models.Catalog.ProductDetailsModel> RequiredProductDetailsModels { get; set; }

    public int EventId { get; set; }

    public string AccommodationStartDate { get; set; }

    public int GroupedProductId { get; set; }

    public string Title { get; set; }

    public int NightSpan { get; set; }

    public int NightsSpanId { get; set; }

    public int UpdatedShoppingCartItemId { get; set; }

    public ShoppingCartType? UpdateShoppingCartItemType { get; set; }

    public bool HasVisibleAttributes { get; set; }

    public string SeName { get; set; }
}
