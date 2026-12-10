using Nop.Plugin.Apollo.POS.Models;

namespace Nop.Plugin.Apollo.POS.Factories;

public partial interface IPOSModelFactory
{

    /// <summary>
    /// Prepare Configration model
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
}
