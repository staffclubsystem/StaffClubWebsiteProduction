using Nop.Core.Configuration;

namespace Nop.Plugin.Apollo.ClubSystem.Settings;

public class ApolloClubSystemSettings : ISettings
{
    public ApolloClubSystemSettings()
    {
        SupportedStoreThemes = string.Empty;
        PublicKey = string.Empty;
        PrivateKey = string.Empty;
        Enabled = false;
        TestMode = false;
        DeleteTablesOnUninstall = false;
        DeleteConfigurationDataOnUninstall = false;
    }

    public string SupportedStoreThemes { get; set; }

    public string PublicKey { get; set; }

    public string PrivateKey { get; set; }

    public bool Enabled { get; set; }

    public bool TestMode { get; set; }

    public bool DeleteTablesOnUninstall { get; set; }

    public bool DeleteConfigurationDataOnUninstall { get; set; }

}