using DocumentFormat.OpenXml.EMMA;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Core.Events;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.Reservation.Domain;
using Nop.Plugin.Apollo.Reservation.Settings;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;

namespace Nop.Plugin.Apollo.Reservation.Services;

public partial class ReservationService : IReservationService
{

    #region Fields

    protected readonly IEventPublisher _eventPublisher;
    protected readonly IRepository<ProductAvailability> _reservationAvailabilityRepository;
    protected readonly IRepository<Order> _orderRepository;
    protected readonly IRepository<OrderItem> _orderItemRepository;
    protected readonly IRepository<Product> _productRepository;
    protected readonly ApolloReservationSettings _apolloReservationSettings;
    protected readonly IOrderService _orderService;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly IProductService _productService;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IProductTemplateService _productTemplateService;
    protected readonly IStoreContext _storeContext;
    protected readonly IRepository<ProductOrderMapping> _reservationOrderMappingRepository;
    protected readonly IPermissionService _permissionService;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILogger _logger;
    protected readonly IWorkContext _workContext;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IAddressService _addressService;
    protected readonly ProductDefaultSettings _productDefaultSettings;
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly ISettingService _settingService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly ApolloAccessSettings _apolloAccessSettings;
    protected readonly IRepository<ProductTypeExtension> _productTypeExtensionRepository;
    protected readonly ITaxService _taxService;
    protected readonly ICurrencyService _currencyService;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IAclService _aclService;
    protected readonly IVendorService _vendorService;
    protected readonly ICustomerService _customerService;
    protected readonly IEncryptionService _encryptionService;
    protected readonly IRepository<ShoppingCartItem> _sciRepository;
    protected readonly IRepository<ProductCategory> _productCategoryRepository;
    protected readonly IRepository<RelatedProduct> _relatedProductRepository;   

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor

    public ReservationService(IEventPublisher eventPublisher,
        IRepository<ProductAvailability> reservationAvailabilityRepository,
        IRepository<Order> orderRepository,
        IRepository<OrderItem> orderItemRepository,
        IRepository<Product> productRepository,
        ApolloReservationSettings apolloReservationSettings,
        IOrderService orderService,
        IProductOrderMappingService productOrderMappingService,
        IProductService productService,
        IProductAttributeService productAttributeService,
        IProductTemplateService productTemplateService,
        IStoreContext storeContext,
        IRepository<ProductOrderMapping> reservationOrderMappingRepository,
        IPermissionService permissionService,
        ILocalizationService localizationService,
        ILogger logger,
        IWorkContext workContext,
        IDateTimeHelper dateTimeHelper,
        IGenericAttributeService genericAttributeService,
        IAddressService addressService,
        ProductDefaultSettings productDefaultSettings,
        IProductTypeExtensionsService productTypeExtensionsService,
        ISettingService settingService,
        IApolloCoreService apolloCoreService,
        ApolloAccessSettings apolloAccessSettings,
        IRepository<ProductTypeExtension> productTypeExtensionRepository,
        ITaxService taxService,
        ICurrencyService currencyService,
        IStoreMappingService storeMappingService,
        IAclService aclService,
        IVendorService vendorService,
        ICustomerService customerService,
        IEncryptionService encryptionService,
        IRepository<ShoppingCartItem> sciRepository,
        IRepository<ProductCategory> productCategoryRepository,
        IRepository<RelatedProduct> relatedProductRepository)
    {
        _eventPublisher = eventPublisher;
        _reservationAvailabilityRepository = reservationAvailabilityRepository;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _productRepository = productRepository;
        _apolloReservationSettings = apolloReservationSettings;
        _orderService = orderService;
        _productOrderMappingService = productOrderMappingService;
        _productService = productService;
        _productAttributeService = productAttributeService;
        _productTemplateService = productTemplateService;
        _storeContext = storeContext;
        _reservationOrderMappingRepository = reservationOrderMappingRepository;
        _permissionService = permissionService;
        _localizationService = localizationService;
        _logger = logger;
        _workContext = workContext;
        _dateTimeHelper = dateTimeHelper;
        _genericAttributeService = genericAttributeService;
        _addressService = addressService;
        _productDefaultSettings = productDefaultSettings;
        _productTypeExtensionsService = productTypeExtensionsService;
        _settingService = settingService;
        _apolloCoreService = apolloCoreService;
        _apolloAccessSettings = apolloAccessSettings;
        _productTypeExtensionRepository = productTypeExtensionRepository;
        _taxService = taxService;
        _currencyService = currencyService;
        _storeMappingService = storeMappingService;
        _aclService = aclService;
        _vendorService = vendorService;
        _customerService = customerService;
        _encryptionService = encryptionService;
        _sciRepository = sciRepository;
        _productCategoryRepository = productCategoryRepository;
        _relatedProductRepository = relatedProductRepository;
    }

    #endregion

    #region Utility

    /// <summary>
    /// Place log in system log
    /// </summary>
    public async Task ApolloLogAsync(LogLevel logLevel, string shortMessage, string fullMessage = "", Customer? customer = null)
    {
        await _apolloCoreService.ApolloLogAsync(logLevel, shortMessage, fullMessage, customer);
    }

    /// <summary>
    /// Gets related parent product identifier
    /// </summary>
    /// <param name="productId">The first product identifier</param>
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the related products
    /// </returns>
    public virtual async Task<Product> GetRelatedProductParentAsync(int productId, bool showHidden = false)
    {
        var query =
            from rp in _relatedProductRepository.Table
            join p in _productRepository.Table
                on rp.ProductId1 equals p.Id
            join parent in _productRepository.Table
                on p.ParentGroupedProductId equals parent.Id
            where rp.ProductId2 == productId
                  && !p.Deleted
                  && (showHidden || p.Published)
                  && !parent.Deleted
                  && (showHidden || parent.Published)
            select parent;

        return await query.FirstOrDefaultAsync();
    }

    #endregion

    #region System Access

    public async Task<bool> AuthorizeAsync(CoreSystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "")
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);

        if (_apolloReservationSettings.PublicKey.Contains("000A0000"))
        {
            try
            {
                string dateInstall = DateTime.Now.Date.ToString();
                var demoDateInstall = DateTime.Parse(dateInstall).AddDays(14);
                Guid pKeyInstall = _systemHelper.DateToGuid(demoDateInstall);
                string publicKeyInstall = pKeyInstall.ToString();
                string privateKeyInstall = _encryptionService.EncryptText(urlInstall, publicKeyInstall);
            }
            catch
            {
                string message = string.Format("Plugin {0} Error - Set Language to English to Enter License Keys",
                    CoreSystemHelper.ApolloDefaults.SystemName);
                await _logger.InformationAsync(message);
            }
        }

        string pKey = string.Empty;
        bool hasKey = false;
        string key = !string.IsNullOrEmpty(publicKey) ? publicKey : _apolloReservationSettings.PublicKey;
        if (key != null)
        {
            if (key.ToString() == ApolloDefaults.SystemKey)
                hasKey = true;
            else if (key.ToString().Contains(ApolloDefaults.LicenceSystemKey))
            {
                // Purchase Key
                string sKey = _encryptionService.EncryptText("Licence", key);
                pKey = (!string.IsNullOrEmpty(privateKey) ? privateKey : _apolloReservationSettings.PrivateKey);
                if (sKey != pKey)
                {
                    _apolloReservationSettings.PrivateKey = sKey;
                    await _settingService.SaveSettingAsync(_apolloReservationSettings);
                    hasKey = true;
                }
                else if (sKey == pKey)
                {
                    hasKey = true;
                }

                //string message = string.Format("Test Plugin {0} sKey {1} with PublicKey {2} and PrivateKey {3} and Status {4}",
                //    SystemHelper.ApolloDefaults.SystemName, sKey, key, pKey, hasKey);
                //await ApolloLogAsync(LogLevel.Debug, message);

            }
            else if (key.ToString() != ApolloDefaults.SystemKey)
            {
                try
                {
                    pKey = _encryptionService.EncryptText(urlInstall, key);
                    if (pKey == (!string.IsNullOrEmpty(privateKey) ? privateKey : _apolloReservationSettings.PrivateKey))
                    {
                        Guid guid = Guid.Parse(key);
                        DateTime keyDate = _systemHelper.GuidToDate(guid);
                        if (keyDate > DateTime.Now)
                            hasKey = true;
                    }
                }
                catch (Exception exc)
                {
                    string message = string.Format("Error checking licence for Store {1} with PublicKey {2} and PrivateKey {3}",
                        ApolloDefaults.SystemName, urlInstall, key, pKey);
                    await _logger.ErrorAsync(message, exc);
                }
            }
        }

        if (hasKey)
        {
            return await _apolloCoreService.AccessAuthorizeAsync(requestedAccess);
        }
        else
        {
            string message = string.Format("Plugin {0} was installed for Store {1} with PublicKey {2} and PrivateKey {3}",
                ApolloDefaults.SystemName, urlInstall, key, pKey);
            await _logger.InformationAsync(message);
        }

        return false;
    }


    public async Task<ApolloAccessSettings> LoadSystemAccessAsync()
    {

        string key = _apolloReservationSettings.PublicKey;

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var apolloAccessSettings = await _settingService.LoadSettingAsync<ApolloAccessSettings>(storeScope);

        if (!string.IsNullOrEmpty(key))
        {
            bool accommodationFlag1 = false;
            bool bookingsFlag2 = false;
            bool rentalsFlag4 = false;
            bool appointmentsFlag8 = false;
            bool systemFlag256 = false;
            string accommodationStringFlag1 = "00000001";
            string bookingsStringFlag2 = "00000010";
            string rentalsStringFlag4 = "00000100";
            string appointmentsStringFlag8 = "00001000";
            string systemStringFlag256 = "10000000";

            if (key.Length == 36)
            {
                string keyString = key.Substring(28, 8);

                for (int i = 0; i < 8; i++)
                {
                    if ((keyString[i] == '1') && (keyString[i] == accommodationStringFlag1[i]))
                        accommodationFlag1 = true;

                    if ((keyString[i] == '1') && (keyString[i] == bookingsStringFlag2[i]))
                        bookingsFlag2 = true;

                    if ((keyString[i] == '1') && (keyString[i] == rentalsStringFlag4[i]))
                        rentalsFlag4 = true;

                    if ((keyString[i] == '1') && (keyString[i] == appointmentsStringFlag8[i]))
                        appointmentsFlag8 = true;

                    if ((keyString[i] == '1') && (keyString[i] == systemStringFlag256[i]))
                        systemFlag256 = true;
                }
            }

            apolloAccessSettings.AccessSystem = systemFlag256;
            apolloAccessSettings.AccessAccommodation = accommodationFlag1;
            apolloAccessSettings.AccessBooking = bookingsFlag2;
            apolloAccessSettings.AccessRental = rentalsFlag4;
            apolloAccessSettings.AccessAppointment = appointmentsFlag8;
        }

        await _settingService.SaveSettingAsync(apolloAccessSettings);

        return apolloAccessSettings;
    }

    public async Task<bool> CheckSystemAccessAsync(CoreSystemHelper.SystemMode requestedAccess)
    {

        var apolloAccessSettings = await _settingService.LoadSettingAsync<ApolloAccessSettings>();

        switch (requestedAccess)
        {
            case CoreSystemHelper.SystemMode.System:
                return apolloAccessSettings.AccessSystem;

            case CoreSystemHelper.SystemMode.Calendar:
            case CoreSystemHelper.SystemMode.AccommodationOption:
            case CoreSystemHelper.SystemMode.SiteReservation:
                return apolloAccessSettings.AccessAccommodation;

            case CoreSystemHelper.SystemMode.CalendarBooking:
                return apolloAccessSettings.AccessBooking;

            case CoreSystemHelper.SystemMode.Appointment:
            case CoreSystemHelper.SystemMode.AppointmentEvent:
            case CoreSystemHelper.SystemMode.OptionBooking:
                return apolloAccessSettings.AccessAppointment;

            case CoreSystemHelper.SystemMode.Rental:
                return apolloAccessSettings.AccessRental;
        }

        return false;
    }

    #endregion

    #region Product Attributes

    public async Task<string> GetProductCalendarFirstDayAsync(int productId)
    {
        string day = "";
        string value = "Saturday"; // Default Value
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var calendarFirstDay = (await _productAttributeService.GetAllProductAttributesAsync()).Where(name => name.Name.Equals("Calendar First Day")).FirstOrDefault();
            if (calendarFirstDay != null)
            {
                var productAttributeMapping = (await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id))
                    .Where(attr => attr.ProductAttributeId == calendarFirstDay.Id).FirstOrDefault();
                if (productAttributeMapping != null)
                    value = productAttributeMapping.DefaultValue;
            }
        }

        switch (value)
        {
            case "Saturday":
                day = "6";
                break;
            case "Friday":
                day = "5";
                break;
            case "Thursday":
                day = "4";
                break;
            case "Wednesday":
                day = "3";
                break;
            case "Tuesday":
                day = "2";
                break;
            case "Monday":
                day = "1";
                break;
            case "Sunday":
                day = "0";
                break;
        }

        return day;

    }

    public async Task<bool> GetProductCalendarMultiselectAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var calendarMultiselect = (await _productAttributeService.GetAllProductAttributesAsync()).Where(name => name.Name.Equals("Calendar Multiselect")).FirstOrDefault();
            if (calendarMultiselect != null)
            {
                var productAttributeMapping = (await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id))
                    .Where(attr => attr.ProductAttributeId == calendarMultiselect.Id).FirstOrDefault();
                if (productAttributeMapping != null)
                    if (productAttributeMapping.DefaultValue.ToLower() == "true")
                        return true;
            }
        }

        return false;

    }

    public async Task<string> GetProductCalendarTitleAsync(int groupedProductId)
    {
        string titleMapping = "Name,Space,Price";

        var title = (await _productAttributeService.GetAllProductAttributesAsync()).Where(name => name.Name.Equals("Calendar Title")).FirstOrDefault();
        if (title != null)
        {
            var groupedProduct = await _productService.GetProductByIdAsync(groupedProductId);
            if (groupedProduct != null && title != null)
            {
                var productAttributeMapping = ((await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(groupedProduct.Id))
                    .Where(attr => attr.ProductAttributeId == title.Id)).FirstOrDefault();
                if (productAttributeMapping != null)
                {
                    titleMapping = productAttributeMapping.DefaultValue;
                }
            }
        }

        return titleMapping;
    }

    public async Task<string> GetCalendarDisplayTitleAsync(int productId, string mapping, string title, decimal productCost, int remaining = 0, int? available = null)
    {

        var priceFormatter = EngineContext.Current.Resolve<IPriceFormatter>();

        string titleText = title;

        if (titleText.Contains("Event Type: Birthday Party"))
            return "Event: Birthday Party";

        else if (mapping != null)
        {
            var items = mapping.Split(new[] { "," }, StringSplitOptions.None);

            string pName = string.Empty;

            var product = await _productService.GetProductByIdAsync(productId);
            if (product != null)
            {
                if (product.Name.Contains("Member Powered Site"))
                    pName = "M-P";
                else if (product.Name.Contains("Member Un-Powered Site"))
                    pName = "M-UP";
                else if (product.Name.Contains("Guest Un-Powered Site"))
                    pName = "G-UP";
                else if (product.Name.Contains("Community Un-Powered Site"))
                    pName = "C-UP";

                foreach (var item in items)
                {
                    if (item.ToLower().Contains("name"))
                        titleText += title + pName;
                    else if (item.ToLower().Contains("remaining") && available != 0)
                    {
                        string remainingString = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Fields.Remaining");
                        titleText += remainingString + ": " + remaining;
                    }
                    else if (item.ToLower().Contains("price"))
                    {
                        string priceString = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AccommodationOrderForm.Price");
                        titleText += priceString + ": " + await priceFormatter.FormatPriceAsync(productCost);
                    }
                    else if (item.ToLower().Contains("newline"))
                        titleText += "\n";
                    else if (item.ToLower().Contains("space"))
                        titleText += " ";
                }
            }
        }
        else
            return "\n";

        return titleText;

    }

    #endregion

    #region Orders

    public async Task<List<Order>> GetAllReservationOrdersForReminder(int numberOfDays = 0)
    {
        var orderList = new List<Order>();

        var store = await _storeContext.GetCurrentStoreAsync();

        var startDate = DateTime.Now.AddDays(numberOfDays - 1).Date;
        var endDate = DateTime.Now.AddDays(numberOfDays + 1).Date;

        var query = from o in _orderRepository.Table
                    join oi in _orderItemRepository.Table on o.Id equals oi.OrderId
                    join aom in _reservationOrderMappingRepository.Table on oi.Id equals aom.OrderItemId
                    join aa in _reservationAvailabilityRepository.Table on aom.ProductAvailabilityId equals aa.Id
                    join pte in _productTypeExtensionRepository.Table on oi.ProductId equals pte.ProductId
                    where o.OrderStatusId != 40 && // Cancelled
                          o.PaymentStatusId == 30 && // Paid
                          !o.Deleted
                    orderby aa.RelatedDate
                    select new AccommodationAvailabilityOrderList
                    {
                        Id = aa.Id,
                        OrderId = o.Id,
                        RelatedDate = aa.RelatedDate
                    };

        if (_apolloReservationSettings.TestMode)
        {
            string message = "Apollo Reminder Task - Order Query Count: " + query.Count().ToString() +
                " for Reminder Days: " + numberOfDays.ToString() +
                " Checking between Start:" + startDate.ToString() + " and End: " + endDate.ToString();
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
        }

        var tmpCollection = query.GroupBy(x => x.OrderId).Select(x => new
        {
            Id = x.First().Id,
            OrderId = x.First().OrderId,
            RelatedDate = x.First().RelatedDate,
        });


        foreach (var item in tmpCollection)
        {
            if (_apolloReservationSettings.TestMode)
            {
                string message = "Apollo Reminder Task - RelatedDate: " + item.RelatedDate.Date.ToString();
                await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
            }

            if (item.RelatedDate.Date > startDate &&
                item.RelatedDate.Date < endDate)
            {
                var order = await _orderService.GetOrderByIdAsync(item.OrderId);
                // Send an email 
                orderList.Add(order);
            }

        }

        return orderList;
    }

    public async Task<int[]> GetAllReservationOrderItemsAsync()
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        var accommodationOrder = _productOrderMappingService.GetAllProductOrderMapping();
        int[] orderItemId = new int[accommodationOrder.Count];
        int i = 0;
        foreach (var item in accommodationOrder)
        {
            var orderItem = await _orderService.GetOrderItemByIdAsync(item.OrderItemId);
            if (orderItem != null)
            {
                if (vendorId != 0)
                {
                    var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
                    if (product.VendorId != vendorId)
                        continue;
                }

                orderItemId[i] = item.OrderItemId;
                i += 1;
            }
        }

        return orderItemId;
    }

    public IList<OrderItem> GetOrderItemsByOrderIds(int[] orderItemIds)
    {
        var query = (from oi in _orderItemRepository.Table
                     join o in _orderRepository.Table on oi.OrderId equals o.Id
                     where orderItemIds.Contains(oi.Id) &&
                        o.OrderStatusId != 40 // Cancelled
                     select oi).ToList();
        return query;
    }

    public async Task<IPagedList<OrderItem>> GetApolloOrderItemsListAsync(int[] orderItemIds, string paymentMethod,
        DateTime? fromDate, DateTime? toDate, bool notPaid, bool orderbyName,
        int groupProductId, int associatedProductId, int accommodationAvailabilityId,
        int pageIndex = 0, int pageSize = int.MaxValue)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        // Keep filtering and pagination in the database rather than loading all
        // candidate order items and joining them in application memory.
        var query = from oi in _orderItemRepository.Table
                    join o in _orderRepository.Table on oi.OrderId equals o.Id
                    where orderItemIds.Contains(oi.Id) &&
                          o.OrderStatusId != 40 &&
                          (paymentMethod == "All" || o.PaymentMethodSystemName == paymentMethod) &&
                          (!notPaid || o.PaymentStatusId != 30)
                    select oi;

        if (accommodationAvailabilityId != 0)
        {
            query = query.Where(oi =>
                _reservationOrderMappingRepository.Table.Any(om =>
                    om.OrderItemId == oi.Id && om.ProductAvailabilityId == accommodationAvailabilityId));
        }

        if (fromDate.HasValue || toDate.HasValue)
        {
            query = query.Where(oi =>
                (from om in _reservationOrderMappingRepository.Table
                 join aa in _reservationAvailabilityRepository.Table on om.ProductAvailabilityId equals aa.Id
                 join pte in _productTypeExtensionRepository.Table on aa.ProductId equals pte.ProductId
                 where om.OrderItemId == oi.Id &&
                     (((pte.ProductTypeId == CoreSystemHelper.SystemMode.Calendar ||
                        pte.ProductTypeId == CoreSystemHelper.SystemMode.AccommodationOption ||
                        pte.ProductTypeId == CoreSystemHelper.SystemMode.SiteReservation) &&
                       (!fromDate.HasValue || fromDate.Value <= aa.RelatedDate || fromDate.Value <= aa.EndDate) &&
                       (!toDate.HasValue || toDate.Value >= aa.RelatedDate || toDate.Value >= aa.EndDate)) ||
                      ((pte.ProductTypeId == CoreSystemHelper.SystemMode.Appointment ||
                        pte.ProductTypeId == CoreSystemHelper.SystemMode.AppointmentEvent ||
                        pte.ProductTypeId == CoreSystemHelper.SystemMode.CalendarBooking ||
                        pte.ProductTypeId == CoreSystemHelper.SystemMode.CalendarRental) &&
                       (!fromDate.HasValue || fromDate.Value <= aa.RelatedDate) &&
                       (!toDate.HasValue || toDate.Value.AddDays(1) >= aa.RelatedDate)) ||
                      (pte.ProductTypeId == CoreSystemHelper.SystemMode.Rental &&
                       (!fromDate.HasValue || fromDate.Value <= aa.RelatedDate) &&
                       (!toDate.HasValue || toDate.Value >= aa.RelatedDate)))
                 select om.Id).Any());
        }

        if (groupProductId > 0)
        {
            var associatedProducts = await _apolloCoreService.GetAssociatedApolloProductsAsync(groupProductId, store.Id);
            if (associatedProducts != null)
            {
                var associatedProductIds = associatedProducts.Select(p => p.Id).ToArray();
                query = query.Where(oi => associatedProductIds.Contains(oi.ProductId) &&
                    _reservationOrderMappingRepository.Table.Any(om => om.OrderItemId == oi.Id));
            }

            if (associatedProductId > 0)
            {
                query = query.Where(oi => oi.ProductId == associatedProductId &&
                    _reservationOrderMappingRepository.Table.Any(om => om.OrderItemId == oi.Id));
            }
        }

        // Stable ordering is essential for repeatable SQL pagination.
        query = query.OrderBy(oi => oi.Id);
        // Execute a count query, then fetch only the requested page.
        // PagedList accepts an IList and an explicit total record count.
        var totalCount = query.Count();
        var pageItems = pageSize == int.MaxValue
            ? query.ToList()
            : query.Skip(pageIndex * pageSize).Take(pageSize).ToList();

        return new PagedList<OrderItem>(pageItems, pageIndex, pageSize, totalCount);
    }

    public async Task<List<OrderItem>> GetApolloOrderItemsListForDateRangeAsync(DateTime? fromDate, DateTime? toDate,
        int groupProductId, int associatedProductId)
    {

        var store = await _storeContext.GetCurrentStoreAsync();

        var query = (from oi in _orderItemRepository.Table
                     join o in _orderRepository.Table on oi.OrderId equals o.Id
                     where o.OrderStatusId != 40 // Cancelled
                     select oi).ToList();

        if (fromDate.HasValue || toDate.HasValue)
        {
            if (query != null)
            {
                query = (from oi in query
                         join od in _reservationOrderMappingRepository.Table on oi.Id equals od.OrderItemId
                         join aa in _reservationAvailabilityRepository.Table on od.ProductAvailabilityId equals aa.Id
                         join pr in _productRepository.Table on aa.ProductId equals pr.Id
                         join pte in _productTypeExtensionRepository.Table on pr.Id equals pte.ProductId
                         where ((pte.ProductTypeId == CoreSystemHelper.SystemMode.Calendar ||
                                pte.ProductTypeId == CoreSystemHelper.SystemMode.AccommodationOption ||
                                pte.ProductTypeId == CoreSystemHelper.SystemMode.SiteReservation) &&
                                    (!fromDate.HasValue || fromDate.Value <= aa.RelatedDate || fromDate.Value <= aa.EndDate) &&
                                    (!toDate.HasValue || toDate.Value >= aa.RelatedDate || toDate.Value >= aa.EndDate)) ||
                               ((pte.ProductTypeId == CoreSystemHelper.SystemMode.Appointment ||
                                 pte.ProductTypeId == CoreSystemHelper.SystemMode.AppointmentEvent) &&
                                    (!fromDate.HasValue || fromDate.Value <= aa.RelatedDate) &&
                                    (!toDate.HasValue || toDate.Value.AddDays(1) >= aa.RelatedDate)) ||
                               (pte.ProductTypeId == CoreSystemHelper.SystemMode.CalendarBooking &&
                                    (!fromDate.HasValue || fromDate.Value <= aa.RelatedDate) &&
                                    (!toDate.HasValue || toDate.Value.AddDays(1) >= aa.RelatedDate)) ||
                               (pte.ProductTypeId == CoreSystemHelper.SystemMode.CalendarRental &&
                                    (!fromDate.HasValue || fromDate.Value <= aa.RelatedDate) &&
                                    (!toDate.HasValue || toDate.Value.AddDays(1) >= aa.RelatedDate)) ||
                               (pte.ProductTypeId == CoreSystemHelper.SystemMode.Rental &&
                                    (!fromDate.HasValue || fromDate.Value <= aa.RelatedDate) &&
                                    (!toDate.HasValue || toDate.Value >= aa.RelatedDate))
                         select oi).ToList().ToList();

            }
        }

        if (query != null && groupProductId > 0)
        {
            var associatedProducts = await _apolloCoreService.GetAssociatedApolloProductsAsync(groupProductId, store.Id);
            if (associatedProducts != null)
            {
                var associatedProductids = associatedProducts.Select(a => a.Id).ToArray();
                query = (from oi in query
                         join od in _reservationOrderMappingRepository.Table on oi.Id equals od.OrderItemId
                         join aa in _reservationAvailabilityRepository.Table on od.ProductAvailabilityId equals aa.Id
                         where associatedProductids.Contains(oi.ProductId)
                         select oi).ToList().ToList();
            }
            if (associatedProductId > 0 && query.Count() > 0)
            {
                query = (from oi in query
                         join om in _reservationOrderMappingRepository.Table on oi.Id equals om.OrderItemId
                         join aa in _reservationAvailabilityRepository.Table on om.ProductAvailabilityId equals aa.Id
                         where oi.ProductId == associatedProductId
                         select oi).ToList().ToList();
            }
        }

        if (query != null && query.Count() > 0)
            query = query.Distinct().ToList();

        return query ?? new List<OrderItem>();
    }

    public async Task<List<OrderItem>> GetApolloItemsListForDateAsync(DateTime? fromDate, int groupProductId, int associatedProductId)
    {

        var store = await _storeContext.GetCurrentStoreAsync();

        var query = (from oi in _orderItemRepository.Table
                     join o in _orderRepository.Table on oi.OrderId equals o.Id
                     where o.OrderStatusId != 40 // Cancelled
                     select oi).ToList();

        if (fromDate.HasValue)
        {
            if (query != null)
            {
                query = (from oi in query
                         join od in _reservationOrderMappingRepository.Table on oi.Id equals od.OrderItemId
                         join aa in _reservationAvailabilityRepository.Table on od.ProductAvailabilityId equals aa.Id
                         join pr in _productRepository.Table on aa.ProductId equals pr.Id
                         join pte in _productTypeExtensionRepository.Table on pr.Id equals pte.ProductId
                         where ((pte.ProductTypeId == CoreSystemHelper.SystemMode.Calendar ||
                                pte.ProductTypeId == CoreSystemHelper.SystemMode.AccommodationOption ||
                                pte.ProductTypeId == CoreSystemHelper.SystemMode.SiteReservation) &&
                                    (!fromDate.HasValue || fromDate.Value.Date == aa.RelatedDate.Date ||
                                    (fromDate.Value >= aa.RelatedDate && fromDate.Value <= aa.EndDate))) ||
                               ((pte.ProductTypeId == CoreSystemHelper.SystemMode.Appointment ||
                                 pte.ProductTypeId == CoreSystemHelper.SystemMode.AppointmentEvent) &&
                                    (!fromDate.HasValue || fromDate.Value.Date == aa.RelatedDate.Date)) ||
                               (pte.ProductTypeId == CoreSystemHelper.SystemMode.CalendarBooking &&
                                    (!fromDate.HasValue || fromDate.Value.Date == aa.RelatedDate.Date)) ||
                               (pte.ProductTypeId == CoreSystemHelper.SystemMode.CalendarRental &&
                                    (!fromDate.HasValue || fromDate.Value.Date == aa.RelatedDate.Date)) ||
                               (pte.ProductTypeId == CoreSystemHelper.SystemMode.Rental &&
                                    (!fromDate.HasValue || fromDate.Value.Date == aa.RelatedDate.Date))                 
                         select oi).ToList();

            }
        }

        if (query != null && groupProductId > 0)
        {
            var associatedProducts = await _apolloCoreService.GetAssociatedApolloProductsAsync(groupProductId, store.Id);
            if (associatedProducts != null)
            {
                var associatedProductsIds = associatedProducts.Select(a => a.Id).ToArray();
                query = (from oi in query
                         join od in _reservationOrderMappingRepository.Table on oi.Id equals od.OrderItemId
                         join aa in _reservationAvailabilityRepository.Table on od.ProductAvailabilityId equals aa.Id
                         where associatedProductsIds.Contains(oi.ProductId)
                         select oi).ToList();
            }
            if (associatedProductId > 0 && query.Count() > 0)
            {
                query = (from oi in query
                         join om in _reservationOrderMappingRepository.Table on oi.Id equals om.OrderItemId
                         join aa in _reservationAvailabilityRepository.Table on om.ProductAvailabilityId equals aa.Id
                         where oi.ProductId == associatedProductId
                         select oi).ToList();
            }
        }

        if (query != null && query.Count() > 0)
            query = query.Distinct().ToList();

        return query ?? new List<OrderItem>();
    }

    #endregion

}