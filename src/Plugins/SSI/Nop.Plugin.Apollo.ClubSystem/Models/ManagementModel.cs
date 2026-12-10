using Nop.Web.Framework.Models;

using Nop.Plugin.Apollo.Core.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Models;

public record ManagementModel : BaseNopModel
{
    public ManagementModel()
    {
        ProductTypeExtensionSettingsSearchModel = new ProductTypeExtensionSettingsSearchModel();
    }

    public int ActiveStoreScopeConfiguration { get; set; }

    public ProductTypeExtensionSettingsSearchModel ProductTypeExtensionSettingsSearchModel { get; set; }

}
