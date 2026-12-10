using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.Core.Models;

public record ApolloLocaleResourceModel : BaseNopEntityModel
{
    public ApolloLocaleResourceModel()
    {
        ResourceName = string.Empty;
        ResourceValue = string.Empty;
        ResourceNameLanguageId = string.Empty;
    }   

    #region Properties

    [NopResourceDisplayName("Plugin.Apollo.Core.Resources.Fields.Name")]
    public string ResourceName { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.Resources.Fields.Value")]
    public string ResourceValue { get; set; }

    public string ResourceNameLanguageId { get; set; }

    public int LanguageId { get; set; }

    #endregion
}
