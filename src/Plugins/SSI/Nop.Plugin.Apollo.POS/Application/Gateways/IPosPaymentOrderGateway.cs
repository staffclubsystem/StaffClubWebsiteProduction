using Nop.Core.Domain.Orders;
using Nop.Services.Payments;

namespace Nop.Plugin.Apollo.POS.Application.Gateways;

/// <summary>
/// Applies a provider payment result to the pending POS order using nopCommerce persistence services.
/// </summary>
public interface IPosPaymentOrderGateway
{
    /// <summary>
    /// Persists the approved or declined payment result against the order identified by the request GUID.
    /// </summary>
    /// <param name="processPaymentRequest">The payment request associated with the pending order.</param>
    /// <param name="processPaymentResult">The provider payment-processing result.</param>
    /// <returns>The updated order.</returns>
    Task<Order> ApplyPaymentResultAsync(ProcessPaymentRequest processPaymentRequest, ProcessPaymentResult processPaymentResult);
}
