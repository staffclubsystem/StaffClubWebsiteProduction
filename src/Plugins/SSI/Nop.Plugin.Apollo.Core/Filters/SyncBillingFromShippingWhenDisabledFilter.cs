using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Logging;

namespace Nop.Plugin.Apollo.Core.Filters;

/// <summary>
/// When the billing address checkout step is disabled, keep the customer's billing address
/// pointed at the selected shipping address for OPC Confirm Order (and related actions).
/// OPC SetShippingAddress only updates ShippingAddressId; Confirm Order AJAX reads billing separately.
/// Also backfills empty customer profile address fields from billing when billing is set.
/// </summary>
public sealed class SyncBillingFromShippingWhenDisabledFilter : IAsyncActionFilter
{
    private const string OpcControllerName = "Opc";

    private static readonly HashSet<string> SyncShippingToBillingBeforeActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "LoadOrderReview",
        "ConfirmOrder"
    };

    private static readonly HashSet<string> SyncShippingToBillingAfterActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "SetShippingAddress"
    };

    private static readonly HashSet<string> ProfileSyncActions = new(StringComparer.OrdinalIgnoreCase)
    {
        "SetBillingAddress",
        "UpdateBillingAddress",
        "ConfirmOrder",
        "ValidateCheckout",
        "SetShippingAddress",
        "LoadOrderReview"
    };

    private readonly IAddressService _addressService;
    private readonly ICustomerProfileAddressSyncService _customerProfileAddressSyncService;
    private readonly ICustomerService _customerService;
    private readonly ILogger _logger;
    private readonly OrderSettings _orderSettings;
    private readonly IWorkContext _workContext;

    public SyncBillingFromShippingWhenDisabledFilter(
        IAddressService addressService,
        ICustomerProfileAddressSyncService customerProfileAddressSyncService,
        ICustomerService customerService,
        ILogger logger,
        OrderSettings orderSettings,
        IWorkContext workContext)
    {
        _addressService = addressService;
        _customerProfileAddressSyncService = customerProfileAddressSyncService;
        _customerService = customerService;
        _logger = logger;
        _orderSettings = orderSettings;
        _workContext = workContext;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor actionDescriptor ||
            !string.Equals(actionDescriptor.ControllerName, OpcControllerName, StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }

        var actionName = actionDescriptor.ActionName;

        if (_orderSettings.DisableBillingAddressCheckoutStep &&
            SyncShippingToBillingBeforeActions.Contains(actionName))
            await SyncBillingFromShippingAsync();

        await next();

        if (_orderSettings.DisableBillingAddressCheckoutStep &&
            SyncShippingToBillingAfterActions.Contains(actionName))
            await SyncBillingFromShippingAsync();

        if (ProfileSyncActions.Contains(actionName))
            await TryCopyBillingToCustomerProfileAsync();
    }

    private async Task SyncBillingFromShippingAsync()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer.ShippingAddressId is not int shippingAddressId || shippingAddressId <= 0)
            return;

        if (customer.BillingAddressId == shippingAddressId)
            return;

        customer.BillingAddressId = shippingAddressId;
        await _customerService.UpdateCustomerAsync(customer);
    }

    private async Task TryCopyBillingToCustomerProfileAsync()
    {
        try
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            if (customer.BillingAddressId is not int billingAddressId || billingAddressId <= 0)
                return;

            var billingAddress = await _addressService.GetAddressByIdAsync(billingAddressId);
            if (billingAddress == null)
                return;

            await _customerProfileAddressSyncService.CopyBillingAddressToCustomerProfileIfEmptyAsync(customer, billingAddress);
        }
        catch (Exception ex)
        {
            await _logger.ErrorAsync("Failed to copy billing address to customer profile.", ex);
        }
    }
}
