using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;

/// <summary>
/// Represents plugin configuration model
/// </summary>
public record ConfigurationModel : BaseNopModel
{
    #region Ctor

    public ConfigurationModel()
    {
        MicrosoftAuthenticatorSearchModel = new MicrosoftAuthenticatorSearchModel();
    }

    #endregion

    #region Properties

    [NopResourceDisplayName("Plugins.MultiFactorAuth.MicrosoftAuthenticator.QRPixelsPerModule")]
    public int QRPixelsPerModule { get; set; }

    [NopResourceDisplayName("Plugins.MultiFactorAuth.MicrosoftAuthenticator.BusinessPrefix")]
    public string BusinessPrefix { get; set; }

    [NopResourceDisplayName("Plugins.MultiFactorAuth.MicrosoftAuthenticator.TrustedDeviceDays")]
    public int TrustedDeviceDays { get; set; }

    public MicrosoftAuthenticatorSearchModel MicrosoftAuthenticatorSearchModel { get; set; }

    #endregion
}