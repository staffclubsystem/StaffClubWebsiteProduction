using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.Core.Models;

public record ApolloLocaleResourceSearchModel : BaseSearchModel
{
    #region Ctor

    public ApolloLocaleResourceSearchModel()
    {
        SearchResourceName = string.Empty;
        SearchPluginSystemName = string.Empty;
        AvailableLanguages = new List<SelectListItem>();
        AvailablePlugins = new List<SelectListItem>();
    }

    #endregion

    #region Properties

    [NopResourceDisplayName("Plugin.Apollo.Core.Resources.List.SearchLanguageId")]
    public int SearchLanguageId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.Resources.List.SearchResourceName")]
    public string SearchResourceName { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.Resources.List.SearchPluginSystemName")]
    public string SearchPluginSystemName { get; set; }

    public IList<SelectListItem> AvailableLanguages { get; set; }
    public IList<SelectListItem> AvailablePlugins { get; set; }

    #endregion
}
