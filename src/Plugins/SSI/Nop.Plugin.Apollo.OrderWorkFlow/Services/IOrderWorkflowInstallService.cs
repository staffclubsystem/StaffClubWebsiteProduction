
namespace Nop.Plugin.Apollo.OrderWorkflow.Services;


public partial interface IOrderWorkflowInstallService
{

    #region Methods

    public Task InstallOrderWorkflowProducts(bool install);

    public Task InstallPermissionsAsync(bool install);

    public Task InstallLocalisationAsync(bool install);

    /// <summary>
    /// Ensures payment reminder schedule task, message template, and default day settings exist.
    /// </summary>
    Task EnsurePaymentNotificationArtifactsAsync();

    #endregion

}
