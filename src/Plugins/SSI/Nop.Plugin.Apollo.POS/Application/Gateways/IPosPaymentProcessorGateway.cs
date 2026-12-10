using Nop.Services.Payments;

namespace Nop.Plugin.Apollo.POS.Application.Gateways;

/// <summary>
/// Executes a POS payment through the selected nopCommerce payment provider.
/// </summary>
public interface IPosPaymentProcessorGateway
{
    /// <summary>
    /// Executes the payment request using the selected active payment provider.
    /// </summary>
    /// <param name="processPaymentRequest">The payment request to execute.</param>
    /// <param name="isRecurringShoppingCart">Whether the request belongs to a recurring cart.</param>
    /// <returns>The provider payment-processing result.</returns>
    Task<ProcessPaymentResult> ProcessAsync(ProcessPaymentRequest processPaymentRequest, bool isRecurringShoppingCart);
}
