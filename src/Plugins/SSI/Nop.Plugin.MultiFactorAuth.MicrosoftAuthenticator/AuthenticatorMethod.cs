using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;

using Nop.Core;
using Nop.Core.Domain.Messages;
using Nop.Services.Authentication.MultiFactor;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Plugins;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Components;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Settings;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator;

/// <summary>
/// Represents method for the multi-factor authentication with Microsoft Authenticator
/// </summary>
public class AuthenticatorMethod : BasePlugin, IMultiFactorAuthenticationMethod
{
    #region Fields

    protected readonly IActionContextAccessor _actionContextAccessor;
    protected readonly ILocalizationService _localizationService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;
    protected readonly IUrlHelperFactory _urlHelperFactory;
    protected readonly IMessageTemplateService _messageTemplateService;
    protected readonly IEmailAccountService _emailAccountService;

    #endregion

    #region Ctor

    public AuthenticatorMethod(IActionContextAccessor actionContextAccessor,
        ILocalizationService localizationService,
        ISettingService settingService,
        IStoreContext storeContext,
        IUrlHelperFactory urlHelperFactory,
        IMessageTemplateService messageTemplateService, 
        IEmailAccountService emailAccountService)
    {
        _actionContextAccessor = actionContextAccessor;
        _localizationService = localizationService;
        _settingService = settingService;
        _storeContext = storeContext;
        _urlHelperFactory = urlHelperFactory;
        _messageTemplateService = messageTemplateService;
        _emailAccountService = emailAccountService;
    }

    #endregion

    #region Utilities

    //Install Message template for backup code 
    protected virtual async void InstallMessageTemplate()
    {
        var body = @"<p>
                    <a href=""%Store.URL%"">%Store.Name%</a> 
                    <br />
                    <br />
                    Hello %Customer.FullName%
                    <br />
Thank you for securing your account with Microsoft Multi-Factor Authentication (MFA). <br>
                    <br />  
Here is your backup code:
<strong> %Customer.BackupCode% </strong> <br>
                    <br />  
                   Please keep this code safe. You can use it to log in if you lose access to your authenticator app. <br>
 <br />  
⚠ Important:
This backup code can only be used once.
When you use this backup code to log in, your existing MFA setup will be removed, and you will be required to set up a new MFA configuration after logging in.
                    <br>
                    <br />                  
                    </p>";

        var template = new MessageTemplate
        {
            Name = "Customer.MFA.BackupCode",
            Subject = "%Customer.FullName%, Microsoft MFA backup code",
            Body = body,
            IsActive = true,
            EmailAccountId = (await _emailAccountService.GetAllEmailAccountsAsync()).FirstOrDefault().Id,
            LimitedToStores = false,
            DelayPeriod = 0
        };

        await _messageTemplateService.InsertMessageTemplateAsync(template);
    }

    //uninstall message template for backup code 
    protected virtual async void UninstallMessageTemplate()
    {
        var templateList = await _messageTemplateService.GetMessageTemplatesByNameAsync("Customer.Cart.Reminder");
        var template = templateList.FirstOrDefault();
        if (template != null)
            await _messageTemplateService.DeleteMessageTemplateAsync(template);
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets a configuration page URL
    /// </summary>
    public override string GetConfigurationPageUrl()
    {
        return _urlHelperFactory.GetUrlHelper(_actionContextAccessor.ActionContext).RouteUrl(AuthenticatorDefaults.ConfigurationRouteName);
    }

    /// <summary>
    /// Gets a type of a view component for displaying plugin in public store
    /// </summary>
    /// <returns>View component name</returns>
    public Type GetPublicViewComponent()
    {
        return typeof(MAAuthenticationViewComponent);
    }

    /// <summary>
    /// Gets a type of a view component for displaying verification page
    /// </summary>
    /// <returns>View component name</returns>
    public Type GetVerificationViewComponent()
    {
        return typeof(MAVerificationViewComponent);
    }

    /// <summary>
    /// Install the plugin
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task InstallAsync()
    {       
        var store = await _storeContext.GetCurrentStoreAsync();
        //settings
        await _settingService.SaveSettingAsync(new MicrosoftAuthenticatorSettings
        {
            BusinessPrefix = store.Name,
            QRPixelsPerModule = AuthenticatorDefaults.DefaultQRPixelsPerModule
        });

        //locales
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            //admin config 
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.BusinessPrefix"] = "Business prefix",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.BusinessPrefix.Hint"] = "Provide your business prefix so users can differentiate the account information for your store in the Microsoft Authenticator app.",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.QRPixelsPerModule"] = "QRPixelsPerModule",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.QRPixelsPerModule.Hint"] = "Sets the number of pixels per unit. The module is one square in the QR code. By default is 3 for a 171x171 pixel image.",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Instructions"] = "To use Microsoft Authenticator, the app is first installed on a smartphone. The plugin provides a shared secret key to the user over a secure channel, to be stored in the Microsoft Authenticator app. This secret key will be used for all future logins to the site.",

            //db fields
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Fields.Customer"] = "Customer",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Fields.SecretKey"] = "Secret key",

            //customer config
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Customer.VerificationToken"] = "Authenticator Code",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Customer.ManualSetupCode"] = "Manual entry setup code",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Customer.SendCode"] = "Confirm",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Customer.Instruction"] = "Please download the Microsoft Authenticator App to scan this QR code. If you cannot scan the QR code then you can manually input the Key beside it",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Customer.InstructionManual"] = "You can not scan code? You can add the entry manually, please provide the following details to the application on your phone.",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Customer.Account"] = "Account: ",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Customer.TypeKey"] = "Time based : Yes",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Customer.Key"] = "Key: ",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.MultiFactorAuthenticationMethodDescription"] = "Microsoft Authenticator is a software-based authenticator that implements two-step verification services for authenticating users. To configure the authenticator app, please click the Config button below.",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Message"] = "Please enter the code you received from authenticator app. ",

            //validators
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Fields.Code.Required"] = "Field cannot be empty. Enter the code from the Microsoft Authenticator app no your mobile phone.",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Fields.Code.Wrong"] = "Field must be 6 digits. Enter the code from the Microsoft Authenticator app no your mobile phone.",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Token.Unsuccessful"] = "Invalid token or its lifetime has expired.",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Token.Successful"] = "Configuration of Microsoft Authenticator for current customer saved successful.",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Record.Notfound"] = "Failed to match user credentials to active authentication provider settings record.",

             //trusted day 
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.TrustedDeviceDays"] = "Trusted Device Days",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.TrustedDeviceDays.Hint"] = "Specify the number of days to trust this device so the authentication code is not required during that period.",
            
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.AlreadyConfigured"] = "You have already completed Multi-Factor Authentication setup.",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.NotConfigured"] = "You enabled MFA but did not complete configuration. Please complete setup to enable OTP verification.",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.Forced"] = "Multifaction Authentication is a requirement for using this website. Please select and Configure an MFA Option below",
            ["Plugins.MultiFactorAuth.MicrosoftAuthenticator.NoAccess"] = "Can't access your authenticator app?"
        });

        InstallMessageTemplate();

        await base.InstallAsync();
    }

    /// <summary>
    /// Uninstall the plugin
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task UninstallAsync()
    {
        //settings
        await _settingService.DeleteSettingAsync<MicrosoftAuthenticatorSettings>();

        //locales
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator");

        UninstallMessageTemplate();

        await base.UninstallAsync();
    }

    /// <summary>
    /// Gets a multi-factor authentication method description that will be displayed on customer info pages in the public store
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<string> GetDescriptionAsync()
    {
        return await _localizationService
             .GetResourceAsync(
                 "Plugins.MultiFactorAuth.MicrosoftAuthenticator.MultiFactorAuthenticationMethodDescription");
    }

    #endregion

    #region Properies

    public MultiFactorAuthenticationType Type => MultiFactorAuthenticationType.ApplicationVerification;

    #endregion
}