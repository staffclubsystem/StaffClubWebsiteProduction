using Nop.Services.Payments;

namespace Nop.Plugin.Apollo.POS.Application.Gateways;

/// <summary>
/// Prepares and validates the POS checkout context required for pending-order creation and payment application.
/// </summary>
public interface IPosOrderPreparationGateway
{
    /// <summary>
    /// Prepares the complete context required before creating a pending POS order.
    /// </summary>
    Task<PosOrderContext> PreparePendingOrderAsync(ProcessPaymentRequest processPaymentRequest);

    /// <summary>
    /// Prepares the context required to apply payment to an existing pending POS order.
    /// </summary>
    Task<PosOrderContext> PreparePaymentApplicationAsync(ProcessPaymentRequest processPaymentRequest);
}
