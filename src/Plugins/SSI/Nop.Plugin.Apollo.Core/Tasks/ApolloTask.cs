using Nop.Core;
using Nop.Core.Events;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Payments;
using Nop.Services.Affiliates;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Orders;
using Nop.Services.Localization;
using Nop.Services.Stores;
using Nop.Services.ScheduleTasks;
using Nop.Services.Vendors;

using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.Core.Tasks;

/// <summary>
/// Represents task for apollo cancel order task
/// </summary>
public partial class ApolloTask : IScheduleTask
{

    #region Fields

    protected readonly ICustomerService _customerService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IStoreService _storeService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;
    protected readonly LocalizationSettings _localizationSettings;
    protected readonly IOrderProcessingService _orderProcessingService;
    protected readonly IVendorService _vendorService; 
    protected readonly ISettingService _settingService;
    protected readonly ApolloCoreSettings _apolloCoreSettings;
    protected readonly IAffiliateService _affiliateService;
    protected readonly IProductService _productService;
    protected readonly IEventPublisher _eventPublisher;
    protected readonly IOrderService _orderService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IApolloMessageService _apolloMessageService;

    #endregion

    #region Ctor

    public ApolloTask(ICustomerService customerService,
        IGenericAttributeService genericAttributeService,
        IApolloCoreService apolloCoreService,
        IStoreService storeService,
        ILocalizationService localizationService,
        IStoreContext storeContext,
        IWorkContext workContext,
        LocalizationSettings localizationSettings,
        IOrderProcessingService orderProcessingService,
        IVendorService vendorService,
        ISettingService settingService,
        ApolloCoreSettings apolloCoreSettings,
        IAffiliateService affiliateService,
        IProductService productService,
        IEventPublisher eventPublisher,
        IOrderService orderService,
        IDateTimeHelper dateTimeHelper,
        IApolloMessageService apolloMessageService)
    {
        _customerService = customerService;
        _genericAttributeService = genericAttributeService;
        _apolloCoreService = apolloCoreService;
        _storeService = storeService;
        _localizationService = localizationService;
        _storeContext = storeContext;
        _workContext = workContext;
        _localizationSettings = localizationSettings;
        _orderProcessingService = orderProcessingService;
        _vendorService = vendorService;
        _settingService = settingService;
        _apolloCoreSettings = apolloCoreSettings;
        _affiliateService = affiliateService;
        _productService = productService;
        _eventPublisher = eventPublisher;
        _orderService = orderService;
        _dateTimeHelper = dateTimeHelper;
        _apolloMessageService = apolloMessageService;   
    }

    #endregion

    #region Methods

    /// <summary>
    /// Executes a task
    /// </summary>
    public async Task ExecuteAsync()
    {
        string message = string.Empty;

        var store = await _storeContext.GetCurrentStoreAsync();

        if (_apolloCoreSettings.TestMode)
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, "Apollo System Task Run");

        if (_apolloCoreSettings.AutomaticallyCancelOrders)
        {
            if (_apolloCoreSettings.TestMode)
                await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, "Apollo Cancel Orders Task - Run");

            var orders = await _apolloCoreService.GetAllAccommodationReminderOrders(2);
            if (orders != null)
            {
                if (_apolloCoreSettings.TestMode)
                {
                    message = "Apollo Cancel Orders Task - Order Count: " + orders.Count().ToString();
                    await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
                }

                foreach (var order in orders)
                {
                    if (order.PaymentStatus == PaymentStatus.Pending && _orderProcessingService.CanCancelOrder(order))
                    {
                        if (_apolloCoreSettings.TestMode)
                        {
                            message = "Apollo Cancel Orders Task - Cancelling Order: " + order.Id.ToString();
                            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
                        }

                        await _orderProcessingService.CancelOrderAsync(order, true);
                    }
                }
            }
        }

        if (_apolloCoreSettings.SendOrderReminders)
        {
            try
            {
                if (_apolloCoreSettings.TestMode)
                    await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, "Apollo Order Reminder Task - Run");

                //move selected checkout attributes
                var apolloReminderTaskDate = await _genericAttributeService.GetAttributeAsync<string>(store, ApolloDefaults.ApolloReminderDate, store.Id);
                if (apolloReminderTaskDate != null)
                {
                    if (_apolloCoreSettings.TestMode)
                    {
                        message = "Apollo Order Reminder Task - Last Run Date: " + apolloReminderTaskDate;
                        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
                    }

                    var apolloReminderDate = DateTime.Parse(apolloReminderTaskDate);
                    if (apolloReminderDate != DateTime.Now.Date)
                    {

                        if (_apolloCoreSettings.TestMode)
                        {
                            message = "Apollo Reminder Task Run - Start Time: " + _apolloCoreSettings.ReminderCheckTime;
                            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
                        }

                        var startTime = DateTime.Parse(_apolloCoreSettings.ReminderCheckTime).TimeOfDay;
                        System.TimeSpan duration = new System.TimeSpan(1, 0, 0);
                        var endTime = startTime.Add(duration);
                        var currentTime = (await _dateTimeHelper.ConvertToUserTimeAsync(DateTime.Now, DateTimeKind.Local)).TimeOfDay;
                        if (currentTime > startTime && currentTime < endTime)
                        {

                            await _genericAttributeService.SaveAttributeAsync(store, ApolloDefaults.ApolloReminderDate, DateTime.Now.Date.ToString(), store.Id);

                            var orders = await _apolloCoreService.GetAllAccommodationReminderOrders(_apolloCoreSettings.OrderReminderDays);

                            if (_apolloCoreSettings.TestMode)
                            {
                                message = "Apollo Reminder Task - Send Message Order Count: " + orders.Count().ToString();
                                await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
                            }

                            foreach (var order in orders)
                            {
                                await _apolloMessageService.SendOrderReminderCustomerNotificationAsync(order, (await _workContext.GetWorkingLanguageAsync()).Id);

                                message = "Apollo Reminder Email sent for Order: " + order.Id.ToString();
                                await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
                            }
                        }
                    }
                }
                else
                {
                    await _genericAttributeService.SaveAttributeAsync(store, ApolloDefaults.ApolloReminderDate, DateTime.Now.AddDays(-1).Date.ToString(), store.Id);
                }
            }
            catch (Exception exc)
            {
                message = "Apollo Reminder Email Error: " + exc.Message;
                await _apolloCoreService.ApolloLogAsync(LogLevel.Error, message);
            }
        }

    }

    #endregion

}
