using Nop.Web.Framework.Models;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;

/// <summary>
/// Represents MicrosoftAuthenticator list model
/// </summary>
public record MicrosoftAuthenticatorListModel : BasePagedListModel<MicrosoftAuthenticatorModel>
{
}