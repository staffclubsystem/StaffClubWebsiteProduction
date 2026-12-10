using FluentValidation;

using Nop.Services.Localization;
using Nop.Web.Framework.Validators;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Validators;

/// <summary>
/// Represents an <see cref="AuthModel"/> validator.
/// </summary>
public class AuthModelValidator : BaseNopValidator<AuthModel>
{
    public AuthModelValidator(ILocalizationService localizationService)
    {
        RuleFor(model => model.Code).NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.Fields.Code.Required"));
        RuleFor(model => model.Code).Matches(@"^[0-9]{6,6}$")
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.Fields.Code.Wrong"));
    }
}