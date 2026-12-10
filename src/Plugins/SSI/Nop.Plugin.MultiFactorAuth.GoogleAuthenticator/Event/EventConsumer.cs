using Nop.Core.Domain.Customers;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Events;
using Nop.Services.Messages;

using Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Services;

namespace Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Event;

public class EventConsumer : IConsumer<CustomerPasswordChangedEvent>
{
    #region Fields

    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly GoogleAuthenticatorService _googleAuthenticatorService;
    protected readonly ICustomerService _customerService;
    protected readonly INotificationService _notificationService;

    #endregion

    #region Ctor

    public EventConsumer(IGenericAttributeService genericAttributeService,
        GoogleAuthenticatorService googleAuthenticatorService,
        ICustomerService customerService,
        INotificationService notificationService)
    {
        _genericAttributeService = genericAttributeService;
        _googleAuthenticatorService = googleAuthenticatorService;
        _customerService = customerService;
        _notificationService = notificationService;
    }

    #endregion

    #region Method

    public async Task HandleEventAsync(CustomerPasswordChangedEvent eventMessage)
    {
        var customerPassword = eventMessage.Password;

        var customer = await _customerService.GetCustomerByIdAsync(customerPassword.CustomerId);
        if (customer == null)
            return;
        var config = _googleAuthenticatorService.GetConfigurationByCustomerEmail(customer.Email);

        if (config != null)
            await _googleAuthenticatorService.DeleteConfigurationAsync(config);
    }

    #endregion
}
