using Nop.Services.Orders;
using Nop.Services.Payments;

namespace Nop.Plugin.Apollo.POS.Application;

/// <summary>
/// Coordinates the two POS-specific order transitions without exposing the full nopCommerce order-processing surface to controllers.
/// </summary>
public interface IPosOrderWorkflowService
{
    /// <summary>
    /// Creates the pending order that precedes collection of payment information.
    /// </summary>
    /// <param name="processPaymentRequest">The POS order request.</param>
    /// <returns>The result of the pending-order workflow.</returns>
    Task<PlaceOrderResult> CreatePendingOrderAsync(ProcessPaymentRequest processPaymentRequest);

    /// <summary>
    /// Applies validated payment information to a pending POS order.
    /// </summary>
    /// <param name="processPaymentRequest">The validated payment request for the pending order.</param>
    /// <returns>The result of the payment-application workflow.</returns>
    Task<PlaceOrderResult> ApplyPaymentAsync(ProcessPaymentRequest processPaymentRequest);
}
