using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;

using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Events;
using Nop.Services.Authentication;
using Nop.Services.Authentication.MultiFactor;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Stores;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Helper;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Services;

/// <summary>
/// Represents token verify with login service
/// </summary>
public class TokenVerifiyLoginServcie : CustomerRegistrationService
{
    #region Fileds 

    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly IDataProtector _dataProtector;
    protected readonly MicrosoftAuthenticatorService _microsoftAuthenticatorService;

    #endregion

    #region Ctor

    public TokenVerifiyLoginServcie(MicrosoftAuthenticatorService microsoftAuthenticatorService,
        IDataProtectionProvider dataProtectionProvider,
        IHttpContextAccessor httpContextAccessor,
        CustomerSettings customerSettings,
        IActionContextAccessor actionContextAccessor,
        IAuthenticationService authenticationService, 
        ICustomerActivityService customerActivityService, 
        ICustomerService customerService, 
        IEncryptionService encryptionService, 
        IEventPublisher eventPublisher, 
        IGenericAttributeService genericAttributeService, 
        ILocalizationService localizationService,
        IMultiFactorAuthenticationPluginManager multiFactorAuthenticationPluginManager,
        INewsLetterSubscriptionService newsLetterSubscriptionService, 
        INotificationService notificationService, 
        IPermissionService permissionService, 
        IRewardPointService rewardPointService,
        IShoppingCartService shoppingCartService, 
        IStoreContext storeContext,
        IStoreService storeService, 
        IUrlHelperFactory urlHelperFactory, 
        IWorkContext workContext,
        IWorkflowMessageService workflowMessageService,
        RewardPointsSettings rewardPointsSettings) : base(customerSettings,
            actionContextAccessor,
            authenticationService,
            customerActivityService,
            customerService,
            encryptionService,
            eventPublisher,
            genericAttributeService,
            localizationService,
            multiFactorAuthenticationPluginManager,
            newsLetterSubscriptionService,
            notificationService,
            permissionService,
            rewardPointService,
            shoppingCartService,
            storeContext,
            urlHelperFactory,
            workContext,
            workflowMessageService,
            rewardPointsSettings)
    {
        _httpContextAccessor =httpContextAccessor;
        _dataProtector = dataProtectionProvider.CreateProtector("MFA.TrustedDevice");
        _microsoftAuthenticatorService = microsoftAuthenticatorService;
    }

    #endregion

    #region Method

    public override async Task<CustomerLoginResults> ValidateCustomerAsync(string usernameOrEmail, string password)
    {
        var result = await base.ValidateCustomerAsync(usernameOrEmail, password);

        if (result == CustomerLoginResults.MultiFactorAuthenticationRequired)
        {
            var customer = _customerSettings.UsernamesEnabled
                ? await _customerService.GetCustomerByUsernameAsync(usernameOrEmail)
                : await _customerService.GetCustomerByEmailAsync(usernameOrEmail);

            if (customer == null)
                return result;

            // ✅ Step 1: Check for Trusted Device
            var isTrusted = CookieHelper.IsTrustedDevice(_httpContextAccessor.HttpContext.Request, _dataProtector, customer);
            if (isTrusted)
                return CustomerLoginResults.Successful;

            // ✅ Step 2: Check if customer enabled MFA but did NOT configure it
            var selectedProvider = await _genericAttributeService.GetAttributeAsync<string>(
                customer, NopCustomerDefaults.SelectedMultiFactorAuthenticationProviderAttribute);

            if (selectedProvider == AuthenticatorDefaults.SystemName)
            {
                var config = _microsoftAuthenticatorService.GetConfigurationByCustomerEmail(customer.Email);
                if (config == null)
                {
                    // ❌ MFA not configured → skip OTP, notify user, and allow login
                    _notificationService.WarningNotification(await _localizationService.GetResourceAsync("Plugins.MultiFactorAuth.MicrosoftAuthenticator.NotConfigured"));
                    return CustomerLoginResults.Successful;
                }
            }

            return CustomerLoginResults.MultiFactorAuthenticationRequired;
        }

        return result;
    }

    #endregion
}
