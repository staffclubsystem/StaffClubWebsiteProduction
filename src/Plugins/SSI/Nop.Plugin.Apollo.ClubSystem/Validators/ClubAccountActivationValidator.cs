using FluentValidation;
using Nop.Plugin.Apollo.ClubSystem.Models;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;

namespace Nop.Plugin.Apollo.ClubSystem.Validators;

public class ClubAccountActivationValidator : BaseNopValidator<ClubAccountActivationModel>
{
    public ClubAccountActivationValidator(ILocalizationService localizationService)
    {
        RuleFor(x => x.MemberServiceNumber)
            .NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Account.MembershipRequest.MSN.Required"));

        RuleFor(x => x.DateOfBirthDay)
            .NotNull()
            .WithMessageAwait(localizationService.GetResourceAsync("Account.Fields.DateOfBirth.Required"));

        RuleFor(x => x.DateOfBirthMonth)
            .NotNull()
            .WithMessageAwait(localizationService.GetResourceAsync("Account.Fields.DateOfBirth.Required"));

        RuleFor(x => x.DateOfBirthYear)
            .NotNull()
            .WithMessageAwait(localizationService.GetResourceAsync("Account.Fields.DateOfBirth.Required"));
    }
}
