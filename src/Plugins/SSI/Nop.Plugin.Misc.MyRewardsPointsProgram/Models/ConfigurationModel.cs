using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Models
{
    public record ConfigurationModel : BaseNopModel
    {
        public ConfigurationModel()
        {
            PublicKey = string.Empty;
            PrivateKey = string.Empty;
        }

        public int ActiveStoreScopeConfiguration { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.IsEnabled")]
        public bool Enabled { get; set; }
        public bool Enabled_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.PublicKey")]
        public string PublicKey { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.PrivateKey")]
        public string PrivateKey { get; set; }

    }
}
