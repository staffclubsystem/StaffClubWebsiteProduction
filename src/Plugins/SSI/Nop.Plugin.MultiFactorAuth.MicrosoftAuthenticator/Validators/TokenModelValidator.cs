using FluentValidation;

using Nop.Services.Localization;
using Nop.Web.Framework.Validators;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Validators;

/// <summary>
/// Represents an <see cref="TokenModel"/> validator.
/// </summary>
public class TokenModelValidator : BaseNopValidator<TokenModel>
{
    public TokenModelValidator(ILocalizationService localizationService)
    {
        RuleFor(model => model.Token).NotEmpty()
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.Fields.Code.Required"));
        RuleFor(model => model.Token).Matches(@"^[0-9]{6,6}$")
            .WithMessageAwait(localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.Fields.Code.Wrong"));
    }
}