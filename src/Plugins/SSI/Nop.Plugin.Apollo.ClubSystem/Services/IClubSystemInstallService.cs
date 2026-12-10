using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public partial interface IClubSystemInstallService : IApolloInstallService
{

    #region Methods

    public Task InstallLocalisationAsync(bool install);

    public Task InstallCommonAsync(bool install);

    #endregion

    #region Product Methods

    public Task InstallProductsAsync(bool install);

    Task SyncMembershipPluginDataAsync();

    Task EnsureFamilyRegistrationDataAsync();

    Task ConfigureMemberOnlyAccessAsync();

    Task ConfigureCustomerRegistrationSettingsAsync();

    #endregion

}
