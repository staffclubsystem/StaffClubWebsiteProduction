using Microsoft.AspNetCore.Http;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Stores;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.Tax;

using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Price calculation service
/// </summary>
public partial class CustomPriceCalculationService : PriceCalculationService
{

    #region Fields

    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly ShoppingCartSettings _shoppingCartSettings;
    protected readonly ITaxService _taxService;
    protected readonly ApolloCoreSettings _apolloCoreSettings;

    #endregion

    #region Ctor

    public CustomPriceCalculationService(CatalogSettings catalogSettings,
        CurrencySettings currencySettings,
        ICategoryService categoryService,
        ICurrencyService currencyService,
        ICustomerService customerService,
        IDiscountService discountService,
        IManufacturerService manufacturerService,
        IProductAttributeService productAttributeService,
        IProductAttributeParser productAttributeParser,
        IProductService productService,
        IStaticCacheManager staticCacheManager,
        IStoreContext storeContext,
        IWorkContext workContext,
        IHttpContextAccessor httpContextAccessor,
        ShoppingCartSettings shoppingCartSettings,
        ITaxService taxService,
        IApolloCoreService apolloCoreService,
        IProductAvailabilityService productAvailabilityService,
        ApolloCoreSettings apolloCoreSettings) : base(catalogSettings,
            currencySettings,
            categoryService,
            currencyService,
            customerService,
            discountService,
            manufacturerService,
            productAttributeParser,
            productService,
            staticCacheManager)
    {
        _storeContext = storeContext;
        _workContext = workContext;
        _httpContextAccessor = httpContextAccessor;
        _shoppingCartSettings = shoppingCartSettings;
        _taxService = taxService;
        _apolloCoreService = apolloCoreService;
        _productAvailabilityService = productAvailabilityService;
        _apolloCoreSettings = apolloCoreSettings;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets the final price
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="customer">The customer</param>
    /// <param name="overriddenProductPrice">Overridden product price. If specified, then it'll be used instead of a product price. For example, used with product attribute combinations</param>
    /// <param name="additionalCharge">Additional charge</param>
    /// <param name="includeDiscounts">A value indicating whether include discounts or not for final price computation</param>
    /// <param name="quantity">Shopping cart item quantity</param>
    /// <param name="rentalStartDate">Rental period start date (for rental products)</param>
    /// <param name="rentalEndDate">Rental period end date (for rental products)</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the final price without discounts, Final price, Applied discount amount, Applied discounts
    /// </returns>
    public override async Task<(decimal priceWithoutDiscounts, decimal finalPrice, decimal appliedDiscountAmount, List<Discount> appliedDiscounts)> GetFinalPriceAsync(Product product,
        Customer customer,
        Store store,
        decimal? overriddenProductPrice,
        decimal additionalCharge,
        bool includeDiscounts,
        int quantity,
        DateTime? rentalStartDate,
        DateTime? rentalEndDate)
    {
        //appointment attributes
        DateTime? appointmentStartDate = null;
        DateTime? appointmentEndDate = null;
        int step = 0;
        int spanQuantity = 1;
        string color = "OrangeRed";

        ArgumentNullException.ThrowIfNull(product);

        //if (_apolloCoreSettings.TestMode)
        //{
        //    string fullMessage = "Custom Price Calculation Service : Product " + product.Name.ToString();
        //    await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, "Apollo Appointments - Product", fullMessage);
        //}

        var cacheKey = _staticCacheManager.PrepareKeyForDefaultCache(NopCatalogDefaults.ProductPriceCacheKey,
            product,
            overriddenProductPrice,
            additionalCharge,
            includeDiscounts,
            quantity,
            await _customerService.GetCustomerRoleIdsAsync(customer),
            await _storeContext.GetCurrentStoreAsync());

        //we do not cache price if this not allowed by settings or if the product is rental product
        //otherwise, it can cause memory leaks (to store all possible date period combinations)
        if (!_catalogSettings.CacheProductPrices || product.IsRental || 
            _apolloCoreService.IsAppointment(product) || 
            _apolloCoreService.IsAppointmentEvent(product) || 
            _apolloCoreService.IsOptionBooking(product) ||
            _apolloCoreService.IsGeneralEvent(product))
            cacheKey.CacheTime = 0;

        bool isCalendarRental = _apolloCoreService.IsCalendarRental(product);

        decimal rezPrice;
        decimal rezPriceWithoutDiscount;
        decimal discountAmount = decimal.Zero;
        decimal variantPrice = decimal.Zero;
        var appliedDiscounts = new List<Discount>();

        (rezPriceWithoutDiscount, rezPrice, discountAmount, appliedDiscounts) = await _staticCacheManager.GetAsync(cacheKey, async () =>
        {
            var discounts = new List<Discount>();
            var appliedDiscountAmount = decimal.Zero;

            //initial price
            var price = overriddenProductPrice ?? product.Price;

            decimal eventPrice = 0;
            string currentUrl = _httpContextAccessor.HttpContext?.Request?.Path.Value ?? string.Empty;

            if (currentUrl.Contains("cart") && overriddenProductPrice.HasValue &&
                    (_apolloCoreService.IsAccommodation(product) ||
                     _apolloCoreService.IsBooking(product) ||
                     _apolloCoreService.IsAccommodationOptions(product) ||
                     _apolloCoreService.IsReservationSite(product) ||
                     isCalendarRental))
            {
                price = overriddenProductPrice.Value;
            }
            else
            {
                if (currentUrl != null && (currentUrl.Contains("OrderForm") || currentUrl.Contains("cart") || currentUrl.Contains("CustomProductDetails_AttributeChange")))
                {
                    if (_apolloCoreService.IsAppointment(product) || 
                        _apolloCoreService.IsAppointmentEvent(product) || 
                        _apolloCoreService.IsOptionBooking(product) ||
                        _apolloCoreService.IsGeneralEvent(product))
                    {
                        if (rentalStartDate.HasValue && rentalEndDate.HasValue)
                        {
                            var availabilities = _productAvailabilityService.GetAllAccommodationAvailabilitiesForProduct(product.Id, rentalStartDate.Value, rentalEndDate.Value);
                            if (availabilities != null && availabilities.Count() > 0)
                            {
                                var availability = availabilities.FirstOrDefault();
                                if (availability != null)
                                    price = availability.ProductCost;
                            }
                            else
                            {
                                (availabilities, appointmentStartDate, appointmentEndDate, step, color) =
                                    await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(product.Id, rentalStartDate.Value);

                                if (appointmentStartDate != null && availabilities != null && availabilities.Count() > 0)
                                {
                                    var availability = availabilities.FirstOrDefault();
                                    if (availability != null)
                                        price = availability.ProductCost;
                                }
                            }
                        }
                    }
                    else if (_apolloCoreService.IsAccommodation(product) || 
                             _apolloCoreService.IsReservationSite(product) || 
                             isCalendarRental)
                    {
                        if (product.IsRental)
                        {
                            price = product.Price;
                        }
                        else
                        {
                            var querystring = _httpContextAccessor.HttpContext?.Request?.QueryString.Value ?? string.Empty;
                            if (!string.IsNullOrEmpty(querystring))
                            {
                                var queryStrings = querystring.Split('&');
                                if (queryStrings.Count() > 2)
                                {
                                    if (!string.IsNullOrEmpty(queryStrings[0]) && queryStrings[0].ToString().Contains("eventId"))
                                    {
                                        var eventId = queryStrings[0].ToString().Replace("?", "").Split('=');
                                        if (!string.IsNullOrEmpty(eventId[1]) && eventId[1] != "0")
                                        {
                                            int.TryParse(eventId[1], out int productAvailabilityId);
                                            if (!string.IsNullOrEmpty(queryStrings[2]) && queryStrings[2].ToString().Contains("span"))
                                            {
                                                var span = queryStrings[2].ToString().Replace("&", "").Split('=');
                                                if (span[1] != "" && span[1] != "0")
                                                    int.TryParse(span[1], out spanQuantity);

                                                var productAvailability = await _productAvailabilityService.GetProductAvailabilityByIdAsync(productAvailabilityId);
                                                if (productAvailability != null)
                                                {
                                                    bool bookingSelected = await _apolloCoreService.GetProductBookingSelectedAsync(productAvailability.ProductId);
                                                    if (bookingSelected)
                                                    {
                                                        eventPrice += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(productAvailability.ProductCost, await _workContext.GetWorkingCurrencyAsync());
                                                        price = overriddenProductPrice ?? eventPrice;
                                                        spanQuantity = 1;
                                                    }
                                                    else
                                                    {
                                                        DateTime endDate = productAvailability.RelatedDate.AddDays(spanQuantity);
                                                        var productAvailabilityForProduct = _productAvailabilityService.GetAllAccommodationAvailabilitiesForProduct(product.Id,
                                                            productAvailability.RelatedDate, endDate);
                                                        if (productAvailabilityForProduct != null)
                                                        {
                                                            TimeSpan spanLength = productAvailability.EndDate - productAvailability.RelatedDate;
                                                            spanQuantity = Convert.ToInt32(spanQuantity / spanLength.TotalDays);
                                                            foreach (var aa in productAvailabilityForProduct)
                                                            {
                                                                eventPrice += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(aa.ProductCost, await _workContext.GetWorkingCurrencyAsync());
                                                                price = overriddenProductPrice ?? eventPrice;
                                                            }
                                                        }
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                    else if (_apolloCoreService.IsBooking(product))
                    {
                        var querystring = _httpContextAccessor.HttpContext?.Request?.QueryString.Value ?? string.Empty;
                        if (!string.IsNullOrEmpty(querystring))
                        {
                            var queryStrings = querystring.Split('&');
                            if (queryStrings.Count() > 2)
                            {
                                if (!string.IsNullOrEmpty(queryStrings[0]) && queryStrings[0].ToString().Contains("eventId"))
                                {
                                    var eventId = queryStrings[0].ToString().Replace("?", "").Split('=');
                                    if (!string.IsNullOrEmpty(eventId[1]) && eventId[1] != "0")
                                    {
                                        int.TryParse(eventId[1], out int productAvailabilityId);
                                        if (!string.IsNullOrEmpty(queryStrings[2]) && queryStrings[2].ToString().Contains("span"))
                                        {
                                            var span = queryStrings[2].ToString().Replace("&", "").Split('=');
                                            if (span[1] != "" && span[1] != "0")
                                                int.TryParse(span[1], out spanQuantity);

                                            var productAvailability = await _productAvailabilityService.GetProductAvailabilityByIdAsync(productAvailabilityId);
                                            if (productAvailability != null)
                                            {
                                                DateTime endDate = productAvailability.RelatedDate.AddDays(spanQuantity);
                                                var productAvailabilityForProduct = _productAvailabilityService.GetAllAccommodationAvailabilitiesForProduct(product.Id,
                                                    productAvailability.RelatedDate, endDate).FirstOrDefault();
                                                if (productAvailabilityForProduct != null)
                                                {
                                                    TimeSpan spanLength = productAvailability.EndDate - productAvailability.RelatedDate;
                                                    spanQuantity = 1; //  Convert.ToInt32(spanQuantity / spanLength.TotalDays); use for hourly rates if ever needed

                                                    eventPrice += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(productAvailabilityForProduct.ProductCost, await _workContext.GetWorkingCurrencyAsync());
                                                    price = overriddenProductPrice ?? eventPrice;

                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                else if (await _apolloCoreService.IsAccommodationAsync(product.ParentGroupedProductId) ||
                         await _apolloCoreService.IsAccommodationOptionsAsync(product.ParentGroupedProductId) ||
                         await _apolloCoreService.IsCalendarRentalAsync(product.ParentGroupedProductId) ||
                         await _apolloCoreService.IsReservationSiteAsync(product.ParentGroupedProductId))
                {
                    if (product.IsRental)
                    {
                        // Check for attribute pricing
                        (variantPrice, _) = await _apolloCoreService.GetProductNumberOfDaysPriceAsync(product);
                        if (variantPrice == 0 && product.OldPrice != product.Price)
                            variantPrice = product.OldPrice;

                        eventPrice += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(variantPrice, await _workContext.GetWorkingCurrencyAsync());
                        price = overriddenProductPrice ?? eventPrice;
                    }
                    else
                    {
                        var productAvailability = _productAvailabilityService.GetNextProductAvailability(product.Id, DateTime.Now);
                        if (productAvailability != null)
                        {
                            var availabilityPrice = productAvailability.ProductCost;

                            string productLinkString = string.Format("apollocoresettings.product.link.{0}", product.Id);
                            int productLink = _apolloCoreService.GetApolloSystemSetting<int>(productLinkString);
                            if (productLink != 0)
                                availabilityPrice = product.Price;

                            eventPrice += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(availabilityPrice, await _workContext.GetWorkingCurrencyAsync());
                            price = overriddenProductPrice ?? eventPrice;
                        }
                        else
                            price = 0;

                        if (price == 0)
                        {
                            // Check for attribute pricing
                            (variantPrice, _) = await _apolloCoreService.GetProductNumberOfDaysPriceAsync(product);

                            eventPrice += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(variantPrice, await _workContext.GetWorkingCurrencyAsync());
                            price = overriddenProductPrice ?? eventPrice;
                        }
                    }
                }
                else if (await _apolloCoreService.IsBookingAsync(product.ParentGroupedProductId))
                {
                    var productAvailability = _productAvailabilityService.GetNextProductAvailability(product.Id, DateTime.Now);
                    if (productAvailability != null)
                    {
                        eventPrice += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(productAvailability.ProductCost, await _workContext.GetWorkingCurrencyAsync());
                        price = overriddenProductPrice ?? eventPrice;
                    }

                    if (price == 0)
                    {
                        eventPrice += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(product.OldPrice, await _workContext.GetWorkingCurrencyAsync());
                        price = overriddenProductPrice ?? eventPrice;
                    }
                }
                else if (await _apolloCoreService.IsAppointmentAsync(product.ParentGroupedProductId) ||
                         await _apolloCoreService.IsAppointmentEventAsync(product.ParentGroupedProductId) ||
                         await _apolloCoreService.IsOptionBookingAsync(product.ParentGroupedProductId) ||
                         await _apolloCoreService.IsGeneralEventAsync(product.ParentGroupedProductId))
                {
                    var productAvailability = _productAvailabilityService.GetNextProductAvailability(product.Id, DateTime.Now);
                    if (productAvailability != null)
                    {
                        eventPrice += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(productAvailability.ProductCost, await _workContext.GetWorkingCurrencyAsync());
                        price = overriddenProductPrice ?? eventPrice;
                    }
                    else
                        price = 0;
                }

                var tierPrice = await _productService.GetPreferredTierPriceAsync(product, customer, store, quantity);
                if (tierPrice != null)
                    price = tierPrice.Price;
            }

            if (!await _apolloCoreService.IsApolloSystemProductAsync(product.Id))
            {
                //tier prices
                var tierPrice = await _productService.GetPreferredTierPriceAsync(product, customer, store, quantity);
                if (tierPrice != null)
                    price = tierPrice.Price;
            }

            //additional charge if price = 0 use attribute pricing
            if (!product.IsRental)
            {
                if (price != 0)
                    price += (additionalCharge * spanQuantity);
                else
                    price = additionalCharge;
            }
            else
            {
                //rental products
                if (isCalendarRental)
                {
                    if (price != 0)
                        price = price + additionalCharge * spanQuantity;
                    else
                        price = additionalCharge;
                }
                else
                {
                    if (price != 0)
                    {
                        if (rentalStartDate.HasValue && rentalEndDate.HasValue)
                            price *= _productService.GetRentalPeriods(product, rentalStartDate.Value, rentalEndDate.Value);
                    }
                    else
                    {
                        if (rentalStartDate != null && rentalEndDate != null)
                        {
                            int daySpan = Convert.ToInt32((rentalEndDate.Value - rentalStartDate.Value).TotalDays) + 1;
                            int numberOfDays = _productAvailabilityService.GetTotalNumberOfDaysRental(product.Id, rentalStartDate.Value, daySpan, out price);
                        }
                        else
                            price = 0;
                    }
                }
            }

            //if (_apolloCoreSettings.TestMode)
            //{
            //    string fullMessage = "Custom Price Calculation Service : Price = " + price.ToString();
            //    await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, "Apollo Appointments - Final Price", fullMessage);
            //}

            var priceWithoutDiscount = price;

            if (includeDiscounts)
            {
                //discount
                var (tmpDiscountAmount, tmpAppliedDiscounts) = await GetDiscountAmountAsync(product, customer, price);
                price -= tmpDiscountAmount;

                if (tmpAppliedDiscounts?.Any() ?? false)
                {
                    discounts.AddRange(tmpAppliedDiscounts);
                    appliedDiscountAmount = tmpDiscountAmount;
                }
            }

            if (price < decimal.Zero)
                price = decimal.Zero;

            if (priceWithoutDiscount < decimal.Zero)
                priceWithoutDiscount = decimal.Zero;

            return (priceWithoutDiscount, price, appliedDiscountAmount, discounts);
        });

        return (rezPriceWithoutDiscount, rezPrice, discountAmount, appliedDiscounts);
    }

    #endregion

}
