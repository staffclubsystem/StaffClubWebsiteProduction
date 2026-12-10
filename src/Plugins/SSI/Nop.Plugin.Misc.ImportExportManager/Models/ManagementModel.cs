using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.ImportExportManager.Models;

public record ManagementModel : BaseNopModel
{
    public ManagementModel()
    {
    }

    public int ActiveStoreScopeConfiguration { get; set; }

}
