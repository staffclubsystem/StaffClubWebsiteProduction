using Nop.Core;
using Nop.Services.Customers;
using Nop.Services.Payments;

using Nop.Plugin.Apollo.POS.Application.Gateways;

namespace Nop.Plugin.Apollo.POS.Infrastructure.Gateways;

/// <summary>
/// Adapts the nopCommerce payment-plugin and payment services to the POS payment-processing gateway.
/// </summary>
public sealed class NopPosPaymentProcessorGateway : IPosPaymentProcessorGateway
{
    private readonly ICustomerService _customerService;
    private readonly IPaymentPluginManager _paymentPluginManager;
    private readonly IPaymentService _paymentService;

    public NopPosPaymentProcessorGateway(
        ICustomerService customerService,
        IPaymentPluginManager paymentPluginManager,
        IPaymentService paymentService)
    {
        _customerService = customerService;
        _paymentPluginManager = paymentPluginManager;
        _paymentService = paymentService;
    }

    /// <inheritdoc />
    public async Task<ProcessPaymentResult> ProcessAsync(
        ProcessPaymentRequest processPaymentRequest,
        bool isRecurringShoppingCart)
    {
        ArgumentNullException.ThrowIfNull(processPaymentRequest);

        var customer = await _customerService.GetCustomerByIdAsync(processPaymentRequest.CustomerId)
            ?? throw new NopException("The payment customer could not be loaded.");
        var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(
                processPaymentRequest.PaymentMethodSystemName,
                customer,
                processPaymentRequest.StoreId)
            ?? throw new NopException("Payment method couldn't be loaded");

        if (!_paymentPluginManager.IsPluginActive(paymentMethod))
            throw new NopException("Payment method is not active");

        if (!isRecurringShoppingCart)
            return await _paymentService.ProcessPaymentAsync(processPaymentRequest);

        return (await _paymentService.GetRecurringPaymentTypeAsync(processPaymentRequest.PaymentMethodSystemName)) switch
        {
            RecurringPaymentType.NotSupported => throw new NopException("Recurring payments are not supported by selected payment method"),
            RecurringPaymentType.Manual or RecurringPaymentType.Automatic =>
                await _paymentService.ProcessRecurringPaymentAsync(processPaymentRequest),
            _ => throw new NopException("Not supported recurring payment type")
        };
    }
}
