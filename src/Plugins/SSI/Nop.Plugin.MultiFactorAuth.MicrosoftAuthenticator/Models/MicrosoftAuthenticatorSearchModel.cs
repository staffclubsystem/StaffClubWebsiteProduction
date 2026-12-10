using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;

/// <summary>
/// Represents MicrosoftAuthenticator search model
/// </summary>
public record MicrosoftAuthenticatorSearchModel : BaseSearchModel
{
    [NopResourceDisplayName("Admin.Customers.Customers.List.SearchEmail")]
    public string SearchEmail { get; set; }

    public bool HideSearchBlock { get; set; }
}