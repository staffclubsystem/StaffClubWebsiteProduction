using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.OrderWorkflow.Services;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Apollo.OrderWorkflow.Tasks;

/// <summary>
/// Reminds customers of unpaid pending orders (legacy PaymentNotificationTask).
/// </summary>
public partial class PaymentNotificationTask : IScheduleTask
{
    #region Constants

    /// <summary>
    /// Generic attribute key for last payment reminder sent (legacy PaymentNotificationSentOn).
    /// No live OrderExtension domain maps the DB column; GA matches IsApproved/MyobSynced pattern.
    /// </summary>
    public const string PaymentNotificationSentOnAttribute = "Apollo.Order.PaymentNotificationSentOn";

    /// <summary>
    /// Legacy ManageInventoryMethodEnum.ManageOffline = 3 (not in Nop 4.90 enum).
    /// </summary>
    private const int LegacyManageOfflineInventoryMethodId = 3;

    private static readonly HashSet<string> SkippedPaymentMethodSystemNames = new(StringComparer.InvariantCultureIgnoreCase)
    {
        "Payments.PayAtEvent",
        "Payments.CashToCaretaker"
    };

    #endregion

    #region Fields

    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly ILogger _logger;
    protected readonly IOrderService _orderService;
    protected readonly IOrderWorkflowMessageService _orderWorkflowMessageService;
    protected readonly IProductService _productService;
    protected readonly ISettingService _settingService;

    #endregion

    #region Ctor

    public PaymentNotificationTask(
        IApolloCoreService apolloCoreService,
        IGenericAttributeService genericAttributeService,
        ILogger logger,
        IOrderService orderService,
        IOrderWorkflowMessageService orderWorkflowMessageService,
        IProductService productService,
        ISettingService settingService)
    {
        _apolloCoreService = apolloCoreService;
        _genericAttributeService = genericAttributeService;
        _logger = logger;
        _orderService = orderService;
        _orderWorkflowMessageService = orderWorkflowMessageService;
        _productService = productService;
        _settingService = settingService;
    }

    #endregion

    #region Methods

    public async Task ExecuteAsync()
    {
        var settings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>();
        var daysUntilFirst = settings.DaysUntilFirstPaymentReminder > 0
            ? settings.DaysUntilFirstPaymentReminder
            : 3;
        var daysBetween = settings.DaysBetweenPaymentReminders > 0
            ? settings.DaysBetweenPaymentReminders
            : 1;

        var period1 = TimeSpan.FromDays(daysUntilFirst);
        var period2 = TimeSpan.FromDays(daysBetween);
        var utcNow = DateTime.UtcNow;

        var pendingOrders = await _orderService.SearchOrdersAsync(
            osIds: [(int)OrderStatus.Pending],
            psIds: [(int)PaymentStatus.Pending],
            pageIndex: 0,
            pageSize: int.MaxValue);

        foreach (var order in pendingOrders)
        {
            try
            {
                if (!await _apolloCoreService.IsOrderApprovedAsync(order))
                    continue;

                if (!await HasNonOfflineOrderItemAsync(order.Id))
                    continue;

                if (ShouldSkipPaymentMethod(order.PaymentMethodSystemName))
                    continue;

                var sentOn = await _genericAttributeService.GetAttributeAsync<DateTime?>(
                    order, PaymentNotificationSentOnAttribute);

                var due = (!sentOn.HasValue && order.CreatedOnUtc <= utcNow.Subtract(period1))
                    || (sentOn.HasValue && sentOn.Value <= utcNow.Subtract(period2));

                if (!due)
                    continue;

                var languageId = order.CustomerLanguageId;
                var queuedIds = await _orderWorkflowMessageService.SendPaymentNotificationAsync(order, languageId);
                if (queuedIds == null || !queuedIds.Any(id => id > 0))
                    continue;

                await _genericAttributeService.SaveAttributeAsync(order, PaymentNotificationSentOnAttribute, utcNow);
            }
            catch (Exception ex)
            {
                await _logger.ErrorAsync($"Error Sending Payment Notification. Order {order.Id}. {ex.Message}", ex);
            }
        }
    }

    #endregion

    #region Utilities

    protected virtual bool ShouldSkipPaymentMethod(string paymentMethodSystemName)
    {
        if (string.IsNullOrWhiteSpace(paymentMethodSystemName))
            return false;

        return SkippedPaymentMethodSystemNames.Contains(paymentMethodSystemName);
    }

    /// <summary>
    /// Legacy orderType=1: include order when any line is not ManageOffline (inventory method id 3).
    /// </summary>
    protected virtual async Task<bool> HasNonOfflineOrderItemAsync(int orderId)
    {
        var orderItems = await _orderService.GetOrderItemsAsync(orderId);
        if (orderItems == null || orderItems.Count == 0)
            return false;

        var resolvedAnyProduct = false;

        foreach (var orderItem in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            if (product == null)
                continue;

            resolvedAnyProduct = true;
            if (product.ManageInventoryMethodId != LegacyManageOfflineInventoryMethodId)
                return true;
        }

        // Missing products: do not block reminders. Only skip when every resolved line is offline (id 3).
        if (!resolvedAnyProduct)
            return true;

        return false;
    }

    #endregion
}
