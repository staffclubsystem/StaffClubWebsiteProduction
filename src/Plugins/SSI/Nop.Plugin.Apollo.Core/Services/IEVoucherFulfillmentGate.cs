using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Plugin.Apollo.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Orders;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Gate for eVoucher barcode allocation / completeness.
/// </summary>
public interface IEVoucherFulfillmentGate
{
    /// <summary>
    /// Returns true when every eVoucher order line has matching allocated barcode count.
    /// Non-eVoucher orders should return true.
    /// </summary>
    Task<bool> AreBarcodesCompleteAsync(Order order);

    /// <summary>
    /// After an order is paid: auto-allocate Available barcodes when enabled.
    /// Idempotent — safe if OrderPaidEvent also runs.
    /// </summary>
    Task HandleOrderPaidAsync(Order order);

    /// <summary>
    /// Queue eVoucher completed customer email when barcodes are complete (admin / allocate paths).
    /// </summary>
    Task SendCompletedEmailIfNeededAsync(Order order);
}

public class EVoucherFulfillmentGate : IEVoucherFulfillmentGate
{
    private readonly IApolloCoreService _apolloCoreService;
    private readonly IOrderService _orderService;
    private readonly IProductService _productService;
    private readonly ITicketService _ticketService;
    private readonly ISettingService _settingService;
    private readonly IEVoucherWorkflowMessageService _eVoucherWorkflowMessageService;

    public EVoucherFulfillmentGate(
        IApolloCoreService apolloCoreService,
        IOrderService orderService,
        IProductService productService,
        ITicketService ticketService,
        ISettingService settingService,
        IEVoucherWorkflowMessageService eVoucherWorkflowMessageService)
    {
        _apolloCoreService = apolloCoreService;
        _orderService = orderService;
        _productService = productService;
        _ticketService = ticketService;
        _settingService = settingService;
        _eVoucherWorkflowMessageService = eVoucherWorkflowMessageService;
    }

    public virtual async Task<bool> AreBarcodesCompleteAsync(Order order)
    {
        if (order == null)
            return true;

        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
        var eVoucherLines = new List<(string Sku, int Quantity)>();

        foreach (var orderItem in orderItems)
        {
            if (!await _apolloCoreService.IsEVoucherAsync(orderItem.ProductId))
                continue;

            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            if (product == null || string.IsNullOrWhiteSpace(product.Sku))
                return false;

            eVoucherLines.Add((product.Sku, orderItem.Quantity));
        }

        if (eVoucherLines.Count == 0)
            return true;

        foreach (var (sku, quantity) in eVoucherLines)
        {
            var tickets = await _ticketService.GetTicketsByOrderIdAndSkuAsync(order.Id, sku);
            if (tickets.Count != quantity)
                return false;
        }

        return true;
    }

    public virtual async Task HandleOrderPaidAsync(Order order)
    {
        if (order == null)
            return;

        if (!await _apolloCoreService.IsEVoucherOrderAsync(order))
            return;

        var settings = await _settingService.LoadSettingAsync<EVoucherSettings>();
        if (!settings.AutoAllocate)
            return;

        await AllocateEVoucherBarcodesAsync(order);
    }

    /// <summary>
    /// Allocates remaining Available barcodes for eVoucher lines (idempotent).
    /// </summary>
    public virtual async Task AllocateEVoucherBarcodesAsync(Order order)
    {
        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);

        foreach (var orderItem in orderItems)
        {
            if (!await _apolloCoreService.IsEVoucherAsync(orderItem.ProductId))
                continue;

            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            if (product == null || string.IsNullOrWhiteSpace(product.Sku))
                continue;

            var existing = await _ticketService.GetTicketsByOrderIdAndSkuAsync(order.Id, product.Sku);
            var needed = orderItem.Quantity - existing.Count;
            for (var i = 0; i < needed; i++)
                await _ticketService.AllocateTicketBySkuAsync(product.Sku, order.Id);
        }

        if (await AreBarcodesCompleteAsync(order))
            await SendCompletedEmailIfNeededAsync(order);
        else
            await SetShipRequiredAsync(order);
    }

    public virtual async Task SendCompletedEmailIfNeededAsync(Order order)
    {
        if (!await AreBarcodesCompleteAsync(order))
            return;

        if (await HasEVoucherCompletedEmailNoteAsync(order))
            return;

        var queuedEmailIds = await _eVoucherWorkflowMessageService
            .SendEVoucherOrderCompletedCustomerNotificationAsync(order, order.CustomerLanguageId);

        if (queuedEmailIds.Any(id => id > 0))
        {
            await _orderService.InsertOrderNoteAsync(new OrderNote
            {
                OrderId = order.Id,
                Note = $"{EVoucherDefaults.CompletedEmailOrderNoteFragment} (to customer) has been queued. Queued email identifiers: {string.Join(", ", queuedEmailIds.Where(id => id > 0))}.",
                DisplayToCustomer = false,
                CreatedOnUtc = DateTime.UtcNow
            });
        }
    }

    protected virtual async Task SetShipRequiredAsync(Order order)
    {
        if (order.ShippingStatus == ShippingStatus.NotYetShipped)
            return;

        order.ShippingStatusId = (int)ShippingStatus.NotYetShipped;
        await _orderService.UpdateOrderAsync(order);
    }

    protected virtual async Task<bool> HasEVoucherCompletedEmailNoteAsync(Order order)
    {
        var notes = await _orderService.GetOrderNotesByOrderIdAsync(order.Id);
        return notes.Any(n => n.Note != null
            && n.Note.Contains(EVoucherDefaults.CompletedEmailOrderNoteFragment, StringComparison.OrdinalIgnoreCase));
    }
}
