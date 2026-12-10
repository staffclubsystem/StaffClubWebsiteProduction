using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Web.Framework.Components;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Factories;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Services;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Components;

/// <summary>
/// Represents view component for setting MicrosoftAuthenticator
/// </summary>
public class MAAuthenticationViewComponent : NopViewComponent
{
    #region Fields

    protected readonly AuthenticationModelFactory _authenticationModelFactory;
    protected readonly IWorkContext _workContext;
    protected readonly MicrosoftAuthenticatorService _microsoftAuthenticatorService;
    protected readonly INotificationService _notificationService;
    protected readonly ILocalizationService _localizationService;

    #endregion

    #region Ctor

    public MAAuthenticationViewComponent(AuthenticationModelFactory authenticationModelFactory,
        IWorkContext workContext,
        MicrosoftAuthenticatorService microsoftAuthenticatorService,
        INotificationService notificationService,
        ILocalizationService localizationService)
    {
        _authenticationModelFactory = authenticationModelFactory;
        _microsoftAuthenticatorService = microsoftAuthenticatorService;
        _workContext = workContext;
        _notificationService = notificationService;
        _localizationService = localizationService;
    }

    #endregion

    #region Methods

    /// <summary>
    ///  Invoke view component
    /// </summary>
    /// <param name="widgetZone">Widget zone name</param>
    /// <param name="additionalData">Additional data</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the view component result
    /// </returns>
    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var model = new AuthModel();
        if (_microsoftAuthenticatorService.IsRegisteredCustomer(customer.Email))
        {
            _notificationService.WarningNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.AlreadyConfigured"));
        }
        model = await _authenticationModelFactory.PrepareAuthModel(model);

        return View("~/Plugins/SSI.MultiFactorAuth.MicrosoftAuthenticator/Views/Customer/MAAuthentication.cshtml", model);
    }

    #endregion
}