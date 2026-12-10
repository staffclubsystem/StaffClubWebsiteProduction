using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.Core.Models;

public record ConfigureModel : BaseNopModel
{
    public ConfigureModel()
    {
        PublicKey = string.Empty;
        PrivateKey = string.Empty;
        AttachFileLocation = string.Empty;
        ProductAttributeIds = new List<int>();
        AvailableProductAttributes = new List<SelectListItem>();
        AvailableOptionTypes = new List<SelectListItem>();
        AccommodationURLPattern = string.Empty;
        AccommodationAccessEnabled = "none";
        BookingURLPattern = string.Empty;
        BookingAccessEnabled = "none";
        AppointmentURLPattern = string.Empty;
        AppointmentAccessEnabled = "none";
        RentalURLPattern = string.Empty;
        RentalAccessEnabled = "none";
        ReminderCheckTime = string.Empty;
        CampaignCss = string.Empty;
        OptionTypeIds = new List<int>();
    }

    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.PublicKey")]
    public string PublicKey { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.PrivateKey")]
    public string PrivateKey { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.IsEnabled")]
    public bool Enabled { get; set; }
    public bool Enabled_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.AccommodationIsEnabled")]
    public bool AccommodationEnabled { get; set; }
    public bool AccommodationEnabled_OverrideForStore { get; set; }
    public string AccommodationAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.AccommodationURLPattern")]
    public string AccommodationURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.BookingIsEnabled")]
    public bool BookingEnabled { get; set; }
    public bool BookingEnabled_OverrideForStore { get; set; }
    public string BookingAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.BookingURLPattern")]
    public string BookingURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.AppointmentIsEnabled")]
    public bool AppointmentEnabled { get; set; }
    public bool AppointmentEnabled_OverrideForStore { get; set; }
    public string AppointmentAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.AppointmentURLPattern")]
    public string AppointmentURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.RentalIsEnabled")]
    public bool RentalEnabled { get; set; }
    public bool RentalEnabled_OverrideForStore { get; set; }
    public string RentalAccessEnabled { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.RentalURLPattern")]
    public string RentalURLPattern { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductAttribute")]
    public IList<int> ProductAttributeIds { get; set; }
    public bool ProductAttributeId_OverrideForStore { get; set; }
    public IList<SelectListItem> AvailableProductAttributes { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.OptionType")]
    public IList<int> OptionTypeIds { get; set; }
    public bool OptionTypeId_OverrideForStore { get; set; }
    public IList<SelectListItem> AvailableOptionTypes { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.MaximumNumberOfNights")]
    public int MaximumNumberOfNights { get; set; }
    public bool MaximumNumberOfNights_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.DeleteTablesOnUninstall")]
    public bool DeleteTablesOnUninstall { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.DeleteConfigurationDataOnUninstall")]
    public bool DeleteConfigurationDataOnUninstall { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.TestMode")]
    public bool TestMode { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.AttachFileLocation")]
    public string AttachFileLocation { get; set; }
    public bool AttachFileLocation_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.UseCustomTemplatesAjaxCart")]
    public bool UseCustomTemplatesAjaxCart { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.OnlyBookOneProductType")]
    public bool OnlyBookOneProductType { get; set; }
    public bool OnlyBookOneProductType_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.DisplayCartAfterAddingProduct")]
    public bool DisplayCartAfterAddingProduct { get; set; }
    public bool DisplayCartAfterAddingProduct_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.SeparateProductBookings")]
    public bool SeparateProductBookings { get; set; }
    public bool SeparateProductBookings_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.DisplayQuantityEntry")]
    public bool DisplayQuantityEntry { get; set; }
    public bool DisplayQuantityEntry_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.DisplayCustomerCalendar")]
    public bool DisplayCustomerCalendar { get; set; }
    public bool DisplayCustomerCalendar_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.AutomaticallyCancelOrders")]
    public bool AutomaticallyCancelOrders { get; set; }
    public bool AutomaticallyCancelOrders_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.SendOrderReminders")]
    public bool SendOrderReminders { get; set; }
    public bool SendOrderReminders_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.OrderReminderDays")]
    public int OrderReminderDays { get; set; }
    public bool OrderReminderDays_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ReminderCheckTime")]
    public string ReminderCheckTime { get; set; }
    public bool ReminderCheckTime_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.GroupPriceDoNotDisplayZero")]
    public bool GroupPriceDoNotDisplayZero { get; set; }
    public bool GroupPriceDoNotDisplayZero_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductsAllowMultipleAttributes")]
    public bool ProductsAllowMultipleAttributes { get; set; }
    public bool ProductsAllowMultipleAttributes_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ReportFirstNameProductAttributeId")]
    public int ReportFirstNameProductAttributeId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ReportLastNameProductAttributeId")]
    public int ReportLastNameProductAttributeId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.BeforeEndBookings")]
    public bool BeforeEndBookings { get; set; }
    public bool BeforeEndBookings_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.UseDateSelector")]
    public bool UseDateSelector { get; set; }
    public bool UseDateSelector_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.DefaultStartLeadtime")]
    public int DefaultStartLeadtime { get; set; }
    public bool DefaultStartLeadtime_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.DefaultEndLeadtime")]
    public int DefaultEndLeadtime { get; set; }
    public bool DefaultEndLeadtime_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.DefaultLookaheadDays")]
    public int DefaultLookaheadDays { get; set; }
    public bool DefaultLookaheadDays_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.AssociateMembershipProductId")]
    public int AssociateMembershipProductId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.AssociateInvoiceLeadPeriodDays")]
    public int AssociateInvoiceLeadPeriodDays { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.CampaignCss")]
    public string CampaignCss { get; set; }
}
