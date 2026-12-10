using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

using Nop.Plugin.Apollo.Core.Models;

namespace Nop.Plugin.Apollo.Reservation.Models;

#region Appointment Product Configuration

/// <summary>
/// Represents a Appointment Product Configuration Model
/// </summary>
/// 
public partial record AppointmentProductConfigurationModel : BaseNopEntityModel
{

    #region Ctor

    public AppointmentProductConfigurationModel()
    {
        ProductAvailabilityStatus = new List<SelectListItem>();
        AvailableProducts = new List<SelectListItem>();
        AvailableColors = new List<SelectListItem>();
        AvailableDays = new List<SelectListItem>();
        ProductName = "";
        AppointmentAvailabilityStartDate = "";
        AppointmentAvailabilityEndDate = "";
        ColorName = "";
        Note = "";
        Description = "";
        WaitingList = "";
        DayName = "";
    }

    #endregion

    #region Properties

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.ProductName")]
    public int ProductId { get; set; }
    public IList<SelectListItem> AvailableProducts { get; set; }
    public string ProductName { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AvailabilityStartDate")]
    public string AppointmentAvailabilityStartDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AvailabilityEndDate")]
    public string AppointmentAvailabilityEndDate { get; set; }

    [NopResourceDisplayName("Admin.AccommodationAvailability.Status")]
    public int StatusId { get; set; }

    public IList<SelectListItem> ProductAvailabilityStatus { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Note")]
    public string Note { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Quantity")]
    public int Available { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Remaining")]
    public int Remaining { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.ProductCost")]
    public decimal ProductCost { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Description")]
    public string Description { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.WaitingList")]
    public string WaitingList { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Color")]
    public int ColorId { get; set; }
    public IList<SelectListItem> AvailableColors { get; set; }
    public string ColorName { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Day")]
    public int DayId { get; set; }
    public IList<SelectListItem> AvailableDays { get; set; }
    public string DayName { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentDuration")]
    public int AppointmentDuration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Products.AccommodationSearch.RoomType")]
    public int BookingTypeId { get; set; }

    #endregion

}

public partial record AppointmentProductConfigurationSearchModel : BaseSearchModel
{
    public AppointmentProductConfigurationSearchModel()
    {
        AvailableGroupProducts = new List<SelectListItem>();
        AvailableAssociatedProducts = new List<SelectListItem>();
    }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.AppointmentProductConfiguration.GroupProductId")]
    public int GroupProductId { get; set; }

    public IList<SelectListItem> AvailableGroupProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.AppointmentProductConfiguration.AssociatedProductId")]
    public int AssociatedProductId { get; set; }

    public IList<SelectListItem> AvailableAssociatedProducts { get; set; }

}

public partial record AppointmentProductConfigurationListModel : BasePagedListModel<AppointmentProductConfigurationModel>
{
}

#endregion

#region Appointment Product Default Settings

public record AppointmentProductDefaultSettingsModel : BaseNopEntityModel, ISettingsModel
{
    public AppointmentProductDefaultSettingsModel()
    {
        AppointmentAvailabilityStartDate = "";
        AppointmentAvailabilityEndDate = "";
        AppointmentDuration = 30;
        AppointmentQuantity = 1;
    }

    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentAvailabilityStartDate")]
    public string AppointmentAvailabilityStartDate { get; set; }
    public bool AppointmentAvailabilityStartDate_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentAvailabilityEndDate")]
    public string AppointmentAvailabilityEndDate { get; set; }
    public bool AppointmentAvailabilityEndDate_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentDuration")]
    public int AppointmentDuration { get; set; }
    public bool AppointmentDuration_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Quantity")]
    public int AppointmentQuantity { get; set; }
    public bool AppointmentQuantity_OverrideForStore { get; set; }

}

#endregion

#region Appointment Product Settings

public record AppointmentProductSettingsModel : BaseNopEntityModel
{
    public AppointmentProductSettingsModel()
    {
        ProductTypeExtension = new ProductTypeExtensionModel();
        AvailableProducts = new List<SelectListItem>();
        ProductName = "";
    }

    public int ActiveStoreScopeConfiguration { get; set; }

    public bool IsMultistore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.ProductName")]
    public IList<SelectListItem> AvailableProducts { get; set; }
    public string ProductName { get; set; }

    public ProductTypeExtensionModel ProductTypeExtension { get; set; }

}

public record AppointmentProductSettingsSearchModel : BaseSearchModel
{
    public AppointmentProductSettingsSearchModel()
    {
        AppointmentAvailabilityStartDate = DateTime.Now;
        AppointmentAvailabilityEndDate = DateTime.Now.AddHours(7);
        AppointmentDuration = 30;
    }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.ProductId")]
    public int ProductId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentAvailabilityStartDate")]
    public DateTime AppointmentAvailabilityStartDate { get; set; }
    public bool AppointmentAvailabilityStartDate_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentAvailabilityEndDate")]
    public DateTime AppointmentAvailabilityEndDate { get; set; }
    public bool AppointmentAvailabilityEndDate_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentDuration")]
    public int AppointmentDuration { get; set; }
    public bool AppointmentDuration_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Quantity")]
    public int Quantity { get; set; }
    public bool Quantity_OverrideForStore { get; set; }

}

public partial record AppointmentProductSettingsListModel : BasePagedListModel<AppointmentProductTypeExtensionModel>
{
}

#endregion
