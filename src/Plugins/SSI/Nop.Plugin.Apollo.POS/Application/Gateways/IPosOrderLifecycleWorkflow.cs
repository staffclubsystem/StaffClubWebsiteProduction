using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Payments;

namespace Nop.Plugin.Apollo.POS.Application.Gateways;

/// <summary>
/// Coordinates POS order lifecycle actions after a pending order is created or payment is applied.
/// </summary>
public interface IPosOrderLifecycleWorkflow
{
    /// <summary>
    /// Performs order-created notifications, checkout cleanup, activity logging, event publication, and paid-order handling.
    /// </summary>
    Task HandlePendingOrderCreatedAsync(ProcessPaymentRequest processPaymentRequest, PosOrderContext context, Order order);

    /// <summary>
    /// Re-evaluates the order status and performs paid-order lifecycle handling after payment application.
    /// </summary>
    Task HandlePaymentAppliedAsync(Order order, PaymentStatus requestedPaymentStatus);
}
