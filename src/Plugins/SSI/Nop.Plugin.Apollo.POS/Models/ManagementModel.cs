using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.POS.Models;

public record ManagementModel : BaseNopModel
{
    public ManagementModel()
    {

    }

    public int ActiveStoreScopeConfiguration { get; set; }

}
