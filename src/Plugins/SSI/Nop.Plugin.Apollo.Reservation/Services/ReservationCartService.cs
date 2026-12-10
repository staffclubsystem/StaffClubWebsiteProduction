using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Http;

using Nop.Core;
using Nop.Core.Events;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Shipping.Date;
using Nop.Services.Stores;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.Reservation.Domain;
using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Services;

/// <summary>
/// Shopping cart service
/// </summary>
public partial class ReservationCartService : IReservationCartService
{

    #region Fields

    protected readonly CatalogSettings _catalogSettings;
    protected readonly IAclService _aclService;
    protected readonly IActionContextAccessor _actionContextAccessor;
    protected readonly ICurrencyService _currencyService;
    protected readonly ICustomerService _customerService;
    protected readonly IDateRangeService _dateRangeService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IEventPublisher _eventPublisher;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly ILocalizationService _localizationService;
    protected readonly IPermissionService _permissionService;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly IProductAttributeParser _productAttributeParser;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IProductService _productService;
    protected readonly IRepository<ShoppingCartItem> _sciRepository;
    protected readonly IShippingService _shippingService;
    protected readonly IStoreContext _storeContext;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IUrlHelperFactory _urlHelperFactory;
    protected readonly IUrlRecordService _urlRecordService;
    protected readonly IWorkContext _workContext;
    protected readonly OrderSettings _orderSettings;
    protected readonly ShoppingCartSettings _shoppingCartSettings;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IReservationAvailabilityService _reservationAvailabilityService;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly ApolloReservationSettings _apolloReservationSettings;

    #endregion

    #region Ctor

    public ReservationCartService(CatalogSettings catalogSettings,
        IAclService aclService,
        IActionContextAccessor actionContextAccessor,
        ICurrencyService currencyService,
        ICustomerService customerService,
        IDateRangeService dateRangeService,
        IDateTimeHelper dateTimeHelper,
        IEventPublisher eventPublisher,
        IGenericAttributeService genericAttributeService,
        IHttpContextAccessor httpContextAccessor,
        ILocalizationService localizationService,
        IPermissionService permissionService,
        IPriceFormatter priceFormatter,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IProductService productService,
        IRepository<ShoppingCartItem> sciRepository,
        IShippingService shippingService,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        IUrlHelperFactory urlHelperFactory,
        IUrlRecordService urlRecordService,
        IWorkContext workContext,
        OrderSettings orderSettings,
        ShoppingCartSettings shoppingCartSettings,
        IShoppingCartService shoppingCartService,
        IApolloCoreService apolloCoreService,
        IProductAvailabilityService productAvailabilityService,
        IReservationAvailabilityService reservationAvailabilityService,
        IProductOrderMappingService productOrderMappingService,
        ApolloReservationSettings apolloReservationSettings)
    {
        _catalogSettings = catalogSettings;
        _aclService = aclService;
        _actionContextAccessor = actionContextAccessor;
        _currencyService = currencyService;
        _customerService = customerService;
        _dateRangeService = dateRangeService;
        _dateTimeHelper = dateTimeHelper;
        _eventPublisher = eventPublisher;
        _genericAttributeService = genericAttributeService;
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _permissionService = permissionService;
        _priceFormatter = priceFormatter;
        _productAttributeParser = productAttributeParser;
        _productAttributeService = productAttributeService;
        _productService = productService;
        _sciRepository = sciRepository;
        _shippingService = shippingService;
        _storeContext = storeContext;
        _storeMappingService = storeMappingService;
        _urlHelperFactory = urlHelperFactory;
        _urlRecordService = urlRecordService;
        _workContext = workContext;
        _orderSettings = orderSettings;
        _shoppingCartSettings = shoppingCartSettings;
        _shoppingCartService = shoppingCartService;
        _apolloCoreService = apolloCoreService;
        _reservationAvailabilityService = reservationAvailabilityService;
        _productOrderMappingService = productOrderMappingService;
        _productAvailabilityService = productAvailabilityService;
        _apolloReservationSettings = apolloReservationSettings;
    }

    #endregion

    #region Add Product Methods

    protected async Task AddAccommodationShoppingCartItem(int shoppingCartItemId, int eventId, int numberOfNightsSpan)
    {
        string message = "Add Booking Shopping Cart Item - Shopping Cart Item Id: " + shoppingCartItemId.ToString() +
                         " Availability Id: " + eventId.ToString() +
                         " Number Span: " + numberOfNightsSpan.ToString();
        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

        if (eventId != 0)
        {
            // Delete all existing 
            await _productOrderMappingService.DeleteProductOrderMappingsAsync(shoppingCartItemId);

            var accommodationAvailability = await _productAvailabilityService.GetProductAvailabilityByIdAsync(eventId);
            if (accommodationAvailability != null)
            {
                var accspan = (accommodationAvailability.EndDate - accommodationAvailability.RelatedDate).TotalDays;
                if (numberOfNightsSpan == accspan)
                {
                    var accommodationOrderMapping = new ReservationOrderMapping
                    {
                        ShoppingCartItemId = shoppingCartItemId,
                        OrderItemId = 0,
                        ProductAvailabilityId = eventId,
                        Status = (int)ProductAvailabilityStatus.Processing
                    };
                    var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
                    if (accommodationOrderMappings != null && accommodationOrderMappings.Count() != 0)
                    {
                        accommodationOrderMappings = accommodationOrderMappings.Where(a => a.ProductAvailabilityId == accommodationAvailability.Id).ToList();
                    }
                    if (accommodationOrderMappings == null || accommodationOrderMappings.Count() == 0)
                    {
                        await _productOrderMappingService.InsertProductOrderMappingAsync(accommodationOrderMapping);
                    }
                }
                else
                {
                    var count = numberOfNightsSpan / accspan;
                    var startDate = accommodationAvailability.RelatedDate;
                    var endDate = accommodationAvailability.EndDate;
                    for (int i = 0; i < count; i++)
                    {
                        var newacc = _reservationAvailabilityService.GetAccommodationAvailabilitiesForProduct(accommodationAvailability.ProductId, startDate, endDate).FirstOrDefault();
                        if (newacc != null)
                        {
                            var accommodationOrderMapping = new ReservationOrderMapping
                            {
                                ShoppingCartItemId = shoppingCartItemId,
                                OrderItemId = 0,
                                ProductAvailabilityId = newacc.Id,
                                Status = (int)ProductAvailabilityStatus.Processing
                            };
                            var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
                            if (accommodationOrderMappings != null && accommodationOrderMappings.Count() != 0)
                            {
                                accommodationOrderMappings = accommodationOrderMappings.Where(a => a.ProductAvailabilityId == newacc.Id).ToList();
                            }
                            if (accommodationOrderMappings == null || accommodationOrderMappings.Count() == 0)
                            {
                                await _productOrderMappingService.InsertProductOrderMappingAsync(accommodationOrderMapping);
                            }
                            startDate = accommodationAvailability.RelatedDate.AddDays((i + 1) * accspan);
                            endDate = accommodationAvailability.EndDate.AddDays((i + 1) * accspan);
                        }
                    }
                }
            }

        }
    }

    protected async Task AddAccommodationOptionShoppingCartItem(int shoppingCartItemId, int numberOfNightsSpan, int productId, DateTime rentalStartDate, DateTime rentalEndDate)
    {
        string message = "Add Accommodation Option Shopping Cart Item - Shopping Cart Item Id: " + shoppingCartItemId.ToString() +
                         " Product Id: " + productId.ToString() +
                         " Start Date: " + rentalStartDate.ToString() +
                         " End Date: " + rentalEndDate.ToString();
        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

        var accommodationAvailability = _productAvailabilityService.GetAllAccommodationAvailabilitiesForProduct(productId, rentalStartDate, rentalEndDate).First();
        if (accommodationAvailability != null)
        {
            var accspan = (accommodationAvailability.EndDate - accommodationAvailability.RelatedDate).TotalDays;
            if (numberOfNightsSpan == accspan)
            {
                var accommodationOrderMapping = new ReservationOrderMapping
                {
                    ShoppingCartItemId = shoppingCartItemId,
                    OrderItemId = 0,
                    ProductAvailabilityId = accommodationAvailability.Id,
                    Status = (int)ProductAvailabilityStatus.Processing
                };
                var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
                if (accommodationOrderMappings != null && accommodationOrderMappings.Count() != 0)
                {
                    accommodationOrderMappings = accommodationOrderMappings.Where(a => a.ProductAvailabilityId == accommodationAvailability.Id).ToList();
                }
                if (accommodationOrderMappings == null || accommodationOrderMappings.Count() == 0)
                {
                    await _productOrderMappingService.InsertProductOrderMappingAsync(accommodationOrderMapping);
                }
            }
            else
            {
                var count = numberOfNightsSpan / accspan;
                var startDate = accommodationAvailability.RelatedDate;
                var endDate = accommodationAvailability.EndDate;
                for (int i = 0; i < count; i++)
                {
                    var newacc = _reservationAvailabilityService.GetAccommodationAvailabilitiesForProduct(accommodationAvailability.ProductId, startDate, endDate).FirstOrDefault();
                    if (newacc != null)
                    {
                        var accommodationOrderMapping = new ReservationOrderMapping
                        {
                            ShoppingCartItemId = shoppingCartItemId,
                            OrderItemId = 0,
                            ProductAvailabilityId = newacc.Id,
                            Status = (int)ProductAvailabilityStatus.Processing
                        };
                        var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
                        if (accommodationOrderMappings != null && accommodationOrderMappings.Count() != 0)
                        {
                            accommodationOrderMappings = accommodationOrderMappings.Where(a => a.ProductAvailabilityId == newacc.Id).ToList();
                        }
                        if (accommodationOrderMappings == null || accommodationOrderMappings.Count() == 0)
                        {
                            await _productOrderMappingService.InsertProductOrderMappingAsync(accommodationOrderMapping);
                        }
                        startDate = accommodationAvailability.RelatedDate.AddDays((i + 1) * accspan);
                        endDate = accommodationAvailability.EndDate.AddDays((i + 1) * accspan);
                    }
                }
            }
        }
    }

    protected async Task AddBookingShoppingCartItem(int shoppingCartItemId, int eventId, int numberOfNightsSpan)
    {
        string message = "Add Booking Shopping Cart Item - Shopping Cart Item Id: " + shoppingCartItemId.ToString() +
             " Availability Id: " + eventId.ToString() +
             " Number Span: " + numberOfNightsSpan.ToString();
        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

        if (eventId != 0)
        {
            var accommodationAvailability = await _productAvailabilityService.GetProductAvailabilityByIdAsync(eventId);
            if (accommodationAvailability != null)
            {
                var accommodationOrderMapping = new ReservationOrderMapping
                {
                    ShoppingCartItemId = shoppingCartItemId,
                    OrderItemId = 0,
                    ProductAvailabilityId = eventId,
                    Status = (int)ProductAvailabilityStatus.Processing
                };

                var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
                if (accommodationOrderMappings != null && accommodationOrderMappings.Count() != 0)
                {
                    accommodationOrderMappings = accommodationOrderMappings.Where(a => a.ProductAvailabilityId == accommodationAvailability.Id).ToList();

                    message = "Add Booking Shopping Cart Item - Update Order Mapping Id: " + accommodationAvailability.Id.ToString();
                    await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
                }
                if (accommodationOrderMappings == null || accommodationOrderMappings.Count() == 0)
                {
                    await _productOrderMappingService.InsertProductOrderMappingAsync(accommodationOrderMapping);

                    message = "Add Booking Shopping Cart Item - Insert Order Mapping Id: " + accommodationOrderMapping.Id.ToString() +
                              " Availability Id: " + accommodationOrderMapping.ProductAvailabilityId.ToString() +
                              " Shopping Cart Id: " + accommodationOrderMapping.ShoppingCartItemId.ToString();
                    await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
                }
            }
        }
    }

    protected async Task AddAppointmentShoppingCartItem(int shoppingCartItemId, int productId,
        DateTime appointmentStartDate, DateTime appointmentEndDate)
    {
        string message = "Add Appointment Shopping Cart Item - Shopping Cart Item Id: " + shoppingCartItemId.ToString() +
             " Product Id: " + productId.ToString() +
             " Start Date: " + appointmentStartDate.ToString() +
             " End Date: " + appointmentEndDate.ToString();
        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

        await _productOrderMappingService.DeleteProductOrderMappingsAsync(shoppingCartItemId);

        var paa = _productAvailabilityService.GetAllAppointmentAvailabilitiesForProduct(productId, appointmentStartDate, appointmentEndDate);
        if (paa == null || paa.Count() == 0)
            await _reservationAvailabilityService.AddAppointmentAvailabilityForProductAsync(productId, appointmentStartDate, appointmentEndDate);

        paa = _productAvailabilityService.GetAllAppointmentAvailabilitiesForProduct(productId, appointmentStartDate, appointmentEndDate);
        if (paa != null && paa.Count() != 0)
        {
            foreach (var aa in paa)
            {
                var accommodationOrderMapping = new ReservationOrderMapping
                {
                    ShoppingCartItemId = shoppingCartItemId,
                    OrderItemId = 0,
                    ProductAvailabilityId = aa.Id,
                    Status = (int)ProductAvailabilityStatus.Processing
                };
                var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
                if (accommodationOrderMappings != null && accommodationOrderMappings.Count() != 0)
                {
                    accommodationOrderMappings = accommodationOrderMappings.Where(a => a.ProductAvailabilityId == aa.Id).ToList();
                }
                if (accommodationOrderMappings == null || accommodationOrderMappings.Count() == 0)
                {
                    await _productOrderMappingService.InsertProductOrderMappingAsync(accommodationOrderMapping);
                }
            }

        }
    }

    protected async Task AddGeneralEventShoppingCartItem(int shoppingCartItemId, int productId,
        DateTime eventStartDate, DateTime eventEndDate)
    {
        string message = "Add Appointment Shopping Cart Item - Shopping Cart Item Id: " + shoppingCartItemId.ToString() +
             " Product Id: " + productId.ToString() +
             " Start Date: " + eventStartDate.ToString() +
             " End Date: " + eventEndDate.ToString();
        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

        await _productOrderMappingService.DeleteProductOrderMappingsAsync(shoppingCartItemId);

        var paa = _productAvailabilityService.GetAllAppointmentAvailabilitiesForProduct(productId, eventStartDate, eventEndDate);
        if (paa == null || paa.Count() == 0)
            await _reservationAvailabilityService.AddAppointmentAvailabilityForProductAsync(productId, eventStartDate, eventEndDate);

        paa = _productAvailabilityService.GetAllAppointmentAvailabilitiesForProduct(productId, eventStartDate, eventEndDate);
        if (paa != null && paa.Count() != 0)
        {
            foreach (var aa in paa)
            {
                var accommodationOrderMapping = new ReservationOrderMapping
                {
                    ShoppingCartItemId = shoppingCartItemId,
                    OrderItemId = 0,
                    ProductAvailabilityId = aa.Id,
                    Status = (int)ProductAvailabilityStatus.Processing
                };
                var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
                if (accommodationOrderMappings != null && accommodationOrderMappings.Count() != 0)
                {
                    accommodationOrderMappings = accommodationOrderMappings.Where(a => a.ProductAvailabilityId == aa.Id).ToList();
                }
                if (accommodationOrderMappings == null || accommodationOrderMappings.Count() == 0)
                {
                    await _productOrderMappingService.InsertProductOrderMappingAsync(accommodationOrderMapping);
                }
            }

        }
    }

    protected async Task AddRentalShoppingCartItem(int shoppingCartItemId, int productId, 
        DateTime rentalStartDate, DateTime rentalEndDate)
    {
        string message = "Add Rental Shopping Cart Item - Shopping Cart Item Id: " + shoppingCartItemId.ToString() +
             " Product Id: " + productId.ToString() +
             " Start Date: " + rentalStartDate.ToString() +
             " End Date: " + rentalEndDate.ToString();
        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

        var productacc = _reservationAvailabilityService.GetAllRentalAvailabilitiesForProduct(productId, rentalStartDate, rentalEndDate);
        if (productacc != null && productacc.Count() != 0)
        {
            foreach (var pa in productacc)
            {
                var accommodationOrderMapping = new ReservationOrderMapping
                {
                    ShoppingCartItemId = shoppingCartItemId,
                    OrderItemId = 0,
                    ProductAvailabilityId = pa.Id,
                    Status = (int)ProductAvailabilityStatus.Processing
                };
                var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
                if (accommodationOrderMappings != null && accommodationOrderMappings.Count() != 0)
                {
                    accommodationOrderMappings = accommodationOrderMappings.Where(a => a.ProductAvailabilityId == pa.Id).ToList();
                }
                if (accommodationOrderMappings == null || accommodationOrderMappings.Count() == 0)
                {
                    await _productOrderMappingService.InsertProductOrderMappingAsync(accommodationOrderMapping);
                }
            }
        }
    }

    #endregion

    #region Add and Update Cart

    /// <summary>
    /// Add a product to shopping cart
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="product">Product</param>
    /// <param name="shoppingCartType">Shopping cart type</param>
    /// <param name="storeId">Store identifier</param>
    /// <param name="attributesXml">Attributes in XML format</param>
    /// <param name="customerEnteredPrice">The price enter by a customer</param>
    /// <param name="rentalStartDate">Rental start date</param>
    /// <param name="rentalEndDate">Rental end date</param>
    /// <param name="quantity">Quantity</param>
    /// <param name="addRequiredProducts">Whether to add required products</param>
    /// <returns>Warnings</returns>
    public async Task<IList<string>> CustomAddItemToCart(int eventId, int numberOfNightsSpan, Customer customer, Product product,
        ShoppingCartType shoppingCartType, int storeId, string? attributesXml = null,
        decimal customerEnteredPrice = decimal.Zero,
        DateTime? rentalStartDate = null, DateTime? rentalEndDate = null,
        int quantity = 1, bool addRequiredProducts = true)
    {
        ArgumentNullException.ThrowIfNull(customer);

        ArgumentNullException.ThrowIfNull(product);

        string message = "Add Custom Add To Cart Shopping Cart Item - Customer Id: " + customer.Id.ToString() +
                         " Availability Id: " + eventId.ToString() +
                         " Number Span: " + numberOfNightsSpan.ToString() +
                         " Product Id: " + product.Id.ToString() +
                         " Start Date: " + rentalStartDate.ToString() +
                         " End Date: " + rentalEndDate.ToString() +
                         " Quantity: " + quantity.ToString();
        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

        var store = await _storeContext.GetCurrentStoreAsync();

        var warnings = new List<string>();
        if (shoppingCartType == ShoppingCartType.ShoppingCart && !await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.ENABLE_SHOPPING_CART, customer))
        {
            warnings.Add("Shopping cart is disabled");
            return warnings;
        }

        if (shoppingCartType == ShoppingCartType.Wishlist && !await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.ENABLE_WISHLIST, customer))
        {
            warnings.Add("Wishlist is disabled");
            return warnings;
        }

        if (customer.IsSearchEngineAccount())
        {
            warnings.Add("Search engine can't add to cart");
            return warnings;
        }

        if (quantity <= 0)
        {
            warnings.Add(await _localizationService.GetResourceAsync("ShoppingCart.QuantityShouldPositive"));
            return warnings;
        }

        //reset checkout info
        await _customerService.ResetCheckoutDataAsync(customer, storeId);

        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        var shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart,
            shoppingCartType, product, attributesXml, customerEnteredPrice,
            rentalStartDate, rentalEndDate);

        if (shoppingCartItem != null && !_apolloReservationSettings.SeparateProductBookings)
        {
            //update existing shopping cart item
            var newQuantity = shoppingCartItem.Quantity + quantity;

            await addRequiredProductsToCartAsync(newQuantity);

            if (warnings.Any())
                return warnings;

            warnings.AddRange(await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, shoppingCartType, product,
                storeId, attributesXml,
                customerEnteredPrice, rentalStartDate, rentalEndDate,
                newQuantity, addRequiredProducts, shoppingCartItem.Id));

            if (warnings.Any())
                return warnings;

            shoppingCartItem.AttributesXml = attributesXml;
            shoppingCartItem.Quantity = newQuantity;
            shoppingCartItem.UpdatedOnUtc = DateTime.UtcNow;

            await _sciRepository.UpdateAsync(shoppingCartItem);

            // Custom add Accommodation Order Mappings

            if (_apolloCoreService.IsAccommodation(product) || 
                _apolloCoreService.IsCalendarRental(product) || 
                _apolloCoreService.IsReservationSite(product))
                await AddAccommodationShoppingCartItem (shoppingCartItem.Id, eventId, numberOfNightsSpan);
            else if (_apolloCoreService.IsAccommodationOptions(product) && rentalStartDate.HasValue && rentalEndDate.HasValue)
                await AddAccommodationOptionShoppingCartItem(shoppingCartItem.Id, numberOfNightsSpan, product.Id, rentalStartDate.Value, rentalEndDate.Value);
            else if (_apolloCoreService.IsBooking(product))
                await AddBookingShoppingCartItem(shoppingCartItem.Id, eventId, numberOfNightsSpan);
            else if (_apolloCoreService.IsAppointment(product) || 
                     _apolloCoreService.IsAppointmentEvent(product) ||
                     _apolloCoreService.IsOptionBooking(product))
            {
                if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                    await AddAppointmentShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId,
                        shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
            }
            else if (_apolloCoreService.IsGeneralEvent(product))
            {
                if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                    await AddGeneralEventShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId,
                        shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
            }
            else if (_apolloCoreService.IsRental(product))
            {
                if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                    await AddRentalShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId,
                        shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
            }
        }
        else
        {
            //new shopping cart item
            warnings.AddRange(await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, shoppingCartType, product,
                storeId, attributesXml, customerEnteredPrice,
                rentalStartDate, rentalEndDate,
                quantity, addRequiredProducts));

            if (warnings.Any())
                return warnings;

            await addRequiredProductsToCartAsync();

            if (warnings.Any())
                return warnings;

            var now = DateTime.UtcNow;
            shoppingCartItem = new ShoppingCartItem
            {
                ShoppingCartType = shoppingCartType,
                StoreId = storeId,
                ProductId = product.Id,
                AttributesXml = attributesXml,
                CustomerEnteredPrice = customerEnteredPrice,
                Quantity = quantity,
                RentalStartDateUtc = rentalStartDate,
                RentalEndDateUtc = rentalEndDate,
                CreatedOnUtc = now,
                UpdatedOnUtc = now,
                CustomerId = customer.Id
            };

            if (_apolloReservationSettings.SeparateProductBookings && 
                (_apolloCoreService.IsAppointment(product) || 
                 _apolloCoreService.IsAppointmentEvent(product) ||
                 _apolloCoreService.IsOptionBooking(product) ||
                 _apolloCoreService.IsOptionBooking(product) ||
                 _apolloCoreService.IsGeneralEvent(product)))
            {

                int shoppingCartItemQuantity = shoppingCartItem.Quantity;
                shoppingCartItem.Quantity = 1;

                for (int i = 0; i < shoppingCartItemQuantity; i++)
                {
                    await _sciRepository.InsertAsync(shoppingCartItem);

                    if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                        await AddAppointmentShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId, 
                            shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
                }

            }
            else
            {
                await _sciRepository.InsertAsync(shoppingCartItem);

                if (_apolloCoreService.IsAccommodation(product) || 
                    _apolloCoreService.IsCalendarRental(product) ||
                    _apolloCoreService.IsReservationSite(product))
                    await AddAccommodationShoppingCartItem(shoppingCartItem.Id, eventId, numberOfNightsSpan);
                else if (_apolloCoreService.IsAccommodationOptions(product) && rentalStartDate.HasValue && rentalEndDate.HasValue)
                    await AddAccommodationOptionShoppingCartItem(shoppingCartItem.Id, numberOfNightsSpan, product.Id, rentalStartDate.Value, rentalEndDate.Value);
                else if (_apolloCoreService.IsBooking(product))
                    await AddBookingShoppingCartItem(shoppingCartItem.Id, eventId, numberOfNightsSpan);
                else if (_apolloCoreService.IsAppointment(product) || 
                         _apolloCoreService.IsAppointmentEvent(product) ||
                         _apolloCoreService.IsOptionBooking(product))
                {
                    if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                        await AddAppointmentShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId, shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
                }
                else if (_apolloCoreService.IsGeneralEvent(product))
                {
                    if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                        await AddGeneralEventShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId, shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
                }
                else if (_apolloCoreService.IsRental(product))
                {
                    if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                        await AddRentalShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId,
                            shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
                }
            }
        }

        //updated "HasShoppingCartItems" property used for performance optimization
        var hasShoppingCartItems = !IsCustomerShoppingCartEmpty(customer);
        if (hasShoppingCartItems != customer.HasShoppingCartItems)
        {
            customer.HasShoppingCartItems = hasShoppingCartItems;
            await _customerService.UpdateCustomerAsync(customer);
        }

        return warnings;

        async Task addRequiredProductsToCartAsync(int qty = 0)
        {
            if (!product.RequireOtherProducts)
                return;

            //get these required products
            var requiredProducts = await _productService.GetProductsByIdsAsync(_productService.ParseRequiredProductIds(product));
            if (!requiredProducts.Any())
                return;

            var finalRequiredProducts = requiredProducts.GroupBy(p => p.Id)
                .Select(g => new { Product = g.First(), Count = g.Count() });

            foreach (var requiredProduct in finalRequiredProducts)
            {
                var productsRequiringRequiredProduct = await _shoppingCartService.GetProductsRequiringProductAsync(cart, requiredProduct.Product);

                //get the required quantity of the required product
                var requiredProductRequiredQuantity = (qty > 0 ? qty : quantity) +
                                                      cart.Where(ci => productsRequiringRequiredProduct.Any(p => p.Id == ci.ProductId))
                                                          .Where(item => item.Id != (shoppingCartItem?.Id ?? 0))
                                                          .Sum(item => item.Quantity);

                //whether required product is already in the cart in the required quantity
                var quantityToAdd = requiredProductRequiredQuantity * requiredProduct.Count - (cart.FirstOrDefault(item => item.ProductId == requiredProduct.Product.Id)?.Quantity ?? 0);
                if (quantityToAdd <= 0)
                    continue;

                if (addRequiredProducts && product.AutomaticallyAddRequiredProducts)
                {
                    //do not add required products to prevent circular references
                    var addToCartWarnings = await _shoppingCartService.AddToCartAsync(customer, requiredProduct.Product, shoppingCartType, storeId,
                        quantity: quantityToAdd, addRequiredProducts: requiredProduct.Product.AutomaticallyAddRequiredProducts);

                    if (addToCartWarnings.Any())
                    {
                        warnings.AddRange(addToCartWarnings);
                        return;
                    }
                }
            }
        }

    }

    /// <summary>
    /// Add a product to shopping cart
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="product">Product</param>
    /// <param name="shoppingCartType">Shopping cart type</param>
    /// <param name="storeId">Store identifier</param>
    /// <param name="attributesXml">Attributes in XML format</param>
    /// <param name="customerEnteredPrice">The price enter by a customer</param>
    /// <param name="rentalStartDate">Rental start date</param>
    /// <param name="rentalEndDate">Rental end date</param>
    /// <param name="quantity">Quantity</param>
    /// <param name="addRequiredProducts">Whether to add required products</param>
    /// <returns>Warnings</returns>
    public async Task<IList<string>> CustomAddItemsToCart(int eventId, int numberOfNightsSpan, Customer customer, Product product,
        ShoppingCartType shoppingCartType, int storeId, string? attributesXml = null,
        decimal customerEnteredPrice = decimal.Zero,
        DateTime? rentalStartDate = null, DateTime? rentalEndDate = null,
        int quantity = 1, bool addRequiredProducts = true)
    {
        ArgumentNullException.ThrowIfNull(customer);

        ArgumentNullException.ThrowIfNull(product);

        string message = "Add Custom Add To Cart Shopping Cart Item - Customer Id: " + customer.Id.ToString() +
                         " Availability Id: " + eventId.ToString() +
                         " Number Span: " + numberOfNightsSpan.ToString() +
                         " Product Id: " + product.Id.ToString() +
                         " Start Date: " + rentalStartDate.ToString() +
                         " End Date: " + rentalEndDate.ToString() +
                         " Quantity: " + quantity.ToString();
        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

        var store = await _storeContext.GetCurrentStoreAsync();

        var warnings = new List<string>();
        if (shoppingCartType == ShoppingCartType.ShoppingCart && !await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.ENABLE_SHOPPING_CART, customer))
        {
            warnings.Add("Shopping cart is disabled");
            return warnings;
        }

        if (shoppingCartType == ShoppingCartType.Wishlist && !await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.ENABLE_WISHLIST, customer))
        {
            warnings.Add("Wishlist is disabled");
            return warnings;
        }

        if (customer.IsSearchEngineAccount())
        {
            warnings.Add("Search engine can't add to cart");
            return warnings;
        }

        if (quantity <= 0)
        {
            warnings.Add(await _localizationService.GetResourceAsync("ShoppingCart.QuantityShouldPositive"));
            return warnings;
        }

        //reset checkout info
        await _customerService.ResetCheckoutDataAsync(customer, storeId);

        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        //new shopping cart item
        warnings.AddRange(await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, shoppingCartType, product,
            storeId, attributesXml, customerEnteredPrice,
            rentalStartDate, rentalEndDate,
            quantity, addRequiredProducts));

        if (warnings.Any())
            return warnings;

        var shoppingCartItem = new ShoppingCartItem();

        await addRequiredProductsToCartAsync();

        if (warnings.Any())
            return warnings;

        var now = DateTime.UtcNow;

        shoppingCartItem.ShoppingCartType = shoppingCartType;
        shoppingCartItem.StoreId = storeId;
        shoppingCartItem.ProductId = product.Id;
        shoppingCartItem.AttributesXml = attributesXml;
        shoppingCartItem.CustomerEnteredPrice = customerEnteredPrice;
        shoppingCartItem.Quantity = quantity;
        shoppingCartItem.RentalStartDateUtc = rentalStartDate;
        shoppingCartItem.RentalEndDateUtc = rentalEndDate;
        shoppingCartItem.CreatedOnUtc = now;
        shoppingCartItem.UpdatedOnUtc = now;
        shoppingCartItem.CustomerId = customer.Id;

        await _sciRepository.InsertAsync(shoppingCartItem);

        if (_apolloCoreService.IsAccommodation(product) ||
            _apolloCoreService.IsCalendarRental(product) ||
            _apolloCoreService.IsReservationSite(product))
            await AddAccommodationShoppingCartItem(shoppingCartItem.Id, eventId, numberOfNightsSpan);
        else if (_apolloCoreService.IsAccommodationOptions(product) && rentalStartDate.HasValue && rentalEndDate.HasValue)
            await AddAccommodationOptionShoppingCartItem(shoppingCartItem.Id, numberOfNightsSpan, product.Id, rentalStartDate.Value, rentalEndDate.Value);
        else if (_apolloCoreService.IsBooking(product))
            await AddBookingShoppingCartItem(shoppingCartItem.Id, eventId, numberOfNightsSpan);
        else if (_apolloCoreService.IsAppointment(product) ||
                    _apolloCoreService.IsAppointmentEvent(product) ||
                    _apolloCoreService.IsOptionBooking(product))
        {
            if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                await AddAppointmentShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId, 
                    shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
        }
        else if (_apolloCoreService.IsGeneralEvent(product))
        {
            if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                await AddGeneralEventShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId, 
                    shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
        }
        else if (_apolloCoreService.IsRental(product))
        {
            if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                await AddRentalShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId,
                    shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
        }

        //updated "HasShoppingCartItems" property used for performance optimization
        var hasShoppingCartItems = !IsCustomerShoppingCartEmpty(customer);
        if (hasShoppingCartItems != customer.HasShoppingCartItems)
        {
            customer.HasShoppingCartItems = hasShoppingCartItems;
            await _customerService.UpdateCustomerAsync(customer);
        }

        return warnings;

        async Task addRequiredProductsToCartAsync(int qty = 0)
        {
            if (!product.RequireOtherProducts)
                return;

            //get these required products
            var requiredProducts = await _productService.GetProductsByIdsAsync(_productService.ParseRequiredProductIds(product));
            if (!requiredProducts.Any())
                return;

            var finalRequiredProducts = requiredProducts.GroupBy(p => p.Id)
                .Select(g => new { Product = g.First(), Count = g.Count() });

            foreach (var requiredProduct in finalRequiredProducts)
            {
                var productsRequiringRequiredProduct = await _shoppingCartService.GetProductsRequiringProductAsync(cart, requiredProduct.Product);

                //get the required quantity of the required product
                var requiredProductRequiredQuantity = (qty > 0 ? qty : quantity) +
                                                      cart.Where(ci => productsRequiringRequiredProduct.Any(p => p.Id == ci.ProductId))
                                                          .Where(item => item.Id != (shoppingCartItem?.Id ?? 0))
                                                          .Sum(item => item.Quantity);

                //whether required product is already in the cart in the required quantity
                var quantityToAdd = requiredProductRequiredQuantity * requiredProduct.Count - (cart.FirstOrDefault(item => item.ProductId == requiredProduct.Product.Id)?.Quantity ?? 0);
                if (quantityToAdd <= 0)
                    continue;

                if (addRequiredProducts && product.AutomaticallyAddRequiredProducts)
                {
                    //do not add required products to prevent circular references
                    var addToCartWarnings = await _shoppingCartService.AddToCartAsync(customer, requiredProduct.Product, shoppingCartType, storeId,
                        quantity: quantityToAdd, addRequiredProducts: requiredProduct.Product.AutomaticallyAddRequiredProducts);

                    if (addToCartWarnings.Any())
                    {
                        warnings.AddRange(addToCartWarnings);
                        return;
                    }
                }
            }
        }

    }

    /// <summary>
    /// Updates the shopping cart item
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="shoppingCartItemId">Shopping cart item identifier</param>
    /// <param name="attributesXml">Attributes in XML format</param>
    /// <param name="customerEnteredPrice">New customer entered price</param>
    /// <param name="rentalStartDate">Rental start date</param>
    /// <param name="rentalEndDate">Rental end date</param>
    /// <param name="quantity">New shopping cart item quantity</param>
    /// <param name="resetCheckoutData">A value indicating whether to reset checkout data</param>
    /// <returns>Warnings</returns>
    public async Task<IList<string>> CustomUpdateShoppingCartItem(int eventId, int numberOfNightsSpan, Customer customer,
        int shoppingCartItemId, string attributesXml,
        decimal customerEnteredPrice,
        DateTime? rentalStartDate = null, DateTime? rentalEndDate = null,
        int quantity = 1, bool resetCheckoutData = true)
    {
        ArgumentNullException.ThrowIfNull(customer);

        string message = "Add Update Shopping Cart Item - Customer Id: " + customer.Id.ToString() +
             " Availability Id: " + eventId.ToString() +
             " Number Span: " + numberOfNightsSpan.ToString() +
             " Start Date: " + rentalStartDate.ToString() +
             " End Date: " + rentalEndDate.ToString() +
             " Quantity: " + quantity.ToString();
        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

        var warnings = new List<string>();

        var shoppingCartItem = await _sciRepository.GetByIdAsync(shoppingCartItemId, cache => default);

        if (shoppingCartItem == null || shoppingCartItem.CustomerId != customer.Id)
            return warnings;

        if (resetCheckoutData)
        {
            //reset checkout data
            await _customerService.ResetCheckoutDataAsync(customer, shoppingCartItem.StoreId);
        }

        var product = await _productService.GetProductByIdAsync(shoppingCartItem.ProductId);

        if (quantity > 0)
        {
            //if everything is OK, then update a shopping cart item

            int updateQuantity = await _reservationAvailabilityService.TotalShoppingCartItemQuantity(shoppingCartItemId);
            int addQuantity = 0;
            int deleteQuantity = 0;

            if (quantity > updateQuantity)
                addQuantity = quantity - updateQuantity;
            else if (quantity < updateQuantity)
                deleteQuantity = updateQuantity - quantity;

            updateQuantity = updateQuantity - deleteQuantity;

            if (_apolloReservationSettings.SeparateProductBookings &&
                (_apolloCoreService.IsAppointment(product) ||
                 _apolloCoreService.IsAppointmentEvent(product) ||
                 _apolloCoreService.IsOptionBooking(product) ||
                 _apolloCoreService.IsGeneralEvent(product)))
            {
                int shoppingCartItemQuantity = shoppingCartItem.Quantity - 1;   // as this is an update there is already one item in the cart

                // In CustomUpdateShoppingCartItem, fix possible null dereference on accommodationOrderMappings.FirstOrDefault()
                int count = 0;
                var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
                if (accommodationOrderMappings != null && accommodationOrderMappings.Count() > 0)
                {
                    var firstOrderMapping = accommodationOrderMappings.FirstOrDefault();
                    if (firstOrderMapping != null)
                    {
                        var aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(firstOrderMapping.ProductAvailabilityId);
                        if (aa != null)
                        {
                            var aoms = _productOrderMappingService.GetProductOrderMappingsByProductAvailabilityId(aa.Id);
                            if (aoms != null)
                            {
                                foreach (var aomItem in aoms)
                                {
                                    shoppingCartItem = await _sciRepository.GetByIdAsync(aomItem.ShoppingCartItemId, cache => default);

                                    if (updateQuantity != 0)
                                    {
                                        shoppingCartItem.Quantity = 1;
                                        shoppingCartItem.AttributesXml = attributesXml;
                                        shoppingCartItem.CustomerEnteredPrice = customerEnteredPrice;
                                        shoppingCartItem.RentalStartDateUtc = rentalStartDate;
                                        shoppingCartItem.RentalEndDateUtc = rentalEndDate;
                                        shoppingCartItem.UpdatedOnUtc = DateTime.UtcNow;

                                        await _sciRepository.UpdateAsync(shoppingCartItem);

                                        if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                                            await AddAppointmentShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId, shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
                                        updateQuantity--;
                                    }
                                    else if (deleteQuantity != 0)
                                    {
                                        await _shoppingCartService.DeleteShoppingCartItemAsync(shoppingCartItem);
                                        await _productOrderMappingService.DeleteProductOrderMappingAsync(aomItem);
                                        deleteQuantity--;
                                    }
                                }

                                if (addQuantity > 0)
                                {
                                    for (int i = count; i < addQuantity; i++)
                                    {
                                        await _sciRepository.InsertAsync(shoppingCartItem);

                                        if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                                            await AddAppointmentShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId, shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
                                    }
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                shoppingCartItem.Quantity = quantity;
                shoppingCartItem.AttributesXml = attributesXml;
                shoppingCartItem.CustomerEnteredPrice = customerEnteredPrice;
                shoppingCartItem.RentalStartDateUtc = rentalStartDate;
                shoppingCartItem.RentalEndDateUtc = rentalEndDate;
                shoppingCartItem.UpdatedOnUtc = DateTime.UtcNow;

                await _sciRepository.UpdateAsync(shoppingCartItem);

                // Custom
                if (_apolloCoreService.IsAccommodation(product) ||
                    _apolloCoreService.IsCalendarRental(product) ||
                    _apolloCoreService.IsReservationSite(product))
                    await AddAccommodationShoppingCartItem(shoppingCartItem.Id, eventId, numberOfNightsSpan);
                else if (_apolloCoreService.IsAccommodationOptions(product) && rentalStartDate.HasValue && rentalEndDate.HasValue)
                    await AddAccommodationOptionShoppingCartItem(shoppingCartItem.Id, numberOfNightsSpan, product.Id, rentalStartDate.Value, rentalEndDate.Value);
                else if (_apolloCoreService.IsBooking(product))
                    await AddBookingShoppingCartItem(shoppingCartItem.Id, eventId, numberOfNightsSpan);
                else if (_apolloCoreService.IsAppointment(product) ||
                         _apolloCoreService.IsAppointmentEvent(product) ||
                         _apolloCoreService.IsOptionBooking(product))
                {
                    if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                        await AddAppointmentShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId,
                            shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
                }
                else if (_apolloCoreService.IsGeneralEvent(product))
                {
                    if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                        await AddGeneralEventShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId,
                            shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
                }
                else if (_apolloCoreService.IsRental(product))
                {
                    if (shoppingCartItem.RentalStartDateUtc.HasValue && shoppingCartItem.RentalEndDateUtc.HasValue)
                        await AddRentalShoppingCartItem(shoppingCartItem.Id, shoppingCartItem.ProductId,
                            shoppingCartItem.RentalStartDateUtc.Value, shoppingCartItem.RentalEndDateUtc.Value);
                }
            }
        }
        else
        {
            //delete a shopping cart item
            await _shoppingCartService.DeleteShoppingCartItemAsync(shoppingCartItem, resetCheckoutData, true);
        }

        return warnings;
    }

    /// <summary>
    /// Gets a value indicating whether customer shopping cart is empty
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>Result</returns>
    protected virtual bool IsCustomerShoppingCartEmpty(Customer customer)
    {
        return !_sciRepository.Table.Any(sci => sci.CustomerId == customer.Id);
    }

    #endregion

}