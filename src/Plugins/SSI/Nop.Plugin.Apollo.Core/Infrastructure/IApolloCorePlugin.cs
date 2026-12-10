using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Services.Plugins;

namespace Nop.Plugin.Apollo.Core.Infrastructure;

public interface IApolloCorePlugin : IPlugin
{
    IList<string> PluginResourcePrefixes => new List<string>();

    bool DeleteObsoletedPluginResources => false;

    IDictionary<string, string> GetPluginResources();
}

public interface IApolloCorePluginManager
{
    Task<IList<IApolloCorePlugin>> LoadApolloCorePluginsAsync(Customer? customer = null, string pluginSystemName = "", int storeId = 0);

    Task<IPagedList<(string Key, string Value)>> LoadPluginStringResourcesAsync(string pluginSystemName = "", string keyword = "", int languageId = 0, int storeId = 0, int pageIndex = 0, int pageSize = int.MaxValue);
}