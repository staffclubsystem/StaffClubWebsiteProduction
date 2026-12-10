using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.ClubSystem.Models;

public record ConfigureModel : BaseNopModel
{
    public ConfigureModel()
    {
        PublicKey = string.Empty;
        PrivateKey = string.Empty;
        EVoucherProductIds = new List<int>();
        AvailableEVoucherProducts = new List<SelectListItem>();
    }

    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.PublicKey")]
    public string PublicKey { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.PrivateKey")]
    public string PrivateKey { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.IsEnabled")]
    public bool Enabled { get; set; }
    public bool Enabled_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.DeleteTablesOnUninstall")]
    public bool DeleteTablesOnUninstall { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.DeleteConfigurationDataOnUninstall")]
    public bool DeleteConfigurationDataOnUninstall { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.TestMode")]
    public bool TestMode { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.EVoucher.AutoAllocate")]
    public bool AutoAllocate { get; set; }
    public bool AutoAllocate_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.EVoucher.SkuList")]
    public IList<int> EVoucherProductIds { get; set; }
    public bool EVoucherSkuList_OverrideForStore { get; set; }
    public IList<SelectListItem> AvailableEVoucherProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.FamilyRegistration.ChildCutoffYears")]
    public int FamilyChildCutoffYears { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ClubSystem.FamilyRegistration.PartyCutOffDate")]
    public DateTime FamilyPartyCutOffDate { get; set; }

}
