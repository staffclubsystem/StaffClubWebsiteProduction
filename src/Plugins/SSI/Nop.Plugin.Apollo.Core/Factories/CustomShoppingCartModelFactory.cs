using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Vendors;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;
using Nop.Web.Factories;
using Nop.Web.Models.ShoppingCart;

namespace Nop.Plugin.Apollo.Core.Factories;

/// <summary>
/// Represents the shopping cart model factory
/// </summary>
public partial class CustomShoppingCartModelFactory : ShoppingCartModelFactory
{

    #region Fields

    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly ApolloCoreSettings _apolloCoreSettings;

    #endregion

    #region Ctor

    public CustomShoppingCartModelFactory(AddressSettings addressSettings,
        CaptchaSettings captchaSettings,
        CatalogSettings catalogSettings,
        CommonSettings commonSettings,
        CustomerSettings customerSettings,
        IAddressModelFactory addressModelFactory,
        IAddressService addressService,
        IAttributeParser<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeParser,
        IAttributeService<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeService,
        ICheckoutAttributeFormatter checkoutAttributeFormatter,
        ICountryService countryService,
        ICurrencyService currencyService,
        ICustomerService customerService,
        ICustomWishlistService customWishlistService,
        IDateTimeHelper dateTimeHelper,
        IDiscountService discountService,
        IDownloadService downloadService,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        IHttpContextAccessor httpContextAccessor,
        ILocalizationService localizationService,
        IOrderProcessingService orderProcessingService,
        IOrderTotalCalculationService orderTotalCalculationService,
        IPaymentPluginManager paymentPluginManager,
        IPaymentService paymentService,
        IPermissionService permissionService,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductAttributeFormatter productAttributeFormatter,
        IProductService productService,
        IShippingService shippingService,
        IShoppingCartService shoppingCartService,
        IShortTermCacheManager shortTermCacheManager,
        IStateProvinceService stateProvinceService,
        IStaticCacheManager staticCacheManager,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        ITaxService taxService,
        IUrlRecordService urlRecordService,
        IVendorService vendorService,
        IWebHelper webHelper,
        IWorkContext workContext,
        MediaSettings mediaSettings,
        OrderSettings orderSettings,
        RewardPointsSettings rewardPointsSettings,
        ShippingSettings shippingSettings,
        ShoppingCartSettings shoppingCartSettings,
        TaxSettings taxSettings,
        VendorSettings vendorSettings,
        ApolloCoreSettings apolloCoreSettings,
        IProductAvailabilityService productAvailabilityService,
        IProductOrderMappingService productOrderMappingService) : base(addressSettings,
            captchaSettings,
            catalogSettings,
            commonSettings,
            customerSettings,
            addressModelFactory,
            addressService,
            checkoutAttributeParser,
            checkoutAttributeService,
            checkoutAttributeFormatter,
            countryService,
            currencyService,
            customerService,
            customWishlistService,
            dateTimeHelper,
            discountService,
            downloadService,
            genericAttributeService,
            giftCardService,
            httpContextAccessor,
            localizationService,
            orderProcessingService,
            orderTotalCalculationService,
            paymentPluginManager,
            paymentService,
            permissionService,
            pictureService,
            priceFormatter,
            productAttributeFormatter,
            productService,
            shippingService,
            shoppingCartService,
            shortTermCacheManager,
            stateProvinceService,
            staticCacheManager,
            storeContext,
            storeMappingService,
            taxService,
            urlRecordService,
            vendorService,
            webHelper,
            workContext,
            mediaSettings,
            orderSettings,
            rewardPointsSettings,
            shippingSettings,
            shoppingCartSettings,
            taxSettings,
            vendorSettings)
    {
        _productAvailabilityService = productAvailabilityService;
        _productOrderMappingService = productOrderMappingService;
        _apolloCoreSettings = apolloCoreSettings;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Prepare the shopping cart item model
    /// </summary>
    /// <param name="cart">List of the shopping cart item</param>
    /// <param name="aaom">Accommodation Availability Order Mapping</param>
    /// <param name="sci">Shopping cart item</param>/// 
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the shopping cart item model
    /// </returns>
    protected virtual async Task<ShoppingCartModel.ShoppingCartItemModel> CustomPrepareShoppingCartItemModelAsync(IList<ShoppingCartItem> cart, 
        ShoppingCartItem sci, ProductAvailabilityOrderMapping aaom)
    {
        ArgumentNullException.ThrowIfNull(cart);

        ArgumentNullException.ThrowIfNull(sci);

        var product = await _productService.GetProductByIdAsync(sci.ProductId);

        aaom.Product = product;

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        bool isCalendarProduct = apolloCoreService.IsAccommodation(product) || 
            apolloCoreService.IsCalendarRental(product) ||
            apolloCoreService.IsReservationSite(product);

        // Custom Product name for Events
        string productName = product.Name;
        if (apolloCoreService.IsEventTicket(product))
        {
            if (product.ParentGroupedProductId != 0)
            {
                var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
                if (parentProduct != null)
                    productName = parentProduct.Name + " - " + productName;
            }
        }
        else
        {
            productName = await _localizationService.GetLocalizedAsync(product, x => x.Name);
        }

        var cartItemModel = new ShoppingCartModel.ShoppingCartItemModel
        {
            Id = sci.Id,
            Sku = await _productService.FormatSkuAsync(product, sci.AttributesXml),
            VendorName = _vendorSettings.ShowVendorOnOrderDetailsPage ? (await _vendorService.GetVendorByProductIdAsync(product.Id))?.Name : string.Empty,
            ProductId = sci.ProductId,
            ProductName = productName,
            ProductSeName = await _urlRecordService.GetSeNameAsync(product),
            Quantity = isCalendarProduct ? 1 : sci.Quantity,
            AttributeInfo = await _productAttributeFormatter.FormatAttributesAsync(product, sci.AttributesXml),
        };

        //allow editing?
        //1. setting enabled?
        //2. simple product?
        //3. has attribute or gift card?
        //4. visible individually?
        cartItemModel.AllowItemEditing = _shoppingCartSettings.AllowCartItemEditing &&
                                         product.ProductType == ProductType.SimpleProduct &&
                                         (!string.IsNullOrEmpty(cartItemModel.AttributeInfo) ||
                                          product.IsGiftCard) &&
                                         product.VisibleIndividually;

        //disable removal?
        //1. do other items require this one?
        cartItemModel.DisableRemoval = (await _shoppingCartService.GetProductsRequiringProductAsync(cart, product)).Any();

        //allowed quantities
        var allowedQuantities = _productService.ParseAllowedQuantities(product);
        foreach (var qty in allowedQuantities)
        {
            cartItemModel.AllowedQuantities.Add(new SelectListItem
            {
                Text = qty.ToString(),
                Value = qty.ToString(),
                Selected = sci.Quantity == qty
            });
        }

        //recurring info
        if (product.IsRecurring)
            cartItemModel.RecurringInfo = string.Format(await _localizationService.GetResourceAsync("ShoppingCart.RecurringPeriod"),
                    product.RecurringCycleLength, await _localizationService.GetLocalizedEnumAsync(product.RecurringCyclePeriod));

        //rental info
        if (product.IsRental)
        {
            var rentalStartDate = sci.RentalStartDateUtc.HasValue
                ? _productService.FormatRentalDate(product, sci.RentalStartDateUtc.Value)
                : string.Empty;
            var rentalEndDate = sci.RentalEndDateUtc.HasValue
                ? _productService.FormatRentalDate(product, sci.RentalEndDateUtc.Value)
                : string.Empty;
            cartItemModel.RentalInfo =
                string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.ShoppingCart.Rental.FormattedDate"),
                    rentalStartDate, rentalEndDate);
        }

        //unit prices
        if (product.CallForPrice &&
            //also check whether the current user is impersonated
            (!_orderSettings.AllowAdminsToBuyCallForPriceProducts || _workContext.OriginalCustomerIfImpersonated == null))
        {
            cartItemModel.UnitPrice = await _localizationService.GetResourceAsync("Products.CallForPrice");
        }
        else
        {
            if (isCalendarProduct)
            {
                var (shoppingCartUnitPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, aaom.Aa.ProductCost);
                var shoppingCartUnitPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(shoppingCartUnitPriceWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());
                cartItemModel.UnitPrice = await _priceFormatter.FormatPriceAsync(shoppingCartUnitPriceWithDiscount);
            }
            else
            {
                var (shoppingCartUnitPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, (await _shoppingCartService.GetUnitPriceAsync(sci, true)).unitPrice);
                var shoppingCartUnitPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(shoppingCartUnitPriceWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());
                cartItemModel.UnitPrice = await _priceFormatter.FormatPriceAsync(shoppingCartUnitPriceWithDiscount);
            }
        }
        //subtotal, discount
        if (product.CallForPrice &&
            //also check whether the current user is impersonated
            (!_orderSettings.AllowAdminsToBuyCallForPriceProducts || _workContext.OriginalCustomerIfImpersonated == null))
        {
            cartItemModel.SubTotal = await _localizationService.GetResourceAsync("Products.CallForPrice");
        }
        else
        {
            //sub total
            var (subTotal, shoppingCartItemDiscountBase, _, maximumDiscountQty) = await _shoppingCartService.GetSubTotalAsync(sci, true);
            var (shoppingCartItemSubTotalWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, subTotal);
            var shoppingCartItemSubTotalWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(shoppingCartItemSubTotalWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());
            cartItemModel.SubTotal = await _priceFormatter.FormatPriceAsync(shoppingCartItemSubTotalWithDiscount);
            cartItemModel.MaximumDiscountedQty = maximumDiscountQty;

            //display an applied discount amount
            if (shoppingCartItemDiscountBase > decimal.Zero)
            {
                (shoppingCartItemDiscountBase, _) = await _taxService.GetProductPriceAsync(product, shoppingCartItemDiscountBase);
                if (shoppingCartItemDiscountBase > decimal.Zero)
                {
                    var shoppingCartItemDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(shoppingCartItemDiscountBase, await _workContext.GetWorkingCurrencyAsync());
                    cartItemModel.Discount = await _priceFormatter.FormatPriceAsync(shoppingCartItemDiscount);
                }
            }
        }

        //picture
        if (_shoppingCartSettings.ShowProductImagesOnShoppingCart)
        {
            cartItemModel.Picture = await PrepareCartItemPictureModelAsync(sci,
                _mediaSettings.CartThumbPictureSize, true, cartItemModel.ProductName);
        }

        //item warnings
        var itemWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(
            await _workContext.GetCurrentCustomerAsync(),
            sci.ShoppingCartType,
            product,
            sci.StoreId,
            sci.AttributesXml,
            sci.CustomerEnteredPrice,
            sci.RentalStartDateUtc,
            sci.RentalEndDateUtc,
            sci.Quantity,
            false,
            sci.Id);
        foreach (var warning in itemWarnings)
            cartItemModel.Warnings.Add(warning);

        return cartItemModel;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Prepare the shopping cart model
    /// </summary>
    /// <param name="model">Shopping cart model</param>
    /// <param name="cart">List of the shopping cart item</param>
    /// <param name="isEditable">Whether model is editable</param>
    /// <param name="validateCheckoutAttributes">Whether to validate checkout attributes</param>
    /// <param name="prepareAndDisplayOrderReviewData">Whether to prepare and display order review data</param>
    /// <returns>Shopping cart model</returns>
    public override async Task<ShoppingCartModel> PrepareShoppingCartModelAsync(ShoppingCartModel model,
        IList<ShoppingCartItem> cart, bool isEditable = true,
        bool validateCheckoutAttributes = false,
        bool prepareAndDisplayOrderReviewData = false)
    {
        ArgumentNullException.ThrowIfNull(cart);

        ArgumentNullException.ThrowIfNull(model);

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();
        var currentCustomer = await _workContext.GetCurrentCustomerAsync();
        var hasOutstandingUnpaid = await apolloCoreService.HasOutstandingUnpaidOrdersAsync(currentCustomer);
        if (hasOutstandingUnpaid)
        {
            model.HideCheckoutButton = true;
            model.CustomProperties["HideCheckoutForUnpaidOrder"] = "true";
        }

        //simple properties
        model.OnePageCheckoutEnabled = _orderSettings.OnePageCheckoutEnabled;

        if (!cart.Any())
            return model;

        model.IsEditable = isEditable;
        model.ShowProductImages = _shoppingCartSettings.ShowProductImagesOnShoppingCart;
        model.ShowSku = _catalogSettings.ShowSkuOnProductDetailsPage;
        model.ShowVendorName = _vendorSettings.ShowVendorOnOrderDetailsPage;
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var checkoutAttributesXml = await _genericAttributeService.GetAttributeAsync<string>(await _workContext.GetCurrentCustomerAsync(),
            NopCustomerDefaults.CheckoutAttributes, (await _storeContext.GetCurrentStoreAsync()).Id);
        var minOrderSubtotalAmountOk = await _orderProcessingService.ValidateMinOrderSubtotalAmountAsync(cart);
        if (!minOrderSubtotalAmountOk)
        {
            var minOrderSubtotalAmount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(_orderSettings.MinOrderSubtotalAmount, await _workContext.GetWorkingCurrencyAsync());
            model.MinOrderSubtotalWarning = string.Format(await _localizationService.GetResourceAsync("Checkout.MinOrderSubtotalAmount"), await _priceFormatter.FormatPriceAsync(minOrderSubtotalAmount, true, false));
        }

        model.TermsOfServiceOnShoppingCartPage = _orderSettings.TermsOfServiceOnShoppingCartPage;
        model.TermsOfServiceOnOrderConfirmPage = _orderSettings.TermsOfServiceOnOrderConfirmPage;
        model.TermsOfServicePopup = _commonSettings.PopupForTermsOfServiceLinks;
        model.DisplayTaxShippingInfo = _catalogSettings.DisplayTaxShippingInfoShoppingCart;

        //discount and gift card boxes
        model.DiscountBox.Display = _shoppingCartSettings.ShowDiscountBox;
        var discountCouponCodes = await _customerService.ParseAppliedDiscountCouponCodesAsync(await _workContext.GetCurrentCustomerAsync());

        foreach (var couponCode in discountCouponCodes)
        {
            var discount = await (await _discountService.GetAllDiscountsAsync(couponCode: couponCode))
                .FirstOrDefaultAwaitAsync(async d => d.RequiresCouponCode && (await _discountService.ValidateDiscountAsync(d, customer, discountCouponCodes)).IsValid);
            if (discount != null)
            {
                model.DiscountBox.AppliedDiscountsWithCodes.Add(new ShoppingCartModel.DiscountBoxModel.DiscountInfoModel()
                {
                    Id = discount.Id,
                    CouponCode = discount.CouponCode
                });
            }
        }

        model.GiftCardBox.Display = _shoppingCartSettings.ShowGiftCardBox;

        //cart warnings
        var cartWarnings = await _shoppingCartService.GetShoppingCartWarningsAsync(cart, checkoutAttributesXml, validateCheckoutAttributes);
        foreach (var warning in cartWarnings)
            model.Warnings.Add(warning);

        //checkout attributes
        model.CheckoutAttributes = await PrepareCheckoutAttributeModelsAsync(cart);

        //cart items
        foreach (var sci in cart)
        {
            //Apollo : splitting apollo order items if configured
            bool canSplit = false;
            if (_apolloCoreSettings.SeparateProductBookings && await apolloCoreService.IsAccommodationAsync(sci.ProductId))
            {
                var productAvailability = _productAvailabilityService.GetAllAccommodationAvailabilities(sci.ProductId, null, ProductAvailabilityStatus.Available).FirstOrDefault();
                if (productAvailability != null)
                {
                    var accSpan = (productAvailability.EndDate - productAvailability.RelatedDate).TotalDays;

                    if (accSpan == 1)
                        canSplit = true;
                }

                if (canSplit)
                {
                    var cartAaom = new List<ProductAvailabilityOrderMapping>();

                    var productAvailabilityOrderMappings = _productOrderMappingService.GetProductAvailabilityOrderMappingsByShoppingCartItemId(sci.Id);
                    if (productAvailabilityOrderMappings.Count() > 0)
                    {
                        foreach (var aaom in productAvailabilityOrderMappings)
                        {
                            bool addCartAom = true;
                            aaom.Scim = await CustomPrepareShoppingCartItemModelAsync(cart, sci, aaom);

                            foreach (var caaam in cartAaom)
                            {
                                if (aaom.Product.Id == caaam.Product.Id && aaom.Aa.ProductCost == caaam.Aa.ProductCost)
                                {
                                    caaam.Scim.Quantity++;
                                    caaam.Scim.AttributeInfo += "," + aaom.Aa.RelatedDate.ToLongDateString();
                                    addCartAom = false;
                                    break;
                                }
                            }

                            if (addCartAom)
                            {
                                string[] attributes = aaom.Scim.AttributeInfo.Split("<br />");
                                if (cartAaom.Count() == 0)
                                {
                                    for (int i = 2; i <= attributes.Count() - 1; i++)
                                        aaom.Attributes += "<br />" + attributes[i];
                                }
                                else
                                {
                                    aaom.Attributes = cartAaom[0].Attributes;
                                }

                                aaom.Scim.AttributeInfo = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Attributes.BookingDate") + " " + aaom.Aa.RelatedDate.ToLongDateString();
                                cartAaom.Add(aaom);
                            }

                        }
                    }

                    foreach (var aaom in cartAaom)
                    {
                        aaom.Scim.AttributeInfo += aaom.Attributes;
                        var (subTotalWithDiscountBase, _) = await _taxService.GetProductPriceAsync(aaom.Product, aaom.Scim.Quantity * aaom.Aa.ProductCost);
                        var shoppingCartUnitPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(subTotalWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());
                        aaom.Scim.SubTotal = await _priceFormatter.FormatPriceAsync(shoppingCartUnitPriceWithDiscount);
                        model.Items.Add(aaom.Scim);
                    }
                }
            }

            if (!canSplit)
            {
                var cartItemModel = await PrepareShoppingCartItemModelAsync(cart, sci);
                model.Items.Add(cartItemModel);
            }
        }

        //payment methods
        //all payment methods (do not filter by country here as it could be not specified yet)
        var paymentMethods = await (await _paymentPluginManager
            .LoadActivePluginsAsync(await _workContext.GetCurrentCustomerAsync(), (await _storeContext.GetCurrentStoreAsync()).Id))
            .WhereAwait(async pm => !await pm.HidePaymentMethodAsync(cart)).ToListAsync();
        //payment methods displayed during checkout (not with "Button" type)
        var nonButtonPaymentMethods = paymentMethods
            .Where(pm => pm.PaymentMethodType != PaymentMethodType.Button)
            .ToList();
        //"button" payment methods(*displayed on the shopping cart page)
        var buttonPaymentMethods = paymentMethods
            .Where(pm => pm.PaymentMethodType == PaymentMethodType.Button)
            .ToList();
        foreach (var pm in buttonPaymentMethods)
        {
            if (await _shoppingCartService.ShoppingCartIsRecurringAsync(cart) && pm.RecurringPaymentType == RecurringPaymentType.NotSupported)
                continue;

            var viewComponent = pm.GetPublicViewComponent();
            model.ButtonPaymentMethodViewComponents.Add(viewComponent);
        }
        //hide "Checkout" button if we have only "Button" payment methods
        model.HideCheckoutButton = model.HideCheckoutButton || (!nonButtonPaymentMethods.Any() && model.ButtonPaymentMethodViewComponents.Any());

        //order review data
        if (prepareAndDisplayOrderReviewData)
        {
            model.OrderReviewData = await PrepareOrderReviewDataModelAsync(cart);
        }

        return model;
    }

    /// <summary>
    /// When billing address step is disabled, Confirm Order / order review must show shipping as billing
    /// (Nop default keeps the customer's previous billing address).
    /// </summary>
    protected override async Task<ShoppingCartModel.OrderReviewDataModel> PrepareOrderReviewDataModelAsync(IList<ShoppingCartItem> cart)
    {
        var model = await base.PrepareOrderReviewDataModelAsync(cart);

        if (!_orderSettings.DisableBillingAddressCheckoutStep || !model.IsShippable || model.SelectedPickupInStore)
            return model;

        var customer = await _workContext.GetCurrentCustomerAsync();
        var shippingAddress = await _customerService.GetCustomerShippingAddressAsync(customer);
        if (shippingAddress == null)
            return model;

        // Keep customer billing in sync so PlaceOrder and the confirm panel match.
        if (customer.BillingAddressId != shippingAddress.Id)
        {
            customer.BillingAddressId = shippingAddress.Id;
            await _customerService.UpdateCustomerAsync(customer);
        }

        await _addressModelFactory.PrepareAddressModelAsync(model.BillingAddress,
            address: shippingAddress,
            excludeProperties: false,
            addressSettings: _addressSettings);

        return model;
    }

    /// <inheritdoc />
    public override async Task<MiniShoppingCartModel> PrepareMiniShoppingCartModelAsync()
    {
        var model = await base.PrepareMiniShoppingCartModelAsync();

        if (model.TotalProducts > 0 &&
            await EngineContext.Current.Resolve<IApolloCoreService>().HasOutstandingUnpaidOrdersAsync(await _workContext.GetCurrentCustomerAsync()))
        {
            model.CustomProperties["HideFlyoutCheckoutForUnpaidOrder"] = "true";
        }

        return model;
    }

    #endregion

}