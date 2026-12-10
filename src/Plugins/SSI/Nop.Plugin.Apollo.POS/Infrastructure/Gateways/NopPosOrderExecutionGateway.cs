using LinqToDB;
using Nop.Core.Caching;
using Nop.Data;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Orders;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Payments;

using Nop.Plugin.Apollo.POS.Application;
using Nop.Plugin.Apollo.POS.Application.Gateways;
using Nop.Plugin.Apollo.POS.Domain;

namespace Nop.Plugin.Apollo.POS.Infrastructure.Gateways;

/// <summary>
/// Coordinates the two Apollo POS order transitions by composing focused preparation, persistence, payment, and lifecycle boundaries.
/// </summary>
public sealed class NopPosOrderExecutionGateway : IPosOrderExecutionGateway
{
    private sealed class OrderLockEntry
    {
        public int ReferenceCount { get; set; }
        public SemaphoreSlim Semaphore { get; } = new(1, 1);
    }

    private static readonly Dictionary<string, OrderLockEntry> _orderLocks = new();
    private static readonly object _orderLocksSync = new();
    private readonly ICustomerService _customerService;
    private readonly ILocalizationService _localizationService;
    private readonly ILogger _logger;
    private readonly IOrderService _orderService;
    private readonly OrderSettings _orderSettings;
    private readonly IPosOrderLifecycleWorkflow _posOrderLifecycleWorkflow;
    private readonly IPosOrderPreparationGateway _posOrderPreparationGateway;
    private readonly IPosPendingOrderGateway _posPendingOrderGateway;
    private readonly IPosPaymentOrderGateway _posPaymentOrderGateway;
    private readonly IPosPaymentProcessorGateway _posPaymentProcessorGateway;
    private readonly IStaticCacheManager _staticCacheManager;
    private readonly IRepository<DepositOrder> _depositOrderRepository;
    private readonly IRepository<DepositTransaction> _depositTransactionRepository;

    public NopPosOrderExecutionGateway(
        ICustomerService customerService,
        ILocalizationService localizationService,
        ILogger logger,
        IOrderService orderService,
        OrderSettings orderSettings,
        IPosOrderLifecycleWorkflow posOrderLifecycleWorkflow,
        IPosOrderPreparationGateway posOrderPreparationGateway,
        IPosPendingOrderGateway posPendingOrderGateway,
        IPosPaymentOrderGateway posPaymentOrderGateway,
        IPosPaymentProcessorGateway posPaymentProcessorGateway,
        IStaticCacheManager staticCacheManager,
        IRepository<DepositOrder> depositOrderRepository,
        IRepository<DepositTransaction> depositTransactionRepository)
    {
        _customerService = customerService;
        _localizationService = localizationService;
        _logger = logger;
        _orderService = orderService;
        _orderSettings = orderSettings;
        _posOrderLifecycleWorkflow = posOrderLifecycleWorkflow;
        _posOrderPreparationGateway = posOrderPreparationGateway;
        _posPendingOrderGateway = posPendingOrderGateway;
        _posPaymentOrderGateway = posPaymentOrderGateway;
        _posPaymentProcessorGateway = posPaymentProcessorGateway;
        _staticCacheManager = staticCacheManager;
        _depositOrderRepository = depositOrderRepository;
        _depositTransactionRepository = depositTransactionRepository;
    }

    /// <inheritdoc />
    public async Task<PlaceOrderResult> CreatePendingOrderAsync(ProcessPaymentRequest processPaymentRequest)
    {
        validateRequest(processPaymentRequest);

        try
        {
            var context = await _posOrderPreparationGateway.PreparePendingOrderAsync(processPaymentRequest);
            return await executeWithOrderLockAsync(
                processPaymentRequest,
                context,
                enforceMinimumOrderInterval: true,
                operation: () => createPendingOrderCoreAsync(processPaymentRequest, context));
        }
        catch (Exception exception)
        {
            var result = new PlaceOrderResult();
            result.AddError(exception.Message);
            return result;
        }
    }

    /// <inheritdoc />
    public async Task<PlaceOrderResult> ApplyPaymentAsync(ProcessPaymentRequest processPaymentRequest)
    {
        validateRequest(processPaymentRequest);

        try
        {
            var context = await _posOrderPreparationGateway.PreparePaymentApplicationAsync(processPaymentRequest);
            return await executeWithOrderLockAsync(
                processPaymentRequest,
                context,
                enforceMinimumOrderInterval: false,
                operation: () => applyPaymentCoreAsync(processPaymentRequest, context));
        }
        catch (Exception exception)
        {
            var result = new PlaceOrderResult();
            result.AddError(exception.Message);
            return result;
        }
    }

    private async Task<PlaceOrderResult> createPendingOrderCoreAsync(
        ProcessPaymentRequest processPaymentRequest,
        PosOrderContext context)
    {
        var result = new PlaceOrderResult();

        try
        {
            var order = await _posPendingOrderGateway.CreateAsync(processPaymentRequest, context);
            result.PlacedOrder = order;

            await _posPendingOrderGateway.CompleteAsync(processPaymentRequest, context, order);
            await _posOrderLifecycleWorkflow.HandlePendingOrderCreatedAsync(processPaymentRequest, context, order);
        }
        catch (Exception exception)
        {
            await _logger.ErrorAsync(exception.Message, exception);
            result.AddError(exception.Message);
        }

        return await logFailureIfRequiredAsync(result, processPaymentRequest, "Error while placing order.");
    }

    private async Task<PlaceOrderResult> applyPaymentCoreAsync(
        ProcessPaymentRequest processPaymentRequest,
        PosOrderContext context)
    {
        var result = new PlaceOrderResult();

        try
        {
            var existingOrder = await _orderService.GetOrderByGuidAsync(processPaymentRequest.OrderGuid)
                ?? throw new InvalidOperationException("The pending POS order could not be loaded.");

            if (existingOrder.CustomerId != processPaymentRequest.CustomerId ||
                existingOrder.StoreId != processPaymentRequest.StoreId)
                throw new InvalidOperationException("The pending POS order does not match the payment request.");

            var completedDeposit = await _depositTransactionRepository.Table
                .FirstOrDefaultAsync(item => item.OrderId == existingOrder.Id &&
                    item.TransactionGuid == processPaymentRequest.OrderGuid &&
                    item.Status == DepositTransactionStatus.Succeeded);
            if (completedDeposit != null)
            {
                result.PlacedOrder = existingOrder;
                return result;
            }

            // Treat completed state as a successful replay. If the provider capture was persisted
            // but the nopCommerce paid transition failed, resume that transition without charging again.
            if (existingOrder.PaymentStatus == PaymentStatus.Paid)
            {
                result.PlacedOrder = existingOrder;
                return result;
            }

            if (!string.IsNullOrWhiteSpace(existingOrder.CaptureTransactionId))
            {
                await _posOrderLifecycleWorkflow.HandlePaymentAppliedAsync(existingOrder, PaymentStatus.Paid);
                result.PlacedOrder = existingOrder;
                return result;
            }

            // Authorized and other non-pending states have already been applied by the provider.
            // Do not submit the same payment request again.
            if (existingOrder.PaymentStatus != PaymentStatus.Pending)
            {
                result.PlacedOrder = existingOrder;
                return result;
            }

            var paymentResult = await _posPaymentProcessorGateway.ProcessAsync(
                processPaymentRequest,
                context.IsRecurringShoppingCart);

            if (paymentResult.Success)
            {
                var order = await _posPaymentOrderGateway.ApplyPaymentResultAsync(processPaymentRequest, paymentResult);
                result.PlacedOrder = order;
                var depositOrder = await _depositOrderRepository.Table
                    .FirstOrDefaultAsync(item => item.OrderId == order.Id);
                var lifecyclePaymentStatus = depositOrder != null && depositOrder.BalanceDue > decimal.Zero
                    ? PaymentStatus.Pending
                    : paymentResult.NewPaymentStatus;
                await _posOrderLifecycleWorkflow.HandlePaymentAppliedAsync(order, lifecyclePaymentStatus);
            }
            else
            {
                foreach (var paymentError in paymentResult.Errors)
                {
                    result.AddError(string.Format(
                        await _localizationService.GetResourceAsync("Checkout.PaymentError"),
                        paymentError));
                }
            }
        }
        catch (Exception exception)
        {
            await _logger.ErrorAsync(exception.Message, exception);
            result.AddError(exception.Message);
        }

        return await logFailureIfRequiredAsync(result, processPaymentRequest, "Error while making payment for order.");
    }

    private async Task<PlaceOrderResult> logFailureIfRequiredAsync(
        PlaceOrderResult result,
        ProcessPaymentRequest processPaymentRequest,
        string errorPrefix)
    {
        if (result.Success)
            return result;

        var errorText = result.Errors.Aggregate(
            errorPrefix + " ",
            (current, next) => $"{current}Error {result.Errors.IndexOf(next) + 1}: {next}. ");
        var customer = await _customerService.GetCustomerByIdAsync(processPaymentRequest.CustomerId);
        await _logger.ErrorAsync(errorText, customer: customer);
        return result;
    }

    private async Task<PlaceOrderResult> executeWithOrderLockAsync(
        ProcessPaymentRequest processPaymentRequest,
        PosOrderContext context,
        bool enforceMinimumOrderInterval,
        Func<Task<PlaceOrderResult>> operation)
    {
        // Payment replay protection remains active even when the optional placement lock is disabled.
        // The minimum placement interval applies only while creating an order, never while paying it.
        if (enforceMinimumOrderInterval && !_orderSettings.PlaceOrderWithLock)
            return await operation();

        var resource = enforceMinimumOrderInterval
            ? $"{processPaymentRequest.StoreId}:{context.Customer.Id}"
            : $"{processPaymentRequest.StoreId}:{context.Customer.Id}:{processPaymentRequest.OrderGuid:N}";
        OrderLockEntry orderLock;

        lock (_orderLocksSync)
        {
            if (!_orderLocks.TryGetValue(resource, out var currentOrderLock))
            {
                currentOrderLock = new OrderLockEntry();
                _orderLocks.Add(resource, currentOrderLock);
            }

            currentOrderLock.ReferenceCount++;
            orderLock = currentOrderLock;
        }

        await orderLock.Semaphore.WaitAsync();

        try
        {
            if (!enforceMinimumOrderInterval)
                return await operation();

            var cacheKey = _staticCacheManager.PrepareKey(NopOrderDefaults.OrderWithLockCacheKey, resource);
            cacheKey.CacheTime = _orderSettings.MinimumOrderPlacementInterval;
            var alreadyPlaced = await _staticCacheManager.GetAsync(cacheKey, () => Task.FromResult(false));

            if (alreadyPlaced)
            {
                var intervalResult = new PlaceOrderResult();
                intervalResult.Errors.Add(await _localizationService
                    .GetResourceAsync("Checkout.MinOrderPlacementInterval"));
                return intervalResult;
            }

            var operationResult = await operation();
            if (operationResult.Success)
                await _staticCacheManager.SetAsync(cacheKey, true);

            return operationResult;
        }
        finally
        {
            orderLock.Semaphore.Release();

            lock (_orderLocksSync)
            {
                orderLock.ReferenceCount--;
                if (orderLock.ReferenceCount == 0 &&
                    _orderLocks.TryGetValue(resource, out var currentLock) &&
                    ReferenceEquals(currentLock, orderLock))
                {
                    _orderLocks.Remove(resource);
                    orderLock.Semaphore.Dispose();
                }
            }
        }
    }

    private static void validateRequest(ProcessPaymentRequest processPaymentRequest)
    {
        ArgumentNullException.ThrowIfNull(processPaymentRequest);

        if (processPaymentRequest.OrderGuid == Guid.Empty)
            throw new ArgumentException("Order GUID is not generated", nameof(processPaymentRequest));
    }
}
