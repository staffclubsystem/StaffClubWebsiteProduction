using Nop.Services.Orders;
using Nop.Services.Payments;

namespace Nop.Plugin.Apollo.POS.Application.Gateways;

/// <summary>
/// Executes the two POS-specific order transitions behind the application workflow boundary.
/// </summary>
public interface IPosOrderExecutionGateway
{
    /// <summary>
    /// Creates a pending POS order before payment information is applied.
    /// </summary>
    Task<PlaceOrderResult> CreatePendingOrderAsync(ProcessPaymentRequest processPaymentRequest);

    /// <summary>
    /// Applies payment information to an existing pending POS order.
    /// </summary>
    Task<PlaceOrderResult> ApplyPaymentAsync(ProcessPaymentRequest processPaymentRequest);
}
