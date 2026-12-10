using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.Reservation.Models;

public partial record AccommodationModel : BaseNopEntityModel
{
    #region Ctor

    public AccommodationModel()
    {
        AvailableGroupProducts = new List<SelectListItem>();
        AvailableAssociatedProducts = new List<SelectListItem>();
        AvailableStatus = new List<SelectListItem>();
        Color = new List<SelectListItem>();
        EventName = "";
        Note = "";
        Description = "";
        //AssociatedProductId = new List<int>();
        //GroupProductId = new List<int>();
        Name = "";
        WaitingList = "";
        AvailableBookingTypes = new List<SelectListItem>();
    }

    #endregion

    #region Properties

    public bool IsLoggedInAsVendor { get; set; }

    public bool AllowVendorsToImportProducts { get; set; }

    public int ProductId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Event")]
    public string EventName { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Note")]
    public string Note { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Description")]
    public string Description { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.EventStartDateTimeUtc")]
    public DateTime EventStartDateTimeUtc { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.EventEndDateTimeUtc")]
    public DateTime EventEndDateTimeUtc { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.IsDelete")]
    public bool IsDelete { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.StatusId")]
    public int StatusId { get; set; }
    public IList<SelectListItem> AvailableStatus { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.ProductCost")]
    public decimal ProductCost { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Available")]
    public int Available { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Remaining")]
    public int Remaining { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.GroupProductId")]
    public int GroupProductId { get; set; }
    public IList<SelectListItem> AvailableGroupProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AssociatedProductId")]
    public int AssociatedProductId { get; set; }
    public IList<SelectListItem> AvailableAssociatedProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Name")]
    public string Name { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.WaitingList")]
    public string WaitingList { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Color")]
    public int ColorId { get; set; }
    public IList<SelectListItem> Color { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Products.AccommodationSearch.RoomType")]
    public int BookingTypeId { get; set; }
    public IList<SelectListItem> AvailableBookingTypes { get; set; }

    #endregion
}
