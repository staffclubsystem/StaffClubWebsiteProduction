using Nop.Core;
using Nop.Core.Events;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Logging;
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

using Nop.Plugin.Apollo.POS.Services;
using Nop.Plugin.Apollo.POS.Settings;

namespace Nop.Plugin.Apollo.POS.Tasks;

/// <summary>
/// Represents task for apollo cancel order task
/// </summary>
public partial class ApolloPOSTask : IScheduleTask
{

    #region Fields

    protected readonly ICustomerService _customerService;
    protected readonly IStoreService _storeService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;
    protected readonly LocalizationSettings _localizationSettings;
    protected readonly IOrderProcessingService _orderProcessingService;
    protected readonly IVendorService _vendorService; 
    protected readonly ISettingService _settingService;
    protected readonly ApolloPOSSettings _apolloPOSSettings;
    protected readonly IAffiliateService _affiliateService;
    protected readonly IProductService _productService;
    protected readonly IEventPublisher _eventPublisher;
    protected readonly IOrderService _orderService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IApolloPOSService _apolloPOSService;

    #endregion

    #region Ctor

    public ApolloPOSTask(ICustomerService customerService,
        IGenericAttributeService genericAttributeService,
        IStoreService storeService,
        ILocalizationService localizationService,
        IStoreContext storeContext,
        IWorkContext workContext,
        LocalizationSettings localizationSettings,
        IOrderProcessingService orderProcessingService,
        IVendorService vendorService,
        ISettingService settingService,
        ApolloPOSSettings apolloPOSSettings,
        IAffiliateService affiliateService,
        IProductService productService,
        IEventPublisher eventPublisher,
        IOrderService orderService,
        IDateTimeHelper dateTimeHelper,
        IApolloPOSService apolloPOSService)
    {
        _customerService = customerService;
        _genericAttributeService = genericAttributeService;
        _storeService = storeService;
        _localizationService = localizationService;
        _storeContext = storeContext;
        _workContext = workContext;
        _localizationSettings = localizationSettings;
        _orderProcessingService = orderProcessingService;
        _vendorService = vendorService;
        _settingService = settingService;
        _apolloPOSSettings = apolloPOSSettings;
        _affiliateService = affiliateService;
        _productService = productService;
        _eventPublisher = eventPublisher;
        _orderService = orderService;
        _dateTimeHelper = dateTimeHelper;
        _apolloPOSService = apolloPOSService;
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

        if (_apolloPOSSettings.TestMode)
            await _apolloPOSService.ApolloLogAsync(LogLevel.Debug, "Apollo Cancel Orders Task Run");

    }

    #endregion
}
