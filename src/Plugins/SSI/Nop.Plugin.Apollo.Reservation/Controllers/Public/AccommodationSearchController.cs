using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Forums;
using Nop.Core.Domain.Gdpr;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Tax;
using Nop.Core.Events;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Reservation.Domain;
using Nop.Plugin.Apollo.Reservation.Models;
using Nop.Plugin.Apollo.Reservation.Services;
using Nop.Services.Authentication;
using Nop.Services.Authentication.External;
using Nop.Services.Authentication.MultiFactor;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.ExportImport;
using Nop.Services.Gdpr;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Tax;
using Nop.Web.Controllers;
using Nop.Web.Factories;
using Nop.Web.Framework.Mvc;
using Nop.Web.Infrastructure.Cache;
using Nop.Web.Models.Media;

namespace Nop.Plugin.Apollo.Reservation.Controllers.Public;

public partial class AccommodationSearchController : BasePublicController
{

    #region Fields

    protected readonly AddressSettings _addressSettings;
    protected readonly CaptchaSettings _captchaSettings;
    protected readonly CustomerSettings _customerSettings;
    protected readonly DateTimeSettings _dateTimeSettings;
    protected readonly IDownloadService _downloadService;
    protected readonly ForumSettings _forumSettings;
    protected readonly GdprSettings _gdprSettings;
    protected readonly IAddressModelFactory _addressModelFactory;
    protected readonly IAddressService _addressService;
    protected readonly IAuthenticationService _authenticationService;
    protected readonly ICountryService _countryService;
    protected readonly ICurrencyService _currencyService;
    protected readonly ICustomerActivityService _customerActivityService;
    protected readonly ICustomerModelFactory _customerModelFactory;
    protected readonly ICustomerRegistrationService _customerRegistrationService;
    protected readonly ICustomerService _customerService;
    protected readonly IEventPublisher _eventPublisher;
    protected readonly IExportManager _exportManager;
    protected readonly IExternalAuthenticationService _externalAuthenticationService;
    protected readonly IGdprService _gdprService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IGiftCardService _giftCardService;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILogger _logger;
    protected readonly IMultiFactorAuthenticationPluginManager _multiFactorAuthenticationPluginManager;
    protected readonly INewsLetterSubscriptionService _newsLetterSubscriptionService;
    protected readonly INotificationService _notificationService;
    protected readonly IOrderService _orderService;
    protected readonly IPictureService _pictureService;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly IProductService _productService;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IStateProvinceService _stateProvinceService;
    protected readonly IStoreContext _storeContext;
    protected readonly ISettingService _settingService;
    protected readonly ITaxService _taxService;
    protected readonly IWebHelper _webHelper;
    protected readonly IWorkContext _workContext;
    protected readonly IWorkflowMessageService _workflowMessageService;
    protected readonly LocalizationSettings _localizationSettings;
    protected readonly MediaSettings _mediaSettings;
    protected readonly MultiFactorAuthenticationSettings _multiFactorAuthenticationSettings;
    protected readonly StoreInformationSettings _storeInformationSettings;
    protected readonly TaxSettings _taxSettings;
    protected readonly IProductAttributeParser _productAttributeParser;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IStaticCacheManager _staticCacheManager;
    protected readonly IPermissionService _permissionService;
    protected readonly ICustomProductModelFactory _customProductModelFactory;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IReservationAvailabilityService _reservationAvailabilityService;

    #endregion

    #region Ctor

    public AccommodationSearchController(AddressSettings addressSettings,
        CaptchaSettings captchaSettings,
        CustomerSettings customerSettings,
        DateTimeSettings dateTimeSettings,
        IDownloadService downloadService,
        ForumSettings forumSettings,
        GdprSettings gdprSettings,
        IAddressModelFactory addressModelFactory,
        IAddressService addressService,
        IAuthenticationService authenticationService,
        ICountryService countryService,
        ICurrencyService currencyService,
        ICustomerActivityService customerActivityService,
        ICustomerModelFactory customerModelFactory,
        ICustomerRegistrationService customerRegistrationService,
        ICustomerService customerService,
        IEventPublisher eventPublisher,
        IExportManager exportManager,
        IExternalAuthenticationService externalAuthenticationService,
        IGdprService gdprService,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        ILocalizationService localizationService,
        ILogger logger,
        IMultiFactorAuthenticationPluginManager multiFactorAuthenticationPluginManager,
        INewsLetterSubscriptionService newsLetterSubscriptionService,
        INotificationService notificationService,
        IOrderService orderService,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductService productService,
        IShoppingCartService shoppingCartService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        ISettingService settingService,
        ITaxService taxService,
        IWebHelper webHelper,
        IWorkContext workContext,
        IWorkflowMessageService workflowMessageService,
        LocalizationSettings localizationSettings,
        MediaSettings mediaSettings,
        MultiFactorAuthenticationSettings multiFactorAuthenticationSettings,
        StoreInformationSettings storeInformationSettings,
        TaxSettings taxSettings,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IStaticCacheManager staticCacheManager,
        IPermissionService permissionService,
        ICustomProductModelFactory customProductModelFactory,
        IApolloCoreService apolloCoreService,
        IProductAvailabilityService productAvailabilityService, 
        IReservationAvailabilityService reservationAvailabilityService)
    {
        _addressSettings = addressSettings;
        _captchaSettings = captchaSettings;
        _customerSettings = customerSettings;
        _dateTimeSettings = dateTimeSettings;
        _downloadService = downloadService;
        _forumSettings = forumSettings;
        _gdprSettings = gdprSettings;
        _addressModelFactory = addressModelFactory;
        _addressService = addressService;
        _authenticationService = authenticationService;
        _countryService = countryService;
        _currencyService = currencyService;
        _customerActivityService = customerActivityService;
        _customerModelFactory = customerModelFactory;
        _customerRegistrationService = customerRegistrationService;
        _customerService = customerService;
        _eventPublisher = eventPublisher;
        _exportManager = exportManager;
        _externalAuthenticationService = externalAuthenticationService;
        _gdprService = gdprService;
        _genericAttributeService = genericAttributeService;
        _giftCardService = giftCardService;
        _localizationService = localizationService;
        _logger = logger;
        _multiFactorAuthenticationPluginManager = multiFactorAuthenticationPluginManager;
        _newsLetterSubscriptionService = newsLetterSubscriptionService;
        _notificationService = notificationService;
        _orderService = orderService;
        _pictureService = pictureService;
        _priceFormatter = priceFormatter;
        _productService = productService;
        _shoppingCartService = shoppingCartService;
        _stateProvinceService = stateProvinceService;
        _storeContext = storeContext;
        _settingService = settingService;
        _taxService = taxService;
        _webHelper = webHelper;
        _workContext = workContext;
        _workflowMessageService = workflowMessageService;
        _localizationSettings = localizationSettings;
        _mediaSettings = mediaSettings;
        _multiFactorAuthenticationSettings = multiFactorAuthenticationSettings;
        _storeInformationSettings = storeInformationSettings;
        _taxSettings = taxSettings;
        _productAttributeParser = productAttributeParser;
        _productAttributeService = productAttributeService;
        _staticCacheManager = staticCacheManager;
        _permissionService = permissionService;
        _customProductModelFactory = customProductModelFactory;
        _apolloCoreService = apolloCoreService;
        _productAvailabilityService = productAvailabilityService;
        _reservationAvailabilityService = reservationAvailabilityService;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    public async Task<IActionResult> AccommodationFullSearch()
    {
        DateTime? searchStartDate = null;
        DateTime? searchEndDate = null;
        List<Product> searchProductList = new List<Product>();

        
        var vendor = await _workContext.GetCurrentVendorAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        searchStartDate = DateTime.Now;
        searchEndDate = DateTime.Now.AddDays(1);

        Web.Models.Catalog.ProductDetailsModel model = new Web.Models.Catalog.ProductDetailsModel();

        var product = new Product();

        if (searchStartDate.HasValue && searchEndDate.HasValue)
        {
            int availableNights = 0;
            int daySpan = Convert.ToInt32((searchStartDate.Value - searchEndDate.Value).TotalDays);
            (searchProductList, availableNights, _) = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForSearchAsync(daySpan, searchEndDate, searchEndDate);
        }

        model = await _customProductModelFactory.PrepareGroupedProductDetailsModelAsync(product, searchProductList, false, true);
        model.SeName = "AccommodationSearch";

        int storeId = await _storeContext.GetCurrentStoreAsync() is not null ? (await _storeContext.GetCurrentStoreAsync()).Id : 0;
        var storeTheme = await _settingService.GetSettingByKeyAsync("storeinformationsettings.defaultstoretheme", "DefaultClean", storeId, true);
        var directory = string.Empty;
        if (storeTheme != null && storeTheme.Equals("Kingdom"))
            directory = "Shared/Themes/Kingdom/";

        string url = string.Format("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/{0}{1}.cshtml", directory, "ProductTemplate.Search");

        return View(url, model);
    }

    public virtual async Task<IActionResult> AccommodationSearch(AccommodationSearchModel searchModel, IFormCollection form)
    {
        List<ReservationAvailability> searchAccommodationAvailabilityList = new List<ReservationAvailability>();
        List<Product> searchProductList = new List<Product>();
        List<int> roomTypeList = new List<int>();

        var errors = new List<string>();

        //search attributes
        Product product = new Product();
        DateTime? rentalStartDate = null;
        DateTime? rentalEndDate = null;
        int productTypeId = 0;
        int roomTypeId = 0;

        if (form.Keys.Count == 0)
            return RedirectToRoute("HomePage");

        (rentalStartDate, rentalEndDate, productTypeId, roomTypeId) = await _apolloCoreService.ParseSearchDates(form);

        if (productTypeId != 0)
        {
            product = await _productService.GetProductByIdAsync(productTypeId);
            if (product == null)
                return new NullJsonResult();
        }

        if (rentalStartDate.HasValue && rentalEndDate.HasValue)
        {
            int daySpan = Convert.ToInt32((rentalEndDate.Value - rentalStartDate.Value).TotalDays);
            (searchProductList, _, _) = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForSearchAsync(daySpan, rentalStartDate, rentalEndDate, roomTypeId, productTypeId);
        }

        var model = await _customProductModelFactory.PrepareGroupedProductDetailsModelAsync(product, searchProductList, false, true);

        model.RentalStartDate = rentalStartDate;
        model.RentalEndDate = rentalEndDate;
        model.ManageInventoryMethod = (ManageInventoryMethod)roomTypeId;

        int storeId = await _storeContext.GetCurrentStoreAsync() is not null ? (await _storeContext.GetCurrentStoreAsync()).Id : 0;
        var storeTheme = await _settingService.GetSettingByKeyAsync("storeinformationsettings.defaultstoretheme", "DefaultClean", storeId, true);
        var directory = string.Empty;
        if (storeTheme != null && storeTheme.Equals("Kingdom"))
            directory = "Shared/Themes/Kingdom/";

        string url = string.Format("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/{0}{1}.cshtml", directory, "ProductTemplate.Search");

        return View(url, model);
    }

    //handle product attribute selection event. this way we return new price, overridden gtin/sku/mpn
    //currently we use this method on the product details pages
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CustomProductDetails_AttributeChange_AccommodationSearch(int productId,
        bool validateAttributeConditions,
        bool loadPicture, IFormCollection form)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            return new NullJsonResult();

        var searchAccommodationAvailabilityList = new List<ProductAvailability>();
        var searchProductList = new List<Product>();

        var errors = new List<string>();
        var attributeXml = await _productAttributeParser.ParseProductAttributesAsync(product, form, errors);

        //search attributes
        int productTypeId = 0;
        int roomTypeId = 0;
        DateTime? rentalStartDate = null;
        DateTime? rentalEndDate = null;
        string rentalStartDateSetOptions = "[new Date(2019,11,12), new Date(2019,11,22)]";
        string rentalEndDateSetOptions = "[new Date(2019,11,12), new Date(2019,11,22)]";

        (rentalStartDate, rentalEndDate, productTypeId, roomTypeId) = await _apolloCoreService.ParseSearchDates(form);

        if (rentalStartDate < DateTime.Now.Date)
            rentalStartDate = DateTime.Now.Date;

        if (rentalStartDate != null)
        {
            searchAccommodationAvailabilityList = _reservationAvailabilityService.GetNextAccommodationSearchAvailabilityList(rentalStartDate.Value, roomTypeId);

            if (rentalEndDate != null && rentalStartDate.Value > rentalEndDate.Value)
                rentalEndDate = null;

            if (rentalEndDate == null || rentalStartDate.Value == rentalEndDate.Value)
            {

                if (searchAccommodationAvailabilityList != null)
                {
                    var pa = searchAccommodationAvailabilityList.First();
                    if (pa != null)
                    {
                        if (pa.RelatedDate != rentalStartDate.Value)
                            errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AvailabilityStatus.AccommodationRequestAdjusted"));

                        rentalStartDate = pa.RelatedDate;
                        rentalEndDate = pa.EndDate;
                    }
                    else
                    {
                        rentalStartDate = null;
                        rentalEndDate = null;
                    }
                }
            }

            if (searchAccommodationAvailabilityList != null)
            {
                if (rentalStartDate != null && rentalEndDate != null && rentalEndDate.Value >= rentalStartDate.Value)
                {

                    int daySpan = Convert.ToInt32((rentalEndDate.Value - rentalStartDate.Value).TotalDays);
                    int availableNights = 0;

                    (searchProductList, availableNights, _) = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForSearchAsync(daySpan, rentalStartDate, rentalEndDate, roomTypeId, productTypeId);

                    if (rentalStartDate.HasValue && (availableNights == 0 || availableNights < daySpan))
                    {
                        foreach (var aa in searchAccommodationAvailabilityList)
                        {
                            if (rentalStartDate.HasValue)
                            {
                                var pa = _productAvailabilityService.GetNextProductAvailability(aa.ProductId, rentalStartDate.Value);
                                if (pa != null)
                                {
                                    rentalStartDate = pa.RelatedDate;
                                    rentalEndDate = pa.EndDate;
                                    break;
                                }
                                else
                                {
                                    rentalStartDate = null;
                                    rentalEndDate = null;
                                }
                            }
                        }
                    }

                    if (availableNights < daySpan && rentalStartDate.HasValue)
                    {
                        if (availableNights != 0)
                            rentalEndDate = rentalStartDate.Value.AddDays(availableNights);
                        else
                            rentalEndDate = rentalStartDate.Value.AddDays(1);

                        errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AvailabilityStatus.AccommodationRequestAdjusted"));
                    }

                    if (availableNights == 0 && searchProductList.Count() > 0 && rentalStartDate.HasValue)
                    {
                        rentalEndDate = rentalStartDate.Value.AddDays(1);
                    }
                }
            }
        }

        if (rentalStartDate == null || rentalEndDate == null || searchAccommodationAvailabilityList == null)
        {
            errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AvailabilityStatus.NoAccommodationAvailability"));
            rentalEndDate = null;
        }

        //sku, mpn, gtin
        var sku = await _productService.FormatSkuAsync(product, attributeXml);
        var mpn = await _productService.FormatMpnAsync(product, attributeXml);
        var gtin = await _productService.FormatGtinAsync(product, attributeXml);

        // calculating weight adjustment
        var attributeValues = await _productAttributeParser.ParseProductAttributeValuesAsync(attributeXml);
        var totalWeight = product.BasepriceAmount;

        foreach (var attributeValue in attributeValues)
        {
            switch (attributeValue.AttributeValueType)
            {
                case AttributeValueType.Simple:
                    //simple attribute
                    totalWeight += attributeValue.WeightAdjustment;
                    break;
                case AttributeValueType.AssociatedToProduct:
                    //bundled product
                    var associatedProduct = await _productService.GetProductByIdAsync(attributeValue.AssociatedProductId);
                    if (associatedProduct != null)
                        totalWeight += associatedProduct.BasepriceAmount * attributeValue.Quantity;
                    break;
            }
        }

        //price
        var price = "";
        decimal finalPriceWithDiscount = 0;
        //base price
        var basepricepangv = "";
        if (await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES) && !product.CustomerEntersPrice)
        {
            var currentStore = await _storeContext.GetCurrentStoreAsync();
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            //we do not calculate price of "customer enters price" option is enabled
            var (finalPrice, _, _) = await _shoppingCartService.GetUnitPriceAsync(product,
                currentCustomer,
                currentStore,
                ShoppingCartType.ShoppingCart,
                1, attributeXml, 0,
                rentalStartDate, rentalEndDate, true);
            var (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, finalPrice);
            finalPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());
            price = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
            basepricepangv = await _priceFormatter.FormatBasePriceAsync(product, finalPriceWithDiscountBase, totalWeight);
        }

        //stock
        var stockAvailability = await _productService.FormatStockMessageAsync(product, attributeXml);

        //conditional attributes
        var enabledAttributeMappingIds = new List<int>();
        var disabledAttributeMappingIds = new List<int>();
        if (validateAttributeConditions)
        {
            var attributes = await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id);
            foreach (var attribute in attributes)
            {
                var conditionMet = await _productAttributeParser.IsConditionMetAsync(attribute, attributeXml);
                if (conditionMet.HasValue)
                {
                    if (conditionMet.Value)
                        enabledAttributeMappingIds.Add(attribute.Id);
                    else
                        disabledAttributeMappingIds.Add(attribute.Id);
                }
            }
        }

        //picture. used when we want to override a default product picture when some attribute is selected
        var pictureFullSizeUrl = string.Empty;
        var pictureDefaultSizeUrl = string.Empty;
        var pictureIds = new List<int>();
        if (loadPicture)
        {
            //first, try to get product attribute combination picture
            var pictureId = 0;
            var combination = await _productAttributeParser.FindProductAttributeCombinationAsync(product, attributeXml);
            if (combination != null)
            {
                var combinationPictures = await _productAttributeService.GetProductAttributeCombinationPicturesAsync(combination.Id);
                pictureIds = combinationPictures.Select(cp => cp.PictureId).ToList();
                pictureId = combinationPictures.FirstOrDefault()?.PictureId ?? 0;
            }

            //then, let's see whether we have attribute values with pictures
            if (pictureId == 0)
            {
                var valuePictures = await (await _productAttributeParser.ParseProductAttributeValuesAsync(attributeXml))
                    .SelectManyAwait(async attributeValue => await _productAttributeService.GetProductAttributeValuePicturesAsync(attributeValue.Id))
                    .ToListAsync();
                pictureIds = valuePictures.Select(vp => vp.PictureId).ToList();
                pictureId = valuePictures.FirstOrDefault()?.PictureId ?? 0;
            }

            if (pictureId > 0)
            {
                var productAttributePictureCacheKey = _staticCacheManager.PrepareKeyForDefaultCache(NopModelCacheDefaults.ProductAttributePictureModelKey,
                    pictureId, _webHelper.IsCurrentConnectionSecured(), await _storeContext.GetCurrentStoreAsync());
                var pictureModel = await _staticCacheManager.GetAsync(productAttributePictureCacheKey, async () =>
                {
                    var picture = await _pictureService.GetPictureByIdAsync(pictureId);
                    string fullSizeImageUrl, imageUrl;

                    (fullSizeImageUrl, picture) = await _pictureService.GetPictureUrlAsync(picture);
                    (imageUrl, picture) = await _pictureService.GetPictureUrlAsync(picture, _mediaSettings.ProductDetailsPictureSize);

                    return picture == null ? new PictureModel() : new PictureModel
                    {
                        FullSizeImageUrl = fullSizeImageUrl,
                        ImageUrl = imageUrl
                    };
                });
                pictureFullSizeUrl = pictureModel.FullSizeImageUrl;
                pictureDefaultSizeUrl = pictureModel.ImageUrl;
            }
        }

        var isFreeShipping = product.IsFreeShipping;
        if (isFreeShipping && !string.IsNullOrEmpty(attributeXml))
        {
            isFreeShipping = await (await _productAttributeParser.ParseProductAttributeValuesAsync(attributeXml))
                .Where(attributeValue => attributeValue.AttributeValueType == AttributeValueType.AssociatedToProduct)
                .SelectAwait(async attributeValue => await _productService.GetProductByIdAsync(attributeValue.AssociatedProductId))
                .AllAsync(associatedProduct => associatedProduct == null || !associatedProduct.IsShipEnabled || associatedProduct.IsFreeShipping);
        }

        return Json(new
        {
            gtin,
            mpn,
            sku,
            price,
            rentalStartDate,
            rentalStartDateSetOptions,
            rentalEndDate,
            rentalEndDateSetOptions,
            basepricepangv,
            stockAvailability,
            enabledattributemappingids = enabledAttributeMappingIds.ToArray(),
            disabledattributemappingids = disabledAttributeMappingIds.ToArray(),
            pictureFullSizeUrl,
            pictureDefaultSizeUrl,
            isFreeShipping,
            message = errors.Any() ? errors.ToArray() : null,
            finalPriceWithDiscount
        });
    }

    #endregion

}