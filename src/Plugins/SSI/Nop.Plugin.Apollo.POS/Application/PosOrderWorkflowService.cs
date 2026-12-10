using Nop.Services.Orders;
using Nop.Services.Payments;

using Nop.Plugin.Apollo.POS.Application.Gateways;

namespace Nop.Plugin.Apollo.POS.Application;

/// <summary>
/// Provides the narrow application boundary over POS order execution.
/// </summary>
public sealed class PosOrderWorkflowService : IPosOrderWorkflowService
{
    private readonly IPosOrderExecutionGateway _orderExecutionGateway;

    public PosOrderWorkflowService(IPosOrderExecutionGateway orderExecutionGateway)
    {
        _orderExecutionGateway = orderExecutionGateway;
    }

    /// <inheritdoc />
    public Task<PlaceOrderResult> CreatePendingOrderAsync(ProcessPaymentRequest processPaymentRequest)
    {
        ArgumentNullException.ThrowIfNull(processPaymentRequest);

        return _orderExecutionGateway.CreatePendingOrderAsync(processPaymentRequest);
    }

    /// <inheritdoc />
    public Task<PlaceOrderResult> ApplyPaymentAsync(ProcessPaymentRequest processPaymentRequest)
    {
        ArgumentNullException.ThrowIfNull(processPaymentRequest);

        return _orderExecutionGateway.ApplyPaymentAsync(processPaymentRequest);
    }
}
