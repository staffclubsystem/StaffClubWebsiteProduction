using Nop.Web.Framework.Models;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;

/// <summary>
/// Represents MicrosoftAuthenticator model
/// </summary>
public record MicrosoftAuthenticatorModel : BaseNopEntityModel
{
    public string Customer { get; set; }

    public string SecretKey { get; set; }
}