using System.ComponentModel.DataAnnotations;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.ClubSystem.Models;

public record ClubAccountActivationModel : BaseNopModel
{
    public string Token { get; set; }

    public string Email { get; set; }

    public Guid Guid { get; set; }

    [NopResourceDisplayName("Account.MembershipRequest.MemberServiceNumber")]
    public string MemberServiceNumber { get; set; }

    [NopResourceDisplayName("Account.Fields.DateOfBirth")]
    public int? DateOfBirthDay { get; set; }

    [NopResourceDisplayName("Account.Fields.DateOfBirth")]
    public int? DateOfBirthMonth { get; set; }

    [NopResourceDisplayName("Account.Fields.DateOfBirth")]
    public int? DateOfBirthYear { get; set; }

    public bool ShowForm { get; set; }

    public string Result { get; set; }

    public string ReturnUrl { get; set; }
}
