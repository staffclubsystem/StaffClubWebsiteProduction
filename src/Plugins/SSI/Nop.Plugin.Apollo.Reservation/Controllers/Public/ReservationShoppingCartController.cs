using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Shipping;
using Nop.Core.Infrastructure;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.Html;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Web.Controllers;
using Nop.Web.Factories;
using Nop.Web.Framework.Mvc.Routing;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Models;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Reservation.Services;
using Nop.Plugin.Apollo.Reservation.Settings;
using Microsoft.AspNetCore.DataProtection.KeyManagement.Internal;

namespace Nop.Plugin.Apollo.Core.Controllers.Public;

public class ReservationShoppingCartController : BasePublicController
{

    #region Fields

    protected readonly CaptchaSettings _captchaSettings;
    protected readonly CustomerSettings _customerSettings;
    protected readonly IAttributeParser<CheckoutAttribute, CheckoutAttributeValue> _checkoutAttributeParser;
    protected readonly IAttributeService<CheckoutAttribute, CheckoutAttributeValue> _checkoutAttributeService;
    protected readonly ICurrencyService _currencyService;
    protected readonly ICustomerActivityService _customerActivityService;
    protected readonly ICustomerService _customerService;
    protected readonly ICustomWishlistService _customWishlistService;
    protected readonly IDiscountService _discountService;
    protected readonly IDownloadService _downloadService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IGiftCardService _giftCardService;
    protected readonly IHtmlFormatter _htmlFormatter;
    protected readonly ILocalizationService _localizationService;
    protected readonly INopFileProvider _fileProvider;
    protected readonly INopUrlHelper _nopUrlHelper;
    protected readonly INotificationService _notificationService;
    protected readonly IPermissionService _permissionService;
    protected readonly IPictureService _pictureService;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly IProductAttributeParser _productAttributeParser;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IProductService _productService;
    protected readonly IShippingService _shippingService;
    protected readonly IShoppingCartModelFactory _shoppingCartModelFactory;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IStaticCacheManager _staticCacheManager;
    protected readonly IStoreContext _storeContext;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly ITaxService _taxService;
    protected readonly IWebHelper _webHelper;
    protected readonly IWorkContext _workContext;
    protected readonly IWorkflowMessageService _workflowMessageService;
    protected readonly MediaSettings _mediaSettings;
    protected readonly OrderSettings _orderSettings;
    protected readonly ShoppingCartSettings _shoppingCartSettings;
    protected readonly ShippingSettings _shippingSettings;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IComplexProductSelectionService _specialProductSelectionService;
    protected readonly IReservationService _accommodationService;
    protected readonly IReservationAvailabilityService _reservationAvailabilityService;
    protected readonly IReservationCartService _accommodationCartService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly IProductModelFactory _productModelFactory;
    protected readonly ApolloReservationSettings _apolloReservationSettings;

    private static readonly string[] _commaSeparator = new[] { "," };

    #endregion

    #region Ctor

    public ReservationShoppingCartController(CaptchaSettings captchaSettings,
        CustomerSettings customerSettings,
        IAttributeParser<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeParser,
        IAttributeService<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeService,
        ICurrencyService currencyService,
        ICustomerActivityService customerActivityService,
        ICustomerService customerService,
        ICustomWishlistService customWishlistService,
        IDiscountService discountService,
        IDownloadService downloadService,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        IHtmlFormatter htmlFormatter,
        ILocalizationService localizationService,
        INopFileProvider fileProvider,
        INopUrlHelper nopUrlHelper,
        INotificationService notificationService,
        IPermissionService permissionService,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IProductService productService,
        IShippingService shippingService,
        IShoppingCartModelFactory shoppingCartModelFactory,
        IShoppingCartService shoppingCartService,
        IStaticCacheManager staticCacheManager,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        ITaxService taxService,
        IWebHelper webHelper,
        IWorkContext workContext,
        IWorkflowMessageService workflowMessageService,
        MediaSettings mediaSettings,
        OrderSettings orderSettings,
        ShoppingCartSettings shoppingCartSettings,
        ShippingSettings shippingSettings,
        IApolloCoreService apolloCoreService,
        IComplexProductSelectionService specialProductSelectionService,
        IReservationService accommodationService,
        IProductAvailabilityService productAvailabilityService,
        IReservationAvailabilityService reservationAvailabilityService,
        IReservationCartService accommodationCartService,
        IProductOrderMappingService productOrderMappingService,
        IProductModelFactory productModelFactory, 
        ApolloReservationSettings apolloReservationSettings)
    {
        _captchaSettings = captchaSettings;
        _customerSettings = customerSettings;
        _checkoutAttributeParser = checkoutAttributeParser;
        _checkoutAttributeService = checkoutAttributeService;
        _currencyService = currencyService;
        _customerActivityService = customerActivityService;
        _customerService = customerService;
        _customWishlistService = customWishlistService;
        _discountService = discountService;
        _downloadService = downloadService;
        _genericAttributeService = genericAttributeService;
        _giftCardService = giftCardService;
        _htmlFormatter = htmlFormatter;
        _localizationService = localizationService;
        _fileProvider = fileProvider;
        _nopUrlHelper = nopUrlHelper;
        _notificationService = notificationService;
        _permissionService = permissionService;
        _pictureService = pictureService;
        _priceFormatter = priceFormatter;
        _productAttributeParser = productAttributeParser;
        _productAttributeService = productAttributeService;
        _productService = productService;
        _shippingService = shippingService;
        _shoppingCartModelFactory = shoppingCartModelFactory;
        _shoppingCartService = shoppingCartService;
        _staticCacheManager = staticCacheManager;
        _storeContext = storeContext;
        _storeMappingService = storeMappingService;
        _taxService = taxService;
        _webHelper = webHelper;
        _workContext = workContext;
        _workflowMessageService = workflowMessageService;
        _mediaSettings = mediaSettings;
        _orderSettings = orderSettings;
        _shoppingCartSettings = shoppingCartSettings;
        _shippingSettings = shippingSettings;
        _apolloCoreService = apolloCoreService;
        _specialProductSelectionService = specialProductSelectionService;
        _accommodationService = accommodationService;
        _productAvailabilityService = productAvailabilityService;
        _reservationAvailabilityService = reservationAvailabilityService;
        _accommodationCartService = accommodationCartService;
        _productOrderMappingService = productOrderMappingService;
        _productModelFactory = productModelFactory;
        _apolloReservationSettings = apolloReservationSettings;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Gets product attributes accommodation dates from XML format 
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="form">Form</param>
    /// <param name="errors">Errors</param>
    /// <returns>Attributes in XML format</returns>
    protected virtual (int?, Dictionary<int, int>) GetAdditionalProductIds(Product product, IFormCollection form, List<string> errors)
    {
        var keyQuantities = new Dictionary<int, int>();

        int quantity = 0;
        int? groupProduct = null;
        int? keyProduct = null;
        foreach (var key in form.Keys)
        {
            if (key.Contains("AdditionalProduct-"))
            {
                if (key.Contains("-EnteredQuantity"))
                {
                    var formValue = form[key].ToString();
                    if (!string.IsNullOrEmpty(formValue))
                    {
                        var value = key.Split('_');
                        groupProduct = int.Parse(value[1]);
                        keyProduct = int.Parse(value[2]);
                        quantity = int.Parse(formValue);
                        if (keyProduct.HasValue && quantity > 0)
                            keyQuantities.Add(keyProduct.Value, quantity);
                    }
                }
            }
        }

        return (groupProduct, keyQuantities);
    }

    /// <summary>
    /// Get product attributes from the passed form
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="form">Form values</param>
    /// <param name="errors">Errors</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the attributes in XML format
    /// </returns>
    protected virtual async Task<string> ParseProductAttributesAsync(Product product, Product? optionProduct, IFormCollection form, DateTime startDate, List<string> errors)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(form);

        //product attributes
        var attributesXml = await _productAvailabilityService.GetProductAttributesXmlAsync(product, optionProduct!, form, startDate, errors);

        //gift cards
        AddGiftCardsAttributesXml(product, form, ref attributesXml);

        return attributesXml;
    }

    /// <summary>
    /// Adds gift cards attributes in XML format
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="form">Form</param>
    /// <param name="attributesXml">Attributes in XML format</param>
    protected virtual void AddGiftCardsAttributesXml(Product product, IFormCollection form, ref string attributesXml)
    {
        if (!product.IsGiftCard)
            return;

        var recipientName = "";
        var recipientEmail = "";
        var senderName = "";
        var senderEmail = "";
        var giftCardMessage = "";
        foreach (var formKey in form.Keys)
        {
            if (formKey.Equals($"giftcard_{product.Id}.RecipientName", StringComparison.InvariantCultureIgnoreCase))
            {
                recipientName = form[formKey];
                continue;
            }
            if (formKey.Equals($"giftcard_{product.Id}.RecipientEmail", StringComparison.InvariantCultureIgnoreCase))
            {
                recipientEmail = form[formKey];
                continue;
            }
            if (formKey.Equals($"giftcard_{product.Id}.SenderName", StringComparison.InvariantCultureIgnoreCase))
            {
                senderName = form[formKey];
                continue;
            }
            if (formKey.Equals($"giftcard_{product.Id}.SenderEmail", StringComparison.InvariantCultureIgnoreCase))
            {
                senderEmail = form[formKey];
                continue;
            }
            if (formKey.Equals($"giftcard_{product.Id}.Message", StringComparison.InvariantCultureIgnoreCase))
            {
                giftCardMessage = form[formKey];
            }
        }

        attributesXml = _productAttributeParser.AddGiftCardAttribute(attributesXml, recipientName, recipientEmail, senderName, senderEmail, giftCardMessage);
    }

    #endregion

    #region Complex Product Handoofs 

    private async Task<(Customer? Customer, ComplexProductSelectionHandoff? Handoff)> ResolveComplexProductCartContextAsync(string? handoffToken)
    {
        var currentCustomer = await _workContext.GetCurrentCustomerAsync();
        if (string.IsNullOrWhiteSpace(handoffToken))
            return (currentCustomer, null);

        var handoff = await _specialProductSelectionService.GetActiveHandoffAsync(handoffToken, ReservationComplexProductSelectionProvider.PROVIDER_SYSTEMNAME);
        if (handoff == null || !string.Equals(handoff.SourceSystemName, "Apollo.POS", StringComparison.Ordinal))
            return (null, null);

        var store = await _storeContext.GetCurrentStoreAsync();
        if (handoff.StoreId != store.Id)
            return (null, null);

        var actingCustomer = _workContext.OriginalCustomerIfImpersonated ?? currentCustomer;
        if (actingCustomer.Id != handoff.InitiatingCustomerId ||
            !await _permissionService.AuthorizeAsync(StandardPermission.Customers.CUSTOMERS_IMPERSONATION, actingCustomer))
        {
            return (null, null);
        }

        var member = await _customerService.GetCustomerByIdAsync(handoff.MemberCustomerId);
        if (member == null || member.Deleted || !member.Active || member.RequireReLogin)
            return (null, null);

        if (!await _customerService.IsAdminAsync(actingCustomer) && await _customerService.IsAdminAsync(member))
            return (null, null);

        return (member, handoff);
    }

    private async Task<bool> IsWithinHandoffProductScopeAsync(ComplexProductSelectionHandoff handoff, int productId)
    {
        if (handoff.ProductId == productId || handoff.ProductVariantId == productId)
            return true;

        var product = await _productService.GetProductByIdAsync(productId);
        return product?.ParentGroupedProductId == handoff.ProductId || product?.ParentGroupedProductId == handoff.ProductVariantId;
    }

    private async Task EndMemberImpersonationIfRequiredAsync(int memberCustomerId)
    {
        var originalCustomer = _workContext.OriginalCustomerIfImpersonated;
        if (originalCustomer == null)
            return;

        var impersonatedCustomerId = await _genericAttributeService
            .GetAttributeAsync<int?>(originalCustomer, NopCustomerDefaults.ImpersonatedCustomerIdAttribute);
        if (impersonatedCustomerId == memberCustomerId)
            await _genericAttributeService.SaveAttributeAsync<int?>(originalCustomer, NopCustomerDefaults.ImpersonatedCustomerIdAttribute, null);
    }

    #endregion

    #region Add Products To Cart

    [HttpPost]
    public async Task<IActionResult> AddProductsToCart_Accommodation(int eventId, int productId, int shoppingCartTypeId, int numberOfNightsSpan, IFormCollection form, string? handoff = null)
    {
        var shoppingCart = new List<CustomShoppingCart>();
        var addToCartWarnings = new List<string>();

        var specialProductContext = await ResolveComplexProductCartContextAsync(handoff);
        if (specialProductContext.Customer == null)
        {
            return Json(new
            {
                success = false,
                message = "The POS member context is no longer valid. Please return to the POS screen and try again."
            });
        }

        var customer = specialProductContext.Customer;
        var store = await _storeContext.GetCurrentStoreAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();

        var bookedProductIds = form["addbooking"]
            .Where(value => value != null)
            .SelectMany(value => value!.Split(_commaSeparator, StringSplitOptions.RemoveEmptyEntries))
            .Select(idString => int.TryParse(idString, out var id) ? id : 0)
            .Distinct().ToList() ?? Enumerable.Empty<int>();

        var bookedRequiredProductIds = form["addrequiredbooking"]
            .Where(value => value != null)
            .SelectMany(value => value!.Split(_commaSeparator, StringSplitOptions.RemoveEmptyEntries))
            .Select(idString => int.TryParse(idString, out var id) ? id : 0)
            .Distinct().ToList() ?? Enumerable.Empty<int>();

        if (bookedProductIds == null || bookedProductIds.Count() == 0)
        {
            var bookProductIdWarning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.SelectOneProductToBook"));
            addToCartWarnings.Add(bookProductIdWarning);
            if (addToCartWarnings.Any())
            {
                //cannot be added to the cart
                //let's display warnings
                return Json(new
                {
                    success = false,
                    message = addToCartWarnings.ToArray()
                });
            }

        }

        // Ensure bookedProductIds and bookedRequiredProductIds are not null before Concat
        int[] allBookedProductIds = (bookedProductIds ?? Enumerable.Empty<int>())
            .Concat(bookedRequiredProductIds ?? Enumerable.Empty<int>())
            .ToArray();

        var activeHandoff = specialProductContext.Handoff;
        if (activeHandoff != null)
        {
            var availability = await _productAvailabilityService.GetProductAvailabilityByIdAsync(eventId);
            
            var eventMatchesHandoff = availability != null &&
                await IsWithinHandoffProductScopeAsync(activeHandoff, availability.ProductId);
            
            var bookedProductsMatchHandoff = // bookedProductIds.Count == 0 ||
                (await Task.WhenAll(bookedProductIds.Select(productId =>
                    IsWithinHandoffProductScopeAsync(activeHandoff, productId)))).All(result => result);

            var allowedRequiredProductIds = new HashSet<int>();
            foreach (var bookedProductId in bookedProductIds)
            {
                var bookedProduct = await _productService.GetProductByIdAsync(bookedProductId);
                if (bookedProduct != null)
                    allowedRequiredProductIds.UnionWith(_productService.ParseRequiredProductIds(bookedProduct));
            }

            var requiredProductsMatchHandoff = bookedRequiredProductIds.All(allowedRequiredProductIds.Contains);

            if (!eventMatchesHandoff || !bookedProductsMatchHandoff || !requiredProductsMatchHandoff)
            {
                return Json(new
                {
                    success = false,
                    message = "The selected product no longer matches this special product selection. Please return to the POS screen and try again."
                });
            }
        }

        foreach (var bookedProductId in allBookedProductIds)
        {
            //we there is a valid product
            var product = await _productService.GetProductByIdAsync(bookedProductId);
            if (product == null)
            {
                return Json(new
                {
                    redirect = Url.RouteUrl("HomePage")
                });
            }

            //we can add only simple products
            if (product.ProductType != ProductType.SimpleProduct)
            {
                return Json(new
                {
                    success = false,
                    message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.OnlySimpleProducts")
                });
            }

            //update existing shopping cart item
            var updateCartItemId = 0;
            foreach (var formKey in form.Keys)
                if (formKey.Equals($"UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
                {
                    int.TryParse(form[formKey], out updateCartItemId);
                    break;
                }

            ShoppingCartItem? updateCartItem = null;
            if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
            {
                //search with the same cart type as specified
                var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
                updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

                if (updateCartItem != null && product.Id != updateCartItem.ProductId)
                {
                    return Json(new
                    {
                        success = false,
                        message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.NoIdentifierMatch")
                    });
                }
            }

            //customer entered price
            var customerEnteredPriceConverted = decimal.Zero;
            if (product.CustomerEntersPrice)
            {
                foreach (var formKey in form.Keys)
                {
                    if (formKey.Equals($"addtocart_{productId}.CustomerEnteredPrice", StringComparison.InvariantCultureIgnoreCase))
                    {
                        if (decimal.TryParse(form[formKey], out decimal customerEnteredPrice))
                            customerEnteredPriceConverted = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(customerEnteredPrice, currency);
                        break;
                    }
                }
            }

            //quantity
            var quantity = 1;
            foreach (var formKey in form.Keys)
                if (formKey.Equals($"addtocart_{productId}.EnteredQuantity", StringComparison.InvariantCultureIgnoreCase))
                {
                    int.TryParse(form[formKey], out quantity);
                    break;
                }

            //product and gift card attributes
            var attributes = await _productAttributeParser.ParseProductAttributesAsync(product, form, addToCartWarnings);

            //rental attributes
            DateTime? rentalStartDate = null;
            DateTime? rentalEndDate = null;

            var cartType = updateCartItem == null ? (ShoppingCartType)shoppingCartTypeId :
                //if the item to update is found, then we ignore the specified "shoppingCartTypeId" parameter
                updateCartItem.ShoppingCartType;

            //get standard warnings without attribute validations

            //first, try to find existing shopping cart item
            var cart1 = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            var shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart1, cartType, product, attributes);
            //if we already have the same product in the cart, then use the total quantity to validate
            if (updateCartItem != null)
            {
                shoppingCartItem = updateCartItem;
            }

            // Apollo : Added in v4.50.3.5
            if (_apolloReservationSettings.OnlyBookOneProductType)
            {
                foreach (var item in cart1)
                {
                    if (updateCartItem == null || item.Id != updateCartItem.Id)
                    {
                        if (!await _apolloCoreService.IsAccommodationAsync(item.ProductId))
                        {
                            var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart.Product"));
                            addToCartWarnings.Add(warning);
                            break;
                        }
                    }
                }
            }

            var accommodationAvailabilityId = 0;
            if (eventId != 0)
            {
                var aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(eventId);
                if (aa != null)
                {
                    accommodationAvailabilityId = aa.Id;
                    var accSpan = (aa.EndDate.Date - aa.RelatedDate.Date).TotalDays;
                    quantity = Convert.ToInt32(numberOfNightsSpan / accSpan);

                    var endDate = aa.RelatedDate.AddDays(numberOfNightsSpan);

                    if (product.IsRental)
                    {
                        rentalStartDate = aa.RelatedDate;
                        rentalEndDate = endDate;
                    }

                    bool bookingSelected = await _apolloCoreService.GetProductBookingSelectedAsync(aa.ProductId);
                    if (bookingSelected)
                    {
                        customerEnteredPriceConverted += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(aa.ProductCost, await _workContext.GetWorkingCurrencyAsync());

                        if (_apolloReservationSettings.OnlyBookOneProductType)
                        {
                            accommodationAvailabilityId = aa.Id;
                            if (cart1.Count() > 0)
                            {
                                var productInShoppingCart = cart1.Where(c => c.ProductId == bookedProductId);
                                if (productInShoppingCart.Count() > 0)
                                {
                                    var shoppingcartids = productInShoppingCart.Select(c => c.Id).ToArray();
                                    var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemIds(shoppingcartids);
                                    if (accommodationOrderMappings != null)
                                    {
                                        accommodationOrderMappings = accommodationOrderMappings.Where(c => c.ProductAvailabilityId == accommodationAvailabilityId).ToList();
                                        if (accommodationOrderMappings != null)
                                        {
                                            if (accommodationOrderMappings.ToList().Where(s => s.ShoppingCartItemId == updateCartItemId).ToList().Count() < 0 || updateCartItemId == 0)
                                            {
                                                var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart"), product.Name);
                                                addToCartWarnings.Add(warning);
                                            }
                                        }
                                    }
                                }
                            }
                        }

                        addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(product, aa, quantity, updateCartItem, customer));

                    }
                    else
                    {
                        var paa = _productAvailabilityService.GetAllAccommodationAvailabilitiesForProduct(bookedProductId, aa.RelatedDate, endDate);
                        if (paa != null && paa.Count() > 0)
                        {

                            foreach (var item in paa)
                            {
                                if (item.Status == (int)ProductAvailabilityStatus.Available)
                                {
                                    customerEnteredPriceConverted += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(item.ProductCost, await _workContext.GetWorkingCurrencyAsync());
                                }
                            }
                            
                            aa = paa.FirstOrDefault();
                            if (aa != null)
                            {
                                accommodationAvailabilityId = aa.Id;
                                if (cart1.Count() > 0)
                                {
                                    var productInShoppingCart = cart1.Where(c => c.ProductId == bookedProductId);
                                    if (productInShoppingCart.Count() > 0)
                                    {
                                        var shoppingcartids = productInShoppingCart.Select(c => c.Id).ToArray();
                                        var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemIds(shoppingcartids);
                                        if (accommodationOrderMappings != null)
                                        {
                                            accommodationOrderMappings = accommodationOrderMappings.Where(c => c.ProductAvailabilityId == accommodationAvailabilityId).ToList();
                                            if (accommodationOrderMappings != null)
                                            {
                                                if (accommodationOrderMappings.ToList().Where(s => s.ShoppingCartItemId == updateCartItemId).ToList().Count() < 0 || updateCartItemId == 0)
                                                {
                                                    var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart"), product.Name);
                                                    addToCartWarnings.Add(warning);
                                                }
                                            }
                                        }
                                    }
                                }

                                addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(product, aa, quantity, updateCartItem, customer));
                            }
                        }
                    }
                }
            }

            if (!addToCartWarnings.Any())
            {
                var quantityToValidate = quantity;

                var addToCartItemWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, cartType,
                product, store.Id, attributes, decimal.Zero, rentalStartDate, rentalEndDate, quantityToValidate, false, shoppingCartItem?.Id ?? 0);

                addToCartWarnings.AddRange(addToCartItemWarnings);
            }

            if (addToCartWarnings.Any())
            {
                //cannot be added to the cart
                //let's display warnings
                return Json(new
                {
                    success = false,
                    message = addToCartWarnings.ToArray()
                });
            }

            CustomShoppingCart cartModel = new CustomShoppingCart
            {
                Product = product,
                Quantity = quantity,
                CustomerEnteredPriceConverted = customerEnteredPriceConverted,
                RentalEndDate = rentalEndDate,
                RentalStartDate = rentalStartDate,
                Attributes = attributes,
                UpdateCartItem = updateCartItem,
                CartType = cartType,
                ProductAvailabilityId = accommodationAvailabilityId,
                NumberofNightsSpan = numberOfNightsSpan
            };

            shoppingCart.Add(cartModel);
        }

        foreach (var bookedProductId in allBookedProductIds)
        {
            var product = await _productService.GetProductByIdAsync(bookedProductId);
            if (product == null)
            {
                return Json(new
                {
                    redirect = Url.RouteUrl("HomePage")
                });
            }

            var cartProduct = shoppingCart.Where(s => s.Product.Id == bookedProductId).FirstOrDefault();
            if (cartProduct != null)
            {
                await CustomSaveItem(cartProduct.ProductAvailabilityId, numberOfNightsSpan, cartProduct.UpdateCartItem,
                    addToCartWarnings, product, cartProduct.CartType, cartProduct.Attributes,
                    cartProduct.CustomerEnteredPriceConverted, cartProduct.RentalStartDate, cartProduct.RentalEndDate, 
                    cartProduct.Quantity, customer);
                    
                if (addToCartWarnings.Any())
                {
                    //cannot be added to the cart
                    //let's display warnings
                    return Json(new
                    {
                        success = false,
                        message = addToCartWarnings.ToArray()
                    });
                }

                await _customerActivityService.InsertActivityAsync(customer, "PublicStore.AddToShoppingCart",
                    string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);
            }
        }

        //Complete the provider-owned handoff only after the member cart has been updated successfully.
        if (specialProductContext.Handoff != null)
        {
            var returnUrl = await _specialProductSelectionService.CompleteAsync(
                specialProductContext.Handoff.Token,
                ReservationComplexProductSelectionProvider.PROVIDER_SYSTEMNAME);
            if (string.IsNullOrWhiteSpace(returnUrl))
            {
                return Json(new
                {
                    success = false,
                    message = "The special product selection is no longer active. Please return to the POS screen and try again."
                });
            }

            await EndMemberImpersonationIfRequiredAsync(specialProductContext.Handoff.MemberCustomerId);
            
            return Json(new { redirect = returnUrl });
        }

        //Keep the existing storefront behavior for non-POS requests.
        return Json(new { redirect = Url.RouteUrl("ShoppingCart") });
    }

    [HttpPost]
    public async Task<IActionResult> AddProductsToCart_ReservationSites(int eventId, int productId, int shoppingCartTypeId, int numberOfNightsSpan, IFormCollection form)
    {
        int quantity = 0;
        var addToCartWarnings = new List<string>();
        var shoppingCart = new List<CustomShoppingCart>();

        var bookedProductIds = form["addbooking"]
            .Where(value => value != null)
            .SelectMany(value => value!.Split(_commaSeparator, StringSplitOptions.RemoveEmptyEntries))
            .Select(idString => int.TryParse(idString, out var id) ? id : 0)
            .ToList();

        var bookedSites = form["bookqty"]
            .Where(value => value != null)
            .SelectMany(value => value!.Split(_commaSeparator, StringSplitOptions.RemoveEmptyEntries))
            .Select(idString => int.TryParse(idString, out var id) ? id : 0)
            .ToList();

        var bookedRequiredProductIds = form["addrequiredbooking"]
            .Where(value => value != null)
            .SelectMany(value => value!.Split(_commaSeparator, StringSplitOptions.RemoveEmptyEntries))
            .Select(idString => int.TryParse(idString, out var id) ? id : 0)            
            .ToList();

        if (bookedProductIds == null || bookedProductIds.Count() == 0)
        {
            var bookProductIdWarning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.SelectOneProductToBook"));           
            addToCartWarnings.Add(bookProductIdWarning);

            //cannot be added to the cart
            //let's display warnings
            return Json(new
            {
                success = false,
                message = addToCartWarnings.ToArray()
            });
        }

        if (bookedSites.Count() != bookedProductIds.Count())
        {
            //cannot be added to the cart
            //let's display warnings
            return Json(new
            {
                success = false,
                message = "Invalid Form Details"
            });
        }

        int count = 0;
        foreach (var bookedProductId in bookedProductIds)
        {
            quantity = bookedSites[count];
            for (int x = 0; x < quantity; x++)
            {
                var (jsonResult, cartItem) = await AddProductToCustomCartAsync(form, shoppingCartTypeId, bookedProductId, eventId, numberOfNightsSpan, 1);

                if (jsonResult != null)
                {
                    return jsonResult;
                }
                else if (cartItem != null)
                {
                    shoppingCart.Add(cartItem);
                }
            }
            count++;
        }

        foreach (var bookedProductId in bookedRequiredProductIds)
        {
            var (jsonResult, cartItem) = await AddProductToCustomCartAsync(form, shoppingCartTypeId, bookedProductId, eventId, numberOfNightsSpan, 1);

            if (jsonResult != null)
            {
                return jsonResult;
            }
            else if (cartItem != null)
            {
                shoppingCart.Add(cartItem);
            }
        }

        foreach (var cartProduct in shoppingCart)
        {
            await CustomSaveItems(cartProduct.ProductAvailabilityId, numberOfNightsSpan, cartProduct.UpdateCartItem,
                                  addToCartWarnings, cartProduct.Product, cartProduct.CartType, cartProduct.Attributes,
                                  cartProduct.CustomerEnteredPriceConverted, cartProduct.RentalStartDate,
                                  cartProduct.RentalEndDate, cartProduct.Quantity);

            if (addToCartWarnings.Any())
            {
                //cannot be added to the cart
                //let's display warnings
                return Json(new
                {
                    success = false,
                    message = addToCartWarnings.ToArray()
                });
            }
        }

        //return result
        return Json(new
        {
            redirect = Url.RouteUrl("ShoppingCart")
        });    
        
    }

    [HttpPost]
    public async Task<IActionResult> AddProductsToCart_AccommodationOption(int eventId, int productId, int shoppingCartTypeId, IFormCollection form)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();

        var shoppingCart = new List<CustomShoppingCart>();
        var addToCartWarnings = new List<string>();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
        {
            return Json(new
            {
                redirect = Url.RouteUrl("HomePage")
            });
        }

        //we can add only simple products
        if (product.ProductType != ProductType.SimpleProduct)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.OnlySimpleProducts")
            });
        }

        //update existing shopping cart item
        var updateCartItemId = 0;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out updateCartItemId);
                break;
            }

        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            //search with the same cart type as specified
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem != null && product.Id != updateCartItem.ProductId)
            {
                return Json(new
                {
                    success = false,
                    message = "This product does not match the passed shopping cart item identifier"
                });
            }
        }

        //customer entered price
        var customerEnteredPriceConverted = decimal.Zero;
        if (product.CustomerEntersPrice)
        {
            foreach (var formKey in form.Keys)
            {
                if (formKey.Equals($"addtocart_{productId}.CustomerEnteredPrice", StringComparison.InvariantCultureIgnoreCase))
                {
                    if (decimal.TryParse(form[formKey], out decimal customerEnteredPrice))
                        customerEnteredPriceConverted = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(customerEnteredPrice, currency);
                    break;
                }
            }
        }

        //quantity
        var quantity = 1;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.EnteredQuantity", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out quantity);
                break;
            }

        //product and gift card attributes
        var attributes = await _productAttributeParser.ParseProductAttributesAsync(product, form, addToCartWarnings);

        // Additional products
        (int? groupProduct, var keyQuantities) = GetAdditionalProductIds(product, form, addToCartWarnings);

        //accommodation attributes
        DateTime? accommodationStartDate = null;
        DateTime? accommodationEndDate = null;
        (accommodationStartDate, accommodationEndDate) = await _productAvailabilityService.GetProductAttributeAccommodationDatesAsync(product, form, addToCartWarnings);
        if (!accommodationStartDate.HasValue)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("ShoppingCart.Rental.EnterStartDate")
            });
        }
        if (!accommodationEndDate.HasValue)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("ShoppingCart.Rental.EnterEndDate")
            });
        }

        var cartType = updateCartItem == null ? (ShoppingCartType)shoppingCartTypeId :
            //if the item to update is found, then we ignore the specified "shoppingCartTypeId" parameter
            updateCartItem.ShoppingCartType;

        //get standard warnings without attribute validations
        //first, try to find existing shopping cart item

        var cart1 = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart1, cartType, product, attributes);

        //if we already have the same product in the cart, then use the total quantity to validate
        //if (updateCartItem != null)
        //{
        //    shoppingCartItem = updateCartItem;
        //}

        var quantityToValidate = shoppingCartItem != null ? shoppingCartItem.Quantity + quantity : quantity;

        var addToCartItemWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, cartType,
            product, store.Id, attributes, decimal.Zero, accommodationStartDate, accommodationEndDate, quantityToValidate, false, shoppingCartItem?.Id ?? 0);

        addToCartWarnings.AddRange(addToCartItemWarnings);

        if (addToCartWarnings.Any())
        {
            //cannot be added to the cart
            //let's display standard warnings
            return Json(new
            {
                success = false,
                message = addToCartWarnings.ToArray()
            });
        }

        int numberOfNightSpan = 0;

        var productaccList = _productAvailabilityService.GetAllAccommodationAvailabilitiesForProduct(productId, accommodationStartDate.Value, accommodationEndDate.Value);
        if (productaccList != null && productaccList.Count() != 0)
        {
            foreach (var item in productaccList)
            {
                if (item.Status == (int)ProductAvailabilityStatus.Available)
                {
                    customerEnteredPriceConverted += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(item.ProductCost, await _workContext.GetWorkingCurrencyAsync());
                }

                addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(product, item, quantity, updateCartItem));

                if (addToCartWarnings.Any())
                {
                    //cannot be added to the cart
                    //let's display warnings
                    return Json(new
                    {
                        success = false,
                        message = addToCartWarnings.ToArray()
                    });
                }

                numberOfNightSpan += (int)(item.EndDate.Date - item.RelatedDate.Date).TotalDays;
            }

            await CustomSaveItem(eventId, numberOfNightSpan, updateCartItem, addToCartWarnings,
                product, cartType, attributes, customerEnteredPriceConverted,
                accommodationStartDate, accommodationEndDate, quantity);

            if (addToCartWarnings.Any())
            {
                //cannot be added to the cart
                //let's display warnings
                return Json(new
                {
                    success = false,
                    message = addToCartWarnings.ToArray()
                });
            }

            await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);

            if (keyQuantities.Count > 0)
            {
                foreach (var key in keyQuantities)
                {
                    product = await _productService.GetProductByIdAsync(key.Key);
                    if (product != null && key.Value != 0)
                    {
                        await CustomSaveItem(0, 0, updateCartItem, addToCartWarnings,
                        product, cartType, string.Empty, 0, null, null, key.Value);
                    }
                }
            }

            if (addToCartWarnings.Any())
            {
                //cannot be added to the cart
                //let's display warnings
                return Json(new
                {
                    success = false,
                    message = addToCartWarnings.ToArray()
                });
            }


            //return result
            return Json(new
            {
                redirect = Url.RouteUrl("ShoppingCart")
            });
        }

        return Json(new
        {
            redirect = Url.RouteUrl("HomePage")
        });
    }

    [HttpPost]
    public async Task<IActionResult> AddProductsToCart_Booking(int eventId, int productId, int shoppingCartTypeId, int numberOfNightsSpan, IFormCollection form)
    {
        var temporaryCart = new List<CustomShoppingCart>();
        var shoppingCart = new List<CustomShoppingCart>();

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();

        var bookedProductIds = form["addbooking"]
            .Where(value => value != null)
            .SelectMany(value => value!.Split(_commaSeparator, StringSplitOptions.RemoveEmptyEntries))
            .Select(idString => int.TryParse(idString, out var id) ? id : 0)
            .Distinct().ToList();

        var bookedRequiredProductIds = form["addrequiredbooking"]
            .Where(value => value != null)
            .SelectMany(value => value!.Split(_commaSeparator, StringSplitOptions.RemoveEmptyEntries))
            .Select(idString => int.TryParse(idString, out var id) ? id : 0)
            .Distinct().ToList();

        var bookQuantity = form["bookqty"]
            .Where(value => value != null)
            .SelectMany(value => value!.Split(_commaSeparator, StringSplitOptions.RemoveEmptyEntries))
            .Select(idString => int.TryParse(idString, out var id) ? id : 0)
            .Distinct().ToList();

        var addToCartWarnings = new List<string>();
        if (bookedProductIds.Count() == 0 || bookedProductIds == null || bookedProductIds.Count() != bookQuantity.Count())
        {
            var bookProductIdWarning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.SelectOneProductToBook"));
            addToCartWarnings.Add(bookProductIdWarning);
            if (addToCartWarnings.Any())
            {
                //cannot be added to the cart
                //let's display warnings
                return Json(new
                {
                    success = false,
                    message = addToCartWarnings.ToArray()
                });
            }
        }
        else
        {

            for (int i = 0; i < bookedProductIds.Count(); i++)
            {
                CustomShoppingCart bookProduct = new CustomShoppingCart();
                bookProduct.Product = await _productService.GetProductByIdAsync(bookedProductIds[i]);
                bookProduct.Quantity = bookQuantity[i];
                temporaryCart.Add(bookProduct);
            }

            for (int i = 0; i < bookedRequiredProductIds.Count(); i++)
            {
                CustomShoppingCart bookProduct = new CustomShoppingCart();
                bookProduct.Product = await _productService.GetProductByIdAsync(bookedRequiredProductIds[i]);
                bookProduct.Quantity = 1;
                temporaryCart.Add(bookProduct);
            }

            foreach (var bp in temporaryCart)
            {

                var product = bp.Product;
                if (product == null)
                {
                    return Json(new
                    {
                        redirect = Url.RouteUrl("HomePage")
                    });
                }

                //we can add only simple products
                if (product.ProductType != ProductType.SimpleProduct)
                {
                    return Json(new
                    {
                        success = false,
                        message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.OnlySimpleProducts")
                    });
                }

                //update existing shopping cart item
                var updateCartItemId = 0;
                foreach (var formKey in form.Keys)
                    if (formKey.Equals($"UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
                    {
                        int.TryParse(form[formKey], out updateCartItemId);
                        break;
                    }

                ShoppingCartItem? updateCartItem = null;
                if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
                {
                    //search with the same cart type as specified
                    var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
                    updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

                    if (updateCartItem != null && product.Id != updateCartItem.ProductId)
                    {
                        return Json(new
                        {
                            success = false,
                            message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.NoIdentifierMatch")
                        });
                    }
                }

                //customer entered price
                var customerEnteredPriceConverted = decimal.Zero;
                if (product.CustomerEntersPrice)
                {
                    foreach (var formKey in form.Keys)
                    {
                        if (formKey.Equals($"addtocart_{productId}.CustomerEnteredPrice", StringComparison.InvariantCultureIgnoreCase))
                        {
                            if (decimal.TryParse(form[formKey], out decimal customerEnteredPrice))
                                customerEnteredPriceConverted = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(customerEnteredPrice, currency);
                            break;
                        }
                    }
                }

                //quantity
                var quantity = bp.Quantity;

                //product and gift card attributes
                var attributes = await _productAttributeParser.ParseProductAttributesAsync(product, form, addToCartWarnings);

                //rental attributes
                DateTime? rentalStartDate = null;
                DateTime? rentalEndDate = null;
                if (product.IsRental)
                {
                    _productAttributeParser.ParseRentalDates(product, form, out rentalStartDate, out rentalEndDate);
                }

                var cartType = updateCartItem == null ? (ShoppingCartType)shoppingCartTypeId :
                    //if the item to update is found, then we ignore the specified "shoppingCartTypeId" parameter
                    updateCartItem.ShoppingCartType;

                //get standard warnings without attribute validations
                //first, try to find existing shopping cart item

                var cart1 = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
                var shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart1, cartType, product, attributes);
                //if we already have the same product in the cart, then use the total quantity to validate
                if (updateCartItem != null)
                {
                    shoppingCartItem = updateCartItem;
                }

                // Apollo : Added in v4.50.3.5
                if (_apolloReservationSettings.OnlyBookOneProductType)
                {
                    foreach (var item in cart1)
                    {
                        if (updateCartItem == null || item.Id != updateCartItem.Id)
                        {
                            if (!await _apolloCoreService.IsBookingAsync(item.ProductId))
                            {
                                var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart.Product"));
                                addToCartWarnings.Add(warning);
                                break;
                            }
                        }
                      }
                }

                var quantityToValidate = quantity;

                var accommodationAvailabilityId = 0;
                if (eventId != 0)
                {
                    DateTime startDate = DateTime.Now;
                    DateTime endDate = DateTime.Now;

                    var acc = await _productAvailabilityService.GetProductAvailabilityByIdAsync(eventId);

                    if (acc != null)
                    {
                        if (await _accommodationService.GetProductCalendarMultiselectAsync(product.ParentGroupedProductId))
                        {
                            startDate = acc.RelatedDate.Date;
                            endDate = acc.EndDate.Date.AddDays(1);
                        }
                        else
                        {
                            startDate = acc.RelatedDate;
                            endDate = acc.EndDate;
                        }

                        var paa = _reservationAvailabilityService.GetAllBookingAvailabilitiesForProduct(bp.Product.Id, startDate, endDate).FirstOrDefault();
                        if (paa != null)
                        {
                            //tier prices
                            var tierPrice = await _productService.GetPreferredTierPriceAsync(product, customer, store, quantity);
                            if (tierPrice != null)
                                customerEnteredPriceConverted = tierPrice.Price;

                            accommodationAvailabilityId = paa.Id;
                            if (customerEnteredPriceConverted == 0)
                                customerEnteredPriceConverted = paa.ProductCost;

                            addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(product, paa, quantity, updateCartItem));

                        }
                    }
                }

                if (!addToCartWarnings.Any())
                {
                    var addToCartItemWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, cartType,
                            product, store.Id, attributes, customerEnteredPriceConverted, null, null, quantityToValidate, false, shoppingCartItem?.Id ?? 0);

                    addToCartWarnings.AddRange(addToCartItemWarnings);
                }

                if (addToCartWarnings.Any())
                {
                    //cannot be added to the cart
                    //let's display warnings
                    return Json(new
                    {
                        success = false,
                        message = addToCartWarnings.ToArray()
                    });
                }

                CustomShoppingCart cartModel = new CustomShoppingCart
                {
                    Product = product,
                    Quantity = quantity,
                    CustomerEnteredPriceConverted = customerEnteredPriceConverted,
                    RentalEndDate = rentalEndDate,
                    RentalStartDate = rentalStartDate,
                    Attributes = attributes,
                    UpdateCartItem = updateCartItem,
                    CartType = cartType,
                    ProductAvailabilityId = accommodationAvailabilityId,
                    NumberofNightsSpan = numberOfNightsSpan
                };
                shoppingCart.Add(cartModel);
            }

            foreach (var bp in temporaryCart)
            {
                var product = bp.Product;
                if (product == null)
                {
                    return Json(new
                    {
                        redirect = Url.RouteUrl("HomePage")
                    });
                }

                //we can add only simple products
                if (product.ProductType != ProductType.SimpleProduct)
                {
                    return Json(new
                    {
                        success = false,
                        message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.OnlySimpleProducts")
                    });
                }

                var cartProduct = shoppingCart.Where(s => s.Product.Id == product.Id).FirstOrDefault();
                if (cartProduct != null)
                {
                    await CustomSaveItem(cartProduct.ProductAvailabilityId, numberOfNightsSpan, cartProduct.UpdateCartItem,
                        addToCartWarnings, product, cartProduct.CartType, cartProduct.Attributes, cartProduct.CustomerEnteredPriceConverted,
                        cartProduct.RentalStartDate, cartProduct.RentalEndDate, cartProduct.Quantity);

                    if (addToCartWarnings.Any())
                    {
                        //cannot be added to the cart
                        //let's display warnings
                        return Json(new
                        {
                            success = false,
                            message = addToCartWarnings.ToArray()
                        });
                    }

                    await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                    string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);
                }
            }
        }

        //return result
        return Json(new
        {
            redirect = Url.RouteUrl("ShoppingCart")
        });
    }

    [HttpPost]
    public async Task<IActionResult> AddProductsToCart_Rental(int eventId, int productId, int shoppingCartTypeId, IFormCollection form)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();

        var shoppingCart = new List<CustomShoppingCart>();
        var addToCartWarnings = new List<string>();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
        {
            return Json(new
            {
                redirect = Url.RouteUrl("HomePage")
            });
        }

        //we can add only simple products
        if (product.ProductType != ProductType.SimpleProduct)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.OnlySimpleProducts")
            });
        }

        //update existing shopping cart item
        var updateCartItemId = 0;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out updateCartItemId);
                break;
            }

        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            //search with the same cart type as specified
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem != null && product.Id != updateCartItem.ProductId)
            {
                return Json(new
                {
                    success = false,
                    message = "This product does not match the passed shopping cart item identifier"
                });
            }
        }

        //customer entered price
        var customerEnteredPriceConverted = decimal.Zero;
        if (product.CustomerEntersPrice)
        {
            foreach (var formKey in form.Keys)
            {
                if (formKey.Equals($"addtocart_{productId}.CustomerEnteredPrice", StringComparison.InvariantCultureIgnoreCase))
                {
                    if (decimal.TryParse(form[formKey], out decimal customerEnteredPrice))
                        customerEnteredPriceConverted = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(customerEnteredPrice, currency);
                    break;
                }
            }
        }

        //quantity
        var quantity = 1;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.EnteredQuantity", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out quantity);
                break;
            }

        //product and gift card attributes
        var attributes = await _productAttributeParser.ParseProductAttributesAsync(product, form, addToCartWarnings);

        //rental attributes
        DateTime? rentalStartDate = null;
        DateTime? rentalEndDate = null;
        _productAttributeParser.ParseRentalDates(product, form, out rentalStartDate, out rentalEndDate);
        if (!rentalStartDate.HasValue)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("ShoppingCart.Rental.EnterStartDate")
            });
        }
        if (!rentalEndDate.HasValue)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("ShoppingCart.Rental.EnterEndDate")
            });
        }

        var cartType = updateCartItem == null ? (ShoppingCartType)shoppingCartTypeId :
            //if the item to update is found, then we ignore the specified "shoppingCartTypeId" parameter
            updateCartItem.ShoppingCartType;

        //get standard warnings without attribute validations
        //first, try to find existing shopping cart item

        var cart1 = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart1, cartType, product, attributes);

        //if we already have the same product in the cart, then use the total quantity to validate
        if (updateCartItem != null)
        {
            shoppingCartItem = updateCartItem;
        }

        // Apollo : Added in v4.50.3.5
        if (_apolloReservationSettings.OnlyBookOneProductType)
        {
            foreach (var item in cart1)
            {
                if (!await _apolloCoreService.IsRentalAsync(item.ProductId))
                {
                    var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart.Product"));
                    addToCartWarnings.Add(warning);
                    break;
                }
            }
        }

        var quantityToValidate = shoppingCartItem != null ? shoppingCartItem.Quantity + quantity : quantity;

        var addToCartItemWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, cartType,
            product, store.Id, attributes,decimal.Zero, rentalStartDate, rentalEndDate, quantityToValidate, false, shoppingCartItem?.Id ?? 0);

        addToCartWarnings.AddRange(addToCartItemWarnings);

        if (addToCartWarnings.Any())
        {
            //cannot be added to the cart
            //let's display standard warnings
            return Json(new
            {
                success = false,
                message = addToCartWarnings.ToArray()
            });
        }

        DateTime startDate = DateTime.Now;
        if (rentalEndDate.HasValue)
            startDate = rentalStartDate.Value.Date;

        DateTime endDate = DateTime.Now.AddDays(-1);
        if (rentalEndDate.HasValue)
            endDate = rentalEndDate.Value.Date;

        int numberOfDaysSpan = 0;

        var productAvailabilities = _reservationAvailabilityService.GetAllRentalAvailabilitiesForProduct(productId, startDate, endDate);
        if (productAvailabilities != null && productAvailabilities.Count() != 0)
        {
            foreach (var pa in productAvailabilities)
            {
                if (cart1.Count() > 0)
                {
                    var productInShoppingCart = cart1.Where(c => c.ProductId == productId);
                    if (productInShoppingCart.Count() > 0)
                    {
                        var shoppingcartids = productInShoppingCart.Select(c => c.Id).ToArray();
                        var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemIds(shoppingcartids);
                        if (accommodationOrderMappings != null)
                        {
                            accommodationOrderMappings = accommodationOrderMappings.Where(c => c.ProductAvailabilityId == pa.Id).ToList();
                            if (accommodationOrderMappings != null)
                            {
                                if (accommodationOrderMappings.ToList().Where(s => s.ShoppingCartItemId == updateCartItemId).ToList().Count() < 0 || updateCartItemId == 0)
                                {
                                    var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart"), product.Name);
                                    addToCartWarnings.Add(warning);
                                }
                            }
                        }
                    }
                }

                addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(product, pa, quantity, updateCartItem));

                if (addToCartWarnings.Any())
                {
                    //cannot be added to the cart
                    //let's display warnings
                    return Json(new
                    {
                        success = false,
                        message = addToCartWarnings.ToArray()
                    });
                }

                numberOfDaysSpan += (int)(pa.EndDate.Date - pa.RelatedDate.Date).TotalDays + 1;
            }

            await CustomSaveItem(eventId, numberOfDaysSpan, updateCartItem, addToCartWarnings,
                product, cartType, attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate, quantity);

            if (addToCartWarnings.Any())
            {
                //cannot be added to the cart
                //let's display warnings
                return Json(new
                {
                    success = false,
                    message = addToCartWarnings.ToArray()
                });
            }

            await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);

            //return result
            return Json(new
            {
                redirect = Url.RouteUrl("ShoppingCart")
            });
        }

        return Json(new
        {
            redirect = Url.RouteUrl("HomePage")
        });
    }

    [HttpPost]
    public async Task<IActionResult> AddProductsToCart_Appointment(int eventId, int productId, int shoppingCartTypeId, IFormCollection form)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();

        var shoppingCart = new List<CustomShoppingCart>();
        var addToCartWarnings = new List<string>();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
        {
            return Json(new
            {
                redirect = Url.RouteUrl("HomePage")
            });
        }

        //we can add only simple products
        if (product.ProductType != ProductType.SimpleProduct)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.OnlySimpleProducts")
            });
        }

        //update existing shopping cart item
        var updateCartItemId = 0;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out updateCartItemId);
                break;
            }

        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            //search with the same cart type as specified
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem != null && product.Id != updateCartItem.ProductId)
            {
                return Json(new
                {
                    success = false,
                    message = "This product does not match the passed shopping cart item identifier"
                });
            }
        }

        //customer entered price
        var customerEnteredPriceConverted = decimal.Zero;
        if (product.CustomerEntersPrice)
        {
            foreach (var formKey in form.Keys)
            {
                if (formKey.Equals($"addtocart_{productId}.CustomerEnteredPrice", StringComparison.InvariantCultureIgnoreCase))
                {
                    if (decimal.TryParse(form[formKey], out decimal customerEnteredPrice))
                        customerEnteredPriceConverted = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(customerEnteredPrice, currency);
                    break;
                }
            }
        }

        //quantity
        var quantity = 1;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.EnteredQuantity", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out quantity);
                break;
            }

        //appointment attributes
        DateTime? appointmentStartDate = null;
        DateTime? appointmentEndDate = null;
        DateTime? appointmentSearchDate = null;
        int timeIndex = 0;
        int step = 0;
        string color = "OrangeRed";
        decimal price = 0;

        (appointmentStartDate, timeIndex, price) = await _productAvailabilityService.ParseAppointmentDetails1(product, form);

        if (customerEnteredPriceConverted == 0)
            customerEnteredPriceConverted = price;

        var availabilities = new List<ProductAvailability>();
        if (appointmentStartDate.HasValue)
        {
            appointmentSearchDate = appointmentStartDate.Value.Date;
            (availabilities, appointmentStartDate, appointmentEndDate, step, color) =
                await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, appointmentSearchDate.Value);
        }
        else
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectStartDate")
            });
        }

        bool found = false;
        if (timeIndex != -1)
        {
            int count = 0;
            foreach (var a in availabilities)
            {
                if (count == timeIndex)
                {
                    appointmentStartDate = a.RelatedDate;
                    appointmentEndDate = a.EndDate;
                    found = true;
                    break;
                }
                count++;
            }
        }

        if (!found)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectTime")
            });
        }

        //product and gift card attributes

        if (!appointmentStartDate.HasValue)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectStartDate")
            });
        }

        var attributes = await ParseProductAttributesAsync(product, null, form, appointmentStartDate.Value, addToCartWarnings);
        var cartType = updateCartItem == null ? (ShoppingCartType)shoppingCartTypeId :
            //if the item to update is found, then we ignore the specified "shoppingCartTypeId" parameter
            updateCartItem.ShoppingCartType;

        //get standard warnings without attribute validations
        //first, try to find existing shopping cart item

        var cart1 = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart1, cartType, product, attributes);

        //if we already have the same product in the cart, then use the total quantity to validate
        if (updateCartItem != null)
        {
            shoppingCartItem = updateCartItem;
        }

        // Apollo : Added in v4.50.3.5
        if (_apolloReservationSettings.OnlyBookOneProductType)
        {
            foreach (var item in cart1)
            {
                if (updateCartItem == null || item.Id != updateCartItem.Id)
                {
                    if (!await _apolloCoreService.IsAppointmentAsync(item.ProductId) 
                        && !await _apolloCoreService.IsAppointmentEventAsync(item.ProductId)
                        && !await _apolloCoreService.IsOptionBookingAsync(item.ProductId))
                    {
                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart.Product"));
                        addToCartWarnings.Add(warning);
                        break;
                    }
                }
            }
        }

        var quantityToValidate = quantity;

        var addToCartItemWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, cartType,
            product, store.Id, attributes, customerEnteredPriceConverted, 
            appointmentStartDate, appointmentEndDate, quantityToValidate, false, shoppingCartItem?.Id ?? 0);

        addToCartWarnings.AddRange(addToCartItemWarnings);

        if (addToCartWarnings.Any())
        {
            //cannot be added to the cart
            //let's display warnings
            return Json(new
            {
                success = false,
                message = addToCartWarnings.ToArray()
            });
        }

        if (appointmentStartDate.HasValue && appointmentEndDate.HasValue)
        {
            DateTime startDate = appointmentStartDate.Value;
            DateTime endDate = appointmentEndDate.Value;
            int numberOfDaysSpan = 0;

            var productAvailabilities = _productAvailabilityService.GetAllAppointmentAvailabilitiesForProduct(productId, startDate, endDate);
            if (productAvailabilities != null && productAvailabilities.Count() != 0)
            {
                foreach (var pa in productAvailabilities)
                {
                    if (cart1.Count() > 0 && _apolloReservationSettings.OnlyBookOneProductType)
                    {
                        // Check for two appointments for the same product - not allowed

                        var productInShoppingCart = cart1.Where(c => c.ProductId == productId);
                        if (productInShoppingCart.Count() > 0)
                        {
                            var shoppingCartIds = productInShoppingCart.Select(c => c.Id).ToArray();
                            var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemIds(shoppingCartIds);
                            if (accommodationOrderMappings != null)
                            {
                                accommodationOrderMappings = accommodationOrderMappings.Where(c => c.ProductAvailabilityId == pa.Id).ToList();
                                if (accommodationOrderMappings != null)
                                {
                                    if (accommodationOrderMappings.ToList().Where(s => s.ShoppingCartItemId == updateCartItemId).ToList().Count() < 0 || updateCartItemId == 0)
                                    {
                                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart"), product.Name);
                                        addToCartWarnings.Add(warning);
                                    }
                                }
                            }
                        }
                    }

                    addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(product, pa, quantity, updateCartItem));

                    if (addToCartWarnings.Any())
                    {
                        //cannot be added to the cart
                        //let's display warnings
                        return Json(new
                        {
                            success = false,
                            message = addToCartWarnings.ToArray()
                        });
                    }

                    numberOfDaysSpan += (int)(pa.EndDate.Date - pa.RelatedDate.Date).TotalDays + 1;
                }

                await CustomSaveItem(eventId, numberOfDaysSpan, updateCartItem, addToCartWarnings,
                    product, cartType, attributes, customerEnteredPriceConverted,
                    appointmentStartDate, appointmentEndDate, quantity);

                if (addToCartWarnings.Any())
                {
                    //cannot be added to the cart
                    //let's display warnings
                    return Json(new
                    {
                        success = false,
                        message = addToCartWarnings.ToArray()
                    });
                }

                await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                    string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);

                if (!_apolloReservationSettings.DisplayCartAfterAddingProduct && updateCartItem == null)
                {
                    // Stay on the product page and display a message
                    return Json(new
                    {
                        success = true,
                        message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.ProductAddedToCart"),
                        redirect = false
                    });
                }
                else
                {
                    //return result
                    return Json(new
                    {
                        redirect = Url.RouteUrl("ShoppingCart")
                    });
                }

            }
            else
            {
                await CustomSaveItem(eventId, numberOfDaysSpan, updateCartItem, addToCartWarnings,
                    product, cartType, attributes, customerEnteredPriceConverted,
                    appointmentStartDate, appointmentEndDate, quantity);

                if (addToCartWarnings.Any())
                {
                    //cannot be added to the cart
                    //let's display warnings
                    return Json(new
                    {
                        success = false,
                        message = addToCartWarnings.ToArray()
                    });
                }

                await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);
            }
        }

        if (!_apolloReservationSettings.DisplayCartAfterAddingProduct && updateCartItem == null)
        {
            // Stay on the product page and display a message
            return Json(new
            {
                success = true,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.ProductAddedToCart"),
                redirect = false
            });
        }
        else
        {
            //return result
            return Json(new
            {
                redirect = Url.RouteUrl("ShoppingCart")
            });
        }

    }

    [HttpPost]
    public async Task<IActionResult> AddProductsToCart_GeneralEvent(int eventId, int productId, int shoppingCartTypeId, IFormCollection form)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();

        var shoppingCart = new List<CustomShoppingCart>();
        var addToCartWarnings = new List<string>();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
        {
            return Json(new
            {
                redirect = Url.RouteUrl("HomePage")
            });
        }

        //we can add only simple products
        if (product.ProductType != ProductType.SimpleProduct)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.OnlySimpleProducts")
            });
        }

        //update existing shopping cart item
        var updateCartItemId = 0;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out updateCartItemId);
                break;
            }

        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            //search with the same cart type as specified
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem != null && product.Id != updateCartItem.ProductId)
            {
                return Json(new
                {
                    success = false,
                    message = "This product does not match the passed shopping cart item identifier"
                });
            }
        }

        //customer entered price
        var customerEnteredPriceConverted = decimal.Zero;
        if (product.CustomerEntersPrice)
        {
            foreach (var formKey in form.Keys)
            {
                if (formKey.Equals($"addtocart_{productId}.CustomerEnteredPrice", StringComparison.InvariantCultureIgnoreCase))
                {
                    if (decimal.TryParse(form[formKey], out decimal customerEnteredPrice))
                        customerEnteredPriceConverted = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(customerEnteredPrice, currency);
                    break;
                }
            }
        }

        //quantity
        var quantity = 1;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.EnteredQuantity", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out quantity);
                break;
            }

        //appointment attributes
        DateTime? eventStartDate = null;
        DateTime? eventEndDate = null;
        DateTime? eventSearchDate = null;
        int timeIndex = 0;
        int step = 0;
        string color = "OrangeRed";
        decimal price = 0;

        (eventStartDate, timeIndex, price) = await _productAvailabilityService.ParseAppointmentDetails1(product, form);

        if (customerEnteredPriceConverted == 0)
            customerEnteredPriceConverted = price;

        var availabilities = new List<ProductAvailability>();
        if (eventStartDate.HasValue)
        {
            eventSearchDate = eventStartDate.Value.Date;
            (availabilities, eventStartDate, eventEndDate, step, color) =
                await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, eventSearchDate.Value);
        }
        else
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectStartDate")
            });
        }

        bool found = false;
        if (timeIndex != -1)
        {
            int count = 0;
            foreach (var a in availabilities)
            {
                if (count == timeIndex)
                {
                    eventStartDate = a.RelatedDate;
                    eventEndDate = a.EndDate;
                    found = true;
                    break;
                }
                count++;
            }
        }

        if (!found)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectTime")
            });
        }

        //product and gift card attributes

        if (!eventStartDate.HasValue)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectStartDate")
            });
        }

        var attributes = await ParseProductAttributesAsync(product, null, form, eventStartDate.Value, addToCartWarnings);
        var cartType = updateCartItem == null ? (ShoppingCartType)shoppingCartTypeId :
            //if the item to update is found, then we ignore the specified "shoppingCartTypeId" parameter
            updateCartItem.ShoppingCartType;

        //get standard warnings without attribute validations
        //first, try to find existing shopping cart item

        var cart1 = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart1, cartType, product, attributes);

        //if we already have the same product in the cart, then use the total quantity to validate
        if (updateCartItem != null)
        {
            shoppingCartItem = updateCartItem;
        }

        // Apollo : Added in v4.50.3.5
        if (_apolloReservationSettings.OnlyBookOneProductType)
        {
            foreach (var item in cart1)
            {
                if (updateCartItem == null || item.Id != updateCartItem.Id)
                {
                    if (!await _apolloCoreService.IsGeneralEventAsync(item.ProductId))
                    {
                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart.Product"));
                        addToCartWarnings.Add(warning);
                        break;
                    }
                }
            }
        }

        var quantityToValidate = quantity;

        var addToCartItemWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, cartType,
            product, store.Id, attributes, customerEnteredPriceConverted,
            eventStartDate, eventEndDate, quantityToValidate, false, shoppingCartItem?.Id ?? 0);

        addToCartWarnings.AddRange(addToCartItemWarnings);

        if (addToCartWarnings.Any())
        {
            //cannot be added to the cart
            //let's display warnings
            return Json(new
            {
                success = false,
                message = addToCartWarnings.ToArray()
            });
        }

        if (eventStartDate.HasValue && eventEndDate.HasValue)
        {
            DateTime startDate = eventStartDate.Value;
            DateTime endDate = eventEndDate.Value;
            int numberOfDaysSpan = 0;

            var productAvailabilities = _productAvailabilityService.GetAllAppointmentAvailabilitiesForProduct(productId, startDate, endDate);
            if (productAvailabilities != null && productAvailabilities.Count() != 0)
            {
                foreach (var pa in productAvailabilities)
                {
                    if (cart1.Count() > 0 && _apolloReservationSettings.OnlyBookOneProductType)
                    {
                        // Check for two appointments for the same product - not allowed

                        var productInShoppingCart = cart1.Where(c => c.ProductId == productId);
                        if (productInShoppingCart.Count() > 0)
                        {
                            var shoppingCartIds = productInShoppingCart.Select(c => c.Id).ToArray();
                            var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemIds(shoppingCartIds);
                            if (accommodationOrderMappings != null)
                            {
                                accommodationOrderMappings = accommodationOrderMappings.Where(c => c.ProductAvailabilityId == pa.Id).ToList();
                                if (accommodationOrderMappings != null)
                                {
                                    if (accommodationOrderMappings.ToList().Where(s => s.ShoppingCartItemId == updateCartItemId).ToList().Count() < 0 || updateCartItemId == 0)
                                    {
                                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart"), product.Name);
                                        addToCartWarnings.Add(warning);
                                    }
                                }
                            }
                        }
                    }

                    addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(product, pa, quantity, updateCartItem));

                    if (addToCartWarnings.Any())
                    {
                        //cannot be added to the cart
                        //let's display warnings
                        return Json(new
                        {
                            success = false,
                            message = addToCartWarnings.ToArray()
                        });
                    }

                    numberOfDaysSpan += (int)(pa.EndDate.Date - pa.RelatedDate.Date).TotalDays + 1;
                }

                await CustomSaveItem(eventId, numberOfDaysSpan, updateCartItem, addToCartWarnings,
                    product, cartType, attributes, customerEnteredPriceConverted,
                    eventStartDate, eventEndDate, quantity);

                if (addToCartWarnings.Any())
                {
                    //cannot be added to the cart
                    //let's display warnings
                    return Json(new
                    {
                        success = false,
                        message = addToCartWarnings.ToArray()
                    });
                }

                await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                    string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);

                if (!_apolloReservationSettings.DisplayCartAfterAddingProduct && updateCartItem == null)
                {
                    // Stay on the product page and display a message
                    return Json(new
                    {
                        success = true,
                        message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.ProductAddedToCart"),
                        redirect = false
                    });
                }
                else
                {
                    //return result
                    return Json(new
                    {
                        redirect = Url.RouteUrl("ShoppingCart")
                    });
                }

            }
            else
            {
                await CustomSaveItem(eventId, numberOfDaysSpan, updateCartItem, addToCartWarnings,
                    product, cartType, attributes, customerEnteredPriceConverted,
                    eventStartDate, eventEndDate, quantity);

                if (addToCartWarnings.Any())
                {
                    //cannot be added to the cart
                    //let's display warnings
                    return Json(new
                    {
                        success = false,
                        message = addToCartWarnings.ToArray()
                    });
                }

                await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);
            }
        }

        if (!_apolloReservationSettings.DisplayCartAfterAddingProduct && updateCartItem == null)
        {
            // Stay on the product page and display a message
            return Json(new
            {
                success = true,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.ProductAddedToCart"),
                redirect = false
            });
        }
        else
        {
            //return result
            return Json(new
            {
                redirect = Url.RouteUrl("ShoppingCart")
            });
        }

    }


    [HttpPost]
    public async Task<IActionResult> AddProductsToCart_OptionBooking(int eventId, int productId, int shoppingCartTypeId, IFormCollection form)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();

        var shoppingCart = new List<CustomShoppingCart>();
        var addToCartWarnings = new List<string>();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
        {
            return Json(new
            {
                redirect = Url.RouteUrl("HomePage")
            });
        }

        int optionProductId = await _apolloCoreService.GetApolloGetOptionBookingProductAsync(product.Id);
        var optionProduct = await _productService.GetProductByIdAsync(optionProductId);
        if (optionProduct == null)
        {
            return Json(new
            {
                redirect = Url.RouteUrl("HomePage")
            });
        }

        //we can add only simple products
        if (product.ProductType != ProductType.SimpleProduct || optionProduct.ProductType != ProductType.SimpleProduct)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.OnlySimpleProducts")
            });
        }

        //appointment attributes
        DateTime? appointmentStartDate = null;
        DateTime? appointmentEndDate = null;
        DateTime? appointmentSearchDate = null;
        int timeIndex = 0;
        decimal price = 0;
        DateTime? optionStartDate = null;
        DateTime? optionEndDate = null;
        int optionTimeIndex = 0;
        decimal optionPrice = 0;
        int step = 0;
        string color = "OrangeRed";

        (appointmentStartDate, timeIndex, price, optionStartDate, optionTimeIndex, optionPrice) = await _productAvailabilityService.ParseAppointmentDetails2(product, optionProduct, form);

        // Get Main Dates 

        var availabilities = new List<ProductAvailability>();
        if (appointmentStartDate.HasValue)
        {
            appointmentSearchDate = appointmentStartDate.Value.Date;
            (availabilities, appointmentStartDate, appointmentEndDate, step, color) =
                await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, appointmentSearchDate.Value);
        }
        else
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectStartDate")
            });
        }

        bool found = false;
        if (timeIndex != -1)
        {
            int count = 0;
            foreach (var a in availabilities)
            {
                if (count == timeIndex)
                {
                    appointmentStartDate = a.RelatedDate;
                    appointmentEndDate = a.EndDate;
                    found = true;
                    break;
                }
                count++;
            }
        }

        if (!found)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectTime")
            });
        }

        // Get Option Dates

        if (optionStartDate != null)
        {
            timeIndex = optionTimeIndex;
            price = optionPrice;

            availabilities = new List<ProductAvailability>();
            if (optionStartDate.HasValue)
            {
                appointmentSearchDate = optionStartDate.Value.Date;
                (availabilities, optionStartDate, optionEndDate, step, color) =
                    await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(optionProductId, appointmentSearchDate.Value);
            }
            else
            {
                return Json(new
                {
                    success = false,
                    message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectStartDate")
                });
            }

            found = false;
            if (timeIndex != -1)
            {
                int count = 0;
                foreach (var a in availabilities)
                {
                    if (count == timeIndex)
                    {
                        optionStartDate = a.RelatedDate;
                        optionEndDate = a.EndDate;
                        found = true;
                        break;
                    }
                    count++;
                }
            }

            if (!found)
            {
                return Json(new
                {
                    success = false,
                    message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectTime")
                });
            }
        }

        if (optionStartDate.HasValue && appointmentStartDate.HasValue && optionStartDate.Value <= appointmentStartDate.Value)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.OptionAfterSelection")
            });
        }

        //update existing shopping cart item
        var updateCartItemId = 0;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out updateCartItemId);
                break;
            }

        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            //search with the same cart type as specified
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem != null && product.Id != updateCartItem.ProductId)
            {
                return Json(new
                {
                    success = false,
                    message = "This product does not match the passed shopping cart item identifier"
                });
            }
        }

        //customer entered price
        var customerEnteredPriceConverted = decimal.Zero;
        if (product.CustomerEntersPrice)
        {
            foreach (var formKey in form.Keys)
            {
                if (formKey.Equals($"addtocart_{productId}.CustomerEnteredPrice", StringComparison.InvariantCultureIgnoreCase))
                {
                    if (decimal.TryParse(form[formKey], out decimal customerEnteredPrice))
                        customerEnteredPriceConverted = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(customerEnteredPrice, currency);
                    break;
                }
            }
        }

        if (customerEnteredPriceConverted == 0)
            customerEnteredPriceConverted = price;

        //quantity
        var quantity = 1;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.EnteredQuantity", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out quantity);
                break;
            }

        // Add Main Product 

        //product and gift card attributes
        if (!appointmentStartDate.HasValue)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentSelectStartDate")
            });
        }

        var attributes = await ParseProductAttributesAsync(product, null, form, appointmentStartDate.Value, addToCartWarnings);
        var overrideQuantity = await  _productAvailabilityService.GetAttributeQuantityOverrideAsync(product, form, attributes);

        if (overrideQuantity != 0)
            quantity = overrideQuantity;

        var cartType = updateCartItem == null ? (ShoppingCartType)shoppingCartTypeId :
            //if the item to update is found, then we ignore the specified "shoppingCartTypeId" parameter
            updateCartItem.ShoppingCartType;

        //get standard warnings without attribute validations
        //first, try to find existing shopping cart item

        var cart1 = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart1, cartType, product, attributes);

        //if we already have the same product in the cart, then use the total quantity to validate
        if (updateCartItem != null)
        {
            shoppingCartItem = updateCartItem;
        }

        // Apollo : Added in v4.50.3.5
        if (_apolloReservationSettings.OnlyBookOneProductType)
        {
            foreach (var item in cart1)
            {
                if (updateCartItem == null || item.Id != updateCartItem.Id)
                {
                    if (!await _apolloCoreService.IsOptionBookingAsync(item.ProductId))
                    {
                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart.Product"));
                        addToCartWarnings.Add(warning);
                        break;
                    }
                }
            }
        }

        var quantityToValidate = quantity;

        var addToCartItemWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, cartType,
            product, store.Id, attributes, customerEnteredPriceConverted,
            appointmentStartDate, appointmentEndDate, quantityToValidate, false, shoppingCartItem?.Id ?? 0);

        addToCartWarnings.AddRange(addToCartItemWarnings);

        if (addToCartWarnings.Any())
        {
            //cannot be added to the cart
            //let's display warnings
            return Json(new
            {
                success = false,
                message = addToCartWarnings.ToArray()
            });
        }

        if (appointmentStartDate.HasValue && appointmentEndDate.HasValue)
        {
            DateTime startDate = appointmentStartDate.Value;
            DateTime endDate = appointmentEndDate.Value;
            int numberOfDaysSpan = 0;

            var productAvailabilities = _productAvailabilityService.GetAllAppointmentAvailabilitiesForProduct(productId, startDate, endDate);
            if (productAvailabilities != null && productAvailabilities.Count() != 0)
            {
                foreach (var pa in productAvailabilities)
                {
                    if (cart1.Count() > 0 && _apolloReservationSettings.OnlyBookOneProductType)
                    {
                        // Check for two appointments for the same product - not allowed

                        var productInShoppingCart = cart1.Where(c => c.ProductId == productId);
                        if (productInShoppingCart.Count() > 0)
                        {
                            var shoppingcartids = productInShoppingCart.Select(c => c.Id).ToArray();
                            var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemIds(shoppingcartids);
                            if (accommodationOrderMappings != null)
                            {
                                accommodationOrderMappings = accommodationOrderMappings.Where(c => c.ProductAvailabilityId == pa.Id).ToList();
                                if (accommodationOrderMappings != null)
                                {
                                    if (accommodationOrderMappings.ToList().Where(s => s.ShoppingCartItemId == updateCartItemId).ToList().Count() < 0 || updateCartItemId == 0)
                                    {
                                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart"), product.Name);
                                        addToCartWarnings.Add(warning);
                                    }
                                }
                            }
                        }
                    }

                    addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(product, pa, quantity, updateCartItem));

                    if (addToCartWarnings.Any())
                    {
                        //cannot be added to the cart
                        //let's display warnings
                        return Json(new
                        {
                            success = false,
                            message = addToCartWarnings.ToArray()
                        });
                    }

                    numberOfDaysSpan += (int)(pa.EndDate.Date - pa.RelatedDate.Date).TotalDays + 1;
                }

                await CustomSaveItem(eventId, numberOfDaysSpan, updateCartItem, addToCartWarnings,
                    product, cartType, attributes, customerEnteredPriceConverted,
                    appointmentStartDate, appointmentEndDate, quantity);

                if (addToCartWarnings.Any())
                {
                    //cannot be added to the cart
                    //let's display warnings
                    return Json(new
                    {
                        success = false,
                        message = addToCartWarnings.ToArray()
                    });
                }

                await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                    string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);

            }
            else
            {
                await CustomSaveItem(eventId, numberOfDaysSpan, updateCartItem, addToCartWarnings,
                    product, cartType, attributes, customerEnteredPriceConverted,
                    appointmentStartDate, appointmentEndDate, quantity);

                if (addToCartWarnings.Any())
                {
                    //cannot be added to the cart
                    //let's display warnings
                    return Json(new
                    {
                        success = false,
                        message = addToCartWarnings.ToArray()
                    });
                }

                await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);
            }
        }

        // End of Add Main Product 

        // Add Option Product 

        if (optionStartDate != null && optionProduct != null)
        {
            //product and gift card attributes
            attributes = await ParseProductAttributesAsync(product, optionProduct, form, optionStartDate.Value, addToCartWarnings);

            cartType = updateCartItem == null ? (ShoppingCartType)shoppingCartTypeId :
                //if the item to update is found, then we ignore the specified "shoppingCartTypeId" parameter
                updateCartItem.ShoppingCartType;

            //get standard warnings without attribute validations
            //first, try to find existing shopping cart item

            cart1 = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart1, cartType, optionProduct, attributes);

            //if we already have the same product in the cart, then use the total quantity to validate
            if (updateCartItem != null)
            {
                shoppingCartItem = updateCartItem;
            }

            // Apollo : Added in v4.50.3.5
            if (_apolloReservationSettings.OnlyBookOneProductType)
            {
                foreach (var item in cart1)
                {
                    if (updateCartItem == null || item.Id != updateCartItem.Id)
                    {
                        if (!await _apolloCoreService.IsOptionBookingAsync(item.ProductId))
                        {
                            var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart.Product"));
                            addToCartWarnings.Add(warning);
                            break;
                        }
                    }
                }
            }

            quantityToValidate = quantity;

            addToCartItemWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, cartType,
                optionProduct, store.Id, attributes, customerEnteredPriceConverted,
                optionStartDate, optionEndDate, quantityToValidate, false, shoppingCartItem?.Id ?? 0);

            addToCartWarnings.AddRange(addToCartItemWarnings);

            if (addToCartWarnings.Any())
            {
                //cannot be added to the cart
                //let's display warnings
                return Json(new
                {
                    success = false,
                    message = addToCartWarnings.ToArray()
                });
            }

            if (optionStartDate.HasValue && optionEndDate.HasValue)
            {
                DateTime startDate = optionStartDate.Value;
                DateTime endDate = optionEndDate.Value;
                int numberOfDaysSpan = 0;

                var productAvailabilities = _productAvailabilityService.GetAllAppointmentAvailabilitiesForProduct(optionProductId, startDate, endDate);
                if (productAvailabilities != null && productAvailabilities.Count() != 0)
                {
                    foreach (var pa in productAvailabilities)
                    {
                        if (cart1.Count() > 0 && _apolloReservationSettings.OnlyBookOneProductType)
                        {
                            // Check for two appointments for the same product - not allowed

                            var productInShoppingCart = cart1.Where(c => c.ProductId == productId);
                            if (productInShoppingCart.Count() > 0)
                            {
                                var shoppingCartIds = productInShoppingCart.Select(c => c.Id).ToArray();
                                var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemIds(shoppingCartIds);
                                if (accommodationOrderMappings != null)
                                {
                                    accommodationOrderMappings = accommodationOrderMappings.Where(c => c.ProductAvailabilityId == pa.Id).ToList();
                                    if (accommodationOrderMappings != null)
                                    {
                                        if (accommodationOrderMappings.ToList().Where(s => s.ShoppingCartItemId == updateCartItemId).ToList().Count() < 0 || updateCartItemId == 0)
                                        {
                                            var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart"), product.Name);
                                            addToCartWarnings.Add(warning);
                                        }
                                    }
                                }
                            }
                        }

                        addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(optionProduct, pa, quantity, updateCartItem));

                        if (addToCartWarnings.Any())
                        {
                            //cannot be added to the cart
                            //let's display warnings
                            return Json(new
                            {
                                success = false,
                                message = addToCartWarnings.ToArray()
                            });
                        }

                        numberOfDaysSpan += (int)(pa.EndDate.Date - pa.RelatedDate.Date).TotalDays + 1;
                    }

                    await CustomSaveItem(eventId, numberOfDaysSpan, updateCartItem, addToCartWarnings,
                        optionProduct, cartType, attributes, customerEnteredPriceConverted,
                        optionStartDate, optionEndDate, quantity);

                    if (addToCartWarnings.Any())
                    {
                        //cannot be added to the cart
                        //let's display warnings
                        return Json(new
                        {
                            success = false,
                            message = addToCartWarnings.ToArray()
                        });
                    }

                    await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                        string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), optionProduct.Name), optionProduct);

                    if (!_apolloReservationSettings.DisplayCartAfterAddingProduct && updateCartItem == null)
                    {
                        // Stay on the product page and display a message
                        return Json(new
                        {
                            success = true,
                            message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.ProductAddedToCart"),
                            redirect = false
                        });
                    }
                    else
                    {
                        //return result
                        return Json(new
                        {
                            redirect = Url.RouteUrl("ShoppingCart")
                        });
                    }

                }
                else
                {
                    await CustomSaveItem(eventId, numberOfDaysSpan, updateCartItem, addToCartWarnings,
                        optionProduct, cartType, attributes, customerEnteredPriceConverted,
                        optionStartDate, optionEndDate, quantity);

                    if (addToCartWarnings.Any())
                    {
                        //cannot be added to the cart
                        //let's display warnings
                        return Json(new
                        {
                            success = false,
                            message = addToCartWarnings.ToArray()
                        });
                    }

                    await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                    string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);
                }
            }
        }

        // End of Add Option Product 

        if (!_apolloReservationSettings.DisplayCartAfterAddingProduct && updateCartItem == null)
        {
            // Stay on the product page and display a message
            return Json(new
            {
                success = true,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.ProductAddedToCart"),
                redirect = false
            });
        }
        else
        {
            //return result
            return Json(new
            {
                redirect = Url.RouteUrl("ShoppingCart")
            });
        }

    }

    #endregion

    #region Shopping Cart 

    protected async Task<(JsonResult?, CustomShoppingCart?)> AddProductToCustomCartAsync(IFormCollection form, int shoppingCartTypeId, int bookedProductId, int eventId, int numberOfNightsSpan, int quantity)
    {
        var addToCartWarnings = new List<string>();
        var cartModel = new CustomShoppingCart();

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();

        //we there is a valid product
        var product = await _productService.GetProductByIdAsync(bookedProductId);
        if (product == null)
        {
            return (Json(new
            {
                redirect = Url.RouteUrl("HomePage")
            }), null);
        }

        //we can add only simple products
        if (product.ProductType != ProductType.SimpleProduct)
        {
            return (Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.OnlySimpleProducts")
            }), null);
        }

        //update existing shopping cart item
        var updateCartItemId = 0;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out updateCartItemId);
                break;
            }

        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            //search with the same cart type as specified
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem != null && product.Id != updateCartItem.ProductId)
            {
                return (Json(new
                {
                    success = false,
                    message = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.NoIdentifierMatch")
                }), null);
            }
        }

        //customer entered price
        var customerEnteredPriceConverted = decimal.Zero;
        if (product.CustomerEntersPrice)
        {
            foreach (var formKey in form.Keys)
            {
                if (formKey.Equals($"addtocart_{product.Id}.CustomerEnteredPrice", StringComparison.InvariantCultureIgnoreCase))
                {
                    if (decimal.TryParse(form[formKey], out decimal customerEnteredPrice))
                        customerEnteredPriceConverted = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(customerEnteredPrice, currency);
                    break;
                }
            }
        }

        //get quantity from form if available

        //product and gift card attributes
        var attributes = await _productAttributeParser.ParseProductAttributesAsync(product, form, addToCartWarnings);

        //rental attributes
        DateTime? rentalStartDate = null;
        DateTime? rentalEndDate = null;

        var cartType = updateCartItem == null ? (ShoppingCartType)shoppingCartTypeId :
            //if the item to update is found, then we ignore the specified "shoppingCartTypeId" parameter
            updateCartItem.ShoppingCartType;

        //get standard warnings without attribute validations

        //first, try to find existing shopping cart item
        var cart1 = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart1, cartType, product, attributes);
        //if we already have the same product in the cart, then use the total quantity to validate
        if (updateCartItem != null)
        {
            shoppingCartItem = updateCartItem;
        }

        // Apollo : Added in v4.50.3.5
        if (_apolloReservationSettings.OnlyBookOneProductType)
        {
            foreach (var item in cart1)
            {
                if (updateCartItem == null || item.Id != updateCartItem.Id)
                {
                    if (!await _apolloCoreService.IsAccommodationAsync(item.ProductId))
                    {
                        var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart.Product"));
                        addToCartWarnings.Add(warning);
                        break;
                    }
                }
            }
        }

        var accommodationAvailabilityId = 0;
        if (eventId != 0)
        {
            var aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(eventId);
            if (aa != null)
            {
                accommodationAvailabilityId = aa.Id;
                var accSpan = (aa.EndDate.Date - aa.RelatedDate.Date).TotalDays;
                quantity = Convert.ToInt32(numberOfNightsSpan / accSpan);

                var endDate = aa.RelatedDate.AddDays(numberOfNightsSpan);

                if (product.IsRental)
                {
                    rentalStartDate = aa.RelatedDate;
                    rentalEndDate = endDate;
                }

                bool bookingSelected = await _apolloCoreService.GetProductBookingSelectedAsync(aa.ProductId);
                if (bookingSelected)
                {
                    customerEnteredPriceConverted += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(aa.ProductCost, await _workContext.GetWorkingCurrencyAsync());

                    if (_apolloReservationSettings.OnlyBookOneProductType)
                    {
                        accommodationAvailabilityId = aa.Id;
                        if (cart1.Count() > 0)
                        {
                            var productInShoppingCart = cart1.Where(c => c.ProductId == bookedProductId);
                            if (productInShoppingCart.Count() > 0)
                            {
                                var shoppingcartids = productInShoppingCart.Select(c => c.Id).ToArray();
                                var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemIds(shoppingcartids);
                                if (accommodationOrderMappings != null)
                                {
                                    accommodationOrderMappings = accommodationOrderMappings.Where(c => c.ProductAvailabilityId == accommodationAvailabilityId).ToList();
                                    if (accommodationOrderMappings != null)
                                    {
                                        if (accommodationOrderMappings.ToList().Where(s => s.ShoppingCartItemId == updateCartItemId).ToList().Count() < 0 || updateCartItemId == 0)
                                        {
                                            var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart"), product.Name);
                                            addToCartWarnings.Add(warning);
                                        }
                                    }
                                }
                            }
                        }
                    }

                    addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(product, aa, quantity, updateCartItem));

                }
                else
                {
                    var paa = _productAvailabilityService.GetAllAccommodationAvailabilitiesForProduct(bookedProductId, aa.RelatedDate, endDate);
                    if (paa != null && paa.Count() > 0)
                    {

                        foreach (var item in paa)
                        {
                            if (item.Status == (int)ProductAvailabilityStatus.Available)
                            {
                                customerEnteredPriceConverted += await _currencyService.ConvertToPrimaryStoreCurrencyAsync(item.ProductCost, await _workContext.GetWorkingCurrencyAsync());
                            }
                        }

                        aa = paa.FirstOrDefault();
                        if (aa != null)
                        {
                            accommodationAvailabilityId = aa.Id;
                            if (cart1.Count() > 0)
                            {
                                var productInShoppingCart = cart1.Where(c => c.ProductId == bookedProductId);
                                if (productInShoppingCart.Count() > 0)
                                {
                                    var shoppingcartids = productInShoppingCart.Select(c => c.Id).ToArray();
                                    var accommodationOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemIds(shoppingcartids);
                                    if (accommodationOrderMappings != null)
                                    {
                                        accommodationOrderMappings = accommodationOrderMappings.Where(c => c.ProductAvailabilityId == accommodationAvailabilityId).ToList();
                                        if (accommodationOrderMappings != null)
                                        {
                                            if (accommodationOrderMappings.ToList().Where(s => s.ShoppingCartItemId == updateCartItemId).ToList().Count() < 0 || updateCartItemId == 0)
                                            {
                                                var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AlreadyInShoppingCart"), product.Name);
                                                addToCartWarnings.Add(warning);
                                            }
                                        }
                                    }
                                }
                            }

                            addToCartWarnings.AddRange(await GetAddToCartAvailabilityWarningsAsync(product, aa, quantity, updateCartItem));
                        }
                    }
                }
            }
        }

        if (!addToCartWarnings.Any())
        {
            var quantityToValidate = quantity;

            var addToCartItemWarnings = await _shoppingCartService.GetShoppingCartItemWarningsAsync(customer, cartType,
            product, store.Id, attributes, decimal.Zero, rentalStartDate, rentalEndDate, quantityToValidate, false, shoppingCartItem?.Id ?? 0);

            addToCartWarnings.AddRange(addToCartItemWarnings);
        }

        if (addToCartWarnings.Any())
        {
            //cannot be added to the cart
            //let's display warnings
            return (Json(new
            {
                success = false,
                message = addToCartWarnings.ToArray()
            }), null);
        }

        cartModel.Product = product;
        cartModel.Quantity = quantity;
        cartModel.CustomerEnteredPriceConverted = customerEnteredPriceConverted;
        cartModel.RentalEndDate = rentalEndDate;
        cartModel.RentalStartDate = rentalStartDate;
        cartModel.Attributes = attributes;
        cartModel.UpdateCartItem = updateCartItem;
        cartModel.CartType = cartType;
        cartModel.ProductAvailabilityId = accommodationAvailabilityId;
        cartModel.NumberofNightsSpan = numberOfNightsSpan;

        return (null, cartModel);

    }

    public async Task CustomSaveItem(int eventId, int numberOfNightsSpan, ShoppingCartItem? updateCartItem, 
                                     List<string> addToCartWarnings, Product product, ShoppingCartType cartType, 
                                     string attributes, decimal customerEnteredPriceConverted,
                                     DateTime? rentalStartDate, DateTime? rentalEndDate, 
                                     int quantity, Customer? customer = null)
    {
        customer ??= await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        if (updateCartItem == null)
        {
            //add to the cart
            addToCartWarnings.AddRange(await _accommodationCartService.CustomAddItemToCart(eventId, numberOfNightsSpan, customer,
                product, cartType, store.Id,
                attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate, quantity, true));
        }
        else
        {
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

            var otherCartItemWithSameParameters = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(
                cart, updateCartItem.ShoppingCartType, product, attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate);
            if (otherCartItemWithSameParameters != null &&
                otherCartItemWithSameParameters.Id == updateCartItem.Id ||
                _apolloCoreService.IsAppointment(product) ||
                _apolloCoreService.IsAppointmentEvent(product) ||
                _apolloCoreService.IsOptionBooking(product) ||
                _apolloCoreService.IsRental(product) ||
                _apolloCoreService.IsGeneralEvent(product))
            {
                //ensure it's some other shopping cart item
                otherCartItemWithSameParameters = null;
            }

            //update existing item
            addToCartWarnings.AddRange(await _accommodationCartService.CustomUpdateShoppingCartItem(eventId, numberOfNightsSpan, customer,
                updateCartItem.Id, attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate, quantity + (otherCartItemWithSameParameters?.Quantity ?? 0), true));
            if (otherCartItemWithSameParameters != null && !addToCartWarnings.Any())
            {
                //delete the same shopping cart item (the other one)
                await _shoppingCartService.DeleteShoppingCartItemAsync(otherCartItemWithSameParameters);
            }
        }

        await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);

    }

    public async Task CustomSaveItems(int eventId, int numberOfNightsSpan, ShoppingCartItem? updateCartItem,
                                 List<string> addToCartWarnings, Product product, ShoppingCartType cartType,
                                 string attributes, decimal customerEnteredPriceConverted,
                                 DateTime? rentalStartDate, DateTime? rentalEndDate, int quantity)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        if (updateCartItem == null)
        {
            //add to the cart
            addToCartWarnings.AddRange(await _accommodationCartService.CustomAddItemsToCart(eventId, numberOfNightsSpan, customer,
                product, cartType, store.Id,
                attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate, quantity, true));
        }
        else
        {
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

            //update existing item
            addToCartWarnings.AddRange(await _accommodationCartService.CustomUpdateShoppingCartItem(eventId, numberOfNightsSpan, customer,
                updateCartItem.Id, attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate, quantity, true));
        }

        await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);

    }
    public async Task<IList<string>> GetAddToCartAvailabilityWarningsAsync(Product product, ProductAvailability aa,
        int quantity, ShoppingCartItem? updateShoppingCartItem = null, Customer? customer = null)
    {
        customer ??= await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, storeId: store.Id);

        var addToCartWarnings = new List<string>();

        if (aa.Remaining < 1 || quantity < 0)
        {
            var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AvailabilityStatus.OutOfStock.InvalidQuantity"));
            if (!addToCartWarnings.Contains(warning))
                addToCartWarnings.Add(warning);
        }
        else if (aa.Status == (int)ProductAvailabilityStatus.Closed ||
                (_apolloReservationSettings.BeforeEndBookings && aa.EndDate.Date.AddDays(-1) <= DateTime.Now.Date) ||
                (!_apolloReservationSettings.BeforeEndBookings && aa.RelatedDate.Date < DateTime.Now.Date))
        {
            var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AvailabilityStatus.Closed"));
            if (!addToCartWarnings.Contains(warning))
                addToCartWarnings.Add(warning);
        }
        else if (aa.Status == (int)ProductAvailabilityStatus.Booked)
        {
            var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AvailabilityStatus.Booked"));
            if (!addToCartWarnings.Contains(warning))
                addToCartWarnings.Add(warning);
        }
        else if (aa.Status == (int)ProductAvailabilityStatus.NotAvailable)
        {
            var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AvailabilityStatus.OutOfStock.NotAvailable"));
            if (!addToCartWarnings.Contains(warning))
                addToCartWarnings.Add(warning);
        }
        else if (aa.Status == (int)ProductAvailabilityStatus.Available)
        {
            string stockRemaining = " (Only " + aa.Remaining.ToString() + " Available)";

            if (_apolloCoreService.IsAccommodationOptions(product) ||
                _apolloCoreService.IsBooking(product) ||
                _apolloCoreService.IsRental(product) || 
                _apolloCoreService.IsAppointment(product) ||
                _apolloCoreService.IsAppointmentEvent(product) ||
                _apolloCoreService.IsOptionBooking(product) ||
                _apolloCoreService.IsReservationSite(product) ||
                _apolloCoreService.IsGeneralEvent(product))
            {
                int totalInCart = 0;
                int totalInCartQuantity = 0;
                int totalInCartRemaining = 0;

                (totalInCart, totalInCartRemaining) = _productOrderMappingService.GetTotalsForProductAvailabilityId(cart, aa.Id, updateShoppingCartItem?.Id ?? 0);

                totalInCartQuantity = totalInCart;

                totalInCart += quantity;

                stockRemaining = $" (Only {totalInCartRemaining} Available)";

                if (totalInCart > totalInCartRemaining)
                {
                    stockRemaining = $" (Only {totalInCartRemaining} available " +
                                     $"and {totalInCartQuantity} in the cart)";

                    var warning = string.Format(
                        await _localizationService.GetResourceAsync(
                            "Plugin.Apollo.Reservation.AvailabilityStatus.OutOfStock.ExcessRequest"),
                        stockRemaining);

                    if (!addToCartWarnings.Contains(warning))
                        addToCartWarnings.Add(warning);

                    return addToCartWarnings;
                }

                //(totalInCart, totalInCartRemaining) = _productOrderMappingService.GetTotalsForProductAvailabilityId(cart, aa.Id);

                //if (quantity > aa.Remaining)
                //{
                //    stockRemaining = " (Only " + aa.Remaining.ToString() + " available)";
                //    var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AvailabilityStatus.OutOfStock.ExcessRequest"), stockRemaining);
                //    addToCartWarnings.Add(warning);
                //    return addToCartWarnings;
                //}

                //totalInCartQuantity = totalInCart;

                //if (updateShoppingCartItem == null)
                //    totalInCart = totalInCart + quantity;

                //if (totalInCart > aa.Remaining)
                //{
                //    stockRemaining = " (Only " + aa.Remaining.ToString() + " Available and " + totalInCartQuantity.ToString() + " in the cart)";
                //    var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AvailabilityStatus.OutOfStock.ExcessRequest"), stockRemaining);
                //    if (!addToCartWarnings.Contains(warning))
                //    {
                //        addToCartWarnings.Add(warning);
                //        return (addToCartWarnings);
                //    }
                //}

                //if (totalInCartRemaining != 0 && totalInCart > totalInCartRemaining)
                //{
                //    stockRemaining = " (Only " + totalInCartRemaining.ToString() + " available and " + totalInCart.ToString() + " in the cart)";
                //    var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AvailabilityStatus.OutOfStock.ExcessRequest"), stockRemaining);
                //    addToCartWarnings.Add(warning);
                //    return addToCartWarnings;
                //}
            }
        }

        return addToCartWarnings;
    }

    #endregion

}