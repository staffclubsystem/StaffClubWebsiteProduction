using Nop.Core.Domain.Orders;
using Nop.Services.Payments;

namespace Nop.Plugin.Apollo.POS.Application.Gateways;

/// <summary>
/// Persists a pending POS order and its associated cart, discount, gift-card, and recurring-payment records.
/// </summary>
public interface IPosPendingOrderGateway
{
    /// <summary>
    /// Creates the pending order record from the prepared POS order context.
    /// </summary>
    Task<Order> CreateAsync(ProcessPaymentRequest processPaymentRequest, PosOrderContext context);

    /// <summary>
    /// Converts the prepared cart and accounting state into order records after the pending order has been created.
    /// </summary>
    Task CompleteAsync(ProcessPaymentRequest processPaymentRequest, PosOrderContext context, Order order);
}
