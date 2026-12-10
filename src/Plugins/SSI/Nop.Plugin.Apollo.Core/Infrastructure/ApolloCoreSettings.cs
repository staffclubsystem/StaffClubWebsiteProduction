using Nop.Core.Configuration;

namespace Nop.Plugin.Apollo.Core.Settings;

public class ApolloSharedSettings
{
    public ApolloSharedSettings()
    {
        SupportedStoreThemes = string.Empty;
        AttachFileLocation = string.Empty;
        ReportType = string.Empty;
        ReminderCheckTime = string.Empty;
        SystemLogDefaultRunTime = "07:00";
        LogErrorThreshold = 5;
        BeforeEndBookings = false;
        FontFileName = string.Empty;
        ProductAttributeIds = string.Empty;
        CheckoutAttributeIds = string.Empty;
    }

    public string SupportedStoreThemes { get; set; }

    public string AttachFileLocation { get; set; }

    public bool UseCustomTemplatesAjaxCart { get; set; }

    public bool DisplayQuantityEntry { get; set; }

    public bool DisplayCustomerCalendar { get; set; }

    public bool SeparateProductBookings { get; set; }

    public bool OnlyBookOneProductType { get; set; }

    public bool DisplayCartAfterAddingProduct { get; set; }

    public bool GroupPriceDoNotDisplayZero { get; set; }

    public bool AutomaticallyCancelOrders { get; set; }

    public bool SendOrderReminders { get; set; }

    public int OrderReminderDays { get; set; }

    public string ReminderCheckTime { get; set; }

    public string SystemLogDefaultRunTime { get; set; }

    public int LogErrorThreshold { get; set; }

    public string ReportType { get; set; }

    public float LogoSize { get; set; }

    public string FontFileName { get; set; }

    public float SalesSearchFromDays { get; set; }

    public bool DisplayGroupProductName { get; set; }

    public int ReportFirstNameProductAttributeId { get; set; }

    public int ReportLastNameProductAttributeId { get; set; }

    public bool BeforeEndBookings { get; set; }

    public bool UseDateSelector { get; set; }

    public int DefaultStartLeadtime { get; set; }

    public int DefaultEndLeadtime { get; set; }

    public int DefaultLookaheadDays { get; set; }

    public string ProductAttributeIds { get; set; }

    public string CheckoutAttributeIds { get; set; }

    public bool ProductsAllowMultipleAttributes { get; set; }
}

public class ApolloCoreSettings : ApolloSharedSettings, ISettings
{
    public ApolloCoreSettings()
    {
        PublicKey = string.Empty;
        PrivateKey = string.Empty;
        Enabled = false;
        TestMode = false;
        DeleteTablesOnUninstall = false;
        DeleteConfigurationDataOnUninstall = false;
        AssociateMembershipProductId = 0;
        AssociateInvoiceLeadPeriodDays = 14;
        CampaignCss = string.Empty;
    }

    public string PublicKey { get; set; }

    public string PrivateKey { get; set; }

    public bool Enabled { get; set; }

    public bool TestMode { get; set; }

    public bool DeleteTablesOnUninstall { get; set; }

    public bool DeleteConfigurationDataOnUninstall { get; set; }

    /// <summary>
    /// Catalog product id for Associate Membership (legacy storefront product 156).
    /// </summary>
    public int AssociateMembershipProductId { get; set; }

    /// <summary>
    /// Days before next payment date to create the renewal invoice (legacy period setting).
    /// </summary>
    public int AssociateInvoiceLeadPeriodDays { get; set; }

    /// <summary>CSS applied to campaign content in CKEditor and generated campaign HTML.</summary>
    public string CampaignCss { get; set; }

}

public record ProductDefaultSettings : ISettings
{
    public DateTime AvailabilityStartDate { get; set; }

    public DateTime AvailabilityEndDate { get; set; }

    public int AvailabilityDuration { get; set; }

    public int Quantity { get; set; }
}

public record ProductSystemModeDefaultSettings
{
    public DateTime AvailabilityStartDate { get; set; }

    public DateTime AvailabilityEndDate { get; set; }

    public int AvailabilityDuration { get; set; }

    public int Quantity { get; set; }
}

public class ApolloCoreOrderStatusColorSettings : ISettings
{

    public ApolloCoreOrderStatusColorSettings()
    {
        CustomOrderStatusPending = "#f39b12";           // Yellow
        CustomOrderStatusProcessing = "#00c0ef";        // Blue
        CustomOrderStatusComplete = "#00a65a";          // Green
        CustomOrderStatusCancelled = "#FF0000";         // Red
        CustomOrderStatusQuote = "#7600bc";             // Purple,
        CustomOrderStatusPick = "#cd5c5c";              // IndianRed
        CustomOrderStatusPack = "#964B00";              // Brown;
        CustomOrderStatusPendingDispatch = "#8B0000";   // DarkRed
        CustomOrderStatusPendingPickup = "#dc143c";     // Crimson
        CustomOrderStatusDispatch = "#006400";          // DarkGreen
        CustomOrderStatusOnHold = "#808000";            // Olive
        CustomOrderStatusNewBackorder = "#00FFFF";      // Aqua
        CustomOrderStatusBackorder = "#008B8B"; // DarkCyan
    }

    public string CustomOrderStatusPending { get; set; }

    public string CustomOrderStatusProcessing { get; set; }

    public string CustomOrderStatusComplete { get; set; }

    public string CustomOrderStatusCancelled { get; set; }

    public string CustomOrderStatusQuote { get; set; }

    public string CustomOrderStatusPick { get; set; }

    public string CustomOrderStatusPack { get; set; }

    public string CustomOrderStatusPendingPickup { get; set; }

    public string CustomOrderStatusPendingDispatch { get; set; }

    public string CustomOrderStatusDispatch { get; set; }

    public string CustomOrderStatusOnHold { get; set; }

    public string CustomOrderStatusNewBackorder { get; set; }

    public string CustomOrderStatusBackorder { get; set; }

}
