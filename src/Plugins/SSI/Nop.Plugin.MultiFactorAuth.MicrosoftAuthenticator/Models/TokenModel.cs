using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;

/// <summary>
/// Represents verification model
/// </summary>
public record TokenModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.MultiFactorAuth.MicrosoftAuthenticator.Customer.VerificationToken")]
    public string Token { get; set; }

    public string BackupCode { get; set; }

    public bool BackupCodeUsed { get; set; }
}