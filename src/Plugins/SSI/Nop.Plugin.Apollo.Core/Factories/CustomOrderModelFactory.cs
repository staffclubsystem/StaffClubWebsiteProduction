using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Tax;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Affiliates;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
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
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Models.Orders;

namespace Nop.Plugin.Apollo.Core.Factories
{
    /// <summary>
    /// Represents the order model factory implementation
    /// </summary>
    public partial class CustomOrderModelFactory : OrderModelFactory
    {

        #region Fields

        protected readonly IApolloCoreService _apolloCoreService;
        protected readonly IShippingMethodAddressFieldReader _shippingMethodAddressFieldReader;

        #endregion

        #region Ctor

        public CustomOrderModelFactory(AddressSettings addressSettings,
            CatalogSettings catalogSettings,
            CurrencySettings currencySettings,
            IActionContextAccessor actionContextAccessor,
            IAddressModelFactory addressModelFactory,
            IAddressService addressService,
            IAffiliateService affiliateService,
            IBaseAdminModelFactory baseAdminModelFactory,
            ICountryService countryService,
            ICurrencyService currencyService,
            ICustomerService customerService,
            IDateTimeHelper dateTimeHelper,
            IDiscountService discountService,
            IDownloadService downloadService,
            IEncryptionService encryptionService,
            IGiftCardService giftCardService,
            ILocalizationService localizationService,
            IMeasureService measureService,
            IOrderProcessingService orderProcessingService,
            IOrderReportService orderReportService,
            IOrderService orderService,
            IPaymentPluginManager paymentPluginManager,
            IPaymentService paymentService,
            IPictureService pictureService,
            IPriceCalculationService priceCalculationService,
            IPriceFormatter priceFormatter,
            IProductAttributeService productAttributeService,
            IProductService productService,
            IReturnRequestService returnRequestService,
            IRewardPointService rewardPointService,
            ISettingService settingService,
            IShipmentService shipmentService,
            IShippingService shippingService,
            IStateProvinceService stateProvinceService,
            IStoreService storeService,
            ITaxService taxService,
            IUrlHelperFactory urlHelperFactory,
            IVendorService vendorService,
            IWarehouseService warehouseService,
            IWorkContext workContext,
            MeasureSettings measureSettings,
            NopHttpClient nopHttpClient,
            OrderSettings orderSettings,
            ShippingSettings shippingSettings,
            IUrlRecordService urlRecordService,
            TaxSettings taxSettings,
            IApolloCoreService apolloCoreService,
            IShippingMethodAddressFieldReader shippingMethodAddressFieldReader) : base(addressSettings,
                catalogSettings,
                currencySettings,
                actionContextAccessor,
                addressModelFactory,
                addressService,
                affiliateService,
                baseAdminModelFactory,
                countryService,
                currencyService,
                customerService,
                dateTimeHelper,
                discountService,
                downloadService,
                encryptionService,
                giftCardService,
                localizationService,
                measureService,
                orderProcessingService,
                orderReportService,
                orderService,
                paymentPluginManager,
                pictureService,
                priceCalculationService,
                priceFormatter,
                productAttributeService,
                productService,
                returnRequestService,
                rewardPointService,
                settingService,
                shipmentService,
                stateProvinceService,
                storeService,
                taxService,
                urlHelperFactory,
                vendorService,
                warehouseService,
                workContext,
                measureSettings,
                nopHttpClient,
                orderSettings,
                shippingSettings,
                urlRecordService,
                taxSettings)
        {
            _apolloCoreService = apolloCoreService;
            _shippingMethodAddressFieldReader = shippingMethodAddressFieldReader;
        }

        #endregion

        #region Methods

        protected override async Task PrepareOrderModelShippingInfoAsync(OrderModel model, Order order)
        {
            await base.PrepareOrderModelShippingInfoAsync(model, order);

            if (!model.IsShippable)
                return;

            if (order.PickupInStore && model.PickupAddress != null)
            {
                var methodKey = _shippingMethodAddressFieldReader.GetMethodKey(order.ShippingMethod, order.PickupInStore);
                var emailEnabled = await _shippingMethodAddressFieldReader.GetEmailEnabledForMethodAsync(methodKey);
                if (!emailEnabled)
                    model.PickupAddress.Email = string.Empty;
            }
        }

        public override async Task<OrderAddressModel> PrepareOrderAddressModelAsync(OrderAddressModel model, Order order, Address address)
        {
            await base.PrepareOrderAddressModelAsync(model, order, address);

            var isOrderShippingAddress = order.ShippingAddressId == address.Id &&
                order.ShippingStatus != ShippingStatus.ShippingNotRequired &&
                !order.PickupInStore;

            if (!isOrderShippingAddress)
                return model;

            var methodKey = _shippingMethodAddressFieldReader.GetMethodKey(order.ShippingMethod, false);
            var addressSettings = await _shippingMethodAddressFieldReader.GetAddressSettingsForMethodAsync(methodKey);
            var emailEnabled = await _shippingMethodAddressFieldReader.GetEmailEnabledForMethodAsync(methodKey);

            model.Address.EmailRequired = emailEnabled;
            model.Address.CompanyRequired = addressSettings.CompanyEnabled && addressSettings.CompanyRequired;
            model.Address.StreetAddressRequired = addressSettings.StreetAddressEnabled && addressSettings.StreetAddressRequired;
            model.Address.StreetAddress2Required = addressSettings.StreetAddress2Enabled && addressSettings.StreetAddress2Required;
            model.Address.CityRequired = addressSettings.CityEnabled && addressSettings.CityRequired;
            model.Address.CountyRequired = addressSettings.CountyEnabled && addressSettings.CountyRequired;
            model.Address.CountryRequired = addressSettings.CountryEnabled;
            model.Address.ZipPostalCodeRequired = addressSettings.ZipPostalCodeEnabled && addressSettings.ZipPostalCodeRequired;
            model.Address.PhoneRequired = addressSettings.PhoneEnabled && addressSettings.PhoneRequired;
            model.Address.FaxRequired = addressSettings.FaxEnabled && addressSettings.FaxRequired;

            if (addressSettings.CountryEnabled)
            {
                var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;
                var countries = await _countryService.GetAllCountriesForShippingAsync(languageId);
                model.Address.AvailableCountries = new List<SelectListItem>();

                if (addressSettings.CountryEnabled && !addressSettings.StreetAddressEnabled)
                {
                    model.Address.AvailableCountries.Add(new SelectListItem
                    {
                        Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Address.Fields.SelectWorkLocation"),
                        Value = "0"
                    });
                }

                foreach (var country in countries)
                {
                    model.Address.AvailableCountries.Add(new SelectListItem
                    {
                        Text = await _localizationService.GetLocalizedAsync(country, x => x.Name),
                        Value = country.Id.ToString(),
                        Selected = country.Id == model.Address.CountryId
                    });
                }
            }

            return model;
        }

        /// <summary>
        /// Prepare order item models
        /// </summary>
        /// <param name="models">List of order item models</param>
        /// <param name="order">Order</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        protected override async Task PrepareOrderItemModelsAsync(IList<OrderItemModel> models, Order order)
        {
            ArgumentNullException.ThrowIfNull(models);

            ArgumentNullException.ThrowIfNull(order);

            var primaryStoreCurrency = await _currencyService.GetCurrencyByIdAsync(_currencySettings.PrimaryStoreCurrencyId);

            //get order items
            var vendor = await _workContext.GetCurrentVendorAsync();
            var orderItems = await _orderService.GetOrderItemsAsync(order.Id, vendorId: vendor?.Id ?? 0);

            foreach (var orderItem in orderItems)
            {
                var product = await _productService.GetProductByIdAsync(orderItem.ProductId);

                string productName = product.Name;
                if (_apolloCoreService.IsEventTicket(product))
                {
                    if (product.ParentGroupedProductId != 0)
                    {
                        var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
                        if (parentProduct != null)
                            productName = parentProduct.Name + " - " + productName;
                    }
                }

                //fill in model values from the entity
                var orderItemModel = new OrderItemModel
                {
                    Id = orderItem.Id,
                    ProductId = orderItem.ProductId,
                    ProductName = productName,
                    Quantity = orderItem.Quantity,
                    IsDownload = product.IsDownload,
                    DownloadCount = orderItem.DownloadCount,
                    DownloadActivationType = product.DownloadActivationType,
                    IsDownloadActivated = orderItem.IsDownloadActivated,
                    UnitPriceInclTaxValue = orderItem.UnitPriceInclTax,
                    UnitPriceExclTaxValue = orderItem.UnitPriceExclTax,
                    DiscountInclTaxValue = orderItem.DiscountAmountInclTax,
                    DiscountExclTaxValue = orderItem.DiscountAmountExclTax,
                    SubTotalInclTaxValue = orderItem.PriceInclTax,
                    SubTotalExclTaxValue = orderItem.PriceExclTax,
                    AttributeInfo = orderItem.AttributeDescription
                };

                //fill in additional values (not existing in the entity)
                orderItemModel.Sku = await _productService.FormatSkuAsync(product, orderItem.AttributesXml);
                orderItemModel.VendorName = (await _vendorService.GetVendorByIdAsync(product.VendorId))?.Name;

                //picture
                var orderItemPicture = await _pictureService.GetProductPictureAsync(product, orderItem.AttributesXml);
                (orderItemModel.PictureThumbnailUrl, _) = await _pictureService.GetPictureUrlAsync(orderItemPicture, 75);

                //license file
                if (orderItem.LicenseDownloadId.HasValue)
                {
                    orderItemModel.LicenseDownloadGuid = (await _downloadService
                        .GetDownloadByIdAsync(orderItem.LicenseDownloadId.Value))?.DownloadGuid ?? Guid.Empty;
                }

                var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;

                //unit price
                orderItemModel.UnitPriceInclTax = await _priceFormatter
                    .FormatOrderPriceAsync(orderItem.UnitPriceInclTax, order.CurrencyRate, order.CustomerCurrencyCode,
                        _orderSettings.DisplayCustomerCurrencyOnOrders, primaryStoreCurrency, languageId, true, true);
                orderItemModel.UnitPriceExclTax = await _priceFormatter
                    .FormatOrderPriceAsync(orderItem.UnitPriceExclTax, order.CurrencyRate, order.CustomerCurrencyCode,
                        _orderSettings.DisplayCustomerCurrencyOnOrders, primaryStoreCurrency, languageId, false, true);

                //discounts
                orderItemModel.DiscountInclTax = await _priceFormatter
                    .FormatOrderPriceAsync(orderItem.DiscountAmountInclTax, order.CurrencyRate, order.CustomerCurrencyCode,
                        _orderSettings.DisplayCustomerCurrencyOnOrders, primaryStoreCurrency, languageId, true, true);
                orderItemModel.DiscountExclTax = await _priceFormatter
                    .FormatOrderPriceAsync(orderItem.DiscountAmountExclTax, order.CurrencyRate, order.CustomerCurrencyCode,
                        _orderSettings.DisplayCustomerCurrencyOnOrders, primaryStoreCurrency, languageId, false, true);

                //subtotal
                orderItemModel.SubTotalInclTax = await _priceFormatter
                    .FormatOrderPriceAsync(orderItem.PriceInclTax, order.CurrencyRate, order.CustomerCurrencyCode,
                        _orderSettings.DisplayCustomerCurrencyOnOrders, primaryStoreCurrency, languageId, true, true);
                orderItemModel.SubTotalExclTax = await _priceFormatter
                    .FormatOrderPriceAsync(orderItem.PriceExclTax, order.CurrencyRate, order.CustomerCurrencyCode,
                        _orderSettings.DisplayCustomerCurrencyOnOrders, primaryStoreCurrency, languageId, false, true);

                //recurring info
                if (product.IsRecurring)
                {
                    orderItemModel.RecurringInfo = string.Format(await _localizationService.GetResourceAsync("Admin.Orders.Products.RecurringPeriod"),
                        product.RecurringCycleLength, await _localizationService.GetLocalizedEnumAsync(product.RecurringCyclePeriod));
                }

                //rental info
                if (product.IsRental)
                {
                    var rentalStartDate = orderItem.RentalStartDateUtc.HasValue
                        ? _productService.FormatRentalDate(product, orderItem.RentalStartDateUtc.Value) : string.Empty;
                    var rentalEndDate = orderItem.RentalEndDateUtc.HasValue
                        ? _productService.FormatRentalDate(product, orderItem.RentalEndDateUtc.Value) : string.Empty;
                    orderItemModel.RentalInfo = string.Format(await _localizationService.GetResourceAsync("Order.Rental.FormattedDate"),
                        rentalStartDate, rentalEndDate);
                }

                //prepare return request models
                await PrepareReturnRequestBriefModelsAsync(orderItemModel.ReturnRequests, orderItem);

                //gift card identifiers
                orderItemModel.PurchasedGiftCardIds = (await _giftCardService
                    .GetGiftCardsByPurchasedWithOrderItemIdAsync(orderItem.Id)).Select(card => card.Id).ToList();

                models.Add(orderItemModel);
            }
        }

        #endregion

    }
}