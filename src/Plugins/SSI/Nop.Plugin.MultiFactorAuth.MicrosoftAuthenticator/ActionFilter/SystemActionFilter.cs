using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Data;
using Nop.Services.Authentication.MultiFactor;
using Nop.Services.Common;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Services;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.ActionFilter;

public class SystemActionFilter : IAsyncActionFilter
{

    #region Fields

    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IMultiFactorAuthenticationPluginManager _multiFactorAuthenticationPluginManager;
    protected readonly IPermissionService _permissionService;
    protected readonly IWorkContext _workContext;
    protected readonly ILocalizationService _localizationService;
    protected readonly INotificationService _notificationService;
    protected readonly MicrosoftAuthenticatorService _microsoftAuthenticatorService;
    protected readonly MultiFactorAuthenticationSettings _multiFactorAuthenticationSettings;

    #endregion

    #region Ctor

    public SystemActionFilter(IGenericAttributeService genericAttributeService,
        IMultiFactorAuthenticationPluginManager multiFactorAuthenticationPluginManager,
        IPermissionService permissionService,
        IWorkContext workContext,
        ILocalizationService localizationService,
        INotificationService notificationService,
        MicrosoftAuthenticatorService microsoftAuthenticatorService,
        MultiFactorAuthenticationSettings multiFactorAuthenticationSettings)
    {
        _genericAttributeService = genericAttributeService;
        _multiFactorAuthenticationPluginManager = multiFactorAuthenticationPluginManager;
        _permissionService = permissionService;
        _workContext = workContext;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _microsoftAuthenticatorService = microsoftAuthenticatorService;
        _multiFactorAuthenticationSettings = multiFactorAuthenticationSettings;
    }

    #endregion

    /// <summary>
    /// Called asynchronously before the action, after model binding is complete.
    /// </summary>
    /// <param name="context">A context for action filters</param>
    /// <param name="next">A delegate invoked to execute the next action filter or the action itself</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        await ValidateAuthenticationForceAsync(context);
        if (context.Result == null)
            await next();
    }

    /// <summary>
    /// Called asynchronously before the action, after model binding is complete.
    /// </summary>
    /// <param name="context">A context for action filters</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task ValidateAuthenticationForceAsync(ActionExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (context.HttpContext.Request == null)
            return;

        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        //whether the feature is enabled
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Security.ENABLE_MULTI_FACTOR_AUTHENTICATION))
            return;

        //don't validate on the 'Multi-factor authentication settings' page
        var actionDescriptor = context.ActionDescriptor as ControllerActionDescriptor;
        var actionName = actionDescriptor?.ActionName;
        var controllerName = actionDescriptor?.ControllerName;
        if (string.IsNullOrEmpty(actionName) || string.IsNullOrEmpty(controllerName))
            return;

        if (controllerName.Equals("Customer", StringComparison.InvariantCultureIgnoreCase) &&
            actionName.Equals("MultiFactorAuthentication", StringComparison.InvariantCultureIgnoreCase))
        {
            return;
        }

        if (actionDescriptor.RouteValues.Any(x => (x.Value != null && x.Value.Contains("Admin"))) ||
            actionName == "Info" || actionName == "Logout" || actionName == "GetQuickViewButton" ||
            actionName == "MultiFactorVerification" || actionName == "MultiFactorAuthentication" ||            
            actionName == "ConfigureMultiFactorAuthenticationProvider" ||
            actionName == "RegisterGoogleAuthenticator" || actionName == "VerifyGoogleAuthenticator" ||
            actionName == "RegisterMicrosoftAuthenticator" || actionName == "VerifyMicrosoftAuthenticator")
        {
            return;
        }

        //whether multi-factor authentication is enforced
        if (!await _multiFactorAuthenticationPluginManager.HasActivePluginsAsync())
            return;

        //check selected provider of MFA
        var customer = await _workContext.GetCurrentCustomerAsync();
        var selectedProvider = await _genericAttributeService
            .GetAttributeAsync<string>(customer, NopCustomerDefaults.SelectedMultiFactorAuthenticationProviderAttribute);
        if (!string.IsNullOrEmpty(selectedProvider))
        {
            var config = _microsoftAuthenticatorService.GetConfigurationByCustomerEmail(customer.Email);
            if (config != null)
                return;
        }

        _notificationService.WarningNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.Forced"));

        //redirect to MultiFactorAuthenticationSettings page if force is enabled
        context.Result = new RedirectToRouteResult("MultiFactorAuthenticationSettings", null);
    }

    public int Order => 100;
}

