using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.Reservation.Models;

public record ConfigureModel : BaseNopModel
{
    public ConfigureModel()
    {
        PublicKey = string.Empty;
        PrivateKey = string.Empty;
        AttachFileLocation = string.Empty;      
        AvailableProductAttributes = new List<SelectListItem>();
        AvailableRoomTypes = new List<SelectListItem>();
        AccommodationURLPattern = string.Empty;
        AccommodationAccessEnabled = "none";
        BookingURLPattern = string.Empty;
        BookingAccessEnabled = "none";
        AppointmentURLPattern = string.Empty;
        AppointmentAccessEnabled = "none";
        RentalURLPattern = string.Empty;
        RentalAccessEnabled = "none";
        ReminderCheckTime = string.Empty;
        CustomBookingFormStyles = string.Empty;
        ProductAttributeIds = new List<int>();
        RoomTypeIds = new List<int>();
    }

    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.PublicKey")]
    public string PublicKey { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.PrivateKey")]
    public string PrivateKey { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.IsEnabled")]
    public bool Enabled { get; set; }
    public bool Enabled_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.AccommodationIsEnabled")]
    public bool AccommodationEnabled { get; set; }
    public bool AccommodationEnabled_OverrideForStore { get; set; }
    public string AccommodationAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.AccommodationURLPattern")]
    public string AccommodationURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.BookingIsEnabled")]
    public bool BookingEnabled { get; set; }
    public bool BookingEnabled_OverrideForStore { get; set; }
    public string BookingAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.BookingURLPattern")]
    public string BookingURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.AppointmentIsEnabled")]
    public bool AppointmentEnabled { get; set; }
    public bool AppointmentEnabled_OverrideForStore { get; set; }
    public string AppointmentAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.AppointmentURLPattern")]
    public string AppointmentURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.RentalIsEnabled")]
    public bool RentalEnabled { get; set; }
    public bool RentalEnabled_OverrideForStore { get; set; }
    public string RentalAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.RentalURLPattern")]
    public string RentalURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.ProductAttribute")]
    public IList<int> ProductAttributeIds { get; set; }
    public bool ProductAttributeId_OverrideForStore { get; set; }
    public IList<SelectListItem> AvailableProductAttributes { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.RoomType")]
    public IList<int> RoomTypeIds { get; set; }
    public bool RoomTypeId_OverrideForStore { get; set; }
    public IList<SelectListItem> AvailableRoomTypes { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.MaximumNumberOfNights")]
    public int MaximumNumberOfNights { get; set; }
    public bool MaximumNumberOfNights_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.DeleteTablesOnUninstall")]
    public bool DeleteTablesOnUninstall { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.DeleteConfigurationDataOnUninstall")]
    public bool DeleteConfigurationDataOnUninstall { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.TestMode")]
    public bool TestMode { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.AttachFileLocation")]
    public string AttachFileLocation { get; set; }
    public bool AttachFileLocation_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.UseCustomTemplatesAjaxCart")]
    public bool UseCustomTemplatesAjaxCart { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.OnlyBookOneProductType")]
    public bool OnlyBookOneProductType { get; set; }
    public bool OnlyBookOneProductType_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.DisplayCartAfterAddingProduct")]
    public bool DisplayCartAfterAddingProduct { get; set; }
    public bool DisplayCartAfterAddingProduct_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.SeparateProductBookings")]
    public bool SeparateProductBookings { get; set; }
    public bool SeparateProductBookings_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.DisplayQuantityEntry")]
    public bool DisplayQuantityEntry { get; set; }
    public bool DisplayQuantityEntry_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.DisplayCustomerCalendar")]
    public bool DisplayCustomerCalendar { get; set; }
    public bool DisplayCustomerCalendar_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.AutomaticallyCancelOrders")]
    public bool AutomaticallyCancelOrders { get; set; }
    public bool AutomaticallyCancelOrders_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.SendOrderReminders")]
    public bool SendOrderReminders { get; set; }
    public bool SendOrderReminders_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.OrderReminderDays")]
    public int OrderReminderDays { get; set; }
    public bool OrderReminderDays_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.ReminderCheckTime")]
    public string ReminderCheckTime { get; set; }
    public bool ReminderCheckTime_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.GroupPriceDoNotDisplayZero")]
    public bool GroupPriceDoNotDisplayZero { get; set; }
    public bool GroupPriceDoNotDisplayZero_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.BookingsAllowMultipleAttributes")]
    public bool BookingsAllowMultipleAttributes { get; set; }
    public bool BookingsAllowMultipleAttributes_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.ReportFirstNameProductAttributeId")]
    public int ReportFirstNameProductAttributeId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.ReportLastNameProductAttributeId")]
    public int ReportLastNameProductAttributeId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.BeforeEndBookings")]
    public bool BeforeEndBookings { get; set; }
    public bool BeforeEndBookings_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.UseDateSelector")]
    public bool UseDateSelector { get; set; }
    public bool UseDateSelector_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.DefaultStartLeadtime")]
    public int DefaultStartLeadtime { get; set; }
    public bool DefaultStartLeadtime_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.DefaultEndLeadtime")]
    public int DefaultEndLeadtime { get; set; }
    public bool DefaultEndLeadtime_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.DefaultLookaheadDays")]
    public int DefaultLookaheadDays { get; set; }
    public bool DefaultLookaheadDays_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.CustomBookingFormStyles")]
    public string CustomBookingFormStyles { get; set; }
    public bool CustomBookingFormStyles_OverrideForStore { get; set; }
}
