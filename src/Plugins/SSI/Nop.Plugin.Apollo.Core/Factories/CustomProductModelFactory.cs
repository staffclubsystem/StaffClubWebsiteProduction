using Microsoft.AspNetCore.Http;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Seo;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Vendors;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Shipping.Date;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;
using Nop.Web.Factories;
using Nop.Web.Models.Catalog;
using Nop.Web.Models.Media;

namespace Nop.Plugin.Apollo.Core.Factories;

/// <summary>
/// Represents the product model factory
/// </summary>
public partial class CustomProductModelFactory: ProductModelFactory, ICustomProductModelFactory
{

    #region Fields

    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly ApolloCoreSettings _apolloCoreSettings;

    #endregion

    #region Ctor

    public CustomProductModelFactory(CaptchaSettings captchaSettings,
        CatalogSettings catalogSettings,
        CustomerSettings customerSettings,
        ICategoryService categoryService,
        ICurrencyService currencyService,
        ICustomerService customerService,
        ICustomWishlistService customWishlistService,
        IDateRangeService dateRangeService,
        IDateTimeHelper dateTimeHelper,
        IDownloadService downloadService,
        IGenericAttributeService genericAttributeService,
        IJsonLdModelFactory jsonLdModelFactory,
        ILocalizationService localizationService,
        IManufacturerService manufacturerService,
        IPermissionService permissionService,
        IPictureService pictureService,
        IPriceCalculationService priceCalculationService,
        IPriceFormatter priceFormatter,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IProductReviewService productReviewService,
        IProductService productService,
        IProductTagService productTagService,
        IProductTemplateService productTemplateService,
        IReviewTypeService reviewTypeService,
        IShoppingCartService shoppingCartService,
        ISpecificationAttributeService specificationAttributeService,
        IStaticCacheManager staticCacheManager,
        IStoreContext storeContext,
        IStoreService storeService,
        IShoppingCartModelFactory shoppingCartModelFactory,
        ITaxService taxService,
        IUrlRecordService urlRecordService,
        IVendorService vendorService,
        IVideoService videoService,
        IWebHelper webHelper,
        IWorkContext workContext,
        MediaSettings mediaSettings,
        OrderSettings orderSettings,
        SeoSettings seoSettings,
        ShippingSettings shippingSettings,
        VendorSettings vendorSettings,
        IHttpContextAccessor httpContextAccessor,
        ApolloCoreSettings apolloCoreSettings) : base(captchaSettings,
            catalogSettings,
            customerSettings,
            categoryService,
            currencyService,
            customerService,
            customWishlistService,
            dateRangeService,
            dateTimeHelper,
            downloadService,
            genericAttributeService,
            jsonLdModelFactory,
            localizationService,
            manufacturerService,
            permissionService,
            pictureService,
            priceCalculationService,
            priceFormatter,
            productAttributeParser,
            productAttributeService,
            productReviewService,
            productService,
            productTagService,
            productTemplateService,
            reviewTypeService,
            shoppingCartService,
            specificationAttributeService,
            staticCacheManager,
            storeContext,
            storeService,
            shoppingCartModelFactory,
            taxService,
            urlRecordService,
            vendorService,
            videoService,
            webHelper,
            workContext,
            mediaSettings,
            orderSettings,
            seoSettings,
            shippingSettings,
            vendorSettings)
    {
        _httpContextAccessor = httpContextAccessor;
        _apolloCoreSettings = apolloCoreSettings;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    /// <summary>
    /// Prepare the group product details model
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="updateCartItem">Updated shopping cart item</param>
    /// <param name="isAssociatedProduct">Whether the product is associated</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the product details model
    /// </returns>
    public virtual async Task<ProductDetailsModel> PrepareGroupedProductDetailsModelAsync(Product product, List<Product> availableProducts, 
        bool includeAssociatedProducts = false, bool includeAvailableProducts = false, bool isAssociatedProduct = false)
    {
        ArgumentNullException.ThrowIfNull(product);

        //standard properties
        var model = new ProductDetailsModel
        {
            Id = product.Id,
            Name = await _localizationService.GetLocalizedAsync(product, x => x.Name),
            ShortDescription = await _localizationService.GetLocalizedAsync(product, x => x.ShortDescription),
            FullDescription = await _localizationService.GetLocalizedAsync(product, x => x.FullDescription),
            MetaKeywords = await _localizationService.GetLocalizedAsync(product, x => x.MetaKeywords),
            MetaDescription = await _localizationService.GetLocalizedAsync(product, x => x.MetaDescription),
            MetaTitle = await _localizationService.GetLocalizedAsync(product, x => x.MetaTitle),
            SeName = await _urlRecordService.GetSeNameAsync(product),
            ProductType = product.ProductType,
            ShowSku = _catalogSettings.ShowSkuOnProductDetailsPage,
            Sku = product.Sku,
            ShowManufacturerPartNumber = _catalogSettings.ShowManufacturerPartNumber,
            FreeShippingNotificationEnabled = _catalogSettings.ShowFreeShippingNotification,
            ManufacturerPartNumber = product.ManufacturerPartNumber,
            ShowGtin = _catalogSettings.ShowGtin,
            Gtin = product.Gtin,
            ManageInventoryMethod = (ManageInventoryMethod)2,
            StockAvailability = await _productService.FormatStockMessageAsync(product, string.Empty),
            HasSampleDownload = product.IsDownload && product.HasSampleDownload,
            DisplayDiscontinuedMessage = !product.Published && _catalogSettings.DisplayDiscontinuedMessageForUnpublishedProducts,
            AvailableEndDate = product.AvailableEndDateTimeUtc,
            VisibleIndividually = product.VisibleIndividually,
            AllowAddingOnlyExistingAttributeCombinations = product.AllowAddingOnlyExistingAttributeCombinations
        };

        //automatically generate product description?
        if (_seoSettings.GenerateProductMetaDescription && string.IsNullOrEmpty(model.MetaDescription))
        {
            //based on short description
            model.MetaDescription = model.ShortDescription;
        }

        //shipping info
        model.IsShipEnabled = false;

        //email a friend
        model.EmailAFriendEnabled = _catalogSettings.EmailAFriendEnabled;
        //compare products
        model.CompareProductsEnabled = _catalogSettings.CompareProductsEnabled;
        //store name
        model.CurrentStoreName = await _localizationService.GetLocalizedAsync(await _storeContext.GetCurrentStoreAsync(), x => x.Name);

        //vendor details
        if (_vendorSettings.ShowVendorOnProductDetailsPage)
        {
            var vendor = await _vendorService.GetVendorByIdAsync(product.VendorId);
            if (vendor != null && !vendor.Deleted && vendor.Active)
            {
                model.ShowVendor = true;

                model.VendorModel = new VendorBriefInfoModel
                {
                    Id = vendor.Id,
                    Name = await _localizationService.GetLocalizedAsync(vendor, x => x.Name),
                    SeName = await _urlRecordService.GetSeNameAsync(vendor),
                };
            }
        }

        //page sharing
        if (_catalogSettings.ShowShareButton && !string.IsNullOrEmpty(_catalogSettings.PageShareCode))
        {
            var shareCode = _catalogSettings.PageShareCode;
            if (_webHelper.IsCurrentConnectionSecured())
            {
                //need to change the add this link to be https linked when the page is, so that the page doesn't ask about mixed mode when viewed in https...
                shareCode = shareCode.Replace("http://", "https://");
            }

            model.PageShareCode = shareCode;
        }

        switch (product.ManageInventoryMethod)
        {
            case ManageInventoryMethod.ManageStock:
                model.InStock = product.BackorderMode != BackorderMode.NoBackorders
                    || await _productService.GetTotalStockQuantityAsync(product) > 0;
                model.DisplayBackInStockSubscription = !model.InStock && product.AllowBackInStockSubscriptions;
                break;

            case ManageInventoryMethod.ManageStockByAttributes:
                model.InStock = (await _productAttributeService
                    .GetAllProductAttributeCombinationsAsync(product.Id))
                    ?.Any(c => c.StockQuantity > 0 || c.AllowOutOfStockOrders)
                    ?? false;
                break;
        }

        //breadcrumb
        //do not prepare this model for the associated products. anyway it's not used
        if (_catalogSettings.CategoryBreadcrumbEnabled && !isAssociatedProduct)
        {
            model.Breadcrumb = await PrepareProductBreadcrumbModelAsync(product);
        }

        //product tags
        //do not prepare this model for the associated products. anyway it's not used
        if (!isAssociatedProduct)
        {
            model.ProductTags = await PrepareProductTagModelsAsync(product);
        }

        //pictures and videos
        model.DefaultPictureZoomEnabled = _mediaSettings.DefaultPictureZoomEnabled;
        IList<PictureModel> allPictureModels;
        IList<VideoModel> allVideoModels;
        (model.DefaultPictureModel, allPictureModels, allVideoModels) = await PrepareProductDetailsPictureModelAsync(product, isAssociatedProduct);
        model.PictureModels = allPictureModels;
        model.VideoModels = allVideoModels;

        //price
        model.ProductPrice = await PrepareProductPriceModelAsync(product);

        //gift card
        if (product.IsGiftCard)
        {
            model.GiftCard.IsGiftCard = true;
            model.GiftCard.GiftCardType = product.GiftCardType;

            model.GiftCard.SenderName = await _customerService.GetCustomerFullNameAsync(await _workContext.GetCurrentCustomerAsync());
            model.GiftCard.SenderEmail = (await _workContext.GetCurrentCustomerAsync()).Email;
        }

        //product attributes
        model.ProductAttributes = await PrepareProductAttributeModelsAsync(product, null);

        //product specifications
        //do not prepare this model for the associated products. anyway it's not used
        if (!isAssociatedProduct)
        {
            model.ProductSpecificationModel = await PrepareProductSpecificationModelAsync(product);
        }

        //product review overview
        model.ProductReviewOverview = await PrepareProductReviewOverviewModelAsync(product);

        //tier prices
        if (await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES))
            model.TierPrices = await PrepareProductTierPriceModelsAsync(product);

        //manufacturers
        model.ProductManufacturers = await PrepareProductManufacturerModelsAsync(product);

        model.IsRental = product.IsRental;

        //estimate shipping
        if (_shippingSettings.EstimateShippingProductPageEnabled && !model.IsFreeShipping)
        {
            var wrappedProduct = new ShoppingCartItem
            {
                StoreId = (await _storeContext.GetCurrentStoreAsync()).Id,
                ShoppingCartTypeId = (int)ShoppingCartType.ShoppingCart,
                CustomerId = (await _workContext.GetCurrentCustomerAsync()).Id,
                ProductId = product.Id,
                CreatedOnUtc = DateTime.UtcNow
            };

            var estimateShippingModel = await _shoppingCartModelFactory.PrepareEstimateShippingModelAsync(new[] { wrappedProduct });

            model.ProductEstimateShipping.ProductId = product.Id;
            model.ProductEstimateShipping.RequestDelay = estimateShippingModel.RequestDelay;
            model.ProductEstimateShipping.Enabled = estimateShippingModel.Enabled;
            model.ProductEstimateShipping.CountryId = estimateShippingModel.CountryId;
            model.ProductEstimateShipping.StateProvinceId = estimateShippingModel.StateProvinceId;
            model.ProductEstimateShipping.ZipPostalCode = estimateShippingModel.ZipPostalCode;
            model.ProductEstimateShipping.UseCity = estimateShippingModel.UseCity;
            model.ProductEstimateShipping.City = estimateShippingModel.City;
            model.ProductEstimateShipping.AvailableCountries = estimateShippingModel.AvailableCountries;
            model.ProductEstimateShipping.AvailableStates = estimateShippingModel.AvailableStates;
        }

        //associated products
        if (product.ProductType == ProductType.GroupedProduct && includeAssociatedProducts)
        {
            //ensure no circular references
            if (!isAssociatedProduct)
            {
                var associatedProducts = await _productService.GetAssociatedProductsAsync(product.Id, (await _storeContext.GetCurrentStoreAsync()).Id);
                foreach (var associatedProduct in associatedProducts)
                    model.AssociatedProducts.Add(await PrepareProductDetailsModelAsync(associatedProduct, null, true));
            }
        }
        
        if (includeAvailableProducts)
        {
            if (!isAssociatedProduct)
            {
                foreach (var associatedProduct in availableProducts)
                {
                    var productDetailsModel = await PrepareProductDetailsModelAsync(associatedProduct, null, true);
                    model.AssociatedProducts.Add(productDetailsModel);
                }
            }
        }

        return model;
    }

    /// <summary>
    /// Prepare the grouped product overview price model
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="priceModel">Price model</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected override async Task PrepareGroupedProductPriceModelAsync(Product product, ProductPriceModel priceModel)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var associatedProducts = await _productService.GetAssociatedProductsAsync(product.Id,
            store.Id);

        if (!associatedProducts.Any())
            return;

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        //we have at least one associated product
        //find a minimum possible price
        decimal? minPossiblePrice = null;
        Product? minPriceProduct = null;
        var customer = await _workContext.GetCurrentCustomerAsync();
        foreach (var associatedProduct in associatedProducts)
        {
            var (_, tmpMinPossiblePrice, _, _) = await _priceCalculationService.GetFinalPriceAsync(associatedProduct, customer, store);

            //calculate price for the maximum quantity if we have tier prices, and choose minimal
            tmpMinPossiblePrice = Math.Min(tmpMinPossiblePrice,
                (await _priceCalculationService.GetFinalPriceAsync(associatedProduct, customer, store, quantity: int.MaxValue)).finalPrice);

            // Apollo : skip zero prices if configured
            if (_apolloCoreSettings.GroupPriceDoNotDisplayZero && await apolloCoreService.IsApolloProductAsync(associatedProduct.Id))
            {
                if (tmpMinPossiblePrice == 0)
                    tmpMinPossiblePrice = associatedProduct.Price;
            }

            if (minPossiblePrice.HasValue && tmpMinPossiblePrice >= minPossiblePrice.Value)
                continue;

            minPriceProduct = associatedProduct;
            minPossiblePrice = tmpMinPossiblePrice;

            // Apollo : skip zero prices if configured
            if (_apolloCoreSettings.GroupPriceDoNotDisplayZero)
            {
                if (tmpMinPossiblePrice != 0)
                {
                    minPossiblePrice = tmpMinPossiblePrice;
                    minPriceProduct = associatedProduct;
                }
            }
            else
            {
                minPriceProduct = associatedProduct;
                minPossiblePrice = tmpMinPossiblePrice;
            }
        }

        if (minPriceProduct == null || minPriceProduct.CustomerEntersPrice)
            return;

        if (minPriceProduct.CallForPrice &&
            //also check whether the current user is impersonated
            (!_orderSettings.AllowAdminsToBuyCallForPriceProducts ||
             _workContext.OriginalCustomerIfImpersonated == null))
        {
            priceModel.OldPrice = null;
            priceModel.OldPriceValue = null;
            priceModel.Price = await _localizationService.GetResourceAsync("Products.CallForPrice");
            priceModel.PriceValue = null;
        }
        else
        {
            //calculate prices
            if (!minPossiblePrice.HasValue)
                return;

            var (finalPriceBase, _) = await _taxService.GetProductPriceAsync(minPriceProduct, minPossiblePrice.Value);
            var finalPrice = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceBase, await _workContext.GetWorkingCurrencyAsync());

            priceModel.OldPrice = null;
            priceModel.OldPriceValue = null;
            priceModel.Price = string.Format(await _localizationService.GetResourceAsync("Products.PriceRangeFrom"), await _priceFormatter.FormatPriceAsync(finalPrice));
            priceModel.PriceValue = finalPrice;

            //PAngV default baseprice (used in Germany)
            priceModel.BasePricePAngV = await _priceFormatter.FormatBasePriceAsync(product, finalPriceBase);
            priceModel.BasePricePAngVValue = finalPriceBase;
        }
    }

    /// <summary>
    /// Prepare the product price model
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="addPriceRangeFrom">Indicates whether to add a price range information</param>
    /// <param name="forceRedirectionAfterAddingToCart">Whether to force redirection after adding to cart</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the product price model
    /// </returns>
    protected override async Task<ProductPriceModel> PrepareProductPriceModelAsync(Product product, bool addPriceRangeFrom = false, bool forceRedirectionAfterAddingToCart = false)
    {
        ArgumentNullException.ThrowIfNull(product);

        var currentCurrency = await _workContext.GetWorkingCurrencyAsync();

        var model = new ProductPriceModel
        {
            ProductId = product.Id,
            //add to cart button (ignore "DisableBuyButton" property for grouped products)
            DisableBuyButton = (product.ProductType != ProductType.GroupedProduct && product.DisableBuyButton) ||
                !await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.ENABLE_SHOPPING_CART) ||
                !await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES),
            //add to wishlist button (ignore "DisableWishlistButton" property for grouped products)
            DisableWishlistButton = (product.ProductType != ProductType.GroupedProduct && product.DisableWishlistButton) ||
                !await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.ENABLE_WISHLIST) ||
                !await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES),
            //compare products
            DisableAddToCompareListButton = !_catalogSettings.CompareProductsEnabled,
            //currency code
            CurrencyCode = currentCurrency.CurrencyCode,
            ForceRedirectionAfterAddingToCart = forceRedirectionAfterAddingToCart
        };

        if (!await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES))
        {
            model.OldPrice = null;
            model.OldPriceValue = null;
            model.Price = null;
            model.PriceValue = null;
            model.HidePrices = true;

            return model;
        }

        if (addPriceRangeFrom && product.ProductType == ProductType.GroupedProduct)
        {
            await PrepareGroupedProductPriceModelAsync(product, model);

            return model;
        }

        //pre-order
        if (product.AvailableForPreOrder)
        {
            model.AvailableForPreOrder = !product.PreOrderAvailabilityStartDateTimeUtc.HasValue ||
                product.PreOrderAvailabilityStartDateTimeUtc.Value >=
                DateTime.UtcNow;

            model.PreOrderAvailabilityStartDateTimeUtc = product.PreOrderAvailabilityStartDateTimeUtc;
        }

        if (product.CustomerEntersPrice)
        {
            model.CustomerEntersPrice = true;

            return model;
        }

        if (product.CallForPrice &&
            //also check whether the current user is impersonated
            (!_orderSettings.AllowAdminsToBuyCallForPriceProducts ||
                _workContext.OriginalCustomerIfImpersonated == null))
        {
            model.CallForPrice = true;

            //call for price
            model.OldPrice = null;
            model.OldPriceValue = null;
            model.Price = await _localizationService.GetResourceAsync("Products.CallForPrice");
            model.PriceValue = null;

            return model;
        }

        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();

        //prices
        decimal minPossiblePriceWithoutDiscount;
        decimal minPossiblePriceWithDiscount;
        var hasMultiplePrices = false;

        if (addPriceRangeFrom)
            (hasMultiplePrices, minPossiblePriceWithoutDiscount, minPossiblePriceWithDiscount) = await GetFromPriceAsync(product, customer, store);
        else
            (minPossiblePriceWithoutDiscount, minPossiblePriceWithDiscount, _, _) = await _priceCalculationService.GetFinalPriceAsync(product, customer, store);

        var (oldPriceBase, _) = await _taxService.GetProductPriceAsync(product, product.OldPrice);
        var (finalPriceWithoutDiscountBase, _) = await _taxService.GetProductPriceAsync(product, minPossiblePriceWithoutDiscount);
        var (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, minPossiblePriceWithDiscount);
        var oldPrice = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(oldPriceBase, currentCurrency);
        var finalPriceWithoutDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithoutDiscountBase, currentCurrency);
        var finalPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, currentCurrency);

        model.Price = await _priceFormatter.FormatPriceAsync(finalPriceWithoutDiscount);
        if (finalPriceWithoutDiscountBase != oldPriceBase && oldPriceBase > decimal.Zero)
        {
            model.OldPrice = await _priceFormatter.FormatPriceAsync(oldPrice);
            model.OldPriceValue = oldPrice;
        }
        else
        {
            model.OldPrice = null;
            model.OldPriceValue = null;
        }

        if (addPriceRangeFrom)
        {
            var strikeThroughPrice = decimal.Zero;

            if (finalPriceWithoutDiscountBase != finalPriceWithDiscountBase)
                strikeThroughPrice = finalPriceWithoutDiscount;

            if (strikeThroughPrice > decimal.Zero)
            {
                model.OldPrice = await _priceFormatter.FormatPriceAsync(strikeThroughPrice);
                model.OldPriceValue = strikeThroughPrice;
            }

            model.Price = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
        }

        if (finalPriceWithoutDiscountBase != finalPriceWithDiscountBase)
        {
            model.PriceWithDiscount = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
            model.PriceWithDiscountValue = finalPriceWithDiscount;
        }

        model.PriceValue = finalPriceWithDiscount;

        if (hasMultiplePrices)
            model.Price = string.Format(await _localizationService.GetResourceAsync("Products.PriceRangeFrom"), model.Price);

        //property for German market
        //we display tax/shipping info only with "shipping enabled" for this product
        //we also ensure this it's not free shipping
        model.DisplayTaxShippingInfo = _catalogSettings.DisplayTaxShippingInfoProductBoxes
            && product.IsShipEnabled
            && !product.IsFreeShipping;

        if (product.IsRental)
        {
            model.IsRental = true;
            model.OldPrice = await _priceFormatter.FormatRentalProductPeriodAsync(product, model.OldPrice);

            // Apollo : get Rental Price
            string? currentUrl = _httpContextAccessor.HttpContext?.Request?.Path.Value;
            if (currentUrl != null && !currentUrl.Contains("OrderForm"))
                model.Price = await _priceFormatter.FormatRentalProductPeriodAsync(product, model.Price);

            var priceStr = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
            model.RentalPrice = await _priceFormatter.FormatRentalProductPeriodAsync(product, priceStr);
            model.RentalPriceValue = finalPriceWithDiscount;
        }

        //PAngV default base price (used in Germany)
        model.BasePricePAngV = await _priceFormatter.FormatBasePriceAsync(product, finalPriceWithDiscountBase);
        model.BasePricePAngVValue = finalPriceWithDiscountBase;

        return model;
    }

    #endregion

}