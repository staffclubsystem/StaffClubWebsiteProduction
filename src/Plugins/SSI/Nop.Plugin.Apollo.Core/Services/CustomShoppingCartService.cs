using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Stores;
using Nop.Core.Events;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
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

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Shopping cart service
/// </summary>
public partial class CustomShoppingCartService : ShoppingCartService
{

    #region Fields

    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly ISettingService _settingService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IEnumerable<IPurchaseLimitValidator> _purchaseLimitValidators;
    protected readonly ApolloCoreSettings _apolloCoreSettings;

    #endregion

    #region Ctor

    public CustomShoppingCartService(CatalogSettings catalogSettings,
        IAclService aclService,
        IActionContextAccessor actionContextAccessor,
        IAttributeParser<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeParser,
        IAttributeService<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeService,
        ICurrencyService currencyService,
        ICustomerService customerService,
        IDateRangeService dateRangeService,
        IDateTimeHelper dateTimeHelper,
        IEventPublisher eventPublisher,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        ILocalizationService localizationService,
        IPermissionService permissionService,
        IPriceCalculationService priceCalculationService,
        IPriceFormatter priceFormatter,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IProductService productService,
        IRepository<ShoppingCartItem> sciRepository,
        IShippingService shippingService,
        IShortTermCacheManager shortTermCacheManager,
        IStaticCacheManager staticCacheManager,
        IStoreContext storeContext,
        IStoreService storeService,
        IStoreMappingService storeMappingService,
        IUrlHelperFactory urlHelperFactory,
        IUrlRecordService urlRecordService,
        IWorkContext workContext,
        OrderSettings orderSettings,
        ShoppingCartSettings shoppingCartSettings,
        IHttpContextAccessor httpContextAccessor,
        ISettingService settingService,
        IProductAvailabilityService productAvailabilityService,
        IProductOrderMappingService productOrderMappingService,
        IApolloCoreService apolloCoreService,
        IEnumerable<IPurchaseLimitValidator> purchaseLimitValidators,
        ApolloCoreSettings apolloCoreSettings) : base(catalogSettings,
            aclService,
            actionContextAccessor,
            checkoutAttributeParser,
            checkoutAttributeService,
            currencyService,
            customerService,
            dateRangeService,
            dateTimeHelper,
            eventPublisher,
            genericAttributeService,
            giftCardService,
            localizationService,
            permissionService,
            priceCalculationService,
            priceFormatter,
            productAttributeParser,
            productAttributeService,
            productService,
            sciRepository,
            shippingService,
            shortTermCacheManager,
            staticCacheManager,
            storeContext,
            storeService,
            storeMappingService,
            urlHelperFactory,
            urlRecordService,
            workContext,
            orderSettings,
            shoppingCartSettings)
    {
        _httpContextAccessor = httpContextAccessor;
        _settingService = settingService;
        _productAvailabilityService = productAvailabilityService;
        _productOrderMappingService = productOrderMappingService;
        _apolloCoreService = apolloCoreService;
        _purchaseLimitValidators = purchaseLimitValidators;
        _apolloCoreSettings = apolloCoreSettings;
    }

    #endregion

    #region Warnings

    /// <summary>
    /// Validates whether this shopping cart is valid
    /// </summary>
    /// <param name="shoppingCart">Shopping cart</param>
    /// <param name="checkoutAttributesXml">Checkout attributes in XML format</param>
    /// <param name="validateCheckoutAttributes">A value indicating whether to validate checkout attributes</param>
    /// <returns>Warnings</returns>
    public async override Task<IList<string>> GetShoppingCartWarningsAsync(IList<ShoppingCartItem> shoppingCart,
        string checkoutAttributesXml, bool validateCheckoutAttributes)
    {
        bool isOrderWorkflow = false;

        var warnings = new List<string>();

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        if (shoppingCart.Count > _shoppingCartSettings.MaximumShoppingCartItems)
            warnings.Add(string.Format(await _localizationService.GetResourceAsync("ShoppingCart.MaximumShoppingCartItems"), _shoppingCartSettings.MaximumShoppingCartItems));

        var hasStandardProducts = false;
        var hasRecurringProducts = false;
        var text = string.Empty;

        foreach (var sci in shoppingCart)
        {
            var product = await _productService.GetProductByIdAsync(sci.ProductId);
            if (product == null)
            {
                warnings.Add(string.Format(await _localizationService.GetResourceAsync("ShoppingCart.CannotLoadProduct"), sci.ProductId));
                return warnings;
            }

            if (!isOrderWorkflow)
                isOrderWorkflow = apolloCoreService.IsOrderWorkflow(product);

            if (product.IsRecurring)
                hasRecurringProducts = true;
            else
                hasStandardProducts = true;
        }

        //don't mix standard and recurring products
        if (hasStandardProducts && hasRecurringProducts)
            warnings.Add(await _localizationService.GetResourceAsync("ShoppingCart.CannotMixStandardAndAutoshipProducts"));

        //recurring cart validation
        if (hasRecurringProducts)
        {
            var cyclesError = (await GetRecurringCycleInfoAsync(shoppingCart)).error;
            if (!string.IsNullOrEmpty(cyclesError))
            {
                warnings.Add(cyclesError);
                return warnings;
            }
        }

        //validate checkout attributes
        if (!validateCheckoutAttributes)
            return warnings;

        //selected attributes
        var attributes1 = await _checkoutAttributeParser.ParseAttributesAsync(checkoutAttributesXml);

        //existing checkout attributes
        var excludeShippableAttributes = !await ShoppingCartRequiresShippingAsync(shoppingCart);
        var store = await _storeContext.GetCurrentStoreAsync();
        var attributes2 = await _checkoutAttributeService.GetAllAttributesAsync(_staticCacheManager, _storeMappingService, store.Id, excludeShippableAttributes);

        //validate conditional attributes only (if specified)
        attributes2 = await attributes2.WhereAwait(async x =>
        {
            var conditionMet = await _checkoutAttributeParser.IsConditionMetAsync(x.ConditionAttributeXml, checkoutAttributesXml);
            return !conditionMet.HasValue || conditionMet.Value;
        }).ToListAsync();

        foreach (var a2 in attributes2)
        {

            if ((isOrderWorkflow && !await apolloCoreService.IsOrderWorkflowCheckoutAttributeAsync(a2)) ||
                (!isOrderWorkflow && await apolloCoreService.IsOrderWorkflowCheckoutAttributeAsync(a2)))
                continue;

            if (!a2.IsRequired)
                continue;

            var found = false;
            //selected checkout attributes
            foreach (var a1 in attributes1)
            {
                if (a1.Id != a2.Id)
                    continue;

                var attributeValuesStr = _checkoutAttributeParser.ParseValues(checkoutAttributesXml, a1.Id);
                foreach (var str1 in attributeValuesStr)
                    if (!string.IsNullOrEmpty(str1.Trim()))
                    {
                        found = true;
                        break;
                    }
            }

            if (found)
                continue;

            //if not found
            warnings.Add(!string.IsNullOrEmpty(await _localizationService.GetLocalizedAsync(a2, a => a.TextPrompt))
                ? await _localizationService.GetLocalizedAsync(a2, a => a.TextPrompt)
                : string.Format(await _localizationService.GetResourceAsync("ShoppingCart.SelectAttribute"),
                    await _localizationService.GetLocalizedAsync(a2, a => a.Name)));
        }

        //now validation rules

        //minimum length
        foreach (var ca in attributes2)
        {
            string enteredText = string.Empty;
            int enteredTextLength;

            if (ca.ValidationMinLength.HasValue)
            {
                if (ca.AttributeControlType == AttributeControlType.TextBox ||
                    ca.AttributeControlType == AttributeControlType.MultilineTextbox)
                {
                    text = _checkoutAttributeParser.ParseValues(checkoutAttributesXml, ca.Id).FirstOrDefault();
                    if (text != null)
                    {
                        enteredText = text;
                        enteredTextLength = string.IsNullOrEmpty(enteredText) ? 0 : enteredText.Length;

                        if (ca.ValidationMinLength.Value > enteredTextLength)
                        {
                            warnings.Add(string.Format(await _localizationService.GetResourceAsync("ShoppingCart.TextboxMinimumLength"),
                                await _localizationService.GetLocalizedAsync(ca, a => a.Name), ca.ValidationMinLength.Value));
                        }
                    }
                }
            }

            //maximum length
            if (!ca.ValidationMaxLength.HasValue)
                continue;

            if (ca.AttributeControlType != AttributeControlType.TextBox && ca.AttributeControlType != AttributeControlType.MultilineTextbox)
                continue;

            text = _checkoutAttributeParser.ParseValues(checkoutAttributesXml, ca.Id).FirstOrDefault();
            if (text != null)
            {
                var enteredValues = text;
                if (enteredValues != null && enteredValues.Count() > 0)
                {
                    enteredText = enteredValues;
                    enteredTextLength = string.IsNullOrEmpty(enteredText) ? 0 : enteredText.Length;

                    if (ca.ValidationMaxLength.Value < enteredTextLength)
                    {
                        warnings.Add(string.Format(await _localizationService.GetResourceAsync("ShoppingCart.TextboxMaximumLength"),
                            await _localizationService.GetLocalizedAsync(ca, a => a.Name), ca.ValidationMaxLength.Value));
                    }
                }
            }
        }

        return warnings;
    }

    /// <summary>
    /// Validates shopping cart item
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="shoppingCartType">Shopping cart type</param>
    /// <param name="product">Product</param>
    /// <param name="storeId">Store identifier</param>
    /// <param name="attributesXml">Attributes in XML format</param>
    /// <param name="customerEnteredPrice">Customer entered price</param>
    /// <param name="rentalStartDate">Rental start date</param>
    /// <param name="rentalEndDate">Rental end date</param>
    /// <param name="quantity">Quantity</param>
    /// <param name="addRequiredProducts">Whether to add required products</param>
    /// <param name="shoppingCartItemId">Shopping cart identifier; pass 0 if it's a new item</param>
    /// <param name="getStandardWarnings">A value indicating whether we should validate a product for standard properties</param>
    /// <param name="getAttributesWarnings">A value indicating whether we should validate product attributes</param>
    /// <param name="getGiftCardWarnings">A value indicating whether we should validate gift card properties</param>
    /// <param name="getRequiredProductWarnings">A value indicating whether we should validate required products (products which require other products to be added to the cart)</param>
    /// <param name="getRentalWarnings">A value indicating whether we should validate rental properties</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the warnings
    /// </returns>
    public override async Task<IList<string>> GetShoppingCartItemWarningsAsync(Customer customer, ShoppingCartType shoppingCartType,
        Product product, int storeId,
        string attributesXml, decimal customerEnteredPrice,
        DateTime? rentalStartDate = null, DateTime? rentalEndDate = null,
        int quantity = 1, bool addRequiredProducts = true, int shoppingCartItemId = 0,
        bool getStandardWarnings = true, bool getAttributesWarnings = true,
        bool getGiftCardWarnings = true, bool getRequiredProductWarnings = true,
        bool getRentalWarnings = true)
    {
        ArgumentNullException.ThrowIfNull(product);

        var warnings = new List<string>();

        int totalNumberofNightSpan = 0;
        if (rentalStartDate.HasValue && rentalEndDate.HasValue)
            totalNumberofNightSpan = (int)(rentalEndDate.Value - rentalStartDate.Value).TotalDays;

        if (shoppingCartItemId != 0)
            warnings.AddRange(await GetShoppingCartItemAvailabilityWarnings(product, quantity, shoppingCartItemId));

        //standard properties
        if (getStandardWarnings)
            warnings.AddRange(await GetStandardWarningsAsync(customer, shoppingCartType, product, attributesXml, customerEnteredPrice, quantity, shoppingCartItemId, storeId));

        //selected attributes
        if (getAttributesWarnings)
            warnings.AddRange(await GetShoppingCartItemAttributeWarningsAsync(customer, shoppingCartType, product, quantity, attributesXml, false, false, false, shoppingCartItemId));

        //gift cards
        if (getGiftCardWarnings)
            warnings.AddRange(await GetShoppingCartItemGiftCardWarningsAsync(shoppingCartType, product, attributesXml));

        //required products
        if (getRequiredProductWarnings)
            warnings.AddRange(await GetRequiredProductWarningsAsync(customer, shoppingCartType, product, storeId, quantity, addRequiredProducts, shoppingCartItemId));

        //rental products
        if (getRentalWarnings)
            warnings.AddRange(await GetRentalProductWarningsAsync(product, rentalStartDate, rentalEndDate));

        //plugin-specific purchase limits
        if (getStandardWarnings)
        {
            var isAccommodation = _apolloCoreService.IsAccommodation(product) ||
                                  _apolloCoreService.IsCalendarRental(product) ||
                                  _apolloCoreService.IsReservationSite(product);
            var cartLineCountForProduct = 0;

            if (isAccommodation)
            {
                var cart = await GetShoppingCartAsync(customer, shoppingCartType, storeId: storeId);
                cartLineCountForProduct = cart.Count(item => item.ProductId == product.Id);

                if (shoppingCartItemId == 0)
                    cartLineCountForProduct++;
            }

            foreach (var validator in _purchaseLimitValidators)
                warnings.AddRange(await validator.GetWarningsAsync(customer, product, quantity,
                    isAccommodation, cartLineCountForProduct));
        }

        return warnings;
    }

    public async Task<IList<string>> GetShoppingCartItemAvailabilityWarnings(Product product, int quantity, int shoppingCartItemId)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (shoppingCartItemId == 0)
            throw new ArgumentNullException("Invalid Shopping Cart");

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        var cart = await GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, storeId: store.Id);

        var addToCartWarnings = new List<string>();

        string stockRemaining = string.Empty;

        ProductAvailability? aa = null;

        var productOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
        if (productOrderMappings != null && productOrderMappings.Count() > 0)
        {
            foreach (var aom in productOrderMappings)
            {
                aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(aom.ProductAvailabilityId);
                if (aa != null)
                {
                    int totalRemaining = 0;
                    if (!string.IsNullOrEmpty(stockRemaining))
                        stockRemaining = " (Only " + aa.Remaining.ToString() + " Available)";

                    if (aa.Remaining < 1 || quantity < 0)
                    {
                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.OutOfStock.InvalidQuantity"));
                        if (!addToCartWarnings.Contains(warning))
                            addToCartWarnings.Add(warning);
                    }
                    else if (aa.Status == (int)ProductAvailabilityStatus.Closed ||                        
                            (_apolloCoreSettings.BeforeEndBookings && aa.EndDate.Date.AddDays(-1) <= DateTime.Now.Date) ||
                            (!_apolloCoreSettings.BeforeEndBookings && aa.RelatedDate.Date < DateTime.Now.Date))
                    {
                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.Closed"));
                        if (!addToCartWarnings.Contains(warning))
                            addToCartWarnings.Add(warning);
                    }
                    else if (aa.Status == (int)ProductAvailabilityStatus.Booked)
                    {
                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.Booked"));
                        if (!addToCartWarnings.Contains(warning))
                            addToCartWarnings.Add(warning);
                    }
                    else if (aa.Status == (int)ProductAvailabilityStatus.NotAvailable)
                    {
                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.OutOfStock.NotAvailable"));
                        if (!addToCartWarnings.Contains(warning))
                            addToCartWarnings.Add(warning);
                    }
                    else if (aa.Status == (int)ProductAvailabilityStatus.Available)
                    {
                        if (apolloCoreService.IsAccommodation(product) ||
                            _apolloCoreService.IsCalendarRental(product) ||
                            _apolloCoreService.IsReservationSite(product))
                        {
                            bool updateCart = false;
                            string? currentUrl = _httpContextAccessor.HttpContext?.Request?.Path.Value;
                            if (!string.IsNullOrEmpty(currentUrl) && currentUrl.Contains("addaccommodationproductstocart"))
                                updateCart = true;

                            totalRemaining = _productOrderMappingService.GetTotalRemainingForProductAvailabilityId(aa.Id, shoppingCartItemId: shoppingCartItemId);

                            stockRemaining = $" (Only {totalRemaining} Available)";

                            if (quantity > totalRemaining)
                            {
                                var warning = string.Format(
                                    await _localizationService.GetResourceAsync(
                                        "Plugin.Apollo.Core.AvailabilityStatus.OutOfStock.ExcessRequest"),
                                    stockRemaining);

                                if (!addToCartWarnings.Contains(warning))
                                    addToCartWarnings.Add(warning);
                            }

                            //totalRemaining = _productOrderMappingService.GetTotalRemainingForProductAvailabilityId(aa.Id);
                            //stockRemaining = " (Only " + totalRemaining.ToString() + " Available)";

                            //var currentTotalQty = cart.Where(x => x.Id != shoppingCartItemId && product.Id == x.ProductId).Select(x => x.Quantity).Sum();
                            //var newTotalQty = currentTotalQty + quantity;
                            //var currentShoppingCartItem = cart.Where(x => x.Id == shoppingCartItemId).FirstOrDefault();

                            //if (quantity > totalRemaining)
                            //{
                            //    var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.OutOfStock.ExcessRequest"), stockRemaining);
                            //    addToCartWarnings.Add(warning);
                            //    if (!addToCartWarnings.Contains(warning))
                            //        addToCartWarnings.Add(warning);
                            //}
                            //else if (newTotalQty > totalRemaining)
                            //{
                            //    if (updateCart)
                            //    {
                            //        stockRemaining = " (Only " + (totalRemaining - currentTotalQty).ToString() + " Available)";
                            //        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.OutOfStock.ExcessRequest"), stockRemaining);
                            //        if (!addToCartWarnings.Contains(warning))
                            //            addToCartWarnings.Add(warning);
                            //    }
                            //    else if (currentShoppingCartItem != null)
                            //    {
                            //        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.OutOfStock.ExcessRequest"), stockRemaining);
                            //        if (!addToCartWarnings.Contains(warning))
                            //            addToCartWarnings.Add(warning);
                            //    }
                            //}
                        }
                    }
                }
            }

            var firstProductOrderMapping = productOrderMappings.FirstOrDefault();
            if (firstProductOrderMapping != null)
            {
                aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(firstProductOrderMapping.ProductAvailabilityId);
                if (aa != null)
                {
                    if (aa.Status == (int)ProductAvailabilityStatus.Available)
                    {
                        if (apolloCoreService.IsBooking(product) ||
                            apolloCoreService.IsRental(product) ||
                            apolloCoreService.IsAppointment(product) ||
                            apolloCoreService.IsAppointmentEvent(product) ||
                            apolloCoreService.IsOptionBooking(product) ||
                            apolloCoreService.IsGeneralEvent(product))
                        {
                            int totalQuantity = 0;
                            int totalInCartRemaining = 0;

                            stockRemaining = " (Only " + aa.Remaining.ToString() + " Available)";

                            (totalQuantity, totalInCartRemaining) = await _productOrderMappingService.GetTotalsForProductAvailabilityIdAsync(cart, aa.Id);

                            stockRemaining = $" (Only {totalInCartRemaining} Available)";

                            if (totalQuantity > totalInCartRemaining)
                            {
                                stockRemaining = $" (Only {totalInCartRemaining} available " +
                                                 $"and {totalQuantity} in the cart)";

                                var warning = string.Format(
                                    await _localizationService.GetResourceAsync(
                                        "Plugin.Apollo.Core.AvailabilityStatus.OutOfStock.ExcessRequest"),
                                    stockRemaining);

                                if (!addToCartWarnings.Contains(warning))
                                    addToCartWarnings.Add(warning);

                                return addToCartWarnings;
                            }
                        }
                    }
                }
            }
        }

        return addToCartWarnings;
    }

    #endregion

    #region Shopping Cart

    /// <summary>
    /// Delete shopping cart item
    /// </summary>
    /// <param name="shoppingCartItem">Shopping cart item</param>
    /// <param name="resetCheckoutData">A value indicating whether to reset checkout data</param>
    /// <param name="ensureOnlyActiveCheckoutAttributes">A value indicating whether to ensure that only active checkout attributes are attached to the current customer</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task DeleteShoppingCartItemAsync(ShoppingCartItem shoppingCartItem, bool resetCheckoutData = true,
        bool ensureOnlyActiveCheckoutAttributes = false)
    {
        ArgumentNullException.ThrowIfNull(shoppingCartItem);

        // Delete any Accommodation Order Mappings 
        await _productOrderMappingService.DeleteProductOrderMappingsAsync(shoppingCartItem.Id);

        await base.DeleteShoppingCartItemAsync(shoppingCartItem, resetCheckoutData, ensureOnlyActiveCheckoutAttributes);
    }

    /// <summary>
    /// Clear shopping cart
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="storeId">Store ID</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task ClearShoppingCartAsync(Customer customer, int storeId)
    {
        ArgumentNullException.ThrowIfNull(customer);

        var cart = await GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, storeId);

        // Delete any Accommodation Order Mappings 
        foreach (var cartItem in cart)
            await _productOrderMappingService.DeleteProductOrderMappingsAsync(cartItem.Id);

        await base.ClearShoppingCartAsync(customer, storeId);
    }

    /// <summary>
    /// Deletes expired shopping cart items
    /// </summary>
    /// <param name="olderThanUtc">Older than date and time</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the number of deleted items
    /// </returns>
    public override async Task<int> DeleteExpiredShoppingCartItemsAsync(DateTime olderThanUtc)
    {
        var query = from sci in _sciRepository.Table
                    where sci.UpdatedOnUtc < olderThanUtc
                    select sci;

        var cartItems = await query.ToListAsync();

        foreach (var cartItem in cartItems)
            // Delete any Accommodation Order Mappings 
            await _productOrderMappingService.DeleteProductOrderMappingsAsync(cartItem.Id);

        return await base.DeleteExpiredShoppingCartItemsAsync(olderThanUtc);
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
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the warnings
    /// </returns>
    public override async Task<IList<string>> UpdateShoppingCartItemAsync(Customer customer,
        int shoppingCartItemId, string attributesXml,
        decimal customerEnteredPrice,
        DateTime? rentalStartDate = null, DateTime? rentalEndDate = null,
        int quantity = 1, bool resetCheckoutData = true)
    {
        ArgumentNullException.ThrowIfNull(customer);

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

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

            if (!apolloCoreService.IsApolloProduct(product))
            {
                //check warnings before update
                warnings.AddRange(await GetShoppingCartItemWarningsAsync(customer, shoppingCartItem.ShoppingCartType,
                    product, shoppingCartItem.StoreId,
                    attributesXml, customerEnteredPrice,
                    rentalStartDate, rentalEndDate, quantity, false, shoppingCartItemId));
                if (warnings.Any())
                    return warnings;
            }

            //if everything is OK, then update a shopping cart item
            shoppingCartItem.Quantity = quantity;
            shoppingCartItem.AttributesXml = attributesXml;
            shoppingCartItem.CustomerEnteredPrice = customerEnteredPrice;
            shoppingCartItem.RentalStartDateUtc = rentalStartDate;
            shoppingCartItem.RentalEndDateUtc = rentalEndDate;
            shoppingCartItem.UpdatedOnUtc = DateTime.UtcNow;

            await _sciRepository.UpdateAsync(shoppingCartItem);

            //check warnings
            warnings.AddRange(await GetShoppingCartItemWarningsAsync(customer, shoppingCartItem.ShoppingCartType,
                product, shoppingCartItem.StoreId,
                attributesXml, customerEnteredPrice,
                rentalStartDate, rentalEndDate, quantity, false, shoppingCartItemId));
            if (warnings.Any())
                return warnings;

            if (apolloCoreService.IsApolloProduct(product))
            {
                //check warnings after update
                warnings.AddRange(await GetShoppingCartItemWarningsAsync(customer, shoppingCartItem.ShoppingCartType,
                    product, shoppingCartItem.StoreId,
                    attributesXml, customerEnteredPrice,
                    rentalStartDate, rentalEndDate, quantity, false, shoppingCartItemId));
                if (warnings.Any())
                    return warnings;
            }
        }
        else
        {
            //check warnings for required products
            warnings.AddRange(await GetRequiredProductWarningsAsync(customer, shoppingCartItem.ShoppingCartType,
                product, shoppingCartItem.StoreId, quantity, false, shoppingCartItemId));
            if (warnings.Any())
                return warnings;

            //delete a shopping cart item
            await DeleteShoppingCartItemAsync(shoppingCartItem, resetCheckoutData, true);
        }

        return warnings;
    }

    /// <summary>
    /// Migrate shopping cart
    /// </summary>
    /// <param name="fromCustomer">From customer</param>
    /// <param name="toCustomer">To customer</param>
    /// <param name="includeCouponCodes">A value indicating whether to coupon codes (discount and gift card) should be also re-applied</param>
    public async override Task MigrateShoppingCartAsync(Customer fromCustomer, Customer toCustomer, bool includeCouponCodes)
    {

        ArgumentNullException.ThrowIfNull(fromCustomer);
        ArgumentNullException.ThrowIfNull(toCustomer);

        var store = await _storeContext.GetCurrentStoreAsync();

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        if (fromCustomer.Id == toCustomer.Id)
            return; //the same customer

        //shopping cart items
        var fromCart = await GetShoppingCartAsync(fromCustomer);

        for (var i = 0; i < fromCart.Count; i++)
        {
            var sci = fromCart[i];
            var product = await _productService.GetProductByIdAsync(sci.ProductId);

            if (apolloCoreService.IsAccommodationOptions(product) ||
                apolloCoreService.IsAppointment(product) || 
                apolloCoreService.IsAppointmentEvent(product) ||
                apolloCoreService.IsOptionBooking(product) ||
                apolloCoreService.IsGeneralEvent(product))
            {
                sci.CustomerId = toCustomer.Id;
                await _sciRepository.UpdateAsync(sci);
            }
            else if (apolloCoreService.IsAccommodation(product) || 
                     apolloCoreService.IsCalendarRental(product) || 
                     apolloCoreService.IsReservationSite(product))
            {
                // For Accommodation check for same Product already in the cart 
                var currentCartItem = (await GetShoppingCartAsync(toCustomer, sci.ShoppingCartType, sci.StoreId, sci.ProductId)).FirstOrDefault();
                if (currentCartItem == null)
                {
                    // Only add Product not already in the cart 

                    await AddToCartAsync(toCustomer, product, sci.ShoppingCartType, sci.StoreId,
                        sci.AttributesXml, sci.CustomerEnteredPrice,
                        sci.RentalStartDateUtc, sci.RentalEndDateUtc, sci.Quantity, false);

                    var cart = await GetShoppingCartAsync(toCustomer, sci.ShoppingCartType, sci.StoreId);
                    if (cart != null)
                    {
                        var newShoppingCartItem = await FindShoppingCartItemInTheCartAsync(cart,
                            sci.ShoppingCartType, product, sci.AttributesXml, sci.CustomerEnteredPrice,
                            sci.RentalStartDateUtc, sci.RentalEndDateUtc);

                        if (newShoppingCartItem != null)
                        {
                            // Update Accommodation Order Mappings

                            var productOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(fromCart[i].Id);
                            if (productOrderMappings != null && productOrderMappings.Count != 0)
                            {
                                foreach (var aom in productOrderMappings)
                                {
                                    aom.ShoppingCartItemId = newShoppingCartItem.Id;
                                    await _productOrderMappingService.UpdateProductOrderMappingAsync(aom);
                                }
                            }
                        }
                    }
                }
                else
                {
                    // Product not added Delete any Accommodation Order Mappings 
                    var productOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(fromCart[i].Id);
                    if (productOrderMappings != null && productOrderMappings.Count != 0)
                    {
                        foreach (var aom in productOrderMappings)
                        {
                            await _productOrderMappingService.DeleteProductOrderMappingAsync(aom);
                        }
                    }
                }
            }
            else if (apolloCoreService.IsBooking(product) ||
                     apolloCoreService.IsRental(product))
            {
                var cart = await GetShoppingCartAsync(toCustomer, sci.ShoppingCartType, sci.StoreId);
                // For Accommodation check for same Product allready in the cart 
                var currentCartItem = await FindShoppingCartItemInTheCartAsync(cart,
                    sci.ShoppingCartType, product, sci.AttributesXml, sci.CustomerEnteredPrice,
                    sci.RentalStartDateUtc, sci.RentalEndDateUtc);
                if (currentCartItem == null)
                {
                    // Only add Product not allready in the cart 

                    await AddToCartAsync(toCustomer, product, sci.ShoppingCartType, sci.StoreId,
                        sci.AttributesXml, sci.CustomerEnteredPrice,
                        sci.RentalStartDateUtc, sci.RentalEndDateUtc, sci.Quantity, false);

                    cart = await GetShoppingCartAsync(toCustomer, sci.ShoppingCartType, sci.StoreId);
                    var newShoppingCartItem = await FindShoppingCartItemInTheCartAsync(cart,
                        sci.ShoppingCartType, product, sci.AttributesXml, sci.CustomerEnteredPrice,
                        sci.RentalStartDateUtc, sci.RentalEndDateUtc);

                    if (newShoppingCartItem != null)
                    {
                        // Update Accommodation Order Mappings

                        var productOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(fromCart[i].Id);
                        if (productOrderMappings != null && productOrderMappings.Count != 0)
                        {
                            foreach (var aom in productOrderMappings)
                            {
                                aom.ShoppingCartItemId = newShoppingCartItem.Id;
                                await _productOrderMappingService.UpdateProductOrderMappingAsync(aom);
                            }
                        }
                    }

                }
                else
                {
                    // Product not added Delete any Accommodation Order Mappings 
                    var productOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(fromCart[i].Id);
                    if (productOrderMappings != null && productOrderMappings.Count != 0)
                    {
                        foreach (var aom in productOrderMappings)
                        {
                            await _productOrderMappingService.DeleteProductOrderMappingAsync(aom);
                        }
                    }
                }
            }
            else
            {
                // Not Accommodation Product
                await AddToCartAsync(toCustomer, product, sci.ShoppingCartType, sci.StoreId,
                    sci.AttributesXml, sci.CustomerEnteredPrice,
                    sci.RentalStartDateUtc, sci.RentalEndDateUtc, sci.Quantity, false);
            }
        }

        for (var i = 0; i < fromCart.Count; i++)
        {
            var sci = fromCart[i];
            if (!(await apolloCoreService.IsAccommodationOptionsAsync(sci.ProductId) ||
                  await apolloCoreService.IsAppointmentAsync(sci.ProductId) ||
                  await apolloCoreService.IsAppointmentEventAsync(sci.ProductId) ||
                  await apolloCoreService.IsOptionBookingAsync(sci.ProductId) ||
                  await apolloCoreService.IsRentalAsync(sci.ProductId) ||
                  await apolloCoreService.IsGeneralEventAsync(sci.ProductId)))
                await DeleteShoppingCartItemAsync(sci);
        }

        //copy discount and gift card coupon codes
        if (includeCouponCodes)
        {
            //discount
            foreach (var code in await _customerService.ParseAppliedDiscountCouponCodesAsync(fromCustomer))
                await _customerService.ApplyDiscountCouponCodeAsync(toCustomer, code);

            //gift card
            foreach (var code in await _customerService.ParseAppliedGiftCardCouponCodesAsync(fromCustomer))
                await _customerService.ApplyGiftCardCouponCodeAsync(toCustomer, code);

            //save customer
            await _customerService.UpdateCustomerAsync(toCustomer);
        }

        //move selected checkout attributes
        var checkoutAttributesXml = await _genericAttributeService.GetAttributeAsync<string>(fromCustomer, NopCustomerDefaults.CheckoutAttributes, store.Id);
        await _genericAttributeService.SaveAttributeAsync(toCustomer, NopCustomerDefaults.CheckoutAttributes, checkoutAttributesXml, store.Id);

        if (fromCustomer.AffiliateId != 0)
        {
            var affiliatesPreserveOriginal = await _settingService.GetSettingByKeyAsync<bool>("Affiliates.PreserveOriginal", false);
            toCustomer = await _customerService.GetCustomerByIdAsync(toCustomer.Id);
            if (!affiliatesPreserveOriginal || toCustomer.AffiliateId == 0)
            {
                toCustomer.AffiliateId = fromCustomer.AffiliateId;
                await _customerService.UpdateCustomerAsync(toCustomer);
            }
        }
    }

    #endregion

    #region Prices

    /// <summary>
    /// Gets the shopping cart unit price (one item)
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="customer">Customer</param>
    /// <param name="shoppingCartType">Shopping cart type</param>
    /// <param name="quantity">Quantity</param>
    /// <param name="attributesXml">Product attributes (XML format)</param>
    /// <param name="customerEnteredPrice">Customer entered price (if specified)</param>
    /// <param name="rentalStartDate">Rental start date (null for not rental products)</param>
    /// <param name="rentalEndDate">Rental end date (null for not rental products)</param>
    /// <param name="includeDiscounts">A value indicating whether include discounts or not for price computation</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the shopping cart unit price (one item). Applied discount amount. Applied discounts
    /// </returns>
    public override async Task<(decimal unitPrice, decimal discountAmount, List<Discount> appliedDiscounts)> GetUnitPriceAsync(Product product,
        Customer customer,
        Store store,
        ShoppingCartType shoppingCartType,
        int quantity,
        string attributesXml,
        decimal customerEnteredPrice,
        DateTime? rentalStartDate, DateTime? rentalEndDate,
        bool includeDiscounts)
    {
        ArgumentNullException.ThrowIfNull(product);

        ArgumentNullException.ThrowIfNull(customer);

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        var discountAmount = decimal.Zero;
        var appliedDiscounts = new List<Discount>();

        decimal finalPrice = 0;

        if (rentalStartDate.HasValue && rentalEndDate.HasValue)
            _productAvailabilityService.GetAppointmentProductOptionsPrice(product.Id, rentalStartDate.Value, rentalEndDate.Value, out finalPrice);

        var combination = await _productAttributeParser.FindProductAttributeCombinationAsync(product, attributesXml);
        if (combination?.OverriddenPrice.HasValue ?? false)
        {
            (_, finalPrice, discountAmount, appliedDiscounts) = await _priceCalculationService.GetFinalPriceAsync(product,
                    customer,
                    store,
                    combination.OverriddenPrice.Value,
                    decimal.Zero,
                    includeDiscounts,
                    quantity,
                    product.IsRental ? rentalStartDate : null,
                    product.IsRental ? rentalEndDate : null);
        }
        else
        {
            //summarize price of all attributes
            var attributesTotalPrice = decimal.Zero;
            var attributeValues = await _productAttributeParser.ParseProductAttributeValuesAsync(attributesXml);
            if (attributeValues != null)
            {
                foreach (var attributeValue in attributeValues)
                {
                    attributesTotalPrice += await _priceCalculationService.GetProductAttributeValuePriceAdjustmentAsync(product,
                        attributeValue,
                        customer,
                        store,
                        product.CustomerEntersPrice ? (decimal?)customerEnteredPrice : null,
                        quantity);
                }
            }

            //get price of a product (with previously calculated price of all attributes)
            if (product.CustomerEntersPrice)
            {
                finalPrice = customerEnteredPrice;
            }
            else if (customerEnteredPrice != 0 && (apolloCoreService.IsAccommodation(product) || apolloCoreService.IsReservationSite(product)))
            {
                finalPrice = customerEnteredPrice + (attributesTotalPrice * quantity);
                (_, finalPrice, discountAmount, appliedDiscounts) = await _priceCalculationService.GetFinalPriceAsync(product,
                        customer,
                        store,
                        finalPrice,
                        decimal.Zero,
                        includeDiscounts,
                        1, null, null);
            }
            else if (product.IsRental && apolloCoreService.IsCalendarRental(product))
            {
                (_, finalPrice, discountAmount, appliedDiscounts) = await _priceCalculationService.GetFinalPriceAsync(product,
                    customer,
                    store,
                    attributesTotalPrice,
                    includeDiscounts,
                    1, null, null);

                finalPrice -= product.Price;

            }
            else if (apolloCoreService.IsAccommodationOptions(product))
            {
                finalPrice = (finalPrice + attributesTotalPrice) * quantity;
                (_, finalPrice, discountAmount, appliedDiscounts) = await _priceCalculationService.GetFinalPriceAsync(product,
                        customer,
                        store,
                        finalPrice,
                        decimal.Zero,
                        includeDiscounts,
                        1, null, null);
            }
            else if (apolloCoreService.IsBooking(product) && customerEnteredPrice != 0)
            {
                finalPrice = customerEnteredPrice;
                (_, finalPrice, discountAmount, appliedDiscounts) = await _priceCalculationService.GetFinalPriceAsync(product,
                        customer,
                        store,
                        finalPrice,
                        attributesTotalPrice,
                        includeDiscounts,
                        1, null, null);
            }
            else if (customerEnteredPrice != 0 &&
                (apolloCoreService.IsAppointment(product) ||
                 apolloCoreService.IsAppointmentEvent(product) ||
                 apolloCoreService.IsOptionBooking(product) ||
                 apolloCoreService.IsGeneralEvent(product)))
            {
                finalPrice = customerEnteredPrice + attributesTotalPrice;
                (_, finalPrice, discountAmount, appliedDiscounts) = await _priceCalculationService.GetFinalPriceAsync(product,
                        customer,
                        store,
                        finalPrice,
                        decimal.Zero,
                        includeDiscounts,
                        1, null, null);
            }
            else 
            {
                int qty;
                if (_shoppingCartSettings.GroupTierPricesForDistinctShoppingCartItems)
                {
                    //the same products with distinct product attributes could be stored as distinct "ShoppingCartItem" records
                    //so let's find how many of the current products are in the cart                        
                    qty = (await GetShoppingCartAsync(customer, shoppingCartType: shoppingCartType, productId: product.Id)).Sum(x => x.Quantity);

                    if (qty == 0)
                    {
                        qty = quantity;
                    }
                }
                else
                {
                    qty = quantity;
                }

                (_, finalPrice, discountAmount, appliedDiscounts) = await _priceCalculationService.GetFinalPriceAsync(product,
                    customer,
                    store,
                    attributesTotalPrice,
                    includeDiscounts,
                    qty,
                    rentalStartDate,
                    rentalEndDate);
            }
        }

        //rounding
        if (_shoppingCartSettings.RoundPricesDuringCalculation)
            finalPrice = await _priceCalculationService.RoundPriceAsync(finalPrice);

        return (finalPrice, discountAmount, appliedDiscounts);
    }

    #region Accomodation extra routines 

    /// <summary>
    /// Gets the shopping cart item sub total
    /// </summary>
    /// <param name="shoppingCartItem">The shopping cart item</param>
    /// <param name="includeDiscounts">A value indicating whether include discounts or not for price computation</param>
    /// <returns>Shopping cart item sub total. Applied discount amount. Applied discounts. Maximum discounted qty. Return not nullable value if discount cannot be applied to ALL items</returns>
    public override async Task<(decimal subTotal, decimal discountAmount, List<Discount> appliedDiscounts, int? maximumDiscountQty)> GetSubTotalAsync(ShoppingCartItem shoppingCartItem,
        bool includeDiscounts)
    {
        ArgumentNullException.ThrowIfNull(shoppingCartItem);

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        decimal subTotal;
        int? maximumDiscountQty = null;

        //unit price
        var (unitPrice, discountAmount, appliedDiscounts) = await GetUnitPriceAsync(shoppingCartItem, includeDiscounts);

        //discount
        if (appliedDiscounts.Any())
        {
            //we can properly use "MaximumDiscountedQuantity" property only for one discount (not cumulative ones)
            Discount? oneAndOnlyDiscount = null;
            if (appliedDiscounts.Count == 1)
                oneAndOnlyDiscount = appliedDiscounts.First();

            if ((oneAndOnlyDiscount?.MaximumDiscountedQuantity.HasValue ?? false) &&
                shoppingCartItem.Quantity > oneAndOnlyDiscount.MaximumDiscountedQuantity.Value)
            {
                maximumDiscountQty = oneAndOnlyDiscount.MaximumDiscountedQuantity.Value;
                //we cannot apply discount for all shopping cart items
                var discountedQuantity = oneAndOnlyDiscount.MaximumDiscountedQuantity.Value;
                var discountedSubTotal = unitPrice * discountedQuantity;
                discountAmount *= discountedQuantity;

                var notDiscountedQuantity = shoppingCartItem.Quantity - discountedQuantity;
                var notDiscountedUnitPrice = (await GetUnitPriceAsync(shoppingCartItem, false)).unitPrice;
                var notDiscountedSubTotal = notDiscountedUnitPrice * notDiscountedQuantity;

                subTotal = discountedSubTotal + notDiscountedSubTotal;
            }
            else
            {
                //discount is applied to all items (quantity)
                //calculate discount amount for all items
                discountAmount *= shoppingCartItem.Quantity;

                subTotal = unitPrice * shoppingCartItem.Quantity;
            }
        }
        else if (await apolloCoreService.IsAccommodationAsync(shoppingCartItem.ProductId) ||
                 await apolloCoreService.IsCalendarRentalAsync(shoppingCartItem.ProductId) ||
                 await apolloCoreService.IsReservationSiteAsync(shoppingCartItem.ProductId))
        {
            subTotal = unitPrice;
        }
        else if (await apolloCoreService.IsAccommodationOptionsAsync(shoppingCartItem.ProductId))
        {
            subTotal = unitPrice;
        }
        else
        {
            subTotal = unitPrice * shoppingCartItem.Quantity;
        }

        return (subTotal, discountAmount, appliedDiscounts, maximumDiscountQty);
    }

    #endregion

    #endregion

}
