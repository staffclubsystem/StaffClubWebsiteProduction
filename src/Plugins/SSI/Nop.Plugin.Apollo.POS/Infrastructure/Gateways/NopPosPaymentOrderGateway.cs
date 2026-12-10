using LinqToDB;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Data;

using Nop.Plugin.Apollo.POS.Application.Gateways;
using Nop.Plugin.Apollo.POS.Domain;

namespace Nop.Plugin.Apollo.POS.Infrastructure.Gateways;

/// <summary>
/// Applies payment-provider results to pending POS orders through nopCommerce order persistence services.
/// </summary>
public sealed class NopPosPaymentOrderGateway : IPosPaymentOrderGateway
{
    private readonly IEncryptionService _encryptionService;
    private readonly IOrderService _orderService;
    private readonly IPaymentService _paymentService;
    private readonly IRepository<DepositOrder> _depositOrderRepository;
    private readonly IRepository<DepositTransaction> _depositTransactionRepository;

    public NopPosPaymentOrderGateway(
        IEncryptionService encryptionService,
        IOrderService orderService,
        IPaymentService paymentService,
        IRepository<DepositOrder> depositOrderRepository,
        IRepository<DepositTransaction> depositTransactionRepository)
    {
        _encryptionService = encryptionService;
        _orderService = orderService;
        _paymentService = paymentService;
        _depositOrderRepository = depositOrderRepository;
        _depositTransactionRepository = depositTransactionRepository;
    }

    /// <inheritdoc />
    public async Task<Order> ApplyPaymentResultAsync(
        ProcessPaymentRequest processPaymentRequest,
        ProcessPaymentResult processPaymentResult)
    {
        ArgumentNullException.ThrowIfNull(processPaymentRequest);
        ArgumentNullException.ThrowIfNull(processPaymentResult);

        var order = await _orderService.GetOrderByGuidAsync(processPaymentRequest.OrderGuid)
            ?? throw new NopException("The pending POS order could not be loaded.");

        // Payment providers own full card data. Persist only a masked card reference and transaction metadata.
        order.AllowStoringCreditCardNumber = false;
        order.CardType = string.Empty;
        order.CardName = string.Empty;
        order.MaskedCreditCardNumber = string.IsNullOrWhiteSpace(processPaymentRequest.CreditCardNumber)
            ? string.Empty
            : _encryptionService.EncryptText(_paymentService.GetMaskedCreditCardNumber(processPaymentRequest.CreditCardNumber));
        order.CardNumber = string.Empty;
        order.CardCvv2 = string.Empty;
        order.CardExpirationMonth = string.Empty;
        order.CardExpirationYear = string.Empty;
        var depositOrder = await _depositOrderRepository.Table
            .FirstOrDefaultAsync(item => item.OrderId == order.Id);

        if (depositOrder != null && processPaymentResult.NewPaymentStatus == PaymentStatus.Paid)
        {
            var existingTransaction = await _depositTransactionRepository.Table
                .FirstOrDefaultAsync(item => item.TransactionGuid == processPaymentRequest.OrderGuid);
            if (existingTransaction == null)
            {
                await _depositTransactionRepository.InsertAsync(new DepositTransaction
                {
                    OrderId = order.Id,
                    TransactionGuid = processPaymentRequest.OrderGuid,
                    PaymentKind = DepositPaymentKind.Deposit,
                    Amount = processPaymentRequest.OrderTotal,
                    Status = DepositTransactionStatus.Succeeded,
                    PaymentMethodSystemName = processPaymentRequest.PaymentMethodSystemName ?? string.Empty,
                    ProviderTransactionId = processPaymentResult.CaptureTransactionId ?? processPaymentResult.AuthorizationTransactionId ?? string.Empty,
                    ProviderTransactionResult = processPaymentResult.CaptureTransactionResult ?? processPaymentResult.AuthorizationTransactionResult ?? string.Empty,
                    CreatedOnUtc = DateTime.UtcNow
                });

                depositOrder.AmountPaid = Math.Min(depositOrder.OrderTotal, depositOrder.AmountPaid + processPaymentRequest.OrderTotal);
                depositOrder.BalanceDue = Math.Max(decimal.Zero, depositOrder.OrderTotal - depositOrder.AmountPaid);
                depositOrder.Status = depositOrder.BalanceDue == decimal.Zero
                    ? DepositOrderStatus.Paid
                    : DepositOrderStatus.DepositPaid;
                depositOrder.UpdatedOnUtc = DateTime.UtcNow;
                await _depositOrderRepository.UpdateAsync(depositOrder);
                await _orderService.InsertOrderNoteAsync(new OrderNote
                {
                    OrderId = order.Id,
                    Note = $"Deposit received: {processPaymentRequest.OrderTotal:0.00}. Balance due: {depositOrder.BalanceDue:0.00}.",
                    DisplayToCustomer = true,
                    CreatedOnUtc = DateTime.UtcNow
                });
            }
        }
        else
        {
            order.AuthorizationTransactionId = processPaymentResult.AuthorizationTransactionId;
            order.AuthorizationTransactionCode = processPaymentResult.AuthorizationTransactionCode;
            order.AuthorizationTransactionResult = processPaymentResult.AuthorizationTransactionResult;
            order.CaptureTransactionId = processPaymentResult.CaptureTransactionId;
            order.CaptureTransactionResult = processPaymentResult.CaptureTransactionResult;
            order.SubscriptionTransactionId = processPaymentResult.SubscriptionTransactionId;
        }

        // Paid transitions must go through IOrderProcessingService.MarkOrderAsPaidAsync so nopCommerce
        // owns idempotency, events, notifications, status changes, and purchased-product processing.
        if (depositOrder != null && depositOrder.BalanceDue > decimal.Zero)
            order.PaymentStatus = PaymentStatus.Pending;
        else if (processPaymentResult.NewPaymentStatus != PaymentStatus.Paid)
            order.PaymentStatus = processPaymentResult.NewPaymentStatus;

        await _orderService.UpdateOrderAsync(order);

        return order;
    }
}
