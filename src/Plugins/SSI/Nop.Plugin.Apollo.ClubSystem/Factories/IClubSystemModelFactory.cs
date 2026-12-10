using Nop.Core.Domain.Vendors;

using Nop.Plugin.Apollo.ClubSystem.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Factories;

public partial interface IClubSystemModelFactory
{

    /// <summary>
    /// Prepare Configuration model
    /// </summary>
    /// <param name="model">ConfigureModel</param>
    /// <returns>Configuration model</returns>
    Task<ConfigureModel> PrepareConfigurationModel(ConfigureModel model);

    /// <summary>
    /// Prepare Management model
    /// </summary>
    /// <param name="Management">Management model</param>
    /// <returns>Management model</returns>
    Task<ManagementModel> PrepareManagementModel(ManagementModel model);

}
