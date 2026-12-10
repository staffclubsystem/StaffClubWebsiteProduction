using Nop.Plugin.Apollo.Core.Models;

namespace Nop.Plugin.Apollo.Core.Factories;

public partial interface ICoreModelFactory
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

}
