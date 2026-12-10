using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Events;
using Nop.Data;
using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.Reservation.Domain;
using Nop.Plugin.Apollo.Reservation.Models;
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
using static Nop.Services.Security.StandardPermission;

namespace Nop.Plugin.Apollo.Reservation.Services;

public partial class ReservationAvailabilityService : IReservationAvailabilityService
{

    #region Fields

    SystemHelper _systemHelper = new SystemHelper();

    protected readonly IEventPublisher _eventPublisher;
    protected readonly IRepository<Order> _orderRepository;
    protected readonly IRepository<OrderItem> _orderItemRepository;
    protected readonly IRepository<Product> _productRepository;
    protected readonly IOrderService _orderService;
    protected readonly IProductService _productService;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IProductTemplateService _productTemplateService;
    protected readonly IStoreContext _storeContext;
    protected readonly IPermissionService _permissionService;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILogger _logger;
    protected readonly IWorkContext _workContext;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IAddressService _addressService;
    protected readonly ISettingService _settingService;
    protected readonly ITaxService _taxService;
    protected readonly ICurrencyService _currencyService;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IAclService _aclService;
    protected readonly IVendorService _vendorService;
    protected readonly ICustomerService _customerService;
    protected readonly IEncryptionService _encryptionService;
    protected readonly IRepository<ShoppingCartItem> _sciRepository;
    protected readonly IRepository<ProductOrderMapping> _reservationOrderMappingRepository;
    protected readonly IRepository<ProductAvailability> _reservationAvailabilityRepository;
    protected readonly IRepository<ProductTypeExtension> _productTypeExtensionRepository;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IReservationService _accommodationService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly ProductDefaultSettings _productDefaultSettings;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly ApolloReservationSettings _apolloReservationSettings;
    protected readonly ApolloAccessSettings _apolloAccessSettings;

    #endregion

    #region Ctor

    public ReservationAvailabilityService(IEventPublisher eventPublisher,
        IRepository<Order> orderRepository,
        IRepository<OrderItem> orderItemRepository,
        IOrderService orderService,
        IRepository<Product> productRepository,
        IProductService productService,
        IProductAttributeService productAttributeService,
        IProductTemplateService productTemplateService,
        IStoreContext storeContext,
        IPermissionService permissionService,
        ILocalizationService localizationService,
        ILogger logger,
        IWorkContext workContext,
        IDateTimeHelper dateTimeHelper,
        IGenericAttributeService genericAttributeService,
        IAddressService addressService,
        ISettingService settingService,
        ITaxService taxService,
        ICurrencyService currencyService,
        IStoreMappingService storeMappingService,
        IAclService aclService,
        IVendorService vendorService,
        ICustomerService customerService,
        IEncryptionService encryptionService,
        IRepository<ShoppingCartItem> sciRepository,
        IRepository<ProductOrderMapping> reservationOrderMappingRepository,
        IRepository<ProductAvailability> reservationAvailabilityRepository,
        IRepository<ProductTypeExtension> productTypeExtensionRepository,
        IApolloCoreService apolloCoreService,
        IReservationService accommodationService,
        IProductAvailabilityService productAvailabilityService,
        ProductDefaultSettings productDefaultSettings,
        IProductOrderMappingService productOrderMappingService,
        IProductTypeExtensionsService productTypeExtensionsService,
        ApolloReservationSettings apolloReservationSettings,
        ApolloAccessSettings apolloAccessSettings)
    {
        _eventPublisher = eventPublisher;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _productRepository = productRepository;
        _orderService = orderService;
        _productService = productService;
        _productAttributeService = productAttributeService;
        _productTemplateService = productTemplateService;
        _storeContext = storeContext;
        _permissionService = permissionService;
        _localizationService = localizationService;
        _logger = logger;
        _workContext = workContext;
        _dateTimeHelper = dateTimeHelper;
        _genericAttributeService = genericAttributeService;
        _addressService = addressService;
        _settingService = settingService;
        _taxService = taxService;
        _currencyService = currencyService;
        _storeMappingService = storeMappingService;
        _aclService = aclService;
        _vendorService = vendorService;
        _customerService = customerService;
        _encryptionService = encryptionService;
        _sciRepository = sciRepository;
        _reservationOrderMappingRepository = reservationOrderMappingRepository;
        _reservationAvailabilityRepository = reservationAvailabilityRepository;
        _productTypeExtensionRepository = productTypeExtensionRepository;
        _apolloCoreService = apolloCoreService;
        _accommodationService = accommodationService;
        _productAvailabilityService = productAvailabilityService;
        _productDefaultSettings = productDefaultSettings;
        _productOrderMappingService = productOrderMappingService;
        _productTypeExtensionsService = productTypeExtensionsService;
        _apolloReservationSettings = apolloReservationSettings;
        _apolloAccessSettings = apolloAccessSettings;
    }

    #endregion

    #region Reservation Availability

    #region Methods

    #endregion

    #region Product Functions

    /// <summary>
    /// Search products
    /// </summary>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <param name="categoryIds">Category identifiers</param>
    /// <param name="manufacturerIds">Manufacturer identifiers</param>
    /// <param name="storeId">Store identifier; 0 to load all records</param>
    /// <param name="vendorId">Vendor identifier; 0 to load all records</param>
    /// <param name="warehouseId">Warehouse identifier; 0 to load all records</param>
    /// <param name="productType">Product type; 0 to load all records</param>
    /// <param name="visibleIndividuallyOnly">A values indicating whether to load only products marked as "visible individually"; "false" to load all records; "true" to load "visible individually" only</param>
    /// <param name="excludeFeaturedProducts">A value indicating whether loaded products are marked as featured (relates only to categories and manufacturers); "false" (by default) to load all records; "true" to exclude featured products from results</param>
    /// <param name="priceMin">Minimum price; null to load all records</param>
    /// <param name="priceMax">Maximum price; null to load all records</param>
    /// <param name="productTagId">Product tag identifier; 0 to load all records</param>
    /// <param name="keywords">Keywords</param>
    /// <param name="searchDescriptions">A value indicating whether to search by a specified "keyword" in product descriptions</param>
    /// <param name="searchManufacturerPartNumber">A value indicating whether to search by a specified "keyword" in manufacturer part number</param>
    /// <param name="searchSku">A value indicating whether to search by a specified "keyword" in product SKU</param>
    /// <param name="searchProductTags">A value indicating whether to search by a specified "keyword" in product tags</param>
    /// <param name="languageId">Language identifier (search for text searching)</param>
    /// <param name="filteredSpecOptions">Specification options list to filter products; null to load all records</param>
    /// <param name="orderBy">Order by</param>
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <param name="overridePublished">
    /// null - process "Published" property according to "showHidden" parameter
    /// true - load only "Published" products
    /// false - load only "Unpublished" products
    /// </param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the products
    /// </returns>
    public virtual async Task<IList<Product>> SearchApolloProductsAsync(
        CoreSystemHelper.RecordType recordTypeId = 0,
        CoreSystemHelper.SystemMode productTypeId = 0,
        int storeId = 0,
        int vendorId = 0,
        ProductType? productType = null,
        int productId = 0,
        bool visibleIndividuallyOnly = false,
        ProductSortingEnum orderBy = ProductSortingEnum.Position,
        bool showHidden = false)
    {

        var productsQuery = from p in _productRepository.Table
                            join pte in _productTypeExtensionRepository.Table on p.Id equals pte.ProductId
                            where
                                (recordTypeId == CoreSystemHelper.RecordType.AllTypes || pte.RecordTypeId == recordTypeId) &&
                                (productTypeId == CoreSystemHelper.SystemMode.System || pte.ProductTypeId == productTypeId)
                            select p;

        if (!showHidden)
            productsQuery = productsQuery.Where(p => p.Published);

        //apply store mapping constraints
        productsQuery = await _storeMappingService.ApplyStoreMapping(productsQuery, storeId);

        //apply ACL constraints
        if (!showHidden)
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            productsQuery = await _aclService.ApplyAcl(productsQuery, customer);
        }

        productsQuery =
            from p in productsQuery
            where !p.Deleted &&
                (vendorId == 0 || p.VendorId == vendorId) &&
                (productId == 0 && (productType == null || (p.ProductTypeId == (int)productType)) ||
                (productId != 0 &&
                    (
                        (productType == null || (productType == ProductType.GroupedProduct) && p.ParentGroupedProductId == productId) ||
                        (productType == null || (productType == ProductType.SimpleProduct) && p.Id == productId)
                        )
                    )
                )

            select p;

        return await productsQuery.OrderBy(null, null, orderBy).ToListAsync();
    }

    #endregion

    #region Custom Properties

    /// <summary>
    ///     Gets the truncated waiting list
    /// </summary>
    public string ApolloBookingWaitingList(ReservationAvailability aa)
    {
        string result = string.Empty;
        if (!string.IsNullOrEmpty(aa.WaitingList))
        {
            var items = aa.WaitingList.Split(new[] { "\n" }, StringSplitOptions.None);
            result = "Waiting : " + items[0];
        }

        return result;
    }

    /// <summary>
    ///     Gets the truncated description
    /// </summary>
    public string ApolloAvailabilityDescription(ReservationAvailability aa)
    {
        string result = string.Empty;
        if (!string.IsNullOrEmpty(aa.Description))
        {
            var items = aa.Description.Split(new[] { "\n" }, StringSplitOptions.None);
            result = items[0];
        }

        return result;
    }

    #endregion

    #region Get Methods

    public string GetEndLeadTimeDate(int? productId)
    {

        DateTime endDate = DateTime.Now.AddDays(_apolloReservationSettings.DefaultLookaheadDays);

        return endDate.ToString("yyyy-MM-dd");

    }

    public async Task<List<ReservationAvailability>> GetAllFutureCalendarClosedDates(int? productId, DateTime selectedStartDate)
    {
        var closedList = new List<ReservationAvailability>();
        DateTime firstDate = DateTime.Now;
        DateTime startDate = selectedStartDate.AddDays(1);
        DateTime endDate = DateTime.Now.AddDays(_apolloReservationSettings.DefaultLookaheadDays);
        DateTime lastDate = DateTime.Now;

        var searchDate = firstDate;
        for (searchDate = firstDate; searchDate <= startDate; searchDate = searchDate.AddDays(1))
        {
            var aa = new ReservationAvailability();
            aa.RelatedDate = searchDate;
            aa.EndDate = searchDate.AddHours(1);
            aa.Status = (int)ProductAvailabilityStatus.Closed;
            closedList.Add(aa);
        }

        if (productId.HasValue)
        {

            var accommodationAvailabilities = await GetAllAccommodationAvailabilitiesForSelectionAsync(productId.Value, selectedStartDate, endDate);
            foreach (var aa in accommodationAvailabilities)
            {
                if (aa.Status != (int)ProductAvailabilityStatus.Available)
                {
                    var found = closedList.Where(x => x.RelatedDate.Equals(aa.RelatedDate)).FirstOrDefault();
                    if (found == null)
                    {
                        var aaa = new ReservationAvailability();
                        aaa.RelatedDate = aa.RelatedDate;
                        aaa.EndDate = aa.RelatedDate.AddHours(1);
                        aaa.Status = (int)ProductAvailabilityStatus.Closed;
                        closedList.Add(aaa);
                    }
                }

                searchDate = aa.EndDate.AddDays(1);
            }

            for (lastDate = searchDate; lastDate < endDate; lastDate = lastDate.AddDays(1))
            {
                var aa = new ReservationAvailability();
                aa.RelatedDate = lastDate;
                aa.EndDate = lastDate.AddHours(1);
                aa.Status = (int)ProductAvailabilityStatus.Closed;
                closedList.Add(aa);
            }
        }

        return closedList;

    }

    public List<ProductAvailability> GetAllAccommodationAvailabilitiesFromDate(int? productId, DateTime? relatedDate, DateTime? endDate)
    {
        if (relatedDate.HasValue)
            relatedDate = relatedDate.Value.Date;

        if (endDate.HasValue)
            endDate = endDate.Value.Date.AddDays(1);

        var accommodationAvailabilities = from aa in _reservationAvailabilityRepository.Table
                                          where (!productId.HasValue || aa.ProductId == productId.Value) &&
                                                (!relatedDate.HasValue || aa.RelatedDate >= relatedDate.Value) &&
                                                (!endDate.HasValue || aa.EndDate <= endDate.Value) &&
                                                !aa.IsDeleted
                                          orderby aa.ProductId, aa.RelatedDate
                                          select aa;

        return accommodationAvailabilities.ToList();
    }

    public virtual List<ProductAvailability> GetAccommodationAvailabilitiesForProduct(int productId, DateTime dateFrom, DateTime dateTo)
    {
        var query = from aa in _reservationAvailabilityRepository.Table
                    where (aa.ProductId == productId) &&
                    (aa.RelatedDate == dateFrom) &&
                    (aa.EndDate == dateTo) && !aa.IsDeleted
                    orderby aa.ProductId
                    select aa;

        return query.ToList();
    }

    public virtual List<ProductAvailability> GetAllBookingAvailabilitiesForProduct(int productId, DateTime dateFrom, DateTime dateTo)
    {
        var query = from aa in _reservationAvailabilityRepository.Table
                    where (aa.ProductId == productId) &&
                    (aa.RelatedDate >= dateFrom) &&
                    (aa.EndDate <= dateTo) && !aa.IsDeleted
                    orderby aa.ProductId
                    select aa;

        return query.ToList();
    }

    public virtual List<ProductAvailability> GetAllRentalAvailabilitiesForProduct(int productId, DateTime dateFrom, DateTime dateTo)
    {
        var query = from aa in _reservationAvailabilityRepository.Table
                    where (aa.ProductId == productId) &&
                    (aa.RelatedDate >= dateFrom) &&
                    (aa.EndDate <= dateTo) && !aa.IsDeleted
                    orderby aa.RelatedDate ascending
                    select aa;

        return query.ToList();
    }

    public List<ProductAvailability> GetAllAccommodationAvailabilitiesByProductIds(int[] productIds, DateTime dateFrom, DateTime dateTo)
    {
        dateFrom = dateFrom.Date;
        dateTo = dateTo.Date;

        var query = from aa in _reservationAvailabilityRepository.Table
                    where productIds.Contains(aa.ProductId) &&
                        aa.RelatedDate == dateFrom && aa.EndDate == dateTo
                    orderby aa.ProductId
                    select aa;

        return query.ToList();
    }

    public List<ProductAvailability> GetAllAccommodationAvailabilitiesForCalendarByProduct(int productId, DateTime? dateFrom, DateTime? dateTo, bool available = false)
    {
        int status = (int)ProductAvailabilityStatus.Available;

        var query = from aa in _reservationAvailabilityRepository.Table
                    where (((dateFrom == null || aa.RelatedDate >= dateFrom) &&
                            (dateTo == null || aa.RelatedDate <= dateTo)) ||
                           ((dateFrom == null || aa.EndDate >= dateFrom) &&
                            (dateTo == null || aa.EndDate <= dateTo)) ||
                           (aa.RelatedDate <= dateFrom && aa.EndDate >= dateTo)) &&
                          aa.ProductId == productId &&
                          (!available || aa.Status == status) &&
                          !aa.IsDeleted
                    orderby aa.ProductId
                    select aa;

        return query.ToList();
    }

    public async Task<(List<ProductAvailability> options, int availableNights)> GetAllAccommodationAvailabilitiesForProductGroupAsync(int parentGroupedProductId, int requestedNights, DateTime? dateFrom, DateTime? dateTo)
    {
        var productAvailabilityList = new List<ProductAvailability>();

        int numberOfNights = 0;
        int availableNights = 0;

        if (dateFrom != null)
            dateFrom = dateFrom.Value.Date;

        var store = await _storeContext.GetCurrentStoreAsync();

        int vendorId = 0;

        var productsAccommodation = await SearchApolloProductsAsync(recordTypeId: CoreSystemHelper.RecordType.Configuration,
            productTypeId: CoreSystemHelper.SystemMode.Calendar,
            store.Id, vendorId, ProductType.GroupedProduct, parentGroupedProductId);

        var productsSiteReservation = await SearchApolloProductsAsync(recordTypeId: CoreSystemHelper.RecordType.Configuration,
            productTypeId: CoreSystemHelper.SystemMode.SiteReservation,
            store.Id, vendorId, ProductType.GroupedProduct, parentGroupedProductId);

        var productsCalendarRental = await SearchApolloProductsAsync(recordTypeId: CoreSystemHelper.RecordType.Configuration,
            productTypeId: CoreSystemHelper.SystemMode.CalendarRental,
            store.Id, vendorId, ProductType.GroupedProduct, parentGroupedProductId);

        var productsAccommodationOptions = await SearchApolloProductsAsync(recordTypeId: CoreSystemHelper.RecordType.Configuration,
            productTypeId: CoreSystemHelper.SystemMode.AccommodationOption,
            store.Id, vendorId, ProductType.GroupedProduct, parentGroupedProductId);

        var productsList = productsAccommodation
            .Concat(productsCalendarRental)
            .Concat(productsAccommodationOptions)
            .Concat(productsSiteReservation);

        var options = new List<ProductAvailability>();

        if (productsList != null)
        {
            foreach (var product in productsList)
            {
                int serachProductId = product.Id;

                string productLinkString = string.Format("apollocoresettings.product.link.{0}", product.Id);
                int productLink = _apolloCoreService.GetApolloSystemSetting<int>(productLinkString);
                if (productLink != 0)
                    serachProductId = productLink;

                var query = from aa in _reservationAvailabilityRepository.Table
                           where aa.ProductId == serachProductId &&
                                 aa.RelatedDate >= dateFrom &&
                                 !aa.IsDeleted
                           orderby aa.RelatedDate ascending
                           select aa;

                var selectDate = dateFrom;

                int maxNights = _apolloReservationSettings.MaximumNumberOfNights;
                int attributePricingDays = await _apolloCoreService.GetProductNumberOfDaysCountAsync(serachProductId);
                if (attributePricingDays != 0 && attributePricingDays < maxNights)
                    maxNights = attributePricingDays;

                numberOfNights = 0;

                foreach (var record in query)
                {

                    int span = Convert.ToInt32((record.EndDate.Date - record.RelatedDate.Date).TotalDays);

                    var nextDate = record.EndDate;

                    if ((record.Status != 3 && record.Status != 5) || record.Remaining == 0) // Status = Available or Low Availability
                        break;

                    if (selectDate != record.RelatedDate.Date || numberOfNights >= maxNights)
                        break;

                    selectDate = nextDate;
                    numberOfNights += span;

                    if (productLink != 0)
                    {
                        record.ProductId = product.Id;
                        record.ProductCost = product.ProductCost;
                    }

                    if (numberOfNights >= requestedNights)
                    {
                        productAvailabilityList.Add(record);
                        if (numberOfNights > availableNights)
                            availableNights = numberOfNights;
                    }
                }
            }
        }

        return (productAvailabilityList, availableNights);
    }

    public async Task<(List<ProductAvailability> options, int availableNights)> GetAllAccommodationAvailabilitiesForProductAsync(int eventId, int requestedNights, DateTime? dateFrom, DateTime? dateTo)
    {
        int numberOfNights = 0;
        int availableNights = 0;

        if (dateFrom != null)
            dateFrom = dateFrom.Value.Date;

        var store = await _storeContext.GetCurrentStoreAsync();

        var productsList = new List<Product>();
        var options = new List<ProductAvailability>();

        var accommodationAvailability = await _productAvailabilityService.GetProductAvailabilityByIdAsync(eventId);
        if (accommodationAvailability != null)
        {
            var accommodationProduct = await _productService.GetProductByIdAsync(accommodationAvailability.ProductId);
            if (accommodationProduct != null)
            {
                productsList.Add(accommodationProduct);

                if (productsList != null)
                {
                    foreach (var product in productsList)
                    {

                        var query = from aa in _reservationAvailabilityRepository.Table
                                    where aa.ProductId == product.Id &&
                                          aa.RelatedDate >= dateFrom &&
                                          !aa.IsDeleted
                                    orderby aa.RelatedDate ascending
                                    select aa;

                        var selectDate = dateFrom;

                        int maxNights = _apolloReservationSettings.MaximumNumberOfNights;
                        int attributePricingDays = await _apolloCoreService.GetProductNumberOfDaysCountAsync(product.Id);
                        if (attributePricingDays != 0 && attributePricingDays < maxNights)
                            maxNights = attributePricingDays;

                        numberOfNights = 0;

                        foreach (var record in query)
                        {
                            int span = Convert.ToInt32((record.EndDate.Date - record.RelatedDate.Date).TotalDays);

                            var nextDate = record.EndDate;

                            if ((record.Status != 3 && record.Status != 5) || record.Remaining == 0) // Status = Available or Low Availability
                                break;

                            if (selectDate != record.RelatedDate.Date || numberOfNights >= maxNights)
                                break;

                            selectDate = nextDate;
                            numberOfNights += span;
                        }

                        if (numberOfNights >= requestedNights)
                        {
                            options.AddRange(query);
                            if (numberOfNights > availableNights)
                                availableNights = numberOfNights;
                        }

                    }

                }
            }
        }

        return (options, availableNights);
    }

    public int GetAccommodationAvailabilitiesForProductsAvailableAsync(IList<Product> productsList, int requestedNights, DateTime? dateFrom)
    {
        int minimumNights = requestedNights;

        if (dateFrom.HasValue)
        {
            dateFrom = dateFrom.Value.Date;
            var dateTo = dateFrom.Value.AddDays(requestedNights - 1);

            if (productsList != null)
            {
                foreach (var product in productsList)
                {
                    int numberOfNights = 0;

                    var query = from aa in _reservationAvailabilityRepository.Table
                                where aa.ProductId == product.Id &&
                                      aa.RelatedDate >= dateFrom &&
                                      aa.RelatedDate <= dateTo &&

                                      !aa.IsDeleted
                                orderby aa.RelatedDate ascending
                                select aa;

                    var selectDate = dateFrom;

                    foreach (var record in query)
                    {
                        int span = Convert.ToInt32((record.EndDate.Date - record.RelatedDate.Date).TotalDays);

                        var nextDate = record.EndDate;

                        if ((record.Status != 3 && record.Status != 5) || record.Remaining == 0) // Status = Available or Low Availability
                            break;

                        if (selectDate != record.RelatedDate.Date || numberOfNights >= requestedNights)
                            break;

                        selectDate = nextDate;
                        numberOfNights += span;
                    }

                    if (numberOfNights < minimumNights)
                        minimumNights = numberOfNights;

                }

                return minimumNights;
            }
        }

        return 0;

    }

    public async Task<List<Product>> GetAllProductsWithBookingAsync(int groupedProductId, DateTime dateFrom, DateTime dateTo)
    {
        var store = _storeContext.GetCurrentStoreAsync();

        var result = new List<Product>();

        var product = await _productService.GetProductByIdAsync(groupedProductId);
        if (product != null)
        {
            if (product.ProductType == ProductType.GroupedProduct)
            {
                var associatedProducts = await _productService.GetAssociatedProductsAsync(product.Id, store.Id);
                foreach (var associatedProduct in associatedProducts)
                {
                    var pIds = GetAllProductsWithAvailability(associatedProduct.Id, dateFrom, dateTo);
                    if (pIds.Any())
                    {
                        foreach (var pId in pIds)
                        {
                            var ap = await _productService.GetProductByIdAsync(pId);
                            if (product != null && !result.Contains(ap))
                                result.Add(ap);
                        }
                    }
                }
            }
        }

        return result.ToList();
    }

    public virtual List<int> GetAllProductsWithAvailability(int productId, DateTime dateFrom, DateTime dateTo)
    {
        var query = from aa in _reservationAvailabilityRepository.Table
                    where (aa.ProductId == productId) &&
                    (aa.RelatedDate >= dateFrom) &&
                    (aa.EndDate <= dateTo) && !aa.IsDeleted
                    orderby aa.ProductId
                    select aa.ProductId;

        return query.ToList();
    }

    public async Task<List<Product>> GetAllProductsForBookingAsync(int groupedProductId, DateTime dateFrom, DateTime dateTo)
    {
        var result = new List<Product>();

        var store = _storeContext.GetCurrentStoreAsync();

        var product = await _productService.GetProductByIdAsync(groupedProductId);
        if (product != null)
        {
            if (product.ProductType == ProductType.GroupedProduct)
            {
                var associatedProducts = await _apolloCoreService.GetAssociatedApolloProductsAsync(product.Id, store.Id);
                foreach (var associatedProduct in associatedProducts)
                {
                    var pIds = GetAllProductsForAvailability(associatedProduct.Id, dateFrom, dateTo);
                    if (pIds.Any())
                    {
                        foreach (var pId in pIds)
                        {
                            var ap = await _productService.GetProductByIdAsync(pId);
                            if (product != null && !result.Contains(ap))
                                result.Add(ap);
                        }
                    }
                }
            }
        }

        return result.ToList();
    }

    public virtual List<int> GetAllProductsForAvailability(int productId, DateTime dateFrom, DateTime dateTo)
    {
        var query = from aa in _reservationAvailabilityRepository.Table
                    where (aa.ProductId == productId) &&
                    (aa.RelatedDate == dateFrom) &&
                    (aa.EndDate == dateTo) && !aa.IsDeleted
                    orderby aa.ProductId
                    select aa.ProductId;

        return query.ToList();
    }

    public async Task<List<ProductAvailability>> GetAllAccommodationAvailabilitiesForSelectionAsync(int groupedProductId, DateTime? dateFrom = null, DateTime? dateTo = null)
    {
        var store = _storeContext.GetCurrentStoreAsync();

        var result = new List<ProductAvailability>();

        var product = await _productService.GetProductByIdAsync(groupedProductId);
        if (product != null)
        {
            if (product.ProductType == ProductType.GroupedProduct)
            {
                var associatedProducts = await _apolloCoreService.GetAssociatedApolloProductsAsync(product.Id, store.Id);
                if (associatedProducts.Count != 0)
                {
                    foreach (var associatedProduct in associatedProducts)
                    {
                        var records = from aa in _reservationAvailabilityRepository.Table
                                    where (dateFrom == null || aa.RelatedDate >= dateFrom) &&
                                          (dateTo == null || aa.RelatedDate <= dateTo) &&
                                          aa.ProductId == associatedProduct.Id &&
                                          !aa.IsDeleted
                                    orderby aa.RelatedDate
                                    select aa;

                        foreach (var aa in records)
                        {
                            if (aa.Status == 3) // Available
                                result.Add(aa);
                            else
                                break;
                        }
                    }
                }
            }
        }

        return result.ToList();
    }

    public async Task<List<ProductAvailability>> GetAllAccommodationAvailabilitiesForCalendarAsync(int groupedProductId, int associatedProductId = 0,
        DateTime? dateFrom = null, DateTime? dateTo = null, bool available = false)
    {
        var store = _storeContext.GetCurrentStoreAsync();

        var result = new List<ProductAvailability>();

        var product = await _productService.GetProductByIdAsync(groupedProductId);
        if (product != null)
        {
            if (product.ProductType == ProductType.GroupedProduct && associatedProductId == 0)
            {
                var associatedProducts = await _apolloCoreService.GetAssociatedApolloProductsAsync(product.Id, store.Id);
                if (associatedProducts.Count != 0)
                {
                    foreach (var associatedProduct in associatedProducts)
                    {
                        var records = GetAllAccommodationAvailabilitiesForCalendarByProduct(associatedProduct.Id, dateFrom, dateTo, available);
                        if (records.Any())
                            result.AddRange(records);

                        string productLinkString = string.Format("apollocoresettings.product.link.{0}", associatedProduct.Id);
                        int productLink = _apolloCoreService.GetApolloSystemSetting<int>(productLinkString);
                        if (productLink != 0)
                        {
                            records = GetAllAccommodationAvailabilitiesForCalendarByProduct(productLink, dateFrom, dateTo, available);
                            if (records.Any())
                            {
                                foreach (var r in records)
                                {
                                    r.ProductId = associatedProduct.Id;
                                    r.ProductCost = associatedProduct.ProductCost;
                                    result.Add(r);
                                }
                            }
                        }
                    }
                }
                //else
                //{
                //    var relatedProducts = await _productService.GetRelatedProductsByProductId1Async(product.Id);
                //    foreach (var relatedProduct in relatedProducts)
                //    {
                //        var relatedAssociatedProducts = await _productService.GetAssociatedProductsAsync(relatedProduct.ProductId2, store.Id);
                //        foreach (var associatedProduct in relatedAssociatedProducts)
                //        {
                //            var records = GetAllAccommodationAvailabilitiesForCalendarByProduct(associatedProduct.Id, dateFrom, dateTo, available);
                //            if (records.Any())
                //                result.AddRange(records);
                //        }
                //    }
                //}
            }
        }

        if (associatedProductId != 0)
        {
            result = new List<ProductAvailability>();
            var records = GetAllAccommodationAvailabilitiesForCalendarByProduct(associatedProductId, dateFrom, dateTo, available);
            if (records.Any())
                result.AddRange(records);
        }

        return result.ToList();
    }

    public DateTime GetNextAccommodationAvailabilityDate(int productId)
    {
        var dateFrom = DateTime.Now;
        var record = _productAvailabilityService.GetNextProductAvailability(productId, dateFrom);
        return record != null ? record.RelatedDate : DateTime.Now;
    }

    public virtual int GetTotalNumberOfNightsAccommodation(int productId, DateTime relatedDate, int maxNights)
    {
        int numberOfNights = 0;
        var relatedDateWithMaxNights = relatedDate.Date.AddDays(maxNights);


        var accommodationAvailabilities = (from aa in _reservationAvailabilityRepository.Table
                                           where aa.ProductId == productId &&
                                                 aa.RelatedDate.Date >= relatedDate.Date && aa.EndDate.Date <= relatedDateWithMaxNights &&
                                                 (aa.Status == 3 || aa.Status == 5) && aa.Remaining > 0 // Status = Available or Low Availability
                                           orderby aa.RelatedDate
                                           select aa);


        if (accommodationAvailabilities != null)
        {
            while (true)
            {
                var selectDate = relatedDate.Date;
                foreach (var record in accommodationAvailabilities)
                {
                    int span = Convert.ToInt32((record.EndDate.Date - record.RelatedDate.Date).TotalDays);
                    var nextDate = record.EndDate;
                    if (selectDate != record.RelatedDate.Date || numberOfNights >= maxNights)
                        break;

                    numberOfNights += span;
                    selectDate = nextDate;
                }

                return numberOfNights;
            }
        }

        return numberOfNights;
    }

    public async Task<List<ReservationAvailability>> GetBookingDatesAsync(int groupedProductId, int associatedProductId = 0,
        DateTime? dateFrom = null, DateTime? dateTo = null)
    {

        var store = await _storeContext.GetCurrentStoreAsync();

        var selectedAvailabilities = new List<ProductAvailability>();

        if (associatedProductId > 0)
        {

            var accommodationAvailabilities = from aa in _reservationAvailabilityRepository.Table
                                              where aa.ProductId == associatedProductId &&
                                                  (dateFrom == null || aa.RelatedDate >= dateFrom) &&
                                                  (dateTo == null || aa.EndDate <= dateTo) && !aa.IsDeleted
                                              orderby aa.ProductId
                                              select aa;

            selectedAvailabilities.AddRange(accommodationAvailabilities);

            var bookingDates = (from sa in selectedAvailabilities
                                join om in _productOrderMappingService.GetAllProductOrderMapping() on sa.Id equals om.ProductAvailabilityId
                                join oi in _orderItemRepository.Table on om.OrderItemId equals oi.Id
                                join o in _orderRepository.Table on oi.OrderId equals o.Id
                                where om.OrderItemId != 0 &&
                                o.OrderStatusId != 40
                                select new ReservationAvailability
                                {
                                    Id = sa.Id,
                                    ProductId = sa.ProductId,
                                    Status = (o.PaymentStatusId == (int)PaymentStatus.Paid) ?
                                          (int)ProductAvailabilityStatus.Paid : (int)ProductAvailabilityStatus.NotPaid,
                                    OrderItemId = om.OrderItemId,
                                    RelatedDate = sa.RelatedDate,
                                    EndDate = sa.EndDate,
                                    ProductCost = sa.ProductCost,
                                    Description = sa.Description,
                                    Note = sa.Note,
                                    Available = sa.Available,
                                    Remaining = sa.Remaining,
                                    WaitingList = sa.WaitingList,
                                    Color = sa.Color,
                                    ProductTypeId = sa.ProductTypeId
                                }).Distinct();

            return bookingDates.ToList();

        }
        else if (groupedProductId > 0)
        {
            var product = await _productService.GetProductByIdAsync(groupedProductId);
            if (product != null)
            {
                if (product.ProductType == ProductType.GroupedProduct)
                {
                    var associatedProducts = (await _apolloCoreService.GetAssociatedApolloProductsAsync(product.Id, store.Id)).ToList();

                    if (associatedProducts.Count > 0)
                    {
                        foreach (var associatedProduct in associatedProducts)
                        {
                            var query = from aa in _reservationAvailabilityRepository.Table
                                        where aa.ProductId == associatedProduct.Id &&
                                            (dateFrom == null || aa.RelatedDate >= dateFrom) &&
                                            (dateTo == null || aa.EndDate <= dateTo) && !aa.IsDeleted
                                        orderby aa.ProductId
                                        select aa;

                            selectedAvailabilities.AddRange(query);

                            var relatedProduct = (await _productService.GetRelatedProductsByProductId1Async(associatedProduct.Id)).FirstOrDefault();
                            if (relatedProduct != null)
                            {
                                product = await _productService.GetProductByIdAsync(relatedProduct.ProductId2);
                                if (product != null)
                                {
                                    query = from aa in _reservationAvailabilityRepository.Table
                                            where aa.ProductId == product.Id &&
                                                (dateFrom == null || aa.RelatedDate >= dateFrom) &&
                                                (dateTo == null || aa.EndDate <= dateTo) && !aa.IsDeleted
                                            orderby aa.ProductId
                                            select aa;

                                    selectedAvailabilities.AddRange(query);
                                }
                            }

                        }

                        var bookingDates = (from sa in selectedAvailabilities
                                            join om in _productOrderMappingService.GetAllProductOrderMapping() on sa.Id equals om.ProductAvailabilityId
                                            join oi in _orderItemRepository.Table on om.OrderItemId equals oi.Id
                                            join o in _orderRepository.Table on oi.OrderId equals o.Id
                                            where om.OrderItemId != 0 &&
                                            o.OrderStatusId != 40
                                            select new ReservationAvailability
                                            {
                                                Id = sa.Id,
                                                ProductId = sa.ProductId,
                                                Status = o.PaymentStatusId == ((int)PaymentStatus.Paid) ?
                                                      (int)ProductAvailabilityStatus.Paid : (int)ProductAvailabilityStatus.NotPaid,
                                                OrderItemId = om.OrderItemId,
                                                RelatedDate = sa.RelatedDate,
                                                EndDate = sa.EndDate,
                                                ProductCost = sa.ProductCost,
                                                Description = sa.Description,
                                                Note = sa.Note,
                                                Available = sa.Available,
                                                Remaining = sa.Remaining,
                                                WaitingList = sa.WaitingList,
                                                Color = sa.Color,
                                                ProductTypeId = sa.ProductTypeId
                                            }).Distinct();

                        return bookingDates.ToList();
                    }
                }
            }
        }

        return new List<ReservationAvailability>();
    }

    public async Task<List<ReservationAvailability>> GetBookingDatesForCustomerAsync(int customerId = 0,
        DateTime? dateFrom = null, DateTime? dateTo = null)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var selectedAvailabilities = new List<ProductAvailability>();

        var accommodationAvailability = from aa in _reservationAvailabilityRepository.Table
                                        where (dateFrom == null || aa.RelatedDate >= dateFrom) &&
                                              (dateTo == null || aa.EndDate <= dateTo) &&
                                              !aa.IsDeleted
                                        orderby aa.ProductId
                                        select aa;

        selectedAvailabilities.AddRange(accommodationAvailability);

        var bookingDates = (from sa in selectedAvailabilities
                            join om in _productOrderMappingService.GetAllProductOrderMapping() on sa.Id equals om.ProductAvailabilityId
                            join oi in _orderItemRepository.Table on om.OrderItemId equals oi.Id
                            join o in _orderRepository.Table on oi.OrderId equals o.Id
                            where om.OrderItemId != 0 &&
                                  (customerId == 0 || o.CustomerId == customerId) &&
                                  o.OrderStatusId != 40
                            select new ReservationAvailability
                            {
                                Id = sa.Id,
                                ProductId = sa.ProductId,
                                Status = (o.PaymentStatusId == ((int)PaymentStatus.Paid)) ?
                                      ((int)ProductAvailabilityStatus.Paid) : ((int)ProductAvailabilityStatus.NotPaid),
                                OrderItemId = om.OrderItemId,
                                RelatedDate = sa.RelatedDate,
                                EndDate = sa.EndDate,
                                ProductCost = sa.ProductCost,
                                Description = sa.Description,
                                Note = sa.Note,
                                Available = sa.Available,
                                Remaining = sa.Remaining,
                                WaitingList = sa.WaitingList,
                                Color = sa.Color,
                                ProductTypeId = sa.ProductTypeId
                            }).ToList().Distinct();

        return bookingDates.ToList();
    }

    public async Task<List<ReservationAvailability>> GetAllGeneralEventsAsync(DateTime? dateFrom = null, DateTime? dateTo = null)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var selectedAvailabilities = new List<ProductAvailability>();

        var accommodationAvailability = from aa in _reservationAvailabilityRepository.Table
                                        join pte in _productTypeExtensionRepository.Table on aa.ProductId equals pte.ProductId
                                        where (dateFrom == null || aa.RelatedDate >= dateFrom) &&
                                              (dateTo == null || aa.EndDate <= dateTo) &&
                                              pte.ProductTypeId == CoreSystemHelper.SystemMode.GeneralEvent &&
                                              !aa.IsDeleted
                                        orderby aa.ProductId
                                        select aa;

        selectedAvailabilities.AddRange(accommodationAvailability);

        var bookingDates = (from sa in selectedAvailabilities
                            join om in _productOrderMappingService.GetAllProductOrderMapping() on sa.Id equals om.ProductAvailabilityId
                            join oi in _orderItemRepository.Table on om.OrderItemId equals oi.Id
                            join o in _orderRepository.Table on oi.OrderId equals o.Id
                            where om.OrderItemId != 0 &&
                                  o.OrderStatusId != 40
                            select new ReservationAvailability
                            {
                                Id = sa.Id,
                                ProductId = sa.ProductId,
                                Status = (o.PaymentStatusId == ((int)PaymentStatus.Paid)) ?
                                      ((int)ProductAvailabilityStatus.Paid) : ((int)ProductAvailabilityStatus.NotPaid),
                                OrderItemId = om.OrderItemId,
                                RelatedDate = sa.RelatedDate,
                                EndDate = sa.EndDate,
                                ProductCost = sa.ProductCost,
                                Description = oi.AttributeDescription,
                                Note = sa.Note,
                                Available = sa.Available,
                                Remaining = sa.Remaining,
                                WaitingList = sa.WaitingList,
                                Color = sa.Color,
                                ProductTypeId = sa.ProductTypeId
                            }).ToList().Distinct();

        return bookingDates.ToList();
    }

    public async Task<List<ExportAccommodationModel>> GetAccommodationsForExportAsync(int groupProductId, int associatedProductId)
    {
        var accommodations = new List<ProductAvailability>();

        var store = await _storeContext.GetCurrentStoreAsync();

        if (associatedProductId != 0)
            accommodations = GetAllAccommodationAvailabilitiesForCalendarByProduct(associatedProductId, null, null);
        else
        {
            var associatedProducts = await _productService.GetAssociatedProductsAsync(groupProductId, store.Id);
            foreach (var associatedProduct in associatedProducts)
            {
                var associatedAccommodations = GetAllAccommodationAvailabilitiesForCalendarByProduct(associatedProduct.Id, null, null);
                accommodations.AddRange(associatedAccommodations);
            }
        }

        var productIds = accommodations.Select(x => x.ProductId).Distinct().ToArray<int>();

        var accommodationProductList = (await _productService.GetProductsByIdsAsync(productIds)).ToList();

        var accommodationsExport = await accommodations.SelectAwait(async x =>
        {
            string sku = string.Empty;
            var groupProduct = await _productService.GetProductByIdAsync(groupProductId);
            string productName = "";
            if (groupProduct != null)
            {
                productName = groupProduct.Name;
            }

            var currentProduct = await _productService.GetProductByIdAsync(x.ProductId);
            if (currentProduct != null)
            {
                productName += " (" + currentProduct.Name + ")";
                sku = currentProduct.Sku;
            }

            return new ExportAccommodationModel
            {
                RelatedDate = x.RelatedDate.ToString("dd/MM/yyyy hh:mm tt"),
                EndDate = x.EndDate.ToString("dd/MM/yyyy hh:mm tt"),
                Status = Enum.GetName(typeof(ProductAvailabilityStatus), x.Status) ?? string.Empty,
                ProductName = productName,
                ProductCost = x.ProductCost.ToString(),
                PurchaseNote = x.Note,
                OrderDescription = x.Description,
                Available = x.Available.ToString(),
                Remaining = x.Remaining.ToString(),
                WaitingList = x.WaitingList,
                Color = Enum.GetName(typeof(ProductAvailabilityColor), x.Color) ?? string.Empty,
                SKU = sku,
                BookingType = await _apolloCoreService.GetProductBookingTypeAsync(x.ProductTypeId)
            };

        }).ToListAsync();

        return accommodationsExport;
    }

    public async Task<(List<Product> options, int availableNights, List<int> roomTypes)> GetAllAccommodationAvailabilitiesForSearchAsync(int requestedNights, DateTime? dateFrom, DateTime? dateTo, int roomTypeId = 0, int productId = 0)
    {
        int numberOfNights = 0;
        int availableNights = 0;

        if (dateFrom != null)
            dateFrom = dateFrom.Value.Date;

        var store = await _storeContext.GetCurrentStoreAsync();

        int vendorId = 0;

        var productsList = await SearchApolloProductsAsync(recordTypeId: CoreSystemHelper.RecordType.Configuration,
            productTypeId: CoreSystemHelper.SystemMode.AccommodationOption,
            store.Id, vendorId, ProductType.SimpleProduct, 0);

        var options = new List<Product>();

        var roomTypes = new List<int>();

        if (productsList != null)
        {
            foreach (var product in productsList)
            {

                var query = from aa in _reservationAvailabilityRepository.Table
                            where aa.ProductId == product.Id &&
                                  aa.RelatedDate >= dateFrom &&
                                  (roomTypeId == 0 || aa.ProductTypeId == roomTypeId) &&
                                  !aa.IsDeleted
                            orderby aa.RelatedDate ascending
                            select aa;

                var selectDate = dateFrom;

                int maxNights = _apolloReservationSettings.MaximumNumberOfNights;
                int attributePricingDays = await _apolloCoreService.GetProductNumberOfDaysCountAsync(product.Id);
                if (attributePricingDays != 0 && attributePricingDays < maxNights)
                    maxNights = attributePricingDays;

                numberOfNights = 0;

                foreach (var record in query)
                {
                    int span = Convert.ToInt32((record.EndDate.Date - record.RelatedDate.Date).TotalDays);

                    var nextDate = record.EndDate;

                    if ((record.Status != 3 && record.Status != 5) || record.Remaining == 0) // Status = Available or Low Availability
                        break;

                    if (selectDate != record.RelatedDate.Date || numberOfNights >= maxNights || numberOfNights >= requestedNights)
                        break;

                    selectDate = nextDate;
                    numberOfNights += span;
                }

                if (numberOfNights >= requestedNights)
                {
                    options.Add(product);
                    if (numberOfNights > availableNights)
                        availableNights = numberOfNights;

                    if (query.Count() > 0)
                    {
                        int bookingType = query.First().ProductTypeId;
                        if (bookingType != 0 && !roomTypes.Contains(bookingType))
                            roomTypes.Add(bookingType);
                    }
                }


            }

        }

        return (options, availableNights, roomTypes);
    }

    public async Task<ProductAvailability?> FindAppointmentAvailabilityOptionForProductAsync(int productId, DateTime? startDate, DateTime? endDate)
    {

        if (productId != 0 && startDate.HasValue && endDate.HasValue)
        {
            var product = await _productService.GetProductByIdAsync(productId);
            if (product != null)
            {
                //appointment attributes
                DateTime? appointmentStartDate = null;
                DateTime? appointmentEndDate = null;
                int step;
                string color;
                var availabilities = new List<ProductAvailability>();

                (availabilities, appointmentStartDate, appointmentEndDate, step, color) = await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, startDate.Value.Date);
                if (availabilities != null && availabilities.Count != 0)
                {
                    foreach (var aac in availabilities)
                    {
                        if (aac.RelatedDate == startDate.Value && aac.EndDate == endDate.Value)
                            return aac;
                    }
                }
            }
        }

        return null;
    }

    public async Task<ProductAvailability> AddAppointmentAvailabilityForProductAsync(int productId = 0, DateTime? dateFrom = null, DateTime? dateEnd = null)
    {
        var aa = new ProductAvailability();
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            if (dateFrom.HasValue && dateEnd.HasValue)
            {
                var found = await FindAppointmentAvailabilityOptionForProductAsync(productId, dateFrom, dateEnd);
                if (found != null)
                {
                    aa = await _productAvailabilityService.InsertProductAvailabilityAsync(productId, dateFrom.Value, dateEnd.Value,
                            ProductAvailabilityStatus.Available, found.ProductCost, "", found.Available, found.Remaining,
                            (ProductAvailabilityColor)found.Color, found.Description, found.WaitingList);
                    return aa;
                }
            }
        }

        return aa;
    }

    /// <summary>
    /// Gets all accommodation availabilities for product
    /// </summary>
    /// <param name="productId">The product identifier; pass 0 to load all records</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <returns>Page list of accommodation availabilities </returns>
    public IPagedList<ProductAvailability> GetAllAccommodationAvailabilitiesForSettings(int productId = 0, int pageIndex = 0, int pageSize = int.MaxValue)
    {

        var configurations = new List<ProductAvailability>();

        for (var count = 0; count < 7; count++)
        {
            DateTime searchTime = _apolloCoreService.GetAppointmentSettingDate(count);
            configurations.AddRange(_productAvailabilityService.GetAllAccommodationAvailabilitiesForConfigurationByProduct(productId, searchTime));
            searchTime = searchTime.AddDays(1);
        }

        var query = (from item in configurations
                     select item).ToList();

        return new PagedList<ProductAvailability>(query, pageIndex, pageSize);
    }

    public virtual async Task<int> TotalShoppingCartItemQuantity(int shoppingCartItemId)
    {
        int count = 0;
        var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
        var firstOrderMapping = accommodationOrderMappings?.FirstOrDefault();
        if (firstOrderMapping != null)
        {
            var aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(firstOrderMapping.ProductAvailabilityId);
            if (aa != null)
            {
                var aoms = _productOrderMappingService.GetProductOrderMappingsByProductAvailabilityId(aa.Id);
                foreach (var aomItem in aoms)
                {
                    var shoppingCartItem = await _sciRepository.GetByIdAsync(aomItem.ShoppingCartItemId, cache => default);
                    if (shoppingCartItem != null)
                        count += shoppingCartItem.Quantity;
                    else
                    {
                        shoppingCartItem = await _sciRepository.GetByIdAsync(aomItem.ShoppingCartItemId);
                        if (shoppingCartItem != null)
                            count += shoppingCartItem.Quantity;
                        else
                            ArgumentNullException.ThrowIfNull(shoppingCartItem);
                    }
                }
            }
        }

        return count;
    }

    #endregion

    #region Settings

    public IList<string> GetAllAppointmentColors()
    {
        IList<string> colors = new List<string>();

        colors.Add("Green");        // 0           
        colors.Add("Brown");        // 1,
        colors.Add("Gray");         // 2,
        colors.Add("Black");        // 3,
        colors.Add("Coral");        // 4,
        colors.Add("Maroon");       // 5,
        colors.Add("IndianRed");    // 6,
        colors.Add("Olive");        // 7,
        colors.Add("Lime");         // 8,
        colors.Add("AquaMarine");   // 9,
        colors.Add("Aqua");         // 10,
        colors.Add("DarkSeaGreen"); // 11,
        colors.Add("LightGreen");   // 12,
        colors.Add("Navy");         // 13,
        colors.Add("SteelBlue");    // 14,
        colors.Add("Pink");         // 15,
        colors.Add("Purple");       // 16
        colors.Add("OrangeRed");    // 17

        return (colors);

    }

    #endregion

    #region Accommodation Search

    public virtual int GetTotalNumberOfNightsAccommodationForType(DateTime relatedDate, int maxNights, int roomType)
    {
        int numberOfNights = 0;
        var relatedDateWithMaxNights = relatedDate.Date.AddDays(maxNights);

        var accommodationAvailabilities = (from aa in _reservationAvailabilityRepository.Table
                                           join pte in _productTypeExtensionRepository.Table on aa.ProductId equals pte.ProductId
                                           where aa.RelatedDate.Date >= relatedDate.Date && aa.EndDate.Date <= relatedDateWithMaxNights &&
                                                 pte.RecordTypeId == CoreSystemHelper.RecordType.Configuration &&
                                                 pte.ProductTypeId == CoreSystemHelper.SystemMode.AccommodationOption &&
                                                 (aa.Status == 3 || aa.Status == 5) && aa.Remaining > 0 // Status = Available or Low Availability
                                           orderby aa.RelatedDate
                                           select aa);


        if (accommodationAvailabilities != null)
        {
            while (true)
            {
                var selectDate = relatedDate.Date;
                foreach (var record in accommodationAvailabilities)
                {
                    int span = Convert.ToInt32((record.EndDate.Date - record.RelatedDate.Date).TotalDays);
                    var nextDate = record.EndDate;
                    if (selectDate != record.RelatedDate.Date || numberOfNights >= maxNights)
                        break;

                    numberOfNights += span;
                    selectDate = nextDate;
                }

                return numberOfNights;
            }
        }

        return numberOfNights;
    }

    public virtual ProductAvailability? GetNextAccommodationSearchAvailability(DateTime dateFrom)
    {
        dateFrom = dateFrom.Date;
        var accommodationAvailabilities = from aa in _reservationAvailabilityRepository.Table
                                          join pte in _productTypeExtensionRepository.Table on aa.ProductId equals pte.ProductId
                                          where aa.RelatedDate >= dateFrom &&
                                                aa.Status == 3 && // Available      
                                                pte.RecordTypeId == CoreSystemHelper.RecordType.Configuration &&
                                                pte.ProductTypeId == CoreSystemHelper.SystemMode.AccommodationOption &&
                                                !aa.IsDeleted
                                          orderby aa.RelatedDate
                                          select aa;

        if (accommodationAvailabilities != null && accommodationAvailabilities.Count() > 0)
            return accommodationAvailabilities.First();
        else
            return null;
    }

    public virtual List<ProductAvailability>? GetNextAccommodationSearchAvailabilityList(DateTime dateFrom, int roomTypeId = 0)
    {
        dateFrom = dateFrom.Date;
        var accommodationAvailabilities = from aa in _reservationAvailabilityRepository.Table
                                          join pte in _productTypeExtensionRepository.Table on aa.ProductId equals pte.ProductId
                                          where aa.RelatedDate >= dateFrom &&
                                                aa.Status == 3 && // Available
                                                (roomTypeId == 0 || aa.ProductTypeId == roomTypeId) &&
                                                 pte.RecordTypeId == CoreSystemHelper.RecordType.Configuration &&
                                                 pte.ProductTypeId == CoreSystemHelper.SystemMode.AccommodationOption &&
                                                 !aa.IsDeleted
                                          orderby aa.RelatedDate
                                          select aa;

        if (accommodationAvailabilities != null && accommodationAvailabilities.Count() > 0)
            return accommodationAvailabilities.ToList();
        else
            return null;
    }

    public virtual async Task PrepareAccommodationRoomTypes(IList<SelectListItem> items, int selectedValue = 0)
    {
        if (!string.IsNullOrEmpty(_apolloReservationSettings.RoomTypeIds))
        {
            var roomTypeIds = _apolloReservationSettings.RoomTypeIds.Split(',').Select(int.Parse).ToList();
            if (roomTypeIds != null && roomTypeIds.Count() > 0)
            {
                foreach (var roomType in roomTypeIds)
                {
                    var pa = await _productAttributeService.GetProductAttributeByIdAsync(roomType);
                    if (pa != null)
                        items.Add(new SelectListItem { Value = pa.Id.ToString(), Text = pa.Name, Selected = pa.Id == selectedValue });
                }
            }
        }
    }

    #endregion

    #endregion

}