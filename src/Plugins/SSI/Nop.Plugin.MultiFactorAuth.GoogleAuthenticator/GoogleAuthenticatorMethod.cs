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

using Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Components;
using Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Settings;

namespace Nop.Plugin.MultiFactorAuth.GoogleAuthenticator;

/// <summary>
/// Represents method for the multi-factor authentication with Google Authenticator
/// </summary>
public class GoogleAuthenticatorMethod : BasePlugin, IMultiFactorAuthenticationMethod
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

    public GoogleAuthenticatorMethod(IActionContextAccessor actionContextAccessor,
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
Thank you for securing your account with Google Multi-Factor Authentication (MFA). <br>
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
            Subject = "%Customer.FullName%, Google MFA backup code",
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
        return _urlHelperFactory.GetUrlHelper(_actionContextAccessor.ActionContext).RouteUrl(GoogleAuthenticatorDefaults.ConfigurationRouteName);
    }

    /// <summary>
    /// Gets a type of a view component for displaying plugin in public store
    /// </summary>
    /// <returns>View component name</returns>
    public Type GetPublicViewComponent()
    {
        return typeof(GAAuthenticationViewComponent);
    }

    /// <summary>
    /// Gets a type of a view component for displaying verification page
    /// </summary>
    /// <returns>View component name</returns>
    public Type GetVerificationViewComponent()
    {
        return typeof(GAVerificationViewComponent);
    }

    /// <summary>
    /// Install the plugin
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task InstallAsync()
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        //settings
        await _settingService.SaveSettingAsync(new GoogleAuthenticatorSettings
        {
            BusinessPrefix = store.Name,
            QRPixelsPerModule = GoogleAuthenticatorDefaults.DefaultQRPixelsPerModule
        });

        //locales
        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            //admin config 
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.BusinessPrefix"] = "Business prefix",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.BusinessPrefix.Hint"] = "Provide your business prefix so users can differentiate the account information for your store in the GoogleAuthenticator app.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.QRPixelsPerModule"] = "QRPixelsPerModule",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.QRPixelsPerModule.Hint"] = "Sets the number of pixels per unit. The module is one square in the QR code. By default is 3 for a 171x171 pixel image.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Instructions"] = "To use Google Authenticator, the app is first installed on a smartphone. The plugin provides a shared secret key to the user over a secure channel, to be stored in the Google Authenticator app. This secret key will be used for all future logins to the site.",

            //db fields
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Fields.Customer"] = "Customer",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Fields.SecretKey"] = "Secret key",

            //customer config
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Customer.VerificationToken"] = "Google Authenticator Code",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Customer.ManualSetupCode"] = "Manual entry setup code",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Customer.SendCode"] = "Confirm",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Customer.Instruction"] = "Please download the app Google Authenticator to scan this QR code. If you already have a verified account with Google Authenticator, then you can change the parameters of your account by registering on this page. Your data in the system will be updated. Since the user is authenticated by email, make sure it is specified for your account.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Customer.InstructionManual"] = "You can not scan code? You can add the entry manually, please provide the following details to the application on your phone.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Customer.Account"] = "Account: ",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Customer.TypeKey"] = "Time based : Yes",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Customer.Key"] = "Key: ",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.MultiFactorAuthenticationMethodDescription"] = "Google Authenticator is a software-based authenticator that implements two-step verification services for authenticating users. To configure the authenticator app, please click the Config button below.",

            //validators
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Fields.Code.Required"] = "Field cannot be empty. Enter the code from the Google Authenticator app no your mobile phone.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Fields.Code.Wrong"] = "Field must be 6 digits. Enter the code from the Google Authenticator app no your mobile phone.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Token.Unsuccessful"] = "Invalid token or its lifetime has expired.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Token.Successful"] = "Configuration of Google Authenticator for current customer saved successful.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.Record.Notfound"] = "Failed to match user credentials to active authentication provider settings record.",

            //trusted day 
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.TrustedDeviceDays"] = "Trusted Device Days",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.TrustedDeviceDays.Hint"] = "Specify the number of days to trust this device so the authentication code is not required during that period.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.AlreadyConfigured"] = "You have already completed Multi-Factor Authentication setup.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.NotConfigured"] = "You enabled MFA but did not complete configuration. Please complete setup to enable OTP verification.",
            ["Plugins.MultiFactorAuth.GoogleAuthenticator.NoAccess"] = "Can't access your authenticator app?"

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
        await _settingService.DeleteSettingAsync<GoogleAuthenticatorSettings>();

        //locales
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.MultiFactorAuth.GoogleAuthenticator");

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
                "Plugins.MultiFactorAuth.GoogleAuthenticator.MultiFactorAuthenticationMethodDescription");
    }

    #endregion

    #region Properies

    public MultiFactorAuthenticationType Type => MultiFactorAuthenticationType.ApplicationVerification;

    #endregion
}