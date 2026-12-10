using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Localization;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Plugins;

namespace Nop.Plugin.Apollo.Core.Infrastructure;

public class ApolloCorePluginManager : PluginManager<IApolloCorePlugin>, IApolloCorePluginManager
{
    private readonly ILocalizationService _localizationService;

    public ApolloCorePluginManager(IPluginService pluginService, ILocalizationService localizationService, ICustomerService customerService)
        : base(customerService, pluginService)
    {
        _localizationService = localizationService;
    }

    public virtual async Task<IList<IApolloCorePlugin>> LoadApolloCorePluginsAsync(Customer? customer = null, string pluginSystemName = "", int storeId = 0)
    {
        return (await ((PluginManager<IApolloCorePlugin>)this).LoadAllPluginsAsync(customer, storeId)).Where((IApolloCorePlugin plugin) => string.IsNullOrWhiteSpace(pluginSystemName) || ((PluginDescriptorBaseInfo)((IPlugin)plugin).PluginDescriptor).SystemName.Equals(pluginSystemName)).ToList();
    }

    public virtual async Task<IPagedList<(string Key, string Value)>> LoadPluginStringResourcesAsync(string pluginSystemName = "", string keyword = "", int languageId = 0, int storeId = 0, int pageIndex = 0, int pageSize = int.MaxValue)
    {
        List<KeyValuePair<string, string>> list = (from x in (await LoadApolloCorePluginsAsync(null, pluginSystemName, storeId)).SelectMany((IApolloCorePlugin x) => 
            from y in x.GetPluginResources()                                                                                                                                                                    
            where string.IsNullOrWhiteSpace(keyword) || y.Key.Contains(keyword, StringComparison.InvariantCultureIgnoreCase)                                                                                                                                                                 select y)
            orderby x.Key
            select x).ToList();

        int total = list.Count;
        list = list.Skip(pageIndex * pageSize).Take(pageSize).ToList();
        List<(string, string)> pagedResources = new List<(string, string)>();
        foreach (KeyValuePair<string, string> item in list)
        {
            string resource = await _localizationService.GetResourceAsync(item.Key, languageId, false, "", true);
            if (string.IsNullOrEmpty(resource))
            {
                resource = item.Value;
                await _localizationService.InsertLocaleStringResourceAsync(new LocaleStringResource
                {
                    ResourceName = item.Key,
                    LanguageId = languageId,
                    ResourceValue = resource
                });
            }

            pagedResources.Add((item.Key, resource));
        }

        return (IPagedList<(string Key, string Value)>)(object)new PagedList<(string, string)>((IList<(string, string)>)pagedResources, pageIndex, pageSize, (int?)total);
    }
}