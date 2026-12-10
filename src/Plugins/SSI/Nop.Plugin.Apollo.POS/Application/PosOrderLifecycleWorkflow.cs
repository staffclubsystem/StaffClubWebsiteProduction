using Nop.Core;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Vendors;
using Nop.Core.Events;
using Nop.Services.Customers;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Common;
using Nop.Services.Vendors;

using Nop.Plugin.Apollo.POS.Application.Gateways;

namespace Nop.Plugin.Apollo.POS.Application;

/// <summary>
/// Coordinates POS order notifications and post-payment lifecycle work through supported nopCommerce services.
/// </summary>
public sealed class PosOrderLifecycleWorkflow : IPosOrderLifecycleWorkflow
{
    private readonly ICustomerActivityService _customerActivityService;
    private readonly ICustomerService _customerService;
    private readonly IEventPublisher _eventPublisher;
    private readonly ILocalizationService _localizationService;
    private readonly IOrderProcessingService _orderProcessingService;
    private readonly IOrderService _orderService;
    private readonly IPdfService _pdfService;
    private readonly IVendorService _vendorService;
    private readonly IWorkflowMessageService _workflowMessageService;
    private readonly IWorkContext _workContext;
    private readonly LocalizationSettings _localizationSettings;
    private readonly OrderSettings _orderSettings;

    public PosOrderLifecycleWorkflow(
        ICustomerActivityService customerActivityService,
        ICustomerService customerService,
        IEventPublisher eventPublisher,
        ILocalizationService localizationService,
        IOrderProcessingService orderProcessingService,
        IOrderService orderService,
        IPdfService pdfService,
        IVendorService vendorService,
        IWorkflowMessageService workflowMessageService,
        IWorkContext workContext,
        LocalizationSettings localizationSettings,
        OrderSettings orderSettings)
    {
        _customerActivityService = customerActivityService;
        _customerService = customerService;
        _eventPublisher = eventPublisher;
        _localizationService = localizationService;
        _orderProcessingService = orderProcessingService;
        _orderService = orderService;
        _pdfService = pdfService;
        _vendorService = vendorService;
        _workflowMessageService = workflowMessageService;
        _workContext = workContext;
        _localizationSettings = localizationSettings;
        _orderSettings = orderSettings;
    }

    /// <inheritdoc />
    public async Task HandlePendingOrderCreatedAsync(
        ProcessPaymentRequest processPaymentRequest,
        PosOrderContext context,
        Order order)
    {
        ArgumentNullException.ThrowIfNull(processPaymentRequest);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(order);

        await SendOrderPlacedNotificationsAsync(order);
        await _customerService.ResetCheckoutDataAsync(
            context.Customer,
            processPaymentRequest.StoreId,
            clearCouponCodes: true,
            clearCheckoutAttributes: true,
            clearPaymentMethod: false);
        await _customerActivityService.InsertActivityAsync(
            "PublicStore.PlaceOrder",
            string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.PlaceOrder"), order.Id),
            order);
        await _eventPublisher.PublishAsync(new OrderPlacedEvent(order));
        await _orderProcessingService.CheckOrderStatusAsync(order);
    }

    /// <inheritdoc />
    public async Task HandlePaymentAppliedAsync(Order order, PaymentStatus requestedPaymentStatus)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (requestedPaymentStatus == PaymentStatus.Paid)
        {
            await _orderProcessingService.MarkOrderAsPaidAsync(order);
            return;
        }

        await _orderProcessingService.CheckOrderStatusAsync(order);
    }

    private async Task AddOrderNoteAsync(Order order, string note)
    {
        await _orderService.InsertOrderNoteAsync(new OrderNote
        {
            OrderId = order.Id,
            Note = note,
            DisplayToCustomer = false,
            CreatedOnUtc = DateTime.UtcNow
        });
    }

    private async Task SendOrderPlacedNotificationsAsync(Order order)
    {
        await AddOrderNoteAsync(order, _workContext.OriginalCustomerIfImpersonated != null
            ? $"Order placed by a store owner ('{_workContext.OriginalCustomerIfImpersonated.Email}'. ID = {_workContext.OriginalCustomerIfImpersonated.Id}) impersonating the customer."
            : "Order placed");

        var storeOwnerEmailIds = await _workflowMessageService
            .SendOrderPlacedStoreOwnerNotificationAsync(order, _localizationSettings.DefaultAdminLanguageId);
        if (storeOwnerEmailIds.Any())
            await AddOrderNoteAsync(order, $"\"Order placed\" email (to store owner) has been queued. Queued email identifiers: {string.Join(", ", storeOwnerEmailIds)}.");

        var attachmentPath = _orderSettings.AttachPdfInvoiceToOrderPlacedEmail
            ? await _pdfService.SaveOrderPdfToDiskAsync(order)
            : null;
        var attachmentName = _orderSettings.AttachPdfInvoiceToOrderPlacedEmail
            ? string.Format(await _localizationService.GetResourceAsync("PDFInvoice.FileName"), order.CustomOrderNumber) + ".pdf"
            : null;
        var customerEmailIds = await _workflowMessageService
            .SendOrderPlacedCustomerNotificationAsync(order, order.CustomerLanguageId, attachmentPath, attachmentName);
        if (customerEmailIds.Any())
            await AddOrderNoteAsync(order, $"\"Order placed\" email (to customer) has been queued. Queued email identifiers: {string.Join(", ", customerEmailIds)}.");

        foreach (var vendor in await GetVendorsInOrderAsync(order))
        {
            var vendorEmailIds = await _workflowMessageService
                .SendOrderPlacedVendorNotificationAsync(order, vendor, _localizationSettings.DefaultAdminLanguageId);
            if (vendorEmailIds.Any())
                await AddOrderNoteAsync(order, $"\"Order placed\" email (to vendor) has been queued. Queued email identifiers: {string.Join(", ", vendorEmailIds)}.");
        }

        if (order.AffiliateId == 0)
            return;

        var affiliateEmailIds = await _workflowMessageService
            .SendOrderPlacedAffiliateNotificationAsync(order, _localizationSettings.DefaultAdminLanguageId);
        if (affiliateEmailIds.Any())
            await AddOrderNoteAsync(order, $"\"Order placed\" email (to affiliate) has been queued. Queued email identifiers: {string.Join(", ", affiliateEmailIds)}.");
    }

    private async Task<IList<Vendor>> GetVendorsInOrderAsync(Order order)
    {
        var productIds = (await _orderService.GetOrderItemsAsync(order.Id))
            .Select(item => item.ProductId)
            .ToArray();
        return await _vendorService.GetVendorsByProductIdsAsync(productIds);
    }
}
