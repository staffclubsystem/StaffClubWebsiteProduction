using Nop.Core.Configuration;

namespace Nop.Plugin.Apollo.POS.Settings;

public class ApolloPOSSettings : ISettings
{
    public const string DefaultImportedAdminMenuItemsJson =
        "[{\"MenuSystemName\":\"Nop.Plugin.Apollo.OrderWorkflow.Menu\",\"IncludeChildren\":true,\"DisplayOrder\":0,\"Enabled\":true}]";

    public ApolloPOSSettings()
    {
        PublicKey = string.Empty;
        PrivateKey = string.Empty;
        Enabled = false;
        TestMode = false;
        DeleteTablesOnUninstall = false;
        DeleteConfigurationDataOnUninstall = false;
        AttachFileLocation = string.Empty;
        DepositProductIds = string.Empty;
        DepositAmount = 0m;
        ImportedAdminMenuItemsJson = DefaultImportedAdminMenuItemsJson;
    }

    public string SupportedStoreThemes { get; set; }

    public string PublicKey { get; set; }

    public string PrivateKey { get; set; }

    public bool Enabled { get; set; }

    public bool TestMode { get; set; }

    public bool DeleteTablesOnUninstall { get; set; }

    public bool DeleteConfigurationDataOnUninstall { get; set; }

    public string AttachFileLocation { get; set; }

    /// <summary>Comma-separated product identifiers that require a deposit at checkout.</summary>
    public string DepositProductIds { get; set; }

    /// <summary>Fixed deposit charged per cart unit for configured products.</summary>
    public decimal DepositAmount { get; set; }

    /// <summary>JSON-serialized admin menu branches selected for display in the POS menu.</summary>
    public string ImportedAdminMenuItemsJson { get; set; }

}

public class ApolloStatusColorSettings : ISettings
{
    public ApolloStatusColorSettings()
    {
        ApolloAvailabilityStatusClosed = "#0000FF";             // Blue
        ApolloAvailabilityStatusBooked = "#FF0000";             // Red
        ApolloAvailabilityStatusAvailable = "#008000";          // Green
        ApolloAvailabilityStatusNotAvailable = "#008B8B";       // DarkCyan
        ApolloAvailabilityStatusLowAvailability = "#FFA500";    // Orange,
        ApolloAvailabilityStatusDepositPaid = "#FF00FF";        // Fuchsia
        ApolloAvailabilityStatusNotPaid = "#FF0000";            // Red;
        ApolloAvailabilityStatusPaid = "#008000";               // Green
        ApolloAvailabilityStatusProcessing = "#FF7F50";         // Coral
        ApolloAvailabilityStatusPickedUp = "#808000";           // Olive
        ApolloAvailabilityStatusReturned = "#800080";           // Purple
        ApolloAvailabilityStatusConfiguration = "#B0BEC5";      // BlueGrey
    }

    public string ApolloAvailabilityStatusClosed { get; set; }

    public string ApolloAvailabilityStatusBooked { get; set; } 

    public string ApolloAvailabilityStatusAvailable { get; set; }

    public string ApolloAvailabilityStatusNotAvailable { get; set; }

    public string ApolloAvailabilityStatusLowAvailability { get; set; }

    public string ApolloAvailabilityStatusDepositPaid { get; set; }

    public string ApolloAvailabilityStatusNotPaid { get; set; }

    public string ApolloAvailabilityStatusPaid { get; set; }

    public string ApolloAvailabilityStatusProcessing { get; set; }

    public string ApolloAvailabilityStatusPickedUp { get; set; }

    public string ApolloAvailabilityStatusReturned { get; set; }

    public string ApolloAvailabilityStatusConfiguration { get; set; }

}

public class ApolloAccessSettings : ISettings
{
    public bool AccessSystem { get; set; }

    public bool AccessAccommodation { get; set; }

    public bool AccessBooking { get; set; }

    public bool AccessAppointment { get; set; }

    public bool AccessRental { get; set; }

}
