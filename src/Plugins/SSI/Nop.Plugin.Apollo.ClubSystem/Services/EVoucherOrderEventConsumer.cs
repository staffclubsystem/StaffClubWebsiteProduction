using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Configuration;
using Nop.Services.Events;
using Nop.Services.Orders;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

/// <summary>
/// OrderPlaced: when AutoAllocate is off, force ShipRequired for eVoucher orders.
/// OrderPaid: delegates to <see cref="IEVoucherFulfillmentGate.HandleOrderPaidAsync"/> (also invoked from Core ProcessOrderPaid).
/// </summary>
public class EVoucherOrderEventConsumer :
    IConsumer<OrderPlacedEvent>,
    IConsumer<OrderPaidEvent>
{
    private readonly IApolloCoreService _apolloCoreService;
    private readonly IOrderService _orderService;
    private readonly ISettingService _settingService;
    private readonly IEVoucherFulfillmentGate _eVoucherFulfillmentGate;

    public EVoucherOrderEventConsumer(
        IApolloCoreService apolloCoreService,
        IOrderService orderService,
        ISettingService settingService,
        IEVoucherFulfillmentGate eVoucherFulfillmentGate)
    {
        _apolloCoreService = apolloCoreService;
        _orderService = orderService;
        _settingService = settingService;
        _eVoucherFulfillmentGate = eVoucherFulfillmentGate;
    }

    public async Task HandleEventAsync(OrderPlacedEvent eventMessage)
    {
        var order = eventMessage?.Order;
        if (order == null)
            return;

        if (!await _apolloCoreService.IsEVoucherOrderAsync(order))
            return;

        var settings = await _settingService.LoadSettingAsync<EVoucherSettings>();
        if (settings.AutoAllocate)
            return;

        await SetShipRequiredAsync(order);
    }

    public async Task HandleEventAsync(OrderPaidEvent eventMessage)
    {
        var order = eventMessage?.Order;
        if (order == null)
            return;

        await _eVoucherFulfillmentGate.HandleOrderPaidAsync(order);
    }

    /// <summary>
    /// Used by admin UpdateSelected after links / order IDs are saved.
    /// </summary>
    public virtual Task SendCompletedEmailIfNeededAsync(Order order)
        => _eVoucherFulfillmentGate.SendCompletedEmailIfNeededAsync(order);

    protected virtual async Task SetShipRequiredAsync(Order order)
    {
        if (order.ShippingStatus == ShippingStatus.NotYetShipped)
            return;

        order.ShippingStatusId = (int)ShippingStatus.NotYetShipped;
        await _orderService.UpdateOrderAsync(order);
    }
}
