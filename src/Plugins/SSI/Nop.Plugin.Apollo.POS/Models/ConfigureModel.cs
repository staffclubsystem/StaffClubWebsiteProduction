using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.POS.Models;

public record ConfigureModel : BaseNopModel
{
    public ConfigureModel()
    {
        PublicKey = string.Empty;
        PrivateKey = string.Empty;
        AttachFileLocation = string.Empty;
        ProductAttributeIds = new List<int>();
        AvailableProductAttributes = new List<SelectListItem>();
        AvailableRoomTypes = new List<SelectListItem>();
        SelectedAdminMenuSystemNames = new List<string>();
        AvailableAdminMenuItems = new List<POSMenuOptionModel>();
        AccommodationAccessEnabled = "none";
        BookingURLPattern = string.Empty;
        BookingAccessEnabled = "none";
        AppointmentURLPattern = string.Empty;
        AppointmentAccessEnabled = "none";
        RentalURLPattern = string.Empty;
        RentalAccessEnabled = "none";
        //ProductAppointmentDefaultSettingsModel = new ProductAppointmentDefaultSettingsModel();
        //ProductAppointmentSettingsSearchModel = new ProductAppointmentSettingsSearchModel();
        //ProductAppointmentConfigurationSearchModel = new ProductAppointmentConfigurationSearchModel();
        //ProductTypeExtensionSettingsSearchModel = new ProductTypeExtensionSettingsSearchModel();
    }
    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.PublicKey")]
    public string PublicKey { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.PrivateKey")]
    public string PrivateKey { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.IsEnabled")]
    public bool Enabled { get; set; }
    public bool Enabled_OverrideForStore { get; set; }

    public string AccommodationAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.BookingIsEnabled")]
    public bool BookingEnabled { get; set; }
    public bool BookingEnabled_OverrideForStore { get; set; }
    public string BookingAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.BookingURLPattern")]
    public string BookingURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.AppointmentIsEnabled")]
    public bool AppointmentEnabled { get; set; }
    public bool AppointmentEnabled_OverrideForStore { get; set; }
    public string AppointmentAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.AppointmentURLPattern")]
    public string AppointmentURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.RentalIsEnabled")]
    public bool RentalEnabled { get; set; }
    public bool RentalEnabled_OverrideForStore { get; set; }
    public string RentalAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.RentalURLPattern")]
    public string RentalURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.ProductAttribute")]
    public IList<int> ProductAttributeIds { get; set; }
    public bool ProductAttributeId_OverrideForStore { get; set; }
    public IList<SelectListItem> AvailableProductAttributes { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.RoomType")]
    public IList<int>? RoomTypeIds { get; set; }
    public bool RoomTypeId_OverrideForStore { get; set; }
    public IList<SelectListItem> AvailableRoomTypes { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.MaximumNumofNights")]
    public int MaximumNumofNights { get; set; }
    public bool MaximumNumofNights_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.DeleteTablesOnUninstall")]
    public bool DeleteTablesOnUninstall { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.DeleteConfigurationDataOnUninstall")]
    public bool DeleteConfigurationDataOnUninstall { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.TestMode")]
    public bool TestMode { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.AttachFileLocation")]
    public string AttachFileLocation { get; set; }
    public bool AttachFileLocation_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.UseNopTemplatesAjaxCart")]
    public bool UseNopTemplatesAjaxCart { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.OnlyBookOneProductType")]
    public bool OnlyBookOneProductType { get; set; }
    public bool OnlyBookOneProductType_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.DisplayCartAfterAddingProduct")]
    public bool DisplayCartAfterAddingProduct { get; set; }
    public bool DisplayCartAfterAddingProduct_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.SeperateProductBookings")]
    public bool SeperateProductBookings { get; set; }
    public bool SeperateProductBookings_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.DisplayQuantityEntry")]
    public bool DisplayQuantityEntry { get; set; }
    public bool DisplayQuantityEntry_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.DisplayCustomerCalendar")]
    public bool DisplayCustomerCalendar { get; set; }
    public bool DisplayCustomerCalendar_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.AutomaticallyCancelOrders")]
    public bool AutomaticallyCancelOrders { get; set; }
    public bool AutomaticallyCancelOrders_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.SendOrderReminders")]
    public bool SendOrderReminders { get; set; }
    public bool SendOrderReminders_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.OrderReminderDays")]
    public int OrderReminderDays { get; set; }
    public bool OrderReminderDays_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.GroupPriceDontDisplayZero")]
    public bool GroupPriceDontDisplayZero { get; set; }
    public bool GroupPriceDontDisplayZero_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.BookingsAllowMultipleAttributes")]
    public bool BookingsAllowMultipleAttributes { get; set; }
    public bool BookingsAllowMultipleAttributes_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.ReportFirstNameProductAttributeId")]
    public int ReportFirstNameProductAttributeId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.ReportLastNameProductAttributeId")]
    public int ReportLastNameProductAttributeId { get; set; }

    public IList<string> SelectedAdminMenuSystemNames { get; set; }

    public IList<POSMenuOptionModel> AvailableAdminMenuItems { get; set; }
}

public record POSMenuOptionModel : BaseNopModel
{
    public string SystemName { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string IconClass { get; set; } = string.Empty;

    public int Depth { get; set; }

    public bool Selected { get; set; }

    public bool Available { get; set; } = true;

    public bool HasChildren { get; set; }
}
