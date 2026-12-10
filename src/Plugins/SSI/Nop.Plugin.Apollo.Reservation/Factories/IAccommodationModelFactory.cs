using Nop.Core.Domain.Vendors;

using Nop.Plugin.Apollo.Reservation.Models;

namespace Nop.Plugin.Apollo.Reservation.Factories;

public partial interface IAccommodationModelFactory
{

    /// <summary>
    /// Prepare Configuration model
    /// </summary>
    /// <param name="model">ConfigureModel</param>
    /// <returns>Configuration model</returns>
    public Task<ConfigureModel> PrepareConfigurationModel(ConfigureModel model);

    /// <summary>
    /// Prepare Management model
    /// </summary>
    /// <param name="model">ManagementModel model</param>
    /// <returns>Configuration model</returns>
    public Task<ManagementModel> PrepareManagementModel(ManagementModel model);

    /// <summary>
    /// Prepare accommodation model
    /// </summary>
    /// <param name="accommodationModel">AccommodationModel  model</param>
    /// <returns>Accommodation model</returns>
    public Task<AccommodationModel> PrepareAccommodationModelAsync(AccommodationModel accommodationModel);

    /// <summary>
    /// Prepare accommodation model
    /// </summary>
    /// <param name="accommodationModel">AccommodationModel  model</param>
    /// <returns>Accommodation model</returns>
    public AppointmentProductConfigurationModel PrepareAccommodationAvailabilityEditModel(AppointmentProductConfigurationModel accommodationAvailabilityEditModel);

    public Task<AppointmentProductConfigurationSearchModel> ProductAppointmentConfigurationSearchModel(int storeScope);

    public Task<AppointmentProductDefaultSettingsModel> PrepareAppointmentProductDefaultSettingsModel(int storeScope, Vendor? vendor = null);

    public Task<GeneralEventProductDefaultSettingsModel> PrepareGeneralEventProductDefaultSettingsModel(int storeScope, Vendor? vendor = null);
}
