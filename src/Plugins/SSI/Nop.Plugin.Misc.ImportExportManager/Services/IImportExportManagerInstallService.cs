namespace Nop.Plugin.Misc.ImportExportManager.Services;

public partial interface IImportExportManagerInstallService
{

    #region Methods

    public Task InstallPermissionsAsync(bool install);

    public Task InstallLocalisationAsync(bool install);

    #endregion

}
