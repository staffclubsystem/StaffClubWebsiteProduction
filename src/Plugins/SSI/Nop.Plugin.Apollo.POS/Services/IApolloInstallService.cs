namespace Nop.Plugin.Apollo.POS.Services;

public partial interface IApolloPOSInstallService
{

    #region Methods

    public Task InstallLocalisationAsync(bool install);

    public Task InstallCommonAsync(bool install);

    public Task InstallPermissionsAsync(bool install);

    public Task InstallTasksAsync(bool install);

    #endregion

    //#region Accommodation Methods

    //public Task InstallAccommodationProductsAsync(bool install);

    //public Task InstallBookingProductsAsync(bool install);

    //public Task InstallAppointmentProductsAsync(bool install);

    //public Task InstallRentalProductsAsync(bool install);

    //#endregion

}
