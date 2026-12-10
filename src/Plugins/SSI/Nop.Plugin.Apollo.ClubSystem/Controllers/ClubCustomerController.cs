using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Domain;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Forums;
using Nop.Core.Domain.Gdpr;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Tax;
using Nop.Core.Events;
using Nop.Core.Http;
using Nop.Plugin.Apollo.ClubSystem.Models;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Plugin.Apollo.Core.Controllers.Public;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Attributes;
using Nop.Services.Authentication;
using Nop.Services.Authentication.External;
using Nop.Services.Authentication.MultiFactor;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.ExportImport;
using Nop.Services.Gdpr;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Tax;
using Nop.Web.Factories;
using Nop.Web.Framework.Mvc.Filters;
using Nop.Web.Models.Customer;

namespace Nop.Plugin.Apollo.ClubSystem.Controllers;

public class ClubCustomerController : CustomCustomerController
{
    private readonly IClubMembershipService _clubMembershipService;
    private readonly ClubCustomerRegistrationService _clubCustomerRegistrationService;
    private readonly ILocalizationService _clubLocalizationService;
    private readonly CustomerSettings _clubCustomerSettings;

    public ClubCustomerController(
        AddressSettings addressSettings,
        CaptchaSettings captchaSettings,
        CustomerSettings customerSettings,
        DateTimeSettings dateTimeSettings,
        IDownloadService downloadService,
        ForumSettings forumSettings,
        GdprSettings gdprSettings,
        HtmlEncoder htmlEncoder,
        IAttributeParser<AddressAttribute, AddressAttributeValue> addressAttributeParser,
        IAttributeParser<CustomerAttribute, CustomerAttributeValue> customerAttributeParser,
        IAttributeService<CustomerAttribute, CustomerAttributeValue> customerAttributeService,
        IAddressModelFactory addressModelFactory,
        IAddressService addressService,
        IAuthenticationService authenticationService,
        ICountryService countryService,
        ICurrencyService currencyService,
        ICustomerActivityService customerActivityService,
        ICustomerModelFactory customerModelFactory,
        ICustomerRegistrationService customerRegistrationService,
        ICustomerService customerService,
        IEventPublisher eventPublisher,
        IExportManager exportManager,
        IExternalAuthenticationService externalAuthenticationService,
        IGdprService gdprService,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        ILocalizationService localizationService,
        ILogger logger,
        IMultiFactorAuthenticationPluginManager multiFactorAuthenticationPluginManager,
        INewsLetterSubscriptionService newsLetterSubscriptionService,
        INotificationService notificationService,
        IOrderService orderService,
        IPermissionService permissionService,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductService productService,
        IShoppingCartService shoppingCartService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        ITaxService taxService,
        IWebHelper webHelper,
        IWorkContext workContext,
        IWorkflowMessageService workflowMessageService,
        LocalizationSettings localizationSettings,
        MediaSettings mediaSettings,
        MultiFactorAuthenticationSettings multiFactorAuthenticationSettings,
        StoreInformationSettings storeInformationSettings,
        TaxSettings taxSettings,
        IApolloCoreService apolloCoreService,
        IClubMembershipService clubMembershipService,
        ClubCustomerRegistrationService clubCustomerRegistrationService)
        : base(addressSettings, captchaSettings, customerSettings, dateTimeSettings, downloadService,
            forumSettings, gdprSettings, htmlEncoder, addressAttributeParser, customerAttributeParser,
            customerAttributeService, addressModelFactory, addressService, authenticationService, countryService,
            currencyService, customerActivityService, customerModelFactory, customerRegistrationService,
            customerService, eventPublisher, exportManager, externalAuthenticationService, gdprService,
            genericAttributeService, giftCardService, localizationService, logger,
            multiFactorAuthenticationPluginManager, newsLetterSubscriptionService, notificationService,
            orderService, permissionService, pictureService, priceFormatter, productService,
            shoppingCartService, stateProvinceService, storeContext, taxService, webHelper, workContext,
            workflowMessageService, localizationSettings, mediaSettings, multiFactorAuthenticationSettings,
            storeInformationSettings, taxSettings, apolloCoreService)
    {
        _clubMembershipService = clubMembershipService;
        _clubCustomerRegistrationService = clubCustomerRegistrationService;
        _clubLocalizationService = localizationService;
        _clubCustomerSettings = customerSettings;
    }

    protected virtual IActionResult RedirectToLoginWithErrors()
    {
        foreach (var state in ModelState.Values)
        {
            foreach (var error in state.Errors)
            {
                if (!string.IsNullOrEmpty(error.ErrorMessage))
                    _notificationService.ErrorNotification(error.ErrorMessage);
            }
        }

        return RedirectToRoute(NopRouteNames.General.LOGIN);
    }

    [HttpPost]
    [ValidateCaptcha]
    [CheckAccessClosedStore(ignore: true)]
    [CheckAccessPublicStore(ignore: true)]
    public virtual async Task<IActionResult> MembershipRequest(MembershipRequestModel model, bool captchaValid)
    {
        if (_clubCustomerSettings.UserRegistrationType == UserRegistrationType.Disabled)
            return RedirectToRoute(NopRouteNames.General.HOMEPAGE);

        if (_clubCustomerSettings.UserRegistrationType == UserRegistrationType.Standard)
        {
            var names = model.FullName?.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();
            return RedirectToRoute(NopRouteNames.Standard.REGISTER, new
            {
                firstName = names.Length > 0 ? names[0] : string.Empty,
                lastName = names.Length > 1 ? names[1] : string.Empty,
                email = model.Email
            });
        }

        if (_captchaSettings.Enabled && _captchaSettings.ShowOnLoginPage && !captchaValid)
        {
            ModelState.AddModelError(string.Empty, await _clubLocalizationService.GetResourceAsync("Common.WrongCaptchaMessage"));
            return RedirectToLoginWithErrors();
        }

        if (!ModelState.IsValid)
            return RedirectToLoginWithErrors();

        try
        {
            var existingByMsn = await _clubMembershipService.GetCustomerByMemberServiceNumberAsync(model.MemberServiceNumber);
            if (existingByMsn?.Active == true)
                return RedirectToRoute(NopRouteNames.Standard.PASSWORD_RECOVERY, new { email = existingByMsn.Email });

            var existingByEmail = await _customerService.GetCustomerByEmailAsync(model.Email?.Trim());
            if (existingByEmail != null)
            {
                if (existingByEmail.Active)
                    return RedirectToRoute(NopRouteNames.Standard.PASSWORD_RECOVERY, new { email = existingByEmail.Email });

                ModelState.AddModelError(string.Empty,
                    await _clubLocalizationService.GetResourceAsync("Account.MembershipRequest.AlreadyPending"));
                return RedirectToLoginWithErrors();
            }

            await _clubCustomerRegistrationService.CreateMembershipRequestAsync(
                model.FullName, model.MemberServiceNumber, model.Email.Trim());

            _notificationService.SuccessNotification(
                await _clubLocalizationService.GetResourceAsync("Account.MembershipRequest.Success"));
            return RedirectToRoute(NopRouteNames.General.LOGIN);
        }
        catch (Exception exc)
        {
            ModelState.AddModelError(string.Empty, exc.Message);
            return RedirectToLoginWithErrors();
        }
    }

    [CheckAccessPublicStore(ignore: true)]
    public override async Task<IActionResult> AccountActivation(string token, string email, Guid guid)
    {
        var customer = await _customerService.GetCustomerByEmailAsync(email)
                       ?? await _customerService.GetCustomerByGuidAsync(guid);

        if (customer == null)
            return RedirectToRoute(NopRouteNames.General.HOMEPAGE);

        var cToken = await _genericAttributeService.GetAttributeAsync<string>(customer, NopCustomerDefaults.AccountActivationTokenAttribute);
        if (string.IsNullOrEmpty(cToken) || customer.Active)
        {
            return View(new ClubAccountActivationModel
            {
                Result = await _clubLocalizationService.GetResourceAsync("Account.AccountActivation.AlreadyActivated"),
                ReturnUrl = Url.RouteUrl(NopRouteNames.General.LOGIN),
                ShowForm = false
            });
        }

        if (!cToken.Equals(token, StringComparison.InvariantCultureIgnoreCase))
            return RedirectToRoute(NopRouteNames.General.HOMEPAGE);

        return View(new ClubAccountActivationModel
        {
            Token = token,
            Email = email,
            Guid = guid,
            ShowForm = true,
            ReturnUrl = Url.RouteUrl(NopRouteNames.General.LOGIN)
        });
    }

    [HttpPost]
    [CheckAccessPublicStore(ignore: true)]
    public virtual async Task<IActionResult> AccountActivationVerify(ClubAccountActivationModel model)
    {
        model.ReturnUrl = Url.RouteUrl(NopRouteNames.General.LOGIN);

        if (!ModelState.IsValid)
        {
            model.ShowForm = true;
            return View(nameof(AccountActivation), model);
        }

        var customerByEmail = await _customerService.GetCustomerByEmailAsync(model.Email)
                              ?? await _customerService.GetCustomerByGuidAsync(model.Guid);
        var customerByMsn = await _clubMembershipService.GetCustomerByMemberServiceNumberAsync(model.MemberServiceNumber?.Trim());

        var dateOfBirth = CommonHelper.ParseDate(model.DateOfBirthYear, model.DateOfBirthMonth, model.DateOfBirthDay);
        var cToken = customerByEmail == null
            ? null
            : await _genericAttributeService.GetAttributeAsync<string>(customerByEmail, NopCustomerDefaults.AccountActivationTokenAttribute);

        if (customerByMsn == null
            || customerByEmail == null
            || customerByMsn.Id != customerByEmail.Id
            || !customerByMsn.DateOfBirth.HasValue
            || !dateOfBirth.HasValue
            || customerByMsn.DateOfBirth.Value.Date != dateOfBirth.Value.Date
            || string.IsNullOrEmpty(cToken)
            || !cToken.Equals(model.Token, StringComparison.InvariantCultureIgnoreCase)
            || customerByMsn.Active)
        {
            model.ShowForm = true;
            model.Result = await _clubLocalizationService.GetResourceAsync("Account.AccountActivation.VerificationFailed");
            return View(nameof(AccountActivation), model);
        }

        var language = await _workContext.GetWorkingLanguageAsync();
        await _clubMembershipService.ActivateAsync(customerByMsn, sendWelcome: true, language.Id);
        await _genericAttributeService.SaveAttributeAsync(customerByMsn, NopCustomerDefaults.AccountActivationTokenAttribute, string.Empty);

        model.ShowForm = false;
        model.Result = await _clubLocalizationService.GetResourceAsync("Account.AccountActivation.VerificationSuccess");
        return View(nameof(AccountActivation), model);
    }

    /// <summary>
    /// Validates the member service number against the customer record before the standard
    /// password recovery email is sent.
    /// </summary>
    public override async Task<IActionResult> PasswordRecoverySend(PasswordRecoveryModel model, bool captchaValid)
    {
        var memberServiceNumber = Request.Form["MemberServiceNumber"].ToString().Trim();

        if (string.IsNullOrEmpty(memberServiceNumber))
        {
            ModelState.AddModelError("MemberServiceNumber",
                await _localizationService.GetResourceAsync("Account.PasswordRecovery.MemberServiceNumber.Required", 0,
                    defaultValue: "Member service number is required."));
        }
        else if (!string.IsNullOrWhiteSpace(model.Email))
        {
            var customer = await _customerService.GetCustomerByEmailAsync(model.Email.Trim());

            // Only compare against active customers. Unknown, inactive or deleted accounts
            // are reported by the base action using its standard "email not found" message.
            if (customer is { Active: true, Deleted: false })
            {
                var storedMemberServiceNumber = await _clubMembershipService.GetMemberServiceNumberAsync(customer.Id);

                if (string.IsNullOrEmpty(storedMemberServiceNumber)
                    || !string.Equals(storedMemberServiceNumber.Trim(), memberServiceNumber, StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError("MemberServiceNumber",
                        await _localizationService.GetResourceAsync("Account.PasswordRecovery.MemberServiceNumber.Mismatch", 0,
                            defaultValue: "The email address and member service number do not match our records."));
                }
            }
        }

        return await base.PasswordRecoverySend(model, captchaValid);
    }

    public override async Task<IActionResult> Info()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (!await _customerService.IsRegisteredAsync(customer))
            return Challenge();

        ViewData["MemberServiceNumber"] = await _clubMembershipService.GetMemberServiceNumberAsync(customer.Id);
        return await base.Info();
    }
}
