using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Misc.ImportExportManager.Models;

public record ConfigurationModel : BaseNopModel
{
    public ConfigurationModel()
    {
        PublicKey = string.Empty;
        PrivateKey = string.Empty;
        ImportExportURLPattern = "";
    }
    public int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImportExportManager.PublicKey")]
    public string PublicKey { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImportExportManager.PrivateKey")]
    public string PrivateKey { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImportExportManager.IsEnabled")]
    public bool Enabled { get; set; }
    public bool Enabled_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImportExportManager.TestMode")]
    public bool TestMode { get; set; }
    public bool TestMode_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImportExportManager.ShippingProductsList")]
    public string ShippingProductsList { get; set; }
    public bool ShippingProductsList_OverrideForStore { get; set; }

    [NopResourceDisplayName("Plugins.Misc.ImportExportManager.ImportExportURLPattern")]
    public string ImportExportURLPattern { get; set; }

}
