using FluentValidation;
using Nop.Plugin.Apollo.ClubSystem.Models;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;

namespace Nop.Plugin.Apollo.ClubSystem.Validators;

public class MembershipRequestValidator : BaseNopValidator<MembershipRequestModel>
{
    public MembershipRequestValidator(ILocalizationService localizationService)
    {
        RuleFor(x => x.FullName)
            .NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Account.MembershipRequest.FullName.Required"));

        RuleFor(x => x.MemberServiceNumber)
            .NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Account.MembershipRequest.MSN.Required"))
            .Must(msn => int.TryParse(msn, out var n) && n >= 10000 && n <= 99999)
            .WithMessageAwait(localizationService.GetResourceAsync("Account.MembershipRequest.MSN.Range"));

        RuleFor(x => x.Email)
            .NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Account.Fields.Email.Required"))
            .EmailAddress()
            .WithMessageAwait(localizationService.GetResourceAsync("Common.WrongEmail"));
    }
}
