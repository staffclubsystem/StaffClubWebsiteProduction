using Nop.Core.Domain.Orders;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.ScheduleTasks;

namespace Nop.Plugin.Apollo.ClubSystem.Tasks;

/// <summary>
/// Creates Associate Member renewal invoice orders within the configured lead window (legacy RecurringCreateOrders).
/// </summary>
public partial class AssociateMembershipInvoiceTask : IScheduleTask
{
    #region Fields

    protected readonly IClubMembershipService _clubMembershipService;
    protected readonly ICustomerService _customerService;
    protected readonly ILogger _logger;
    protected readonly IOrderProcessingService _orderProcessingService;
    protected readonly IOrderService _orderService;
    protected readonly ISettingService _settingService;

    #endregion

    #region Ctor

    public AssociateMembershipInvoiceTask(
        IClubMembershipService clubMembershipService,
        ICustomerService customerService,
        ILogger logger,
        IOrderProcessingService orderProcessingService,
        IOrderService orderService,
        ISettingService settingService)
    {
        _clubMembershipService = clubMembershipService;
        _customerService = customerService;
        _logger = logger;
        _orderProcessingService = orderProcessingService;
        _orderService = orderService;
        _settingService = settingService;
    }

    #endregion

    #region Methods

    public async Task ExecuteAsync()
    {
        var settings = await _settingService.LoadSettingAsync<ApolloCoreSettings>();
        var leadDays = settings.AssociateInvoiceLeadPeriodDays > 0
            ? settings.AssociateInvoiceLeadPeriodDays
            : 14;
        var leadCutoff = DateTime.UtcNow.AddDays(leadDays);
        var associateProductId = settings.AssociateMembershipProductId;

        var recurringPayments = await _orderService.SearchRecurringPaymentsAsync(
            showHidden: false,
            pageIndex: 0,
            pageSize: int.MaxValue);

        foreach (var recurringPayment in recurringPayments)
        {
            try
            {
                if (!recurringPayment.IsActive)
                    continue;

                var initialOrder = await _orderService.GetOrderByIdAsync(recurringPayment.InitialOrderId);
                if (initialOrder == null)
                    continue;

                var customer = await _customerService.GetCustomerByIdAsync(initialOrder.CustomerId);
                if (customer == null || customer.Deleted)
                    continue;

                if (!await _clubMembershipService.IsAssociateMemberAsync(customer))
                    continue;

                if (associateProductId > 0)
                {
                    var orderItems = await _orderService.GetOrderItemsAsync(initialOrder.Id);
                    if (orderItems.All(oi => oi.ProductId != associateProductId))
                        continue;
                }

                var nextPaymentDate = await _orderProcessingService.GetNextPaymentDateAsync(recurringPayment);
                if (!nextPaymentDate.HasValue || nextPaymentDate.Value > leadCutoff)
                    continue;

                await _orderProcessingService.ProcessNextRecurringPaymentAsync(recurringPayment);
            }
            catch (Exception ex)
            {
                var customerId = 0;
                try
                {
                    var initialOrder = await _orderService.GetOrderByIdAsync(recurringPayment.InitialOrderId);
                    customerId = initialOrder?.CustomerId ?? 0;
                }
                catch
                {
                    // ignored
                }

                await _logger.ErrorAsync(
                    $"Error Generating Recurring Invoice for Customer: {customerId} - {ex.Message}", ex);
            }
        }
    }

    #endregion
}
