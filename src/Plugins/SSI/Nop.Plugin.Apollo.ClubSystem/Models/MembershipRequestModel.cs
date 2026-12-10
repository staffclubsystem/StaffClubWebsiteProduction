using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.ClubSystem.Models;

public record MembershipRequestModel
{
    [NopResourceDisplayName("Account.MembershipRequest.FullName")]
    public string FullName { get; set; }

    [NopResourceDisplayName("Account.MembershipRequest.MemberServiceNumber")]
    public string MemberServiceNumber { get; set; }

    [NopResourceDisplayName("Account.Fields.Email")]
    public string Email { get; set; }

    public bool DisplayCaptcha { get; set; }
}
