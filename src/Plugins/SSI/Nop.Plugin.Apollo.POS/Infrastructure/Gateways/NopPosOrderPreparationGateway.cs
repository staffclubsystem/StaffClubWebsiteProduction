using System.Globalization;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Tax;
using Nop.Core.Events;
using Nop.Services.Affiliates;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;

using Nop.Plugin.Apollo.POS.Application;
using Nop.Plugin.Apollo.POS.Application.Gateways;
using Nop.Plugin.Apollo.POS.Settings;

namespace Nop.Plugin.Apollo.POS.Infrastructure.Gateways
{
    /// <summary>
    /// Adapts nopCommerce checkout, cart, tax, and shipping services to the POS order-preparation boundary.
    /// </summary>
    public partial class NopPosOrderPreparationGateway : IPosOrderPreparationGateway
    {
        #region Fields

        protected readonly CurrencySettings _currencySettings;
        protected readonly IAddressService _addressService;
        protected readonly IAffiliateService _affiliateService;
        protected readonly ICheckoutAttributeFormatter _checkoutAttributeFormatter;
        protected readonly ICountryService _countryService;
        protected readonly ICurrencyService _currencyService;
        protected readonly ICustomerActivityService _customerActivityService;
        protected readonly ICustomerService _customerService;
        protected readonly ICustomNumberFormatter _customNumberFormatter;
        protected readonly IDiscountService _discountService;
        protected readonly IEventPublisher _eventPublisher;
        protected readonly IGenericAttributeService _genericAttributeService;
        protected readonly IGiftCardService _giftCardService;
        protected readonly ILanguageService _languageService;
        protected readonly ILocalizationService _localizationService;
        protected readonly ILogger _logger;
        protected readonly IOrderService _orderService;
        protected readonly IOrderTotalCalculationService _orderTotalCalculationService;
        protected readonly IPaymentService _paymentService;
        protected readonly IPosPaymentOrderGateway _posPaymentOrderGateway;
        protected readonly IPosPaymentProcessorGateway _posPaymentProcessorGateway;
        protected readonly IPdfService _pdfService;
        protected readonly IPriceCalculationService _priceCalculationService;
        protected readonly IPriceFormatter _priceFormatter;
        protected readonly IProductAttributeFormatter _productAttributeFormatter;
        protected readonly IProductAttributeParser _productAttributeParser;
        protected readonly IProductService _productService;
        protected readonly IReturnRequestService _returnRequestService;
        protected readonly IRewardPointService _rewardPointService;
        protected readonly IShipmentService _shipmentService;
        protected readonly IShippingService _shippingService;
        protected readonly IShoppingCartService _shoppingCartService;
        protected readonly IStateProvinceService _stateProvinceService;
        protected readonly IStaticCacheManager _staticCacheManager;
        protected readonly IStoreMappingService _storeMappingService;
        protected readonly IStoreService _storeService;
        protected readonly ITaxService _taxService;
        protected readonly IVendorService _vendorService;
        protected readonly IWebHelper _webHelper;
        protected readonly IWorkContext _workContext;
        protected readonly IWorkflowMessageService _workflowMessageService;
        protected readonly LocalizationSettings _localizationSettings;
        protected readonly OrderSettings _orderSettings;
        protected readonly PaymentSettings _paymentSettings;
        protected readonly RewardPointsSettings _rewardPointsSettings;
        protected readonly ShippingSettings _shippingSettings;
        protected readonly IOrderProcessingService _orderProcessingService;
        protected readonly TaxSettings _taxSettings;
        protected readonly ApolloPOSSettings _apolloPOSSettings;

        #endregion

        #region Ctor

        public NopPosOrderPreparationGateway(CurrencySettings currencySettings,
            IAddressService addressService,
            IAffiliateService affiliateService,
            ICheckoutAttributeFormatter checkoutAttributeFormatter,
            ICountryService countryService,
            ICurrencyService currencyService,
            ICustomerActivityService customerActivityService,
            ICustomerService customerService,
            ICustomNumberFormatter customNumberFormatter,
            IDiscountService discountService,
            IEventPublisher eventPublisher,
            IGenericAttributeService genericAttributeService,
            IGiftCardService giftCardService,
            ILanguageService languageService,
            ILocalizationService localizationService,
            ILogger logger,
            IOrderService orderService,
            IOrderTotalCalculationService orderTotalCalculationService,
            IPaymentService paymentService,
            IPosPaymentOrderGateway posPaymentOrderGateway,
            IPosPaymentProcessorGateway posPaymentProcessorGateway,
            IPdfService pdfService,
            IPriceCalculationService priceCalculationService,
            IPriceFormatter priceFormatter,
            IProductAttributeFormatter productAttributeFormatter,
            IProductAttributeParser productAttributeParser,
            IProductService productService,
            IReturnRequestService returnRequestService,
            IRewardPointService rewardPointService,
            IShipmentService shipmentService,
            IShippingService shippingService,
            IShoppingCartService shoppingCartService,
            IStateProvinceService stateProvinceService,
            IStaticCacheManager staticCacheManager,
            IStoreMappingService storeMappingService,
            IStoreService storeService,
            ITaxService taxService,
            IVendorService vendorService,
            IWebHelper webHelper,
            IWorkContext workContext,
            IWorkflowMessageService workflowMessageService,
            LocalizationSettings localizationSettings,
            OrderSettings orderSettings,
            PaymentSettings paymentSettings,
            RewardPointsSettings rewardPointsSettings,
            ShippingSettings shippingSettings,
            TaxSettings taxSettings,
            IOrderProcessingService orderProcessingService,
            ApolloPOSSettings apolloPOSSettings)
        {
            _currencySettings = currencySettings;
            _addressService = addressService;
            _affiliateService = affiliateService;
            _checkoutAttributeFormatter = checkoutAttributeFormatter;
            _countryService = countryService;
            _currencyService = currencyService;
            _customerActivityService = customerActivityService;
            _customerService = customerService;
            _customNumberFormatter = customNumberFormatter;
            _discountService = discountService;
            _eventPublisher = eventPublisher;
            _genericAttributeService = genericAttributeService;
            _giftCardService = giftCardService;
            _languageService = languageService;
            _localizationService = localizationService;
            _logger = logger;
            _orderService = orderService;
            _orderTotalCalculationService = orderTotalCalculationService;
            _paymentService = paymentService;
            _posPaymentOrderGateway = posPaymentOrderGateway;
            _posPaymentProcessorGateway = posPaymentProcessorGateway;
            _pdfService = pdfService;
            _priceCalculationService = priceCalculationService;
            _priceFormatter = priceFormatter;
            _productAttributeFormatter = productAttributeFormatter;
            _productAttributeParser = productAttributeParser;
            _productService = productService;
            _returnRequestService = returnRequestService;
            _rewardPointService = rewardPointService;
            _shipmentService = shipmentService;
            _shippingService = shippingService;
            _shoppingCartService = shoppingCartService;
            _stateProvinceService = stateProvinceService;
            _staticCacheManager = staticCacheManager;
            _storeMappingService = storeMappingService;
            _storeService = storeService;
            _taxService = taxService;
            _vendorService = vendorService;
            _webHelper = webHelper;
            _workContext = workContext;
            _workflowMessageService = workflowMessageService;
            _localizationSettings = localizationSettings;
            _orderSettings = orderSettings;
            _paymentSettings = paymentSettings;
            _rewardPointsSettings = rewardPointsSettings;
            _shippingSettings = shippingSettings;
            _taxSettings = taxSettings;
            _orderProcessingService = orderProcessingService;
            _apolloPOSSettings = apolloPOSSettings;
        }

        #endregion

        #region Preparation

        public async Task<PosOrderContext> PreparePendingOrderAsync(ProcessPaymentRequest processPaymentRequest)
        {
            var details = new PosOrderContext();

            var currentCurrency = await _workContext.GetWorkingCurrencyAsync();
            await PrepareAndValidateCustomerAsync(details, processPaymentRequest, currentCurrency);
            await PrepareAndValidateShoppingCartAndCheckoutAttributesAsync(details, processPaymentRequest, currentCurrency);
            await PrepareAndValidateBillingAddressAsync(details);
            await PrepareAndValidateShippingInfoAsync(details, processPaymentRequest);
            await PrepareAndValidateTotalsAsync(details, processPaymentRequest);

            //affiliate
            var affiliate = await _affiliateService.GetAffiliateByIdAsync(details.Customer.AffiliateId);
            if (affiliate != null && affiliate.Active && !affiliate.Deleted)
                details.AffiliateId = affiliate.Id;

            //tax display type
            details.CustomerTaxDisplayType = await _customerService.GetCustomerTaxDisplayTypeAsync(details.Customer);

            //recurring or standard shopping cart?
            details.IsRecurringShoppingCart = await _shoppingCartService.ShoppingCartIsRecurringAsync(details.Cart);
            if (!details.IsRecurringShoppingCart)
                return details;

            await PrepareAndValidateRecurringShoppingAsync(details, processPaymentRequest);

            return details;
        }

        /// <summary>
        /// Prepare details to place an order. It also sets some properties to "processPaymentRequest"
        /// </summary>
        /// <param name="processPaymentRequest">Process payment request</param>
        /// <returns>
        /// A task that represents the asynchronous operation
        /// The task result contains the details
        /// </returns>
        public async Task<PosOrderContext> PreparePaymentApplicationAsync(ProcessPaymentRequest processPaymentRequest)
        {
            var details = new PosOrderContext();

            var currentCurrency = await _workContext.GetWorkingCurrencyAsync();
            await PrepareAndValidateCustomerAsync(details, processPaymentRequest, currentCurrency);
            await PrepareAndValidateBillingAddressAsync(details);

            //affiliate
            var affiliate = await _affiliateService.GetAffiliateByIdAsync(details.Customer.AffiliateId);
            if (affiliate != null && affiliate.Active && !affiliate.Deleted)
                details.AffiliateId = affiliate.Id;

            //tax display type
            details.CustomerTaxDisplayType = await _customerService.GetCustomerTaxDisplayTypeAsync(details.Customer);

            //recurring or standard shopping cart?
            details.IsRecurringShoppingCart = await _shoppingCartService.ShoppingCartIsRecurringAsync(details.Cart);
            if (!details.IsRecurringShoppingCart)
                return details;

            await PrepareAndValidateRecurringShoppingAsync(details, processPaymentRequest);

            return details;
        }

        /// <summary>
        /// Prepare and validate recurring shopping cart
        /// </summary>
        /// <param name="details">PlaceOrder container</param>
        /// <param name="processPaymentRequest">payment info holder</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        /// <exception cref="NopException">Validation problems</exception>
        private async Task PrepareAndValidateRecurringShoppingAsync(PosOrderContext details, ProcessPaymentRequest processPaymentRequest)
        {
            var (recurringCyclesError, recurringCycleLength, recurringCyclePeriod, recurringTotalCycles) = await _shoppingCartService.GetRecurringCycleInfoAsync(details.Cart);

            if (!string.IsNullOrEmpty(recurringCyclesError))
                throw new NopException(recurringCyclesError);

            processPaymentRequest.RecurringCycleLength = recurringCycleLength;
            processPaymentRequest.RecurringCyclePeriod = recurringCyclePeriod;
            processPaymentRequest.RecurringTotalCycles = recurringTotalCycles;
        }

        /// <summary>
        /// Prepare and validate all totals
        ///
        /// sub total, shipping total, payment total, tax amount etc.
        /// </summary>
        /// <param name="details">PlaceOrder container</param>
        /// <param name="processPaymentRequest">payment info holder</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        /// <exception cref="NopException">Validation problems</exception>
        private async Task PrepareAndValidateTotalsAsync(PosOrderContext details, ProcessPaymentRequest processPaymentRequest)
        {
            var (discountAmountInclTax, discountAmountExclTax, appliedDiscounts, subTotalWithoutDiscountInclTax,
                    subTotalWithoutDiscountExclTax, _, _, _) =
                await _orderTotalCalculationService.GetShoppingCartSubTotalsAsync(details.Cart);

            //sub total (incl tax)
            details.OrderSubTotalInclTax = subTotalWithoutDiscountInclTax;
            details.OrderSubTotalDiscountInclTax = discountAmountInclTax;

            //discount history
            foreach (var disc in appliedDiscounts)
                if (!_discountService.ContainsDiscount(details.AppliedDiscounts, disc))
                    details.AppliedDiscounts.Add(disc);

            //sub total (excl tax)
            details.OrderSubTotalExclTax = subTotalWithoutDiscountExclTax;
            details.OrderSubTotalDiscountExclTax = discountAmountExclTax;

            //shipping total
            var (orderShippingTotalInclTax, orderShippingTotalExclTax, _, shippingTotalDiscounts) = await _orderTotalCalculationService.GetShoppingCartShippingTotalsAsync(details.Cart);

            if (!orderShippingTotalInclTax.HasValue || !orderShippingTotalExclTax.HasValue)
                throw new NopException("Shipping total couldn't be calculated");

            details.OrderShippingTotalInclTax = orderShippingTotalInclTax.Value;
            details.OrderShippingTotalExclTax = orderShippingTotalExclTax.Value;

            foreach (var disc in shippingTotalDiscounts)
                if (!_discountService.ContainsDiscount(details.AppliedDiscounts, disc))
                    details.AppliedDiscounts.Add(disc);

            //payment total
            var paymentAdditionalFee = await _paymentService.GetAdditionalHandlingFeeAsync(details.Cart, processPaymentRequest.PaymentMethodSystemName);
            details.PaymentAdditionalFeeInclTax = (await _taxService.GetPaymentMethodAdditionalFeeAsync(paymentAdditionalFee, true, details.Customer)).price;
            details.PaymentAdditionalFeeExclTax = (await _taxService.GetPaymentMethodAdditionalFeeAsync(paymentAdditionalFee, false, details.Customer)).price;

            //tax amount
            SortedDictionary<decimal, decimal> taxRatesDictionary;
            (details.OrderTaxTotal, taxRatesDictionary) = await _orderTotalCalculationService.GetTaxTotalAsync(details.Cart);

            //VAT number
            if (_taxSettings.EuVatEnabled && details.Customer.VatNumberStatus == VatNumberStatus.Valid)
                details.VatNumber = details.Customer.VatNumber;

            //tax rates
            details.TaxRates = taxRatesDictionary.Aggregate(string.Empty, (current, next) =>
                $"{current}{next.Key.ToString(CultureInfo.InvariantCulture)}:{next.Value.ToString(CultureInfo.InvariantCulture)};   ");

            //order total (and applied discounts, gift cards, reward points)
            var (orderTotal, orderDiscountAmount, orderAppliedDiscounts, appliedGiftCards, redeemedRewardPoints, redeemedRewardPointsAmount) = await _orderTotalCalculationService.GetShoppingCartTotalAsync(details.Cart);
            if (!orderTotal.HasValue)
                throw new NopException("Order total couldn't be calculated");

            details.OrderDiscountAmount = orderDiscountAmount;
            details.RedeemedRewardPoints = redeemedRewardPoints;
            details.RedeemedRewardPointsAmount = redeemedRewardPointsAmount;
            details.AppliedGiftCards = appliedGiftCards;
            details.OrderTotal = orderTotal.Value;

            //discount history
            foreach (var disc in orderAppliedDiscounts)
                if (!_discountService.ContainsDiscount(details.AppliedDiscounts, disc))
                    details.AppliedDiscounts.Add(disc);

            processPaymentRequest.OrderTotal = details.OrderTotal;
            ApplyDepositAmount(details, processPaymentRequest);
        }

        private void ApplyDepositAmount(PosOrderContext details, ProcessPaymentRequest processPaymentRequest)
        {
            if (_apolloPOSSettings.DepositAmount <= decimal.Zero ||
                string.IsNullOrWhiteSpace(_apolloPOSSettings.DepositProductIds) ||
                details.Cart.Count == 0)
                return;

            var depositProductIds = _apolloPOSSettings.DepositProductIds
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(value => int.TryParse(value, out var productId) ? productId : 0)
                .Where(productId => productId > 0)
                .ToHashSet();

            if (!details.Cart.Any(item => depositProductIds.Contains(item.ProductId)))
                return;

            if (details.Cart.Any(item => !depositProductIds.Contains(item.ProductId)))
                throw new NopException("Products requiring a deposit cannot be checked out with products requiring full payment.");

            var requiredDeposit = Math.Min(
                details.OrderTotal,
                _apolloPOSSettings.DepositAmount * details.Cart.Sum(item => item.Quantity));

            if (requiredDeposit <= decimal.Zero || requiredDeposit >= details.OrderTotal)
                return;

            processPaymentRequest.OrderTotal = requiredDeposit;

            processPaymentRequest.CustomValues.Add(
                new CustomValue(
                    "ApolloPOS.DepositOrder",
                    bool.TrueString,
                    CustomValueDisplayLocation.Payment,
                    true));

            processPaymentRequest.CustomValues.Add(
                new CustomValue(
                    "ApolloPOS.RequiredDeposit",
                    requiredDeposit.ToString(CultureInfo.InvariantCulture),
                    CustomValueDisplayLocation.Payment,
                    true));

            processPaymentRequest.CustomValues.Add(
                new CustomValue(
                    "ApolloPOS.FullOrderTotal",
                    details.OrderTotal.ToString(CultureInfo.InvariantCulture),
                    CustomValueDisplayLocation.Payment,
                    true));

        }

        /// <summary>
        /// Prepare and validate shipping info
        /// </summary>
        /// <param name="details">PlaceOrder container</param>
        /// <param name="processPaymentRequest">payment info holder</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        /// <exception cref="NopException">Validation problems</exception>
        private async Task PrepareAndValidateShippingInfoAsync(PosOrderContext details, ProcessPaymentRequest processPaymentRequest)
        {
            //shipping info
            if (await _shoppingCartService.ShoppingCartRequiresShippingAsync(details.Cart))
            {
                var pickupPoint = await _genericAttributeService.GetAttributeAsync<PickupPoint>(details.Customer,
                    NopCustomerDefaults.SelectedPickupPointAttribute, processPaymentRequest.StoreId);
                if (_shippingSettings.AllowPickupInStore && pickupPoint != null)
                {
                    var country = await _countryService.GetCountryByTwoLetterIsoCodeAsync(pickupPoint.CountryCode);
                    var state = await _stateProvinceService.GetStateProvinceByAbbreviationAsync(pickupPoint.StateAbbreviation, country?.Id);

                    details.PickupInStore = true;
                    details.PickupAddress = new Address
                    {
                        Address1 = pickupPoint.Address,
                        City = pickupPoint.City,
                        County = pickupPoint.County,
                        CountryId = country?.Id,
                        StateProvinceId = state?.Id,
                        ZipPostalCode = pickupPoint.ZipPostalCode,
                        CreatedOnUtc = DateTime.UtcNow
                    };
                }
                else
                {
                    if (details.Customer.ShippingAddressId == null)
                    {
                        var shippingAddress = await _customerService.GetCustomerShippingAddressAsync(details.Customer);
                        if (CommonHelper.IsValidEmail(shippingAddress?.Email))
                            details.ShippingAddress = _addressService.CloneAddress(shippingAddress);
                        else
                        {
                            var address = new Address();

                            address.FirstName = details.Customer.FirstName;
                            address.LastName = details.Customer.LastName;
                            address.Email = details.Customer.Email;
                            address.Address1 = details.Customer.StreetAddress;
                            address.Address2 = details.Customer.StreetAddress2;
                            address.City = details.Customer.City;
                            address.County = details.Customer.County;
                            address.CountryId = details.Customer.CountryId;
                            address.StateProvinceId = details.Customer.StateProvinceId;
                            address.ZipPostalCode = details.Customer.ZipPostalCode;
                            address.PhoneNumber = details.Customer.Phone;
                            address.Company = details.Customer.Company;
                            address.CreatedOnUtc = DateTime.UtcNow;

                            await _addressService.InsertAddressAsync(address);

                            var addedAddress = await _addressService.GetAddressByIdAsync(address.Id);
                            if (addedAddress == null)
                                throw new NopException("Shipping address is not provided");

                            details.ShippingAddress = addedAddress;
                            details.Customer.ShippingAddressId = addedAddress.Id;

                            var customer = await _customerService.GetCustomerByIdAsync(details.Customer.Id);
                            if (customer != null)
                            {
                                customer.ShippingAddressId = details.Customer.ShippingAddressId;
                                await _customerService.UpdateCustomerAsync(customer);
                                await _customerService.InsertCustomerAddressAsync(customer, address);
                            }
                        }

                        if (await _countryService.GetCountryByAddressAsync(details.ShippingAddress) is Country shippingCountry && !shippingCountry.AllowsShipping)
                            throw new NopException($"Country '{shippingCountry.Name}' is not allowed for shipping");
                    }
                    else
                    {
                        var shippingAddress = await _customerService.GetCustomerShippingAddressAsync(details.Customer);
                        if (shippingAddress != null && CommonHelper.IsValidEmail(shippingAddress?.Email))
                            details.ShippingAddress = shippingAddress!;
                    }   
                }

                var shippingOption = await _genericAttributeService.GetAttributeAsync<ShippingOption>(details.Customer,
                    ApolloPOSDefaults.SelectedShippingMethodOption, processPaymentRequest.StoreId);
                if (shippingOption != null)
                {
                    details.ShippingMethodName = shippingOption.Name;
                    details.ShippingRateComputationMethodSystemName = shippingOption.ShippingRateComputationMethodSystemName;
                }

                details.ShippingStatus = ShippingStatus.NotYetShipped;
            }
            else
                details.ShippingStatus = ShippingStatus.ShippingNotRequired;
        }

        /// <summary>
        /// Prepare and validate shopping cart and checkout attributes
        /// </summary>
        /// <param name="details">PlaceOrder container</param>
        /// <param name="processPaymentRequest">payment info holder</param>
        /// <param name="currentCurrency">The working currency</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        /// <exception cref="NopException">Validation problems</exception>
        private async Task PrepareAndValidateShoppingCartAndCheckoutAttributesAsync(PosOrderContext details, ProcessPaymentRequest processPaymentRequest, Currency currentCurrency)
        {
            //checkout attributes
            details.CheckoutAttributesXml = await _genericAttributeService.GetAttributeAsync<string>(details.Customer, NopCustomerDefaults.CheckoutAttributes, processPaymentRequest.StoreId);
            details.CheckoutAttributeDescription = await _checkoutAttributeFormatter.FormatAttributesAsync(details.CheckoutAttributesXml, details.Customer);

            //load shopping cart
            details.Cart = await _shoppingCartService.GetShoppingCartAsync(details.Customer, ShoppingCartType.ShoppingCart, processPaymentRequest.StoreId);

            if (!details.Cart.Any())
                throw new NopException("Cart is empty");

            //validate the entire shopping cart
            var warnings = await _shoppingCartService.GetShoppingCartWarningsAsync(details.Cart, details.CheckoutAttributesXml, true);
            if (warnings.Any())
                throw new NopException(warnings.Aggregate(string.Empty, (current, next) => $"{current}{next};"));

            //validate individual cart items
            foreach (var sci in details.Cart)
            {
                var product = await _productService.GetProductByIdAsync(sci.ProductId);

                var sciWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(details.Customer,
                    sci.ShoppingCartType, product, processPaymentRequest.StoreId, sci.AttributesXml,
                    sci.CustomerEnteredPrice, sci.RentalStartDateUtc, sci.RentalEndDateUtc, sci.Quantity, false, sci.Id);
                if (sciWarnings.Any())
                    throw new NopException(sciWarnings.Aggregate(string.Empty, (current, next) => $"{current}{next};"));
            }

            //min totals validation
            if (!await _orderProcessingService.ValidateMinOrderSubtotalAmountAsync(details.Cart))
            {
                var minOrderSubtotalAmount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(_orderSettings.MinOrderSubtotalAmount, currentCurrency);
                throw new NopException(string.Format(await _localizationService.GetResourceAsync("Checkout.MinOrderSubtotalAmount"),
                    await _priceFormatter.FormatPriceAsync(minOrderSubtotalAmount, true, false)));
            }

            if (!await _orderProcessingService.ValidateMinOrderTotalAmountAsync(details.Cart))
            {
                var minOrderTotalAmount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(_orderSettings.MinOrderTotalAmount, currentCurrency);
                throw new NopException(string.Format(await _localizationService.GetResourceAsync("Checkout.MinOrderTotalAmount"),
                    await _priceFormatter.FormatPriceAsync(minOrderTotalAmount, true, false)));
            }
        }

        /// <summary>
        /// Prepare and validate billing address
        /// </summary>
        /// <param name="details">PlaceOrder container</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        /// <exception cref="NopException">Validation problems</exception>
        private async Task PrepareAndValidateBillingAddressAsync(PosOrderContext details)
        {
            if (details.Customer.BillingAddressId is null)
            {
                var addressList = await _customerService.GetAddressesByCustomerIdAsync(details.Customer.Id);
                if (addressList != null && addressList.Count() > 0)
                    details.Customer.BillingAddressId = addressList.FirstOrDefault()!.Id;

                var billingAddress = await _customerService.GetCustomerBillingAddressAsync(details.Customer);
                if (CommonHelper.IsValidEmail(billingAddress?.Email))
                    details.BillingAddress = _addressService.CloneAddress(billingAddress);
                else
                {
                    var address = new Address();

                    address.FirstName = details.Customer.FirstName;
                    address.LastName = details.Customer.LastName;
                    address.Email = details.Customer.Email;
                    address.Address1 = details.Customer.StreetAddress;
                    address.Address2 = details.Customer.StreetAddress2;
                    address.City = details.Customer.City;
                    address.County = details.Customer.County;
                    address.CountryId = details.Customer.CountryId;
                    address.StateProvinceId = details.Customer.StateProvinceId;
                    address.ZipPostalCode = details.Customer.ZipPostalCode;
                    address.PhoneNumber = details.Customer.Phone;
                    address.Company = details.Customer.Company;
                    address.CreatedOnUtc = DateTime.UtcNow;

                    await _addressService.InsertAddressAsync(address);

                    var addedAddress = await _addressService.GetAddressByIdAsync(address.Id);
                    if (addedAddress == null)
                        throw new NopException("Billing address is not provided");

                    details.BillingAddress = addedAddress;
                    details.Customer.BillingAddressId = addedAddress.Id;

                    var customer = await _customerService.GetCustomerByIdAsync(details.Customer.Id);
                    if (customer != null)
                    {
                        customer.BillingAddressId = details.Customer.BillingAddressId;
                        await _customerService.UpdateCustomerAsync(customer);
                        await _customerService.InsertCustomerAddressAsync(customer, address);
                    }                       
                }

            }
            else
            {
                var billingAddress = await _customerService.GetCustomerBillingAddressAsync(details.Customer);
                if (billingAddress != null && CommonHelper.IsValidEmail(billingAddress?.Email))
                    details.BillingAddress = billingAddress!;
            }

            if (await _countryService.GetCountryByAddressAsync(details.BillingAddress) is Country billingCountry && !billingCountry.AllowsBilling)
                throw new NopException($"Country '{billingCountry.Name}' is not allowed for billing");
        }

        /// <summary>
        /// Prepare and validate customer
        /// </summary>
        /// <param name="details">PlaceOrder container</param>
        /// <param name="processPaymentRequest">payment info holder</param>
        /// <param name="currentCurrency">The working currency</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        /// <exception cref="NopException">Validation problems</exception>
        private async Task PrepareAndValidateCustomerAsync(PosOrderContext details, ProcessPaymentRequest processPaymentRequest, Currency currentCurrency)
        {
            details.Customer = await _customerService.GetCustomerByIdAsync(processPaymentRequest.CustomerId);

            if (details.Customer == null)
                throw new ArgumentException("Customer is not set");

            //check whether customer is guest
            if (await _customerService.IsGuestAsync(details.Customer) && !_orderSettings.AnonymousCheckoutAllowed)
                throw new NopException("Anonymous checkout is not allowed");

            //customer currency
            var currencyTmp = await _currencyService.GetCurrencyByIdAsync(details.Customer.CurrencyId ?? 0);
            var customerCurrency = currencyTmp != null && currencyTmp.Published && await _storeMappingService.AuthorizeAsync(currencyTmp) ? currencyTmp : currentCurrency;
            var primaryStoreCurrency = await _currencyService.GetCurrencyByIdAsync(_currencySettings.PrimaryStoreCurrencyId);
            details.CustomerCurrencyCode = customerCurrency.CurrencyCode;
            details.CustomerCurrencyRate = customerCurrency.Rate / primaryStoreCurrency.Rate;

            //customer language
            details.CustomerLanguage = await _languageService.GetLanguageByIdAsync(details.Customer.LanguageId ?? 0);
            if (details.CustomerLanguage == null || !details.CustomerLanguage.Published || !await _storeMappingService.AuthorizeAsync(details.CustomerLanguage))
                details.CustomerLanguage = await _workContext.GetWorkingLanguageAsync();
        }

        /// <summary>
        /// Prepare details to place order based on the recurring payment.
        /// </summary>
        /// <param name="processPaymentRequest">Process payment request</param>
        /// <returns>
        /// A task that represents the asynchronous operation
        /// The task result contains the details
        /// </returns>
        private async Task<PosOrderContext> PrepareRecurringOrderDetailsAsync(ProcessPaymentRequest processPaymentRequest)
        {
            var details = new PosOrderContext
            {
                IsRecurringShoppingCart = true,
                //load initial order
                InitialOrder = processPaymentRequest.InitialOrder
            };

            if (details.InitialOrder == null)
                throw new ArgumentException("Initial order is not set for recurring payment");

            processPaymentRequest.PaymentMethodSystemName = details.InitialOrder.PaymentMethodSystemName;

            //customer
            details.Customer = await _customerService.GetCustomerByIdAsync(processPaymentRequest.CustomerId);
            if (details.Customer == null)
                throw new ArgumentException("Customer is not set");

            //affiliate
            var affiliate = await _affiliateService.GetAffiliateByIdAsync(details.Customer.AffiliateId);
            if (affiliate != null && affiliate.Active && !affiliate.Deleted)
                details.AffiliateId = affiliate.Id;

            //check whether customer is guest
            if (await _customerService.IsGuestAsync(details.Customer) && !_orderSettings.AnonymousCheckoutAllowed)
                throw new NopException("Anonymous checkout is not allowed");

            //customer currency
            details.CustomerCurrencyCode = details.InitialOrder.CustomerCurrencyCode;
            details.CustomerCurrencyRate = details.InitialOrder.CurrencyRate;

            //customer language
            details.CustomerLanguage = await _languageService.GetLanguageByIdAsync(details.InitialOrder.CustomerLanguageId);
            if (details.CustomerLanguage == null || !details.CustomerLanguage.Published)
                details.CustomerLanguage = await _workContext.GetWorkingLanguageAsync();

            //billing address
            if (details.InitialOrder.BillingAddressId == 0)
                throw new NopException("Billing address is not available");

            var billingAddress = await _addressService.GetAddressByIdAsync(details.InitialOrder.BillingAddressId);

            details.BillingAddress = _addressService.CloneAddress(billingAddress);
            if (await _countryService.GetCountryByAddressAsync(billingAddress) is Country billingCountry && !billingCountry.AllowsBilling)
                throw new NopException($"Country '{billingCountry.Name}' is not allowed for billing");

            //checkout attributes
            details.CheckoutAttributesXml = details.InitialOrder.CheckoutAttributesXml;
            details.CheckoutAttributeDescription = details.InitialOrder.CheckoutAttributeDescription;

            //tax display type
            details.CustomerTaxDisplayType = details.InitialOrder.CustomerTaxDisplayType;

            //sub total
            details.OrderSubTotalInclTax = details.InitialOrder.OrderSubtotalInclTax;
            details.OrderSubTotalExclTax = details.InitialOrder.OrderSubtotalExclTax;
            details.OrderSubTotalDiscountExclTax = details.InitialOrder.OrderSubTotalDiscountExclTax;
            details.OrderSubTotalDiscountInclTax = details.InitialOrder.OrderSubTotalDiscountInclTax;

            //shipping info
            if (details.InitialOrder.ShippingStatus != ShippingStatus.ShippingNotRequired)
            {
                details.PickupInStore = details.InitialOrder.PickupInStore;
                if (!details.PickupInStore)
                {
                    if (!details.InitialOrder.ShippingAddressId.HasValue || await _addressService.GetAddressByIdAsync(details.InitialOrder.ShippingAddressId.Value) is not Address shippingAddress)
                        throw new NopException("Shipping address is not available");

                    //clone shipping address
                    details.ShippingAddress = _addressService.CloneAddress(shippingAddress);
                    if (await _countryService.GetCountryByAddressAsync(details.ShippingAddress) is Country shippingCountry && !shippingCountry.AllowsShipping)
                        throw new NopException($"Country '{shippingCountry.Name}' is not allowed for shipping");
                }
                else if (details.InitialOrder.PickupAddressId.HasValue && await _addressService.GetAddressByIdAsync(details.InitialOrder.PickupAddressId.Value) is Address pickupAddress)
                    details.PickupAddress = _addressService.CloneAddress(pickupAddress);

                details.ShippingMethodName = details.InitialOrder.ShippingMethod;
                details.ShippingRateComputationMethodSystemName = details.InitialOrder.ShippingRateComputationMethodSystemName;
                details.ShippingStatus = ShippingStatus.NotYetShipped;
            }
            else
                details.ShippingStatus = ShippingStatus.ShippingNotRequired;

            //shipping total
            details.OrderShippingTotalInclTax = details.InitialOrder.OrderShippingInclTax;
            details.OrderShippingTotalExclTax = details.InitialOrder.OrderShippingExclTax;

            //payment total
            details.PaymentAdditionalFeeInclTax = details.InitialOrder.PaymentMethodAdditionalFeeInclTax;
            details.PaymentAdditionalFeeExclTax = details.InitialOrder.PaymentMethodAdditionalFeeExclTax;

            //tax total
            details.OrderTaxTotal = details.InitialOrder.OrderTax;

            //tax rates
            details.TaxRates = details.InitialOrder.TaxRates;

            //VAT number
            details.VatNumber = details.InitialOrder.VatNumber;

            //discount history (the same)
            foreach (var duh in await _discountService.GetAllDiscountUsageHistoryAsync(orderId: details.InitialOrder.Id))
            {
                var d = await _discountService.GetDiscountByIdAsync(duh.DiscountId);
                if (d != null)
                    details.AppliedDiscounts.Add(d);
            }

            //order total
            details.OrderDiscountAmount = details.InitialOrder.OrderDiscount;
            details.OrderTotal = details.InitialOrder.OrderTotal;
            processPaymentRequest.OrderTotal = details.OrderTotal;

            return details;
        }

        #endregion
    }
}
