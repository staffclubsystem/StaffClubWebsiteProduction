using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Reservation.Services;

public partial interface IReservationInstallService : IApolloInstallService
{

    #region Methods

    public Task InstallAccommodationProductsAsync(bool install);

    public Task InstallBookingProductsAsync(bool install);

    public Task InstallAppointmentProductsAsync(bool install);

    public Task InstallRentalProductsAsync(bool install);

    public Task InstallLocalisationAsync(bool install);

    public Task InstallCommonAsync(bool install);

    public Task InstallPermissionsAsync(bool install);

    public Task InstallTasksAsync(bool install);

    #endregion

}
