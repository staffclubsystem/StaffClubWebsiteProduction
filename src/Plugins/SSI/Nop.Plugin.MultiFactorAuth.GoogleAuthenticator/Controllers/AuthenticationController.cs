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

using Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Factories;
using Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Models;
using Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Services;
using Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Helper;
using Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Settings;

namespace Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Controllers;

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
    protected readonly GoogleAuthenticatorService _googleAuthenticatorService;
    protected readonly GoogleAuthenticatorSettings _authenticatorSettings;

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
        GoogleAuthenticatorService googleAuthenticatorService,
        GoogleAuthenticatorSettings authenticatorSettings)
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
        _googleAuthenticatorService = googleAuthenticatorService;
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
        var config = _googleAuthenticatorService.GetConfigurationByCustomerEmail(customer.Email);
        if (config != null)
            await _googleAuthenticatorService.DeleteConfigurationAsync(config);
    }

    #endregion

    #region Methods

    [HttpPost]
    public async Task<IActionResult> RegisterGoogleAuthenticator(AuthModel model)
    {
        var currentCustomer = await _workContext.GetCurrentCustomerAsync();

        var isValidToken = _googleAuthenticatorService.ValidateTwoFactorToken(model.SecretKey, model.Code);
        if (isValidToken)
        {
            var backupCode = _googleAuthenticatorService.GenerateBackupCode();
            model.BackupCode = backupCode;

            //try to find config with current customer and update
            if (_googleAuthenticatorService.IsRegisteredCustomer(currentCustomer.Email))
            {
                await _googleAuthenticatorService.UpdateGoogleAuthenticatorAccountAsync(currentCustomer.Email, model.SecretKey, backupCode);
            }
            else
            {
                await _googleAuthenticatorService.AddGoogleAuthenticatorAccountAsync(currentCustomer, model.SecretKey, backupCode);
            }

            await _genericAttributeService.SaveAttributeAsync(currentCustomer, NopCustomerDefaults.SelectedMultiFactorAuthenticationProviderAttribute, GoogleAuthenticatorDefaults.SystemName);

            await SendBackupCodesEmail(currentCustomer, backupCode);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.GoogleAuthenticator.Token.Successful"));
        }
        else
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.GoogleAuthenticator.Token.Unsuccessful"));
            return RedirectToRoute("CustomerMultiFactorAuthenticationProviderConfig", new { providerSysName = GoogleAuthenticatorDefaults.SystemName });
        }

        return RedirectToRoute("MultiFactorAuthenticationSettings");
    }

    [HttpPost]
    public async Task<IActionResult> VerifyGoogleAuthenticator(TokenModel model)
    {
        var customerMultiFactorAuthenticationInfo = await HttpContext.Session.GetAsync<CustomerMultiFactorAuthenticationInfo>(NopCustomerDefaults.CustomerMultiFactorAuthenticationInfo);
        var username = customerMultiFactorAuthenticationInfo.UserName;
        var returnUrl = customerMultiFactorAuthenticationInfo.ReturnUrl;
        var isPersist = customerMultiFactorAuthenticationInfo.RememberMe;

        var customer = _customerSettings.UsernamesEnabled ? await _customerService.GetCustomerByUsernameAsync(username) : await _customerService.GetCustomerByEmailAsync(username);
        if (customer == null)
            return RedirectToRoute("Login");

        var input = model.BackupCode?.Trim();
        var record = _googleAuthenticatorService.GetConfigurationByCustomerEmail(customer.Email);
        if (record != null)
        {
            if (!string.IsNullOrEmpty(record.BackupCode) &&
                    !record.BackupCodeUsed &&
                    string.Equals(input, record.BackupCode, StringComparison.OrdinalIgnoreCase))
            {
                // Backup code is correct
                await _googleAuthenticatorService.UpdateBackupCodesAsync(customer.Email, null); // null to clear backup
                await ClearMfaDataAsync(customer);
                await _genericAttributeService.SaveAttributeAsync(customer, NopCustomerDefaults.SelectedMultiFactorAuthenticationProviderAttribute, string.Empty);
                return await _customerRegistrationService.SignInCustomerAsync(customer, returnUrl, isPersist);
            }
            else
            {
                var isValidToken = _googleAuthenticatorService.ValidateTwoFactorToken(record.SecretKey, model.Token);
                if (isValidToken)
                {
                    await HttpContext.Session.SetAsync<CustomerMultiFactorAuthenticationInfo>(NopCustomerDefaults.CustomerMultiFactorAuthenticationInfo, null);
                    await HttpContext.Session.SetAsync("PostLoginCustomerId", customer.Id);
                    await HttpContext.Session.SetAsync("PostLoginReturnUrl", returnUrl ?? "/");
                    await HttpContext.Session.SetAsync("PostLoginRememberMe", isPersist);
                    ViewBag.ShowTrustPopup = true;
                    ViewBag.TrustedDays = _authenticatorSettings.TrustedDeviceDays;
                    ViewBag.ReturnUrl = await HttpContext.Session.GetAsync<string>("PostLoginReturnUrl");

                    return View("~/Plugins/SSI.MultiFactorAuth.GoogleAuthenticator/Views/TrustedPopup/TrustedPopup.cshtml", model);
                }
                else
                {
                    _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.GoogleAuthenticator.Token.Unsuccessful"));
                }
            }
        }
        else
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.GoogleAuthenticator.Record.Notfound"));
        }

        return RedirectToRoute("MultiFactorVerification");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GoogleTrustedDeviceChoiceAsync([FromBody] TrustedDeviceModel model)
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