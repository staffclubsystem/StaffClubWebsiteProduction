using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

using Nop.Plugin.Apollo.Core.Models;

namespace Nop.Plugin.Apollo.Reservation.Models;

#region General Event Product Configuration

/// <summary>
/// Represents a General Event Product Configuration Model
/// </summary>
/// 
public partial record GeneralEventProductConfigurationModel : BaseNopEntityModel
{

    #region Ctor

    public GeneralEventProductConfigurationModel()
    {
        ProductAvailabilityStatus = new List<SelectListItem>();
        AvailableProducts = new List<SelectListItem>();
        AvailableColors = new List<SelectListItem>();
        AvailableDays = new List<SelectListItem>();
        ProductName = "";
        GeneralEventAvailabilityStartDate = "";
        GeneralEventAvailabilityEndDate = "";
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
    public string GeneralEventAvailabilityStartDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AvailabilityEndDate")]
    public string GeneralEventAvailabilityEndDate { get; set; }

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

public partial record GeneralEventProductConfigurationSearchModel : BaseSearchModel
{
    public GeneralEventProductConfigurationSearchModel()
    {
        AvailableGroupProducts = new List<SelectListItem>();
        AvailableAssociatedProducts = new List<SelectListItem>();
    }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.GeneralEventProductConfiguration.GroupProductId")]
    public int GroupProductId { get; set; }

    public IList<SelectListItem> AvailableGroupProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.GeneralEventProductConfiguration.AssociatedProductId")]
    public int AssociatedProductId { get; set; }

    public IList<SelectListItem> AvailableAssociatedProducts { get; set; }

}

public partial record GeneralEventProductConfigurationListModel : BasePagedListModel<GeneralEventProductConfigurationModel>
{
}

#endregion

#region General Event Product Default Settings

public record GeneralEventProductDefaultSettingsModel : BaseNopEntityModel, ISettingsModel
{
    public GeneralEventProductDefaultSettingsModel()
    {
        GeneralEventAvailabilityStartDate = "";
        GeneralEventAvailabilityEndDate = "";
        GeneralEventDuration = 30;
        GeneralEventQuantity = 1;
    }

    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentAvailabilityStartDate")]
    public string GeneralEventAvailabilityStartDate { get; set; }
    public bool GeneralEventAvailabilityStartDate_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentAvailabilityEndDate")]
    public string GeneralEventAvailabilityEndDate { get; set; }
    public bool GeneralEventAvailabilityEndDate_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentDuration")]
    public int GeneralEventDuration { get; set; }
    public bool GeneralEventDuration_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Quantity")]
    public int GeneralEventQuantity { get; set; }
    public bool GeneralEventQuantity_OverrideForStore { get; set; }

}

#endregion

#region General Event Product Settings

public record GeneralEventProductSettingsModel : BaseNopEntityModel
{
    public GeneralEventProductSettingsModel()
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

public record GeneralEventProductSettingsSearchModel : BaseSearchModel
{
    public GeneralEventProductSettingsSearchModel()
    {
        GeneralEventAvailabilityStartDate = DateTime.Now;
        GeneralEventAvailabilityEndDate = DateTime.Now.AddHours(7);
        GeneralEventDuration = 30;
    }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.ProductId")]
    public int ProductId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentAvailabilityStartDate")]
    public DateTime GeneralEventAvailabilityStartDate { get; set; }
    public bool GeneralEventAvailabilityStartDate_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentAvailabilityEndDate")]
    public DateTime GeneralEventAvailabilityEndDate { get; set; }
    public bool GeneralEventAvailabilityEndDate_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AppointmentDuration")]
    public int GeneralEventDuration { get; set; }
    public bool GeneralEventDuration_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Quantity")]
    public int GeneralEventQuantity { get; set; }
    public bool GeneralEventQuantity_OverrideForStore { get; set; }

}

public partial record GeneralEventProductSettingsListModel : BasePagedListModel<GeneralEventProductTypeExtensionModel>
{
}

#endregion
