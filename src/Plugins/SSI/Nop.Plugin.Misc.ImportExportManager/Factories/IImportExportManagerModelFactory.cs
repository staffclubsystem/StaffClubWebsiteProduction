using Nop.Plugin.Misc.ImportExportManager.Models;

namespace Nop.Plugin.Misc.ImportExportManager.Factories;

public partial interface IImportExportManagerModelFactory
{

    /// <summary>
    /// Prepare Configration model
    /// </summary>
    /// <param name="model">ConfigureModel</param>
    /// <returns>Configuration model</returns>
    public Task<ConfigurationModel> PrepareConfigurationModel(ConfigurationModel model);

}
