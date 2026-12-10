using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Tax;
using Nop.Core.Events;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Settings;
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
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Order processing service
/// </summary>
public partial class CustomOrderProcessingService : OrderProcessingService
{

    #region Fields

    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly ApolloCoreSettings _apolloCoreSettings;
    protected readonly ICustomerProfileAddressSyncService _customerProfileAddressSyncService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly IEVoucherFulfillmentGate _eVoucherFulfillmentGate;

    #endregion

    #region Ctor

    public CustomOrderProcessingService(CurrencySettings currencySettings,
        IAddressService addressService,
        IAffiliateService affiliateService,
        ICheckoutAttributeFormatter checkoutAttributeFormatter,
        ICountryService countryService,
        ICurrencyService currencyService,
        ICustomerActivityService customerActivityService,
        ICustomerService customerService,
        ICustomNumberFormatter customNumberFormatter,
        IDiscountService discountService,
        IEncryptionService encryptionService,
        IEventPublisher eventPublisher,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ILogger logger,
        IOrderService orderService,
        IOrderTotalCalculationService orderTotalCalculationService,
        IPaymentPluginManager paymentPluginManager,
        IPaymentService paymentService,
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
        IStoreContext storeContext,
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
        IApolloCoreService apolloCoreService,
        ApolloCoreSettings apolloCoreSettings,
        ICustomerProfileAddressSyncService customerProfileAddressSyncService,
        IProductAvailabilityService productAvailabilityService,
        IProductOrderMappingService productOrderMappingService,
        IEVoucherFulfillmentGate eVoucherFulfillmentGate) : base(currencySettings,
            addressService,
            affiliateService,
            checkoutAttributeFormatter,
            countryService,
            currencyService,
            customerActivityService,
            customerService,
            customNumberFormatter,
            discountService,
            encryptionService,
            eventPublisher,
            genericAttributeService,
            giftCardService,
            languageService,
            localizationService,
            logger,
            orderService,
            orderTotalCalculationService,
            paymentPluginManager,
            paymentService,
            pdfService,
            priceCalculationService,
            priceFormatter,
            productAttributeFormatter,
            productAttributeParser,
            productService,
            returnRequestService,
            rewardPointService,
            shipmentService,
            shippingService,
            shoppingCartService,
            stateProvinceService,
            staticCacheManager,
            storeContext,
            storeMappingService,
            storeService,
            taxService,
            vendorService,
            webHelper,
            workContext,
            workflowMessageService,
            localizationSettings,
            orderSettings,
            paymentSettings,
            rewardPointsSettings,
            shippingSettings,
            taxSettings)
    {
        _apolloCoreService = apolloCoreService;
        _apolloCoreSettings = apolloCoreSettings;
        _customerProfileAddressSyncService = customerProfileAddressSyncService;
        _productAvailabilityService = productAvailabilityService;
        _productOrderMappingService = productOrderMappingService;
        _eVoucherFulfillmentGate = eVoucherFulfillmentGate;
    }

    #endregion

    /// <summary>
    /// When the billing address checkout step is disabled, use the shipping address as billing.
    /// After billing is resolved, backfill empty customer profile address fields (best-effort).
    /// </summary>
    protected override async Task PrepareAndValidateBillingAddressAsync(PlaceOrderContainer details)
    {
        if (_orderSettings.DisableBillingAddressCheckoutStep &&
            details.Customer.ShippingAddressId is int shippingAddressId and > 0)
        {
            var shippingAddress = await _customerService.GetCustomerShippingAddressAsync(details.Customer)
                ?? await _addressService.GetAddressByIdAsync(shippingAddressId);

            if (shippingAddress != null)
            {
                if (!CommonHelper.IsValidEmail(shippingAddress.Email))
                    throw new NopException("Email is not valid");

                if (details.Customer.BillingAddressId != shippingAddress.Id)
                {
                    details.Customer.BillingAddressId = shippingAddress.Id;
                    await _customerService.UpdateCustomerAsync(details.Customer);
                }

                details.BillingAddress = _addressService.CloneAddress(shippingAddress);

                await TryCopyBillingToCustomerProfileAsync(details.Customer, details.BillingAddress);
                return;
            }
        }

        await base.PrepareAndValidateBillingAddressAsync(details);

        if (details.BillingAddress != null)
            await TryCopyBillingToCustomerProfileAsync(details.Customer, details.BillingAddress);
    }

    private async Task TryCopyBillingToCustomerProfileAsync(Customer customer, Nop.Core.Domain.Common.Address billingAddress)
    {
        try
        {
            await _customerProfileAddressSyncService.CopyBillingAddressToCustomerProfileIfEmptyAsync(customer, billingAddress);
        }
        catch (Exception ex)
        {
            await _logger.ErrorAsync("Failed to copy billing address to customer profile during place order.", ex);
        }
    }

    #region Utilities 

    private OrderItem CreateOrderItem(Guid orderItemGuid, int orderId, int productId,
        decimal unitPriceInclTax, decimal unitPriceExclTax, decimal priceInclTax, decimal priceExclTax,
        decimal originalProductCost, string attributeDescription, string attributesXml,
        int quantity, decimal discountAmountInclTax, decimal discountAmountExclTax,
        int downloadCount, bool isDownloadActivated, int licenseDownloadId, decimal itemWeight,
        DateTime? rentalStartDateUtc, DateTime? rentalEndDateUtc)
    {

        var orderItem = new OrderItem
        {
            OrderItemGuid = orderItemGuid,
            OrderId = orderId,
            ProductId = productId,
            UnitPriceInclTax = unitPriceInclTax,
            UnitPriceExclTax = unitPriceExclTax,
            PriceInclTax = priceInclTax,
            PriceExclTax = priceExclTax,
            OriginalProductCost = originalProductCost,
            AttributeDescription = attributeDescription,
            AttributesXml = attributesXml,
            Quantity = quantity,
            DiscountAmountInclTax = discountAmountInclTax,
            DiscountAmountExclTax = discountAmountExclTax,
            DownloadCount = downloadCount,
            IsDownloadActivated = isDownloadActivated,
            LicenseDownloadId = licenseDownloadId,
            ItemWeight = itemWeight,
            RentalStartDateUtc = rentalStartDateUtc,
            RentalEndDateUtc = rentalEndDateUtc
        };

        return orderItem;
    }

    protected virtual async Task<bool> OrderContainsAssociateMembershipProductAsync(Order order)
    {
        if (order == null || _apolloCoreSettings.AssociateMembershipProductId <= 0)
            return false;

        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
        return orderItems.Any(oi => oi.ProductId == _apolloCoreSettings.AssociateMembershipProductId);
    }

    /// <summary>
    /// Recalculate recurring renewal totals at current catalog price (associate membership only).
    /// When billing checkout is disabled, shipping is the billing address — skip the AllowsBilling
    /// check that blocks work-location depot countries on renewal.
    /// </summary>
    protected override async Task<PlaceOrderContainer> PrepareRecurringOrderDetailsAsync(ProcessPaymentRequest processPaymentRequest)
    {
        var details = _orderSettings.DisableBillingAddressCheckoutStep
            ? await PrepareRecurringOrderDetailsUsingShippingAsBillingAsync(processPaymentRequest)
            : await base.PrepareRecurringOrderDetailsAsync(processPaymentRequest);

        if (details.InitialOrder == null || !await OrderContainsAssociateMembershipProductAsync(details.InitialOrder))
            return details;

        await ApplyCurrentAssociateMembershipPricingToDetailsAsync(details, processPaymentRequest);
        return details;
    }

    /// <summary>
    /// Same as nopCommerce recurring order prep, but billing is the initial order's shipping address
    /// (checkout does not collect a separate billing address) and depot countries are not rejected.
    /// </summary>
    protected virtual async Task<PlaceOrderContainer> PrepareRecurringOrderDetailsUsingShippingAsBillingAsync(ProcessPaymentRequest processPaymentRequest)
    {
        var details = new PlaceOrderContainer
        {
            IsRecurringShoppingCart = true,
            InitialOrder = processPaymentRequest.InitialOrder
        };

        if (details.InitialOrder == null)
            throw new ArgumentException("Initial order is not set for recurring payment");

        processPaymentRequest.PaymentMethodSystemName = details.InitialOrder.PaymentMethodSystemName;

        details.Customer = await _customerService.GetCustomerByIdAsync(processPaymentRequest.CustomerId)
            ?? throw new ArgumentException("Customer is not set");

        var affiliate = await _affiliateService.GetAffiliateByIdAsync(details.Customer.AffiliateId);
        if (affiliate != null && affiliate.Active && !affiliate.Deleted)
            details.AffiliateId = affiliate.Id;

        if (await _customerService.IsGuestAsync(details.Customer) && !_orderSettings.AnonymousCheckoutAllowed)
            throw new NopException("Anonymous checkout is not allowed");

        details.CustomerCurrencyCode = details.InitialOrder.CustomerCurrencyCode;
        details.CustomerCurrencyRate = details.InitialOrder.CurrencyRate;

        details.CustomerLanguage = await _languageService.GetLanguageByIdAsync(details.InitialOrder.CustomerLanguageId);
        if (details.CustomerLanguage == null || !details.CustomerLanguage.Published)
            details.CustomerLanguage = await _workContext.GetWorkingLanguageAsync();

        var sourceAddress = details.InitialOrder.ShippingAddressId is int shippingAddressId and > 0
            ? await _addressService.GetAddressByIdAsync(shippingAddressId)
            : null;
        sourceAddress ??= details.InitialOrder.BillingAddressId > 0
            ? await _addressService.GetAddressByIdAsync(details.InitialOrder.BillingAddressId)
            : null;

        if (sourceAddress == null)
            throw new NopException("Billing address is not available");

        if (!CommonHelper.IsValidEmail(sourceAddress.Email))
            throw new NopException("Email is not valid");

        details.BillingAddress = _addressService.CloneAddress(sourceAddress);

        details.CheckoutAttributesXml = details.InitialOrder.CheckoutAttributesXml;
        details.CheckoutAttributeDescription = details.InitialOrder.CheckoutAttributeDescription;
        details.CustomerTaxDisplayType = details.InitialOrder.CustomerTaxDisplayType;
        details.OrderSubTotalInclTax = details.InitialOrder.OrderSubtotalInclTax;
        details.OrderSubTotalExclTax = details.InitialOrder.OrderSubtotalExclTax;
        details.OrderSubTotalDiscountExclTax = details.InitialOrder.OrderSubTotalDiscountExclTax;
        details.OrderSubTotalDiscountInclTax = details.InitialOrder.OrderSubTotalDiscountInclTax;

        if (details.InitialOrder.ShippingStatus != ShippingStatus.ShippingNotRequired)
        {
            details.PickupInStore = details.InitialOrder.PickupInStore;
            if (!details.PickupInStore)
            {
                if (!details.InitialOrder.ShippingAddressId.HasValue || await _addressService.GetAddressByIdAsync(details.InitialOrder.ShippingAddressId.Value) is not Address shippingAddress)
                    throw new NopException("Shipping address is not available");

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

        details.OrderShippingTotalInclTax = details.InitialOrder.OrderShippingInclTax;
        details.OrderShippingTotalExclTax = details.InitialOrder.OrderShippingExclTax;
        details.PaymentAdditionalFeeInclTax = details.InitialOrder.PaymentMethodAdditionalFeeInclTax;
        details.PaymentAdditionalFeeExclTax = details.InitialOrder.PaymentMethodAdditionalFeeExclTax;
        details.OrderTaxTotal = details.InitialOrder.OrderTax;
        details.TaxRates = details.InitialOrder.TaxRates;
        details.VatNumber = details.InitialOrder.VatNumber;

        foreach (var duh in await _discountService.GetAllDiscountUsageHistoryAsync(orderId: details.InitialOrder.Id))
        {
            var discount = await _discountService.GetDiscountByIdAsync(duh.DiscountId);
            if (discount != null)
                details.AppliedDiscounts.Add(discount);
        }

        details.OrderDiscountAmount = details.InitialOrder.OrderDiscount;
        details.OrderTotal = details.InitialOrder.OrderTotal;
        processPaymentRequest.OrderTotal = details.OrderTotal;

        return details;
    }

    protected virtual async Task ApplyCurrentAssociateMembershipPricingToDetailsAsync(
        PlaceOrderContainer details, ProcessPaymentRequest processPaymentRequest)
    {
        decimal orderSubTotalInclTax = decimal.Zero;
        decimal orderSubTotalExclTax = decimal.Zero;
        decimal orderTaxTotal = decimal.Zero;

        foreach (var orderItem in await _orderService.GetOrderItemsAsync(details.InitialOrder.Id))
        {
            var priced = await GetCurrentAssociateOrderItemPricesAsync(orderItem, details.Customer, details.InitialOrder.StoreId);
            orderSubTotalInclTax += priced.PriceInclTax;
            orderSubTotalExclTax += priced.PriceExclTax;
            orderTaxTotal += priced.PriceInclTax - priced.PriceExclTax;
        }

        details.OrderSubTotalInclTax = orderSubTotalInclTax;
        details.OrderSubTotalExclTax = orderSubTotalExclTax;
        details.OrderSubTotalDiscountInclTax = decimal.Zero;
        details.OrderSubTotalDiscountExclTax = decimal.Zero;
        details.OrderTaxTotal = orderTaxTotal;
        details.OrderDiscountAmount = decimal.Zero;
        details.OrderTotal = orderSubTotalInclTax
            + details.OrderShippingTotalInclTax
            + details.PaymentAdditionalFeeInclTax;
        processPaymentRequest.OrderTotal = details.OrderTotal;
    }

    protected virtual async Task<(decimal UnitPriceInclTax, decimal UnitPriceExclTax, decimal PriceInclTax, decimal PriceExclTax, decimal DiscountAmountInclTax, decimal DiscountAmountExclTax, decimal OriginalProductCost)>
        GetCurrentAssociateOrderItemPricesAsync(OrderItem sourceItem, Customer customer, int storeId)
    {
        var product = await _productService.GetProductByIdAsync(sourceItem.ProductId)
                      ?? throw new NopException($"Product {sourceItem.ProductId} could not be loaded");

        var cartItem = new ShoppingCartItem
        {
            CustomerId = customer.Id,
            ProductId = product.Id,
            AttributesXml = sourceItem.AttributesXml,
            Quantity = sourceItem.Quantity,
            StoreId = storeId,
            ShoppingCartType = ShoppingCartType.ShoppingCart,
            CreatedOnUtc = DateTime.UtcNow,
            UpdatedOnUtc = DateTime.UtcNow,
            RentalStartDateUtc = sourceItem.RentalStartDateUtc,
            RentalEndDateUtc = sourceItem.RentalEndDateUtc
        };

        var (unitPrice, _, _) = await _shoppingCartService.GetUnitPriceAsync(cartItem, true);
        var (subTotal, discountAmount, _, _) = await _shoppingCartService.GetSubTotalAsync(cartItem, true);
        var (unitPriceInclTax, _) = await _taxService.GetProductPriceAsync(product, unitPrice, true, customer);
        var (unitPriceExclTax, _) = await _taxService.GetProductPriceAsync(product, unitPrice, false, customer);
        var (priceInclTax, _) = await _taxService.GetProductPriceAsync(product, subTotal, true, customer);
        var (priceExclTax, _) = await _taxService.GetProductPriceAsync(product, subTotal, false, customer);
        var (discountAmountInclTax, _) = await _taxService.GetProductPriceAsync(product, discountAmount, true, customer);
        var (discountAmountExclTax, _) = await _taxService.GetProductPriceAsync(product, discountAmount, false, customer);
        var originalProductCost = await _priceCalculationService.GetProductCostAsync(product, sourceItem.AttributesXml);

        return (unitPriceInclTax, unitPriceExclTax, priceInclTax, priceExclTax,
            discountAmountInclTax, discountAmountExclTax, originalProductCost);
    }

    /// <summary>
    /// Process next recurring payment — associate membership renewals use current product price.
    /// </summary>
    public override async Task<IEnumerable<string>> ProcessNextRecurringPaymentAsync(
        RecurringPayment recurringPayment, ProcessPaymentResult paymentResult = null)
    {
        ArgumentNullException.ThrowIfNull(recurringPayment);

        var initialOrder = await _orderService.GetOrderByIdAsync(recurringPayment.InitialOrderId);
        if (initialOrder == null || !await OrderContainsAssociateMembershipProductAsync(initialOrder))
            return await base.ProcessNextRecurringPaymentAsync(recurringPayment, paymentResult);

        try
        {
            if (!recurringPayment.IsActive)
                throw new NopException("Recurring payment is not active");

            var customer = await _customerService.GetCustomerByIdAsync(initialOrder.CustomerId)
                           ?? throw new NopException("Customer could not be loaded");

            if (await GetNextPaymentDateAsync(recurringPayment) is null)
                throw new NopException("Next payment date could not be calculated");

            var processPaymentRequest = new ProcessPaymentRequest
            {
                StoreId = initialOrder.StoreId,
                CustomerId = customer.Id,
                OrderGuid = Guid.NewGuid(),
                InitialOrder = initialOrder,
                RecurringCycleLength = recurringPayment.CycleLength,
                RecurringCyclePeriod = recurringPayment.CyclePeriod,
                RecurringTotalCycles = recurringPayment.TotalCycles
            };

            processPaymentRequest.CustomValues.FillByXml(initialOrder.CustomValuesXml);

            var details = await PrepareRecurringOrderDetailsAsync(processPaymentRequest);

            ProcessPaymentResult processPaymentResult;
            var skipPaymentWorkflow = details.OrderTotal == decimal.Zero;
            if (!skipPaymentWorkflow)
            {
                var paymentMethod = await _paymentPluginManager
                                        .LoadPluginBySystemNameAsync(processPaymentRequest.PaymentMethodSystemName, customer, initialOrder.StoreId)
                                    ?? throw new NopException("Payment method couldn't be loaded");

                if (!_paymentPluginManager.IsPluginActive(paymentMethod))
                    throw new NopException("Payment method is not active");

                if (details.InitialOrder.AllowStoringCreditCardNumber)
                {
                    processPaymentRequest.CreditCardType = _encryptionService.DecryptText(details.InitialOrder.CardType);
                    processPaymentRequest.CreditCardName = _encryptionService.DecryptText(details.InitialOrder.CardName);
                    processPaymentRequest.CreditCardNumber = _encryptionService.DecryptText(details.InitialOrder.CardNumber);
                    processPaymentRequest.CreditCardCvv2 = _encryptionService.DecryptText(details.InitialOrder.CardCvv2);
                    try
                    {
                        processPaymentRequest.CreditCardExpireMonth = Convert.ToInt32(_encryptionService.DecryptText(details.InitialOrder.CardExpirationMonth));
                        processPaymentRequest.CreditCardExpireYear = Convert.ToInt32(_encryptionService.DecryptText(details.InitialOrder.CardExpirationYear));
                    }
                    catch
                    {
                        // ignored
                    }
                }

                processPaymentResult = (await _paymentService.GetRecurringPaymentTypeAsync(processPaymentRequest.PaymentMethodSystemName)) switch
                {
                    RecurringPaymentType.NotSupported => throw new NopException("Recurring payments are not supported by selected payment method"),
                    RecurringPaymentType.Manual => await _paymentService.ProcessRecurringPaymentAsync(processPaymentRequest),
                    RecurringPaymentType.Automatic => paymentResult ?? new ProcessPaymentResult(),
                    _ => throw new NopException("Not supported recurring payment type"),
                };
            }
            else
                processPaymentResult = paymentResult ?? new ProcessPaymentResult { NewPaymentStatus = PaymentStatus.Paid };

            if (processPaymentResult == null)
                throw new NopException("processPaymentResult is not available");

            if (processPaymentResult.Success)
            {
                var order = await SaveOrderDetailsAsync(processPaymentRequest, processPaymentResult, details);

                foreach (var orderItem in await _orderService.GetOrderItemsAsync(details.InitialOrder.Id))
                {
                    var priced = await GetCurrentAssociateOrderItemPricesAsync(orderItem, details.Customer, details.InitialOrder.StoreId);

                    var newOrderItem = new OrderItem
                    {
                        OrderItemGuid = Guid.NewGuid(),
                        OrderId = order.Id,
                        ProductId = orderItem.ProductId,
                        UnitPriceInclTax = priced.UnitPriceInclTax,
                        UnitPriceExclTax = priced.UnitPriceExclTax,
                        PriceInclTax = priced.PriceInclTax,
                        PriceExclTax = priced.PriceExclTax,
                        OriginalProductCost = priced.OriginalProductCost,
                        AttributeDescription = orderItem.AttributeDescription,
                        AttributesXml = orderItem.AttributesXml,
                        Quantity = orderItem.Quantity,
                        DiscountAmountInclTax = priced.DiscountAmountInclTax,
                        DiscountAmountExclTax = priced.DiscountAmountExclTax,
                        DownloadCount = 0,
                        IsDownloadActivated = false,
                        LicenseDownloadId = 0,
                        ItemWeight = orderItem.ItemWeight,
                        RentalStartDateUtc = orderItem.RentalStartDateUtc,
                        RentalEndDateUtc = orderItem.RentalEndDateUtc
                    };

                    await _orderService.InsertOrderItemAsync(newOrderItem);

                    var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
                    await AddGiftCardsAsync(product, orderItem.AttributesXml, orderItem.Quantity, newOrderItem, amount: priced.UnitPriceExclTax);
                    await _productService.AdjustInventoryAsync(product, -orderItem.Quantity, orderItem.AttributesXml,
                        string.Format(await _localizationService.GetResourceAsync("Admin.StockQuantityHistory.Messages.PlaceOrder"), order.Id));
                }

                await SaveDiscountUsageHistoryAsync(details, order);
                await SendNotificationsAndSaveNotesAsync(order);
                await _eventPublisher.PublishAsync(new OrderPlacedEvent(order));
                await CheckOrderStatusAsync(order);

                if (order.PaymentStatus == PaymentStatus.Paid)
                    await ProcessOrderPaidAsync(order);

                recurringPayment.LastPaymentFailed = false;
                await _orderService.InsertRecurringPaymentHistoryAsync(new RecurringPaymentHistory
                {
                    RecurringPaymentId = recurringPayment.Id,
                    CreatedOnUtc = DateTime.UtcNow,
                    OrderId = order.Id
                });
                await _orderService.UpdateRecurringPaymentAsync(recurringPayment);

                return new List<string>();
            }

            var logError = processPaymentResult.Errors.Aggregate("Error while processing recurring order. ",
                (current, next) => $"{current}Error {processPaymentResult.Errors.IndexOf(next) + 1}: {next}. ");
            await _logger.ErrorAsync(logError, customer: customer);

            if (!processPaymentResult.RecurringPaymentFailed)
                return processPaymentResult.Errors;

            recurringPayment.LastPaymentFailed = true;
            await _orderService.UpdateRecurringPaymentAsync(recurringPayment);

            if (_paymentSettings.CancelRecurringPaymentsAfterFailedPayment)
            {
                var errors = (await CancelRecurringPaymentAsync(recurringPayment)).ToList();
                foreach (var error in errors)
                    await _logger.ErrorAsync(error);

                await _workflowMessageService.SendRecurringPaymentCancelledCustomerNotificationAsync(recurringPayment, initialOrder.CustomerLanguageId);
            }
            else
                await _workflowMessageService.SendRecurringPaymentFailedCustomerNotificationAsync(recurringPayment, initialOrder.CustomerLanguageId);

            return processPaymentResult.Errors;
        }
        catch (Exception exc)
        {
            await _logger.ErrorAsync($"Error while processing recurring order. {exc.Message}", exc);
            throw;
        }
    }

    /// <summary>
    /// When the billing address checkout step is disabled, use the shipping address as billing - Duplicate Method removed 
    /// (Nop default reuses the customer's existing billing address instead).
    /// </summary>
    //protected override async Task PrepareAndValidateBillingAddressAsync(PlaceOrderContainer details)
    //{
    //    if (_orderSettings.DisableBillingAddressCheckoutStep &&
    //        details.Customer.ShippingAddressId is int shippingAddressId and > 0)
    //    {
    //        var shippingAddress = await _customerService.GetCustomerShippingAddressAsync(details.Customer)
    //            ?? await _addressService.GetAddressByIdAsync(shippingAddressId);

    //        if (shippingAddress != null)
    //        {
    //            if (!CommonHelper.IsValidEmail(shippingAddress.Email))
    //                throw new NopException("Email is not valid");

    //            // Point customer billing at the same source address for this checkout.
    //            if (details.Customer.BillingAddressId != shippingAddress.Id)
    //            {
    //                details.Customer.BillingAddressId = shippingAddress.Id;
    //                await _customerService.UpdateCustomerAsync(details.Customer);
    //            }

    //            // Clone for the order snapshot (same content as shipping; order stores separate address rows).
    //            details.BillingAddress = _addressService.CloneAddress(shippingAddress);

    //            // Skip AllowsBilling check: work-location depot countries are shipping-only by design.
    //            return;
    //        }
    //    }

    //    await base.PrepareAndValidateBillingAddressAsync(details);
    //}

    #endregion

    #region Methods

    /// <summary>
    /// Move shopping cart items to order items
    /// </summary>
    /// <param name="details">Place order container</param>
    /// <param name="order">Order</param>
    protected async override Task MoveShoppingCartItemsToOrderItemsAsync(PlaceOrderContainer details, Order order)
    {
        var orderItem = new OrderItem();

        var productOrderMappingService = EngineContext.Current.Resolve<IProductOrderMappingService>();
        var priceFormatter = EngineContext.Current.Resolve<IPriceFormatter>();

        foreach (var sc in details.Cart)
        {
            var product = await _productService.GetProductByIdAsync(sc.ProductId);

            if (_apolloCoreSettings.SeparateProductBookings && 
                    (_apolloCoreService.IsAccommodation(product) ||  
                     _apolloCoreService.IsReservationSite(product)))
            {
                var cartAaom = new List<ProductAvailabilityOrderMapping>();

                var productAvailabilityOrderMappings = productOrderMappingService.GetProductAvailabilityOrderMappingsByShoppingCartItemId(sc.Id);
                if (productAvailabilityOrderMappings.Count() > 0)
                {
                    foreach (var aaom in productAvailabilityOrderMappings)
                    {
                        bool addCartAom = true;

                        foreach (var cAaom in cartAaom)
                        {
                            if (aaom.Product.Id == cAaom.Product.Id && aaom.Aa.ProductCost == cAaom.Aa.ProductCost)
                            {
                                cAaom.Scim.Quantity++;
                                cAaom.Scim.AttributeInfo += "," + aaom.Aa.RelatedDate.ToLongDateString();
                                addCartAom = false;
                                break;
                            }
                        }

                        if (addCartAom)
                        {
                            string attributesStr = await _productAttributeFormatter.FormatAttributesAsync(product, sc.AttributesXml);
                            string[] attributes = attributesStr.Split("<br />");
                            if (cartAaom.Count() == 0)
                            {
                                for (int i = 2; i <= attributes.Count() - 1; i++)
                                    aaom.Attributes += "<br />" + attributes[i];
                            }
                            else
                            {
                                aaom.Attributes = cartAaom[0].Attributes;
                            }

                            aaom.Scim = new Nop.Web.Models.ShoppingCart.ShoppingCartModel.ShoppingCartItemModel();
                            aaom.Scim.AttributeInfo = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Attributes.BookingDate") + " " + aaom.Aa.RelatedDate.ToLongDateString();
                            aaom.Scim.Quantity = 1;
                            cartAaom.Add(aaom);
                        }

                    }
                }

                foreach (var aaom in cartAaom)
                {
                    aaom.Scim.AttributeInfo += aaom.Attributes;

                    //prices
                    var (subTotalWithDiscountBase, _) = await _taxService.GetProductPriceAsync(aaom.Product, aaom.Scim.Quantity * aaom.Aa.ProductCost);
                    var shoppingCartUnitPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(subTotalWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());
                    aaom.Scim.SubTotal = await _priceFormatter.FormatPriceAsync(shoppingCartUnitPriceWithDiscount);

                    var (scSubTotal, discountAmount, scDiscounts, _) = await _shoppingCartService.GetSubTotalAsync(sc, true);
                    var (scUnitPriceInclTax, _) = await _taxService.GetProductPriceAsync(product, aaom.Aa.ProductCost, true, details.Customer);
                    var (scUnitPriceExclTax, _) = await _taxService.GetProductPriceAsync(product, aaom.Aa.ProductCost, false, details.Customer);
                    var (scSubTotalInclTax, _) = await _taxService.GetProductPriceAsync(product, subTotalWithDiscountBase, true, details.Customer);
                    var (scSubTotalExclTax, _) = await _taxService.GetProductPriceAsync(product, subTotalWithDiscountBase, false, details.Customer);
                    var discountAmountInclTax = 0; await _taxService.GetProductPriceAsync(product, discountAmount, true, details.Customer);
                    var discountAmountExclTax = 0; await _taxService.GetProductPriceAsync(product, discountAmount, false, details.Customer);

                    //discounts
                    foreach (var disc in scDiscounts)
                        if (!_discountService.ContainsDiscount(details.AppliedDiscounts, disc))
                            details.AppliedDiscounts.Add(disc);

                    //save order item
                    orderItem = CreateOrderItem(Guid.NewGuid(), order.Id, product.Id,
                        scUnitPriceInclTax, scUnitPriceExclTax,
                        scSubTotalInclTax, scSubTotalExclTax,
                        aaom.Aa.ProductCost,
                        aaom.Scim.AttributeInfo,
                        sc.AttributesXml,
                        aaom.Scim.Quantity,
                        discountAmountInclTax, discountAmountExclTax,
                        0, false, 0, 0, null, null);

                    await _orderService.InsertOrderItemAsync(orderItem);

                    await AddGiftCardsAsync(product, sc.AttributesXml, sc.Quantity, orderItem, scUnitPriceExclTax);

                    //inventory
                    await _productService.AdjustInventoryAsync(product, -sc.Quantity, sc.AttributesXml,
                        string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Messages.PlaceOrder"), order.Id));
                }
            }
            else
            {

                //prices
                var scUnitPrice = (await _shoppingCartService.GetUnitPriceAsync(sc, true)).unitPrice;
                var (scSubTotal, discountAmount, scDiscounts, _) = await _shoppingCartService.GetSubTotalAsync(sc, true);
                var (scUnitPriceInclTax, _) = await _taxService.GetProductPriceAsync(product, scUnitPrice, true, details.Customer);
                var (scUnitPriceExclTax, _) = await _taxService.GetProductPriceAsync(product, scUnitPrice, false, details.Customer);
                var (scSubTotalInclTax, _) = await _taxService.GetProductPriceAsync(product, scSubTotal, true, details.Customer);
                var (scSubTotalExclTax, _) = await _taxService.GetProductPriceAsync(product, scSubTotal, false, details.Customer);
                var (discountAmountInclTax, _) = await _taxService.GetProductPriceAsync(product, discountAmount, true, details.Customer);
                var (discountAmountExclTax, _) = await _taxService.GetProductPriceAsync(product, discountAmount, false, details.Customer);

                //discounts
                foreach (var disc in scDiscounts)
                    if (!_discountService.ContainsDiscount(details.AppliedDiscounts, disc))
                        details.AppliedDiscounts.Add(disc);

                //attributes
                var store = await _storeService.GetStoreByIdAsync(sc.StoreId);
                var attributeDescription =
                    await _productAttributeFormatter.FormatAttributesAsync(product, sc.AttributesXml, details.Customer, store);

                var itemWeight = await _shippingService.GetShoppingCartItemWeightAsync(sc);

                int downloadCount = 0;
                bool isDownloadActivated = false;
                int licenseDownloadId = 0;

                //save order item
                orderItem = CreateOrderItem(Guid.NewGuid(), 
                    order.Id, 
                    product.Id,
                    scUnitPriceInclTax, 
                    scUnitPriceExclTax,
                    scSubTotalInclTax, 
                    scSubTotalExclTax,
                    await _priceCalculationService.GetProductCostAsync(product, sc.AttributesXml),
                    attributeDescription, 
                    sc.AttributesXml, 
                    sc.Quantity,
                    discountAmountInclTax, 
                    discountAmountExclTax,
                    downloadCount,
                    isDownloadActivated, 
                    licenseDownloadId,
                    itemWeight, sc.RentalStartDateUtc, sc.RentalEndDateUtc);

                //save order item
                orderItem = new OrderItem
                {
                    OrderItemGuid = Guid.NewGuid(),
                    OrderId = order.Id,
                    ProductId = product.Id,
                    UnitPriceInclTax = scUnitPriceInclTax,
                    UnitPriceExclTax = scUnitPriceExclTax,
                    PriceInclTax = scSubTotalInclTax,
                    PriceExclTax = scSubTotalExclTax,
                    OriginalProductCost = await _priceCalculationService.GetProductCostAsync(product, sc.AttributesXml),
                    AttributeDescription = attributeDescription,
                    AttributesXml = sc.AttributesXml,
                    Quantity = sc.Quantity,
                    DiscountAmountInclTax = discountAmountInclTax,
                    DiscountAmountExclTax = discountAmountExclTax,
                    DownloadCount = downloadCount,
                    IsDownloadActivated = isDownloadActivated,
                    LicenseDownloadId = licenseDownloadId,
                    ItemWeight = itemWeight,
                    RentalStartDateUtc = sc.RentalStartDateUtc,
                    RentalEndDateUtc = sc.RentalEndDateUtc
                };

                await _orderService.InsertOrderItemAsync(orderItem);

                await AddGiftCardsAsync(product, sc.AttributesXml, sc.Quantity, orderItem, scUnitPriceExclTax);

                //inventory
                await _productService.AdjustInventoryAsync(product, -sc.Quantity, sc.AttributesXml,
                    string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Messages.PlaceOrder"), order.Id));
            }

            // Check for Apollo Product 
            if (await _apolloCoreService.IsApolloProductAsync(orderItem.ProductId))
            {
                var count = 0;
                ProductAvailability? endLeadtimeAA = null;
                var productOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(sc.Id);
                if (productOrderMappings != null && productOrderMappings.Count() != 0)
                {
                    foreach (var accoOrderMappingByShoppingCart in productOrderMappings)
                    {
                        if (await _apolloCoreService.IsAccommodationAsync(orderItem.ProductId) ||
                            await _apolloCoreService.IsCalendarRentalAsync(orderItem.ProductId) ||
                            await _apolloCoreService.IsReservationSiteAsync(orderItem.ProductId))
                        {
                            if (count < sc.Quantity)
                            {
                                count += 1;
                                var accoMapping = await _productAvailabilityService.GetProductAvailabilityByIdAsync(accoOrderMappingByShoppingCart.ProductAvailabilityId);
                                if (accoMapping != null)
                                {
                                    accoMapping.Remaining -= 1;
                                    if (accoMapping.Remaining == 0)
                                    {
                                        if (order.PaymentStatus == PaymentStatus.Paid)
                                            accoMapping.Status = (int)ProductAvailabilityStatus.Booked;
                                        else
                                            accoMapping.Status = (int)ProductAvailabilityStatus.NotAvailable;
                                    }
                                    await _productAvailabilityService.UpdateProductAvailabilityAsync(accoMapping);
                                    endLeadtimeAA = accoMapping;
                                }

                                // Update OrderItemId
                                accoOrderMappingByShoppingCart.OrderItemId = orderItem.Id;
                                await _productOrderMappingService.UpdateProductOrderMappingAsync(accoOrderMappingByShoppingCart);
                            }
                        }
                        else if (await _apolloCoreService.IsAccommodationOptionsAsync(orderItem.ProductId))
                        {
                            var aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(accoOrderMappingByShoppingCart.ProductAvailabilityId);
                            if (aa != null)
                            {
                                aa.Remaining -= sc.Quantity;
                                if (aa.Remaining == 0)
                                {
                                    if (order.PaymentStatus == PaymentStatus.Paid)
                                        aa.Status = (int)ProductAvailabilityStatus.Booked;
                                    else
                                        aa.Status = (int)ProductAvailabilityStatus.NotAvailable;
                                }
                                await _productAvailabilityService.UpdateProductAvailabilityAsync(aa);
                            }

                            // Update OrderItemId
                            accoOrderMappingByShoppingCart.OrderItemId = orderItem.Id;
                            await _productOrderMappingService.UpdateProductOrderMappingAsync(accoOrderMappingByShoppingCart);
                        }
                        else if (await _apolloCoreService.IsBookingAsync(orderItem.ProductId))
                        {
                            var aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(accoOrderMappingByShoppingCart.ProductAvailabilityId);
                            if (aa != null)
                            {
                                aa.Remaining -= sc.Quantity;
                                if (aa.Remaining == 0)
                                {
                                    if (order.PaymentStatus == PaymentStatus.Paid)
                                        aa.Status = (int)ProductAvailabilityStatus.Booked;
                                    else
                                        aa.Status = (int)ProductAvailabilityStatus.NotAvailable;
                                }
                                await _productAvailabilityService.UpdateProductAvailabilityAsync(aa);
                            }

                            // Update OrderItemId
                            accoOrderMappingByShoppingCart.OrderItemId = orderItem.Id;
                            await _productOrderMappingService.UpdateProductOrderMappingAsync(accoOrderMappingByShoppingCart);
                        }
                        else if (await _apolloCoreService.IsAppointmentAsync(orderItem.ProductId) || 
                                 await _apolloCoreService.IsAppointmentEventAsync(orderItem.ProductId) ||
                                 await _apolloCoreService.IsOptionBookingAsync(orderItem.ProductId) ||
                                 await _apolloCoreService.IsGeneralEventAsync(orderItem.ProductId))
                        {
                            var aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(accoOrderMappingByShoppingCart.ProductAvailabilityId);
                            if (aa != null)
                            {
                                aa.Remaining -= sc.Quantity;
                                if (aa.Remaining == 0)
                                {
                                    if (order.PaymentStatus == PaymentStatus.Paid)
                                        aa.Status = (int)ProductAvailabilityStatus.Booked;
                                    else
                                        aa.Status = (int)ProductAvailabilityStatus.NotAvailable;
                                }
                                await _productAvailabilityService.UpdateProductAvailabilityAsync(aa);
                            }

                            // Update OrderItemId
                            accoOrderMappingByShoppingCart.OrderItemId = orderItem.Id;
                            await _productOrderMappingService.UpdateProductOrderMappingAsync(accoOrderMappingByShoppingCart);
                        }
                        else if (await _apolloCoreService.IsRentalAsync(orderItem.ProductId))
                        {
                            var aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(accoOrderMappingByShoppingCart.ProductAvailabilityId);
                            if (aa != null)
                            {
                                aa.Remaining -= sc.Quantity;
                                if (aa.Remaining == 0)
                                {
                                    if (order.PaymentStatus == PaymentStatus.Paid)
                                        aa.Status = (int)ProductAvailabilityStatus.Booked;
                                    else
                                        aa.Status = (int)ProductAvailabilityStatus.NotAvailable;
                                }
                                await _productAvailabilityService.UpdateProductAvailabilityAsync(aa);
                            }

                            // Update OrderItemId
                            accoOrderMappingByShoppingCart.OrderItemId = orderItem.Id;
                            await _productOrderMappingService.UpdateProductOrderMappingAsync(accoOrderMappingByShoppingCart);
                        }
                    }
                }

                // Block out End Lead time Availability 

                if (_apolloCoreSettings.DefaultEndLeadtime != 0 && endLeadtimeAA != null)
                {
                    DateTime endDate = endLeadtimeAA.RelatedDate.AddDays(_apolloCoreSettings.DefaultEndLeadtime + 1);
                    var aaList = _productAvailabilityService.GetAllAccommodationAvailabilitiesForProduct(endLeadtimeAA.ProductId, endLeadtimeAA.EndDate, endDate);
                    if (aaList.Count() != 0)
                    {
                        foreach (var aa in aaList)
                        {
                            if (aa.Status == (int)ProductAvailabilityStatus.Available && aa.Remaining > 0)
                            {
                                aa.Remaining -= 1;
                                if (aa.Remaining == 0)
                                {
                                    aa.Status = (int)ProductAvailabilityStatus.NotAvailable;
                                }
                                await _productAvailabilityService.UpdateProductAvailabilityAsync(aa);
                            }
                        }
                    }
                }
            }
        }

        await _shoppingCartService.ClearShoppingCartAsync(details.Customer, order.StoreId);
    }

    /// <summary>
    /// Gets a value indicating whether cancel is allowed (Paid / Cancelled blocked).
    /// MyobSynced is gated asynchronously via <see cref="IApolloCoreService.CanCustomerCancelOrderAsync"/>.
    /// </summary>
    public override bool CanCancelOrder(Order order)
    {
        if (order == null)
            return false;

        if (order.OrderStatus == OrderStatus.Cancelled)
            return false;

        if (order.PaymentStatus == PaymentStatus.Paid)
            return false;

        return true;
    }

    /// <summary>
    /// Cancels order
    /// </summary>
    /// <param name="order">Order</param>
    /// <param name="notifyCustomer">True to notify customer</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task CancelOrderAsync(Order order, bool notifyCustomer)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (!CanCancelOrder(order))
            throw new NopException("Cannot do cancel for order.");

        //Adjust inventory
        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
        foreach (var orderItem in orderItems)
        {
            // Check for Apollo Product 

            if (await _apolloCoreService.IsApolloProductAsync(orderItem.ProductId))
            {
                var orderMappings = _productOrderMappingService.GetProductOrderMappingsByOrderItemId(orderItem.Id);
                if (orderMappings != null)
                {
                    foreach (var om in orderMappings)
                    {
                        var aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(om.ProductAvailabilityId);
                        if (aa != null)
                        {
                            if (aa.Remaining < aa.Available)
                                aa.Remaining += 1;

                            if ((await _apolloCoreService.IsAppointmentAsync(aa.ProductId) ||
                                 await _apolloCoreService.IsOptionBookingAsync(aa.ProductId) ||
                                 await _apolloCoreService.IsGeneralEventAsync(aa.ProductId)) &&
                                aa.Remaining == aa.Available &&
                                om.OrderItemId == 0)
                            {
                                // Delete as availability is not required for appointment
                                // // Note: do not delete for Appointment Event
                                await _productAvailabilityService.DeleteProductAvailabilityAsync(aa.Id);
                            }
                            else if (aa.Remaining > 0)
                            {
                                aa.Status = (int)ProductAvailabilityStatus.Available;
                                await _productAvailabilityService.UpdateProductAvailabilityAsync(aa);
                            }

                            om.IsDeleted = true;
                            await _productOrderMappingService.UpdateProductOrderMappingAsync(om);
                        }
                    }
                }
            }
        }

        await base.CancelOrderAsync(order, notifyCustomer);

        // Legacy storefront cancel: MarkOrderAsDeleted after CancelOrder when the order owner initiated cancel.
        // CustomOrderController.CancelOrder cannot override the non-virtual OrderController action.
        var currentCustomer = await _workContext.GetCurrentCustomerAsync();
        if (order.CustomerId == currentCustomer.Id && !order.Deleted)
            await _orderService.DeleteOrderAsync(order);
    }

    /// <summary>
    /// Marks order as paid
    /// </summary>
    /// <param name="order">Order</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task MarkOrderAsPaidAsync(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (!CanMarkOrderAsPaid(order))
            throw new NopException("You can't mark this order as paid");

        // Accommodation
        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
        foreach (var orderItem in orderItems)
        {
            // Check for Apollo Product 
            if (await _apolloCoreService.IsApolloProductAsync(orderItem.ProductId))
            {
                var orderMappings = _productOrderMappingService.GetProductOrderMappingsByOrderItemId(orderItem.Id);
                if (orderMappings != null)
                {
                    foreach (var om in orderMappings)
                    {
                        var accoMapping = await _productAvailabilityService.GetProductAvailabilityByIdAsync(om.ProductAvailabilityId);
                        if (accoMapping != null)
                        {

                            if (accoMapping.Status == (int)ProductAvailabilityStatus.NotAvailable)
                                accoMapping.Status = (int)ProductAvailabilityStatus.Booked;

                            await _productAvailabilityService.UpdateProductAvailabilityAsync(accoMapping);

                        }
                    }
                }
            }
        }

        await base.MarkOrderAsPaidAsync(order);

    }

    /// <summary>
    /// After paid processing (emails / OrderPaidEvent), allocate eVoucher barcodes via ClubSystem gate.
    /// Ensures Mark as paid / capture / paid-at-place-order all allocate even if the event consumer is skipped.
    /// </summary>
    protected override async Task ProcessOrderPaidAsync(Order order)
    {
        await base.ProcessOrderPaidAsync(order);
        await _eVoucherFulfillmentGate.HandleOrderPaidAsync(order);
    }

    /// <summary>
    /// Send a shipment — blocked for incomplete eVoucher barcode allocation.
    /// </summary>
    public override async Task ShipAsync(Shipment shipment, bool notifyCustomer)
    {
        ArgumentNullException.ThrowIfNull(shipment);

        var order = await _orderService.GetOrderByIdAsync(shipment.OrderId)
            ?? throw new NopException("Order cannot be loaded");

        if (await _apolloCoreService.IsEVoucherOrderAsync(order)
            && !await _eVoucherFulfillmentGate.AreBarcodesCompleteAsync(order))
        {
            throw new NopException("Cannot ship this order until all eVoucher barcodes are allocated.");
        }

        await base.ShipAsync(shipment, notifyCustomer);
    }

    #endregion

}
