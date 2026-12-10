using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Http.Extensions;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Web.Framework.Controllers;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Factories;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Helper;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Services;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Settings;
using DocumentFormat.OpenXml.Math;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Controllers;

[AutoValidateAntiforgeryToken]
public class AuthenticationController : BasePluginController
{
    #region Fields

    protected readonly CustomerSettings _customerSettings;
    protected readonly ICustomerRegistrationService _customerRegistrationService;
    protected readonly ICustomerService _customerService;
    protected readonly ILocalizationService _localizationService;
    protected readonly INotificationService _notificationService;
    protected readonly IWorkContext _workContext;
    protected readonly IDataProtector _dataProtector;
    protected readonly IWorkflowMessageService _workflowMessageService;
    protected readonly IStoreContext _storeContext;
    protected readonly ILanguageService _languageService;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly IMessageTemplateService _messageTemplateService;
    protected readonly IEmailAccountService _emailAccountService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly AuthenticationModelFactory _authenticationModelFactory;
    protected readonly MicrosoftAuthenticatorService _microsoftAuthenticatorService;
    protected readonly MicrosoftAuthenticatorSettings _authenticatorSettings;

    #endregion

    #region Ctor
    public AuthenticationController(
        CustomerSettings customerSettings,
        ICustomerRegistrationService customerRegistrationService,
        ICustomerService customerService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        IWorkContext workContext,
        IDataProtectionProvider dataProtectionProvider,      
        IWorkflowMessageService workflowMessageService,
        IStoreContext storeContext,
        IMessageTemplateService messageTemplateService,
        ILanguageService languageService,
        IHttpContextAccessor httpContextAccessor,
        IEmailAccountService emailAccountService,
        IGenericAttributeService genericAttributeService,
        AuthenticationModelFactory authenticationModelFactory,
        MicrosoftAuthenticatorService microsoftAuthenticatorService,
        MicrosoftAuthenticatorSettings authenticatorSettings)
    {
        _customerSettings = customerSettings;
        _customerRegistrationService = customerRegistrationService;
        _customerService = customerService;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _workContext = workContext;
        _dataProtector = dataProtectionProvider.CreateProtector("MFA.TrustedDevice");
        _workflowMessageService = workflowMessageService;
        _storeContext = storeContext;
        _messageTemplateService = messageTemplateService;
        _languageService = languageService;
        _httpContextAccessor = httpContextAccessor;
        _emailAccountService = emailAccountService;
        _genericAttributeService = genericAttributeService;
        _dataProtector = dataProtectionProvider.CreateProtector("MFA.TrustedDevice");
        _authenticationModelFactory = authenticationModelFactory;
        _microsoftAuthenticatorService = microsoftAuthenticatorService;
        _authenticatorSettings = authenticatorSettings;
    }

    #endregion

    #region Utilites

    protected async Task SendBackupCodesEmail(Customer customer, string backupCodes)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var languageId = _languageService.GetAllLanguagesAsync();
        var tokens = new List<Token>
        {
            new Token("Customer.FullName", customer.FirstName +" " + customer.LastName),
            new Token("Customer.Email", customer.Email),
            new Token("Customer.BackupCode", backupCodes),
            new Token("Store.URL" , store.Url),
            new Token("Store.Name", store.Name),
        };

        var templateList = await _messageTemplateService.GetMessageTemplatesByNameAsync("Customer.MFA.BackupCode");
        var template = templateList.FirstOrDefault();

        var emailAccountList = await _emailAccountService.GetAllEmailAccountsAsync();
        var emailAccount = emailAccountList.FirstOrDefault();

        if (emailAccount == null)
            throw new Exception("No email account configured");

        await _workflowMessageService.SendNotificationAsync(
            template,
            emailAccount,
            subject: "MFA(Mutli factor authenticator) Backup Code ",
            fromEmail: emailAccount.Email,
            fromName: emailAccount.DisplayName,
            toEmailAddress: customer.Email,
            toName: customer.FirstName + " " + customer.LastName,
            tokens: tokens,
            replyToEmailAddress: null,
            replyToName: null,
            ignoreDelayBeforeSend: true,
            attachmentFilePath: null,
            attachmentFileName: null,
            languageId: languageId.Id);
    }

    protected async Task ClearMfaDataAsync(Customer customer)
    {
        var config = _microsoftAuthenticatorService.GetConfigurationByCustomerEmail(customer.Email);
        if (config != null)
            await _microsoftAuthenticatorService.DeleteConfigurationAsync(config);
    }

    #endregion

    #region Methods

    [HttpPost]
    public async Task<IActionResult> RegisterMicrosoftAuthenticator(AuthModel model)
    {
        var currentCustomer = await _workContext.GetCurrentCustomerAsync();

        //if (_microsoftAuthenticatorService.IsRegisteredCustomer(currentCustomer.Email))
        //{
        //    _notificationService.WarningNotification("You have already completed Multi-Factor Authentication setup.");
        //    return RedirectToRoute("MultiFactorAuthenticationSettings");
        //}

        var token = _microsoftAuthenticatorService.GetTwoFactorToken(model.SecretKey);
        string message = "Register Microsoft Authenticator - Secret Key: " + model.SecretKey + " Code: " + model.Code + " Token: " + token;
        await _microsoftAuthenticatorService.ApolloLogAsync(Core.Domain.Logging.LogLevel.Debug, message);

        var isValidToken = _microsoftAuthenticatorService.ValidateTwoFactorToken(model.SecretKey, model.Code);
        if (isValidToken)
        {
            message = "Register Microsoft Authenticator - Valid Token";
            await _microsoftAuthenticatorService.ApolloLogAsync(Core.Domain.Logging.LogLevel.Debug, message);

            var backupCode = _microsoftAuthenticatorService.GenerateBackupCode();
            model.BackupCode = backupCode;

            //try to find config with current customer and update
            if (_microsoftAuthenticatorService.IsRegisteredCustomer(currentCustomer.Email))
            {
                await _microsoftAuthenticatorService.UpdateMicrosoftAuthenticatorAccountAsync(currentCustomer.Email, model.SecretKey, backupCode);
            }
            else
            {
                await _microsoftAuthenticatorService.AddMicrosoftAuthenticatorAccountAsync(currentCustomer.Email, model.SecretKey, backupCode);
            }

            await _genericAttributeService.SaveAttributeAsync(currentCustomer, NopCustomerDefaults.SelectedMultiFactorAuthenticationProviderAttribute,AuthenticatorDefaults.SystemName);

            await SendBackupCodesEmail(currentCustomer, backupCode);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.Token.Successful"));
        }
        else
        {
            message = "Register Microsoft Authenticator - Invalid Token";
            await _microsoftAuthenticatorService.ApolloLogAsync(Core.Domain.Logging.LogLevel.Debug, message);

            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.Token.Unsuccessful"));
            //return RedirectToRoute("CustomerMultiFactorAuthenticationProviderConfig", new { providerSysName = AuthenticatorDefaults.SystemName });
        }

        return RedirectToRoute("MultiFactorAuthenticationSettings");
    }

    [HttpPost]
    public async Task<IActionResult> VerifyMicrosoftAuthenticator(TokenModel model)
    {
        var customerMultiFactorAuthenticationInfo = await HttpContext.Session.GetAsync<CustomerMultiFactorAuthenticationInfo>(NopCustomerDefaults.CustomerMultiFactorAuthenticationInfo);
        var username = customerMultiFactorAuthenticationInfo.UserName;
        var returnUrl = customerMultiFactorAuthenticationInfo.ReturnUrl;
        var isPersist = customerMultiFactorAuthenticationInfo.RememberMe;

        var customer = _customerSettings.UsernamesEnabled ? await _customerService.GetCustomerByUsernameAsync(username) : await _customerService.GetCustomerByEmailAsync(username);
        if (customer == null)
            return RedirectToRoute("Login");

        var input = model.BackupCode?.Trim();
        var record = _microsoftAuthenticatorService.GetConfigurationByCustomerEmail(customer.Email);
        if (record != null)
        {
            if (!string.IsNullOrEmpty(record.BackupCode) &&
                   !record.BackupCodeUsed &&
                   string.Equals(input, record.BackupCode, StringComparison.OrdinalIgnoreCase))
            {
                // Backup code is correct
                await _microsoftAuthenticatorService.UpdateBackupCodesAsync(customer.Email, null); // null to clear backup
                await ClearMfaDataAsync(customer);
                await _genericAttributeService.SaveAttributeAsync(customer, NopCustomerDefaults.SelectedMultiFactorAuthenticationProviderAttribute, string.Empty);
                return await _customerRegistrationService.SignInCustomerAsync(customer, returnUrl, isPersist);
            }
            else
            {
                var isValidToken = _microsoftAuthenticatorService.ValidateTwoFactorToken(record.SecretKey, model.Token);
                if (isValidToken)
                {
                    await HttpContext.Session.SetAsync<CustomerMultiFactorAuthenticationInfo>(NopCustomerDefaults.CustomerMultiFactorAuthenticationInfo, null);
                    await HttpContext.Session.SetAsync("PostLoginCustomerId", customer.Id);
                    await HttpContext.Session.SetAsync("PostLoginReturnUrl", returnUrl ?? "/");
                    await HttpContext.Session.SetAsync("PostLoginRememberMe", isPersist);
                    ViewBag.ShowTrustPopup = true;
                    ViewBag.TrustedDays = _authenticatorSettings.TrustedDeviceDays;
                    ViewBag.ReturnUrl = await HttpContext.Session.GetAsync<string>("PostLoginReturnUrl");

                    return View("~/Plugins/SSI.MultiFactorAuth.MicrosoftAuthenticator/Views/TrustedPopup/TrustedPopup.cshtml", model);
                }
                else
                {
                    string message = "Register Microsoft Authenticator - Invalid Verify Token";
                    await _microsoftAuthenticatorService.ApolloLogAsync(Core.Domain.Logging.LogLevel.Debug, message);

                    _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.Token.Unsuccessful"));
                }
            }
        }
        else
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.Record.Notfound"));
        }

        return RedirectToRoute("MultiFactorVerification");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MicrosoftTrustedDeviceChoiceAsync([FromBody] TrustedDeviceModel model)
    {
        var customerId = await HttpContext.Session.GetAsync<int>("PostLoginCustomerId");
        var isPersist = await HttpContext.Session.GetAsync<bool>("PostLoginRememberMe");
        var returnUrl = await HttpContext.Session.GetAsync<string>("PostLoginReturnUrl"); 
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (model.IsTrusted)
        {
            // Only set the trusted device if user clicked "Yes"
            var protector = _dataProtector;
            CookieHelper.SetTrustedDevice(Response, Request, protector, customer, _authenticatorSettings.TrustedDeviceDays);
        }
        await _customerRegistrationService.SignInCustomerAsync(customer, returnUrl, isPersist);
        return Ok(new { redirectUrl = Url.Content("~/") });
    }

    #endregion
}