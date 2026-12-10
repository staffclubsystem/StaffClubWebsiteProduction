using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Primitives;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Shipping;
using Nop.Core.Http;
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
using Nop.Services.Html;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Web.Components;
using Nop.Web.Controllers;
using Nop.Web.Factories;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Web.Infrastructure.Cache;
using Nop.Web.Models.Media;
using Nop.Web.Models.ShoppingCart;

namespace Nop.Plugin.Apollo.Core.Controllers.Public;

public class CustomShoppingCartController : ShoppingCartController
{

    #region Fields

    private static readonly char[] _separator = [','];

    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly IProductModelFactory _productModelFactory;
    protected readonly ApolloCoreSettings _apolloCoreSettings;

    #endregion

    #region Ctor

    public CustomShoppingCartController(CaptchaSettings captchaSettings,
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
        IUrlRecordService urlRecordService,
        IWebHelper webHelper,
        IWorkContext workContext,
        IWorkflowMessageService workflowMessageService,
        MediaSettings mediaSettings,
        OrderSettings orderSettings,
        ShoppingCartSettings shoppingCartSettings,
        ShippingSettings shippingSettings,
        IApolloCoreService apolloCoreService,
        IProductAvailabilityService productAvailabilityService,
        IProductOrderMappingService productOrderMappingService,
        IProductModelFactory productModelFactory, 
        ApolloCoreSettings apolloCoreSettings) : base(captchaSettings,
            customerSettings,
            checkoutAttributeParser,
            checkoutAttributeService,
            currencyService,
            customerActivityService,
            customerService,
            customWishlistService,
            discountService,
            downloadService,
            genericAttributeService,
            giftCardService,
            htmlFormatter,
            localizationService,
            fileProvider,
            nopUrlHelper,
            notificationService,
            permissionService,
            pictureService,
            priceFormatter,
            productAttributeParser,
            productAttributeService,
            productService,
            shippingService,
            shoppingCartModelFactory,
            shoppingCartService,
            staticCacheManager,
            storeContext,
            storeMappingService,
            taxService,
            webHelper,
            workContext,
            workflowMessageService,
            mediaSettings,
            orderSettings,
            shoppingCartSettings,
            shippingSettings)
    {
        _apolloCoreService = apolloCoreService;
        _productAvailabilityService = productAvailabilityService;
        _productOrderMappingService = productOrderMappingService;
        _productModelFactory = productModelFactory;
        _apolloCoreSettings = apolloCoreSettings;
    }

    #endregion

    #region Utilities

    #endregion

    #region Add Products To Cart

    //add product to cart using AJAX
    //currently we use this method on catalog pages (category/manufacturer/etc)
    [HttpPost]
    public override async Task<IActionResult> AddProductToCart_Catalog(int productId, int shoppingCartTypeId,
        int quantity, bool forceRedirection = false)
    {

        string message = "Apollo AddProductToCart_Catalog for ProductId: " + productId.ToString() +
            " for ShoppingCartTypeId: " + shoppingCartTypeId.ToString() +
            " Quantity:" + quantity.ToString() + " ForceRedirection: " + forceRedirection.ToString();
        await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

        var cartType = (ShoppingCartType)shoppingCartTypeId;

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            //no product found
            return Json(new
            {
                success = false,
                message = "No product found with the specified ID"
            });

        var redirectUrl = await _nopUrlHelper.RouteGenericUrlAsync(product);
        if (redirectUrl.StartsWith("/"))
            redirectUrl = redirectUrl.Substring(1);

        if (_apolloCoreService.IsAccommodation(product))
        {
            message = "Apollo AddProductToCart_Catalog for IsAccommodation - ProductId: " + product.Name + " for SeName: " + redirectUrl;
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

            return Json(new
            {
                redirect = Url.RouteUrl("Nop.Plugin.Apollo.Front.Accommodation", new { SeName = redirectUrl })
            });
        }
        else if (_apolloCoreService.IsCalendarRental(product))
        {
            message = "Apollo AddProductToCart_Catalog for IsCalendarRental - ProductId: " + product.Name + " for SeName: " + redirectUrl;
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

            return Json(new
            {
                redirect = Url.RouteUrl("Nop.Plugin.Apollo.Front.Accommodation", new { SeName = redirectUrl })
            });
        }
        else if (_apolloCoreService.IsAccommodationOptions(product))
        {
            message = "Apollo AddProductToCart_Catalog for IsAccommodationOptions - ProductId: " + product.Name + " for SeName: " + redirectUrl;
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

            return Json(new
            {
                redirect = Url.RouteUrl("Nop.Plugin.Apollo.Front.AccommodationOptions", new { SeName = redirectUrl })
            });
        }
        else if (_apolloCoreService.IsReservationSite(product))
        {
            message = "Apollo AddProductToCart_Catalog for IsReservation - ProductId: " + product.Name + " for SeName: " + redirectUrl;
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

            return Json(new
            {
                redirect = Url.RouteUrl("Nop.Plugin.Apollo.Front.Accommodation", new { SeName = redirectUrl })
            });
        }
        else if (_apolloCoreService.IsBooking(product))
        {
            message = "Apollo AddProductToCart_Catalog for IsBooking - ProductId: " + product.Name + " for SeName: " + redirectUrl;
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

            return Json(new
            {
                redirect = Url.RouteUrl("Nop.Plugin.Apollo.Front.Booking", new { SeName = redirectUrl })
            });
        }

        //we can add only simple products
        if (product.ProductType != ProductType.SimpleProduct)
            return Json(new { redirect = redirectUrl });

        //products with "minimum order quantity" more than a specified qty
        if (product.OrderMinimumQuantity > quantity)
        {
            //we cannot add to the cart such products from category pages
            //it can confuse customers. That's why we redirect customers to the product details page
            return Json(new { redirect = redirectUrl });
        }

        if (product.CustomerEntersPrice)
        {
            //cannot be added to the cart (requires a customer to enter price)
            return Json(new { redirect = redirectUrl });
        }

        if (product.IsRental)
        {
            //rental products require start/end dates to be entered
            return Json(new { redirect = redirectUrl });
        }

        var allowedQuantities = _productService.ParseAllowedQuantities(product);
        if (allowedQuantities.Length > 0)
        {
            //cannot be added to the cart (requires a customer to select a quantity from dropdownlist)
            return Json(new { redirect = redirectUrl });
        }

        //allow a product to be added to the cart when all attributes are with "read-only checkboxes" type
        var productAttributes = await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id);
        if (productAttributes.Any(pam => pam.AttributeControlType != AttributeControlType.ReadonlyCheckboxes))
        {
            //product has some attributes. let a customer see them
            return Json(new { redirect = redirectUrl });
        }

        //creating XML for "read-only checkboxes" attributes
        var attXml = await productAttributes.AggregateAwaitAsync(string.Empty, async (attributesXml, attribute) =>
        {
            var attributeValues = await _productAttributeService.GetProductAttributeValuesAsync(attribute.Id);
            foreach (var selectedAttributeId in attributeValues
                .Where(v => v.IsPreSelected)
                .Select(v => v.Id)
                .ToList())
            {
                attributesXml = _productAttributeParser.AddProductAttribute(attributesXml,
                    attribute, selectedAttributeId.ToString());
            }

            return attributesXml;
        });

        //get standard warnings without attribute validations
        //first, try to find existing shopping cart item
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, cartType, store.Id);
        var shoppingCartItem = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(cart, cartType, product);
        //if we already have the same product in the cart, then use the total quantity to validate
        var quantityToValidate = shoppingCartItem != null ? shoppingCartItem.Quantity + quantity : quantity;
        var addToCartWarnings = await _shoppingCartService
            .GetShoppingCartItemWarningsAsync(customer, cartType,
                product, store.Id, string.Empty,
                decimal.Zero, null, null, quantityToValidate, false, shoppingCartItem?.Id ?? 0, true, false, false, false);

        // Apollo: Added in v4.50.3.5
        if (_apolloCoreSettings.OnlyBookOneProductType)
        {
            foreach (var item in cart)
            {
                if (await _apolloCoreService.IsApolloProductAsync(item.ProductId))
                {
                    var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AlreadyInShoppingCart.Booking"));
                    addToCartWarnings.Add(warning);
                }
            }
        }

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

        //now let's try adding product to the cart (now including product attribute validation, etc)
        addToCartWarnings = await _shoppingCartService.AddToCartAsync(customer: customer,
            product: product,
            shoppingCartType: cartType,
            storeId: store.Id,
            attributesXml: attXml,
            quantity: quantity);
        if (addToCartWarnings.Any())
        {
            //cannot be added to the cart
            //but we do not display attribute and gift card warnings here. let's do it on the product details page
            return Json(new { redirect = redirectUrl });
        }

        //added to the cart/wishlist
        switch (cartType)
        {
            case ShoppingCartType.Wishlist:
            {

                var wishlistRouteUrl = Url.RouteUrl(NopRouteNames.General.WISHLIST);
                //activity log
                await _customerActivityService.InsertActivityAsync("PublicStore.AddToWishlist",
                    string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToWishlist"), product.Name), product);

                if (_shoppingCartSettings.DisplayWishlistAfterAddingProduct || forceRedirection)
                {
                    //redirect to the wishlist page
                    return Json(new
                    {
                        redirect = wishlistRouteUrl
                    });
                }

                //display notification message and update appropriate blocks
                var shoppingCarts = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.Wishlist, store.Id);

                var updatetopwishlistsectionhtml = string.Format(await _localizationService.GetResourceAsync("Wishlist.HeaderQuantity"),
                    shoppingCarts.Sum(item => item.Quantity));

                var customWishlists = await _customWishlistService.GetAllCustomWishlistsAsync(customer.Id);
                var isGuest = await _customerService.IsGuestAsync(customer);

                if (!isGuest && customWishlists.Any())
                {
                    var onclick = $"showMoveToWishlistModal({productId}); return false;";
                    return Json(new
                    {
                        success = true,
                        message = string.Format(await _localizationService.GetResourceAsync("Products.ProductHasBeenAddedToTheWishlistAndMoved.Link"), wishlistRouteUrl, onclick),
                        updatetopwishlistsectionhtml
                    });
                }
                else
                {
                    return Json(new
                    {
                        success = true,
                        message = string.Format(await _localizationService.GetResourceAsync("Products.ProductHasBeenAddedToTheWishlist.Link"), wishlistRouteUrl),
                        updatetopwishlistsectionhtml
                    });
                }
            }

            case ShoppingCartType.ShoppingCart:
            default:
                {
                    //activity log
                    await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart",
                        string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name), product);

                    if (_shoppingCartSettings.DisplayCartAfterAddingProduct || forceRedirection)
                    {
                        //redirect to the shopping cart page
                        return Json(new
                        {
                            redirect = Url.RouteUrl("ShoppingCart")
                        });
                    }

                    //display notification message and update appropriate blocks
                    var shoppingCarts = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

                    var updatetopcartsectionhtml = string.Format(await _localizationService.GetResourceAsync("ShoppingCart.HeaderQuantity"),
                        shoppingCarts.Sum(item => item.Quantity));

                    var updateflyoutcartsectionhtml = _shoppingCartSettings.MiniShoppingCartEnabled
                        ? await RenderViewComponentToStringAsync(typeof(FlyoutShoppingCartViewComponent))
                        : string.Empty;

                    return Json(new
                    {
                        success = true,
                        message = string.Format(await _localizationService.GetResourceAsync("Products.ProductHasBeenAddedToTheCart.Link"), Url.RouteUrl("ShoppingCart")),
                        updatetopcartsectionhtml,
                        updateflyoutcartsectionhtml
                    });
                }
        }
    }

    //add product to cart using AJAX
    //currently we use this method on the product details pages
    [HttpPost]
    public override async Task<IActionResult> AddProductToCart_Details(int productId, int shoppingCartTypeId, IFormCollection form)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
        {
            return Json(new
            {
                redirect = Url.RouteUrl("Homepage")
            });
        }

        //we can add only simple products
        if (product.ProductType != ProductType.SimpleProduct)
        {
            return Json(new
            {
                success = false,
                message = "Only simple products could be added to the cart"
            });
        }

        //update existing shopping cart item
        var updateCartItemId = 0;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{productId}.UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
            {
                _ = int.TryParse(form[formKey], out updateCartItemId);
                break;
            }

        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            //search with the same cart type as specified
            var cart = await _shoppingCartService.GetShoppingCartAsync(await _workContext.GetCurrentCustomerAsync(), (ShoppingCartType)shoppingCartTypeId, store.Id);

            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);
            if (updateCartItem != null && product.Id != updateCartItem.ProductId)
            {
                return Json(new
                {
                    success = false,
                    message = "This product does not match a passed shopping cart item identifier"
                });
            }
        }

        var addToCartWarnings = new List<string>();

        var cart1 = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        // Apollo : Added in v4.50.3.5
        if (_apolloCoreSettings.OnlyBookOneProductType)
        {
            foreach (var item in cart1)
            {
                if (await _apolloCoreService.IsApolloProductAsync(item.ProductId))
                {
                    var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AlreadyInShoppingCart.Booking"));
                    addToCartWarnings.Add(warning);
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
        }

        //customer entered price
        var customerEnteredPriceConverted = await _productAttributeParser.ParseCustomerEnteredPriceAsync(product, form);

        //entered quantity
        var quantity = _productAttributeParser.ParseEnteredQuantity(product, form);

        //product and gift card attributes
        var attributes = await _productAttributeParser.ParseProductAttributesAsync(product, form, addToCartWarnings);

        //rental attributes
        _productAttributeParser.ParseRentalDates(product, form, out var rentalStartDate, out var rentalEndDate);

        var cartType = updateCartItem == null ? (ShoppingCartType)shoppingCartTypeId :
            //if the item to update is found, then we ignore the specified "shoppingCartTypeId" parameter
            updateCartItem.ShoppingCartType;

        await SaveItemAsync(updateCartItem, addToCartWarnings, product, cartType, attributes, customerEnteredPriceConverted, rentalStartDate, rentalEndDate, quantity);

        //return result
        return await GetProductToCartDetailsAsync(addToCartWarnings, cartType, product);
    }

    //add every associated product with a quantity greater than zero to the cart in a single post
    //currently we use this method on the "Variants in Grid" grouped product template
    [HttpPost]
    public virtual async Task<IActionResult> AddAssociatedProductsToCart(int productId, int shoppingCartTypeId, IFormCollection form)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var parentProduct = await _productService.GetProductByIdAsync(productId);
        if (parentProduct == null || parentProduct.ProductType != ProductType.GroupedProduct)
        {
            return Json(new
            {
                redirect = Url.RouteUrl("Homepage")
            });
        }

        var cartType = (ShoppingCartType)shoppingCartTypeId;

        var associatedProducts = await _productService.GetAssociatedProductsAsync(parentProduct.Id, store.Id);

        var addedQuantity = 0;

        foreach (var associatedProduct in associatedProducts)
        {
            if (associatedProduct.DisableBuyButton)
                continue;

            var quantity = _productAttributeParser.ParseEnteredQuantity(associatedProduct, form);
            if (quantity <= 0)
                continue;

            var addToCartWarnings = new List<string>();

            //product and gift card attributes
            var attributes = await _productAttributeParser.ParseProductAttributesAsync(associatedProduct, form, addToCartWarnings);

            //rental attributes
            _productAttributeParser.ParseRentalDates(associatedProduct, form, out var rentalStartDate, out var rentalEndDate);

            //customer entered price
            var customerEnteredPriceConverted = await _productAttributeParser.ParseCustomerEnteredPriceAsync(associatedProduct, form);

            await SaveItemAsync(null, addToCartWarnings, associatedProduct, cartType, attributes,
                customerEnteredPriceConverted, rentalStartDate, rentalEndDate, quantity);

            //stop on the first failing line, earlier lines stay in the cart (legacy MultiVariantSelect behaviour)
            if (addToCartWarnings.Any())
                return await GetProductToCartDetailsAsync(addToCartWarnings, cartType, associatedProduct);

            addedQuantity += quantity;
        }

        if (addedQuantity == 0)
        {
            return Json(new
            {
                success = false,
                message = await _localizationService.GetResourceAsync("Plugin.Apollo.ClubSystem.MultiVariantSelect.NoQuantitySelected")
            });
        }

        return Json(new
        {
            redirect = Url.RouteUrl("ShoppingCart")
        });
    }

    #endregion

    #region Shopping cart

    public async override Task<IActionResult> Cart()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        if (!await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.ENABLE_SHOPPING_CART))
            return RedirectToRoute("Homepage");

        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var model = new ShoppingCartModel();
        model = await _shoppingCartModelFactory.PrepareShoppingCartModelAsync(model, cart);
        return View(model);
    }

    [HttpPost, ActionName("Cart")]
    [FormValueRequired("updatecart")]
    public async override Task<IActionResult> UpdateCart(IFormCollection form)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.ENABLE_SHOPPING_CART))
            return RedirectToRoute("Homepage");

        var cart = await _shoppingCartService.GetShoppingCartAsync(await _workContext.GetCurrentCustomerAsync(), ShoppingCartType.ShoppingCart, (await _storeContext.GetCurrentStoreAsync()).Id);

        //get identifiers of items to remove
        var itemIdsToRemove = StringValues.IsNullOrEmpty(form["removefromcart"])
            ? new List<int>()
            : form["removefromcart"]
                .Where(value => value != null)
                .SelectMany(value => value!.Split(_separator, StringSplitOptions.RemoveEmptyEntries))
                .Select(idString => int.TryParse(idString, out var id) ? id : 0)
                .Distinct()
                .ToList();

        var products = (await _productService.GetProductsByIdsAsync(cart.Select(item => item.ProductId).Distinct().ToArray()))
            .ToDictionary(item => item.Id, item => item);

        //get order items with changed quantity
        var itemsWithNewQuantity = cart.Select(item => new
        {
            //try to get a new quantity for the item, set 0 for items to remove
            NewQuantity = itemIdsToRemove.Contains(item.Id) ? 0 : int.TryParse(form[$"itemquantity{item.Id}"], out var quantity) ? quantity : item.Quantity,
            Item = item,
            Product = products.ContainsKey(item.ProductId) ? products[item.ProductId] : null
        }).Where(item => item.NewQuantity != item.Item.Quantity);

        //order cart items
        //first should be items with a reduced quantity and that require other products; or items with an increased quantity and are required for other products
        var orderedCart = await itemsWithNewQuantity
            .OrderByDescendingAwait(async cartItem =>
                (cartItem.NewQuantity < cartItem.Item.Quantity &&
                 (cartItem.Product?.RequireOtherProducts ?? false)) ||
                (cartItem.NewQuantity > cartItem.Item.Quantity && cartItem.Product != null && (await _shoppingCartService
                     .GetProductsRequiringProductAsync(cart, cartItem.Product)).Any()))
            .ToListAsync();


        //Apollo : handle required products
        var isApolloCart = false;
        foreach (var cartItem in cart)
        {
            if (await _apolloCoreService.IsApolloSystemProductAsync(cartItem.ProductId))
            {
                isApolloCart = true;
                var apolloProduct = await _productService.GetProductByIdAsync(cartItem.ProductId);
                if (apolloProduct != null && apolloProduct.RequiredProductIds != null && apolloProduct.RequiredProductIds.Count() > 0)
                {
                    foreach (var orderedCartItem in orderedCart)
                    {
                        if (orderedCartItem.NewQuantity == 0 && orderedCartItem.Product != null &&
                            apolloProduct.RequiredProductIds.Contains(orderedCartItem.Product.Id.ToString()))
                        {
                            //delete a shopping cart item
                            await _shoppingCartService.DeleteShoppingCartItemAsync(orderedCartItem.Item, true);
                        }
                    }
                }
            }
        }

        if (isApolloCart)
        {
            // Remove Accommodation Order Mappings
            foreach (var item in itemIdsToRemove)
            {
                var productOrderMappings = _productOrderMappingService.GetProductOrderMappingsByShoppingCartItemId(item);
                if (productOrderMappings != null)
                {
                    foreach (var aom in productOrderMappings)
                    {
                        var aa = await _productAvailabilityService.GetProductAvailabilityByIdAsync(aom.ProductAvailabilityId);
                        if (aa != null)
                        {
                            // Check to Remove Appointment Availability
                            if (await _apolloCoreService.IsAppointmentAsync(aa.ProductId) ||
                                await _apolloCoreService.IsAppointmentEventAsync(aa.ProductId) ||
                                await _apolloCoreService.IsOptionBookingAsync(aa.ProductId) ||
                                await _apolloCoreService.IsGeneralEventAsync(aa.ProductId))
                            {
                                if (aa.Available == 1 && (ProductAvailabilityStatus)aa.Status == ProductAvailabilityStatus.Available)
                                    await _productAvailabilityService.DeleteProductAvailabilityAsync(aa.Id);
                            }
                        }

                        await _productOrderMappingService.DeleteProductOrderMappingAsync(aom);

                    }
                }
            }
        }

        //try to update cart items with new quantities and get warnings
        var warnings = await orderedCart.SelectAwait(async cartItem => new
        {
            ItemId = cartItem.Item.Id,
            Warnings = await _shoppingCartService.UpdateShoppingCartItemAsync(await _workContext.GetCurrentCustomerAsync(),
                cartItem.Item.Id, cartItem.Item.AttributesXml, cartItem.Item.CustomerEnteredPrice,
                cartItem.Item.RentalStartDateUtc, cartItem.Item.RentalEndDateUtc, cartItem.NewQuantity, true)
        }).ToListAsync();

        //updated cart
        cart = await _shoppingCartService.GetShoppingCartAsync(await _workContext.GetCurrentCustomerAsync(), ShoppingCartType.ShoppingCart, (await _storeContext.GetCurrentStoreAsync()).Id);

        //parse and save checkout attributes
        await ParseAndSaveCheckoutAttributesAsync(cart, form);

        //prepare model
        var model = new ShoppingCartModel();
        model = await _shoppingCartModelFactory.PrepareShoppingCartModelAsync(model, cart);

        //update current warnings
        foreach (var warningItem in warnings.Where(warningItem => warningItem.Warnings.Any()))
        {
            //find shopping cart item model to display appropriate warnings
            var itemModel = model.Items.FirstOrDefault(item => item.Id == warningItem.ItemId);
            if (itemModel != null)
                itemModel.Warnings = warningItem.Warnings.Concat(itemModel.Warnings).Distinct().ToList();
        }

        return View(model);
    }

    #endregion

    #region Attributes Change

    //handle product attribute selection event. this way we return new price, overridden gtin/sku/mpn
    //currently we use this method on the product details pages
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CustomProductDetails_AttributeChange(int eventId, int productId, bool validateAttributeConditions,
       bool loadPicture, IFormCollection form)
    {
        var currentCustomer = await _workContext.GetCurrentCustomerAsync();
        var currentStore = await _storeContext.GetCurrentStoreAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();
        DateTime? appointmentStartDate = null;

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            return new NullJsonResult();

        var errors = new List<string>();
        var attributeXml = await _productAttributeParser.ParseProductAttributesAsync(product, form, errors);

        //rental attributes
        DateTime? rentalStartDate = null;
        DateTime? rentalEndDate = null;
        if (product.IsRental)
        {
            _productAttributeParser.ParseRentalDates(product, form, out rentalStartDate, out rentalEndDate);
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
            if (_apolloCoreService.IsAppointment(product) ||
                _apolloCoreService.IsAppointmentEvent(product) ||
                _apolloCoreService.IsOptionBooking(product) ||
                _apolloCoreService.IsGeneralEvent(product))
            {
                appointmentStartDate = null;
                (appointmentStartDate, _, _) = await _productAvailabilityService.ParseAppointmentDetails1(product, form);

                if (appointmentStartDate == null)
                {
                    var startDate = _productAvailabilityService.GetNextAppointmentAvailabilityDate(product.Id, DateTime.Now);
                    if (startDate == null)
                    {
                        startDate = DateTime.Now;
                        List<Discount> scDiscounts;
                        decimal finalPrice = 0;
                        (finalPrice, _, scDiscounts) = await _shoppingCartService.GetUnitPriceAsync(product, currentCustomer, currentStore,
                            ShoppingCartType.ShoppingCart, 1, attributeXml, 0, startDate, startDate, true);
                        var (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, finalPrice);
                        finalPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, currency);
                        price = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
                        basepricepangv = await _priceFormatter.FormatBasePriceAsync(product, finalPriceWithDiscountBase);
                    }
                }

                if (appointmentStartDate != null)
                {
                    List<Discount> scDiscounts;
                    decimal finalPrice = 0;
                    (finalPrice, _, scDiscounts) = await _shoppingCartService.GetUnitPriceAsync(product, currentCustomer, currentStore,
                        ShoppingCartType.ShoppingCart, 1, attributeXml, 0, appointmentStartDate, appointmentStartDate, true);
                    var (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, finalPrice);
                    finalPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, currency);
                    price = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
                    basepricepangv = await _priceFormatter.FormatBasePriceAsync(product, finalPriceWithDiscountBase);
                }

            }
            else
            {
                //we do not calculate price of "customer enters price" option is enabled
                List<Discount> scDiscounts;
                decimal finalPrice = 0;
                (finalPrice, _, scDiscounts) = await _shoppingCartService.GetUnitPriceAsync(product,
                    currentCustomer,
                    currentStore,
                    ShoppingCartType.ShoppingCart, 1, attributeXml, 0, rentalStartDate, rentalEndDate, true);
                var (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, finalPrice);
                finalPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, currency);
                price = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
                basepricepangv = await _priceFormatter.FormatBasePriceAsync(product, finalPriceWithDiscountBase);
            }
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

        bool clearAppointmentDetails = (appointmentStartDate != null &&
            (_apolloCoreService.IsAppointment(product) ||
            _apolloCoreService.IsAppointmentEvent(product) ||
            _apolloCoreService.IsOptionBooking(product)));
        if (clearAppointmentDetails)
            price = price = await _priceFormatter.FormatPriceAsync(product.Price);

        bool isApolloProduct = _apolloCoreService.IsAccommodation(product) || 
                               _apolloCoreService.IsCalendarRental(product) ||
                               _apolloCoreService.IsReservationSite(product);

        return Json(new
        {
            gtin,
            mpn,
            sku,
            price,
            basepricepangv,
            stockAvailability,
            enabledattributemappingids = enabledAttributeMappingIds.ToArray(),
            disabledattributemappingids = disabledAttributeMappingIds.ToArray(),
            pictureFullSizeUrl,
            pictureDefaultSizeUrl,
            isFreeShipping,
            isApolloProduct = isApolloProduct,
            clearAppointmentDetails = clearAppointmentDetails,
            message = errors.Any() ? errors.ToArray() : null,
            finalPriceWithDiscount
        });
    }

    //handle product attribute selection event. this way we return new price, overridden gtin/sku/mpn
    //currently we use this method on the product details pages
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CustomProductDetails_AttributeChange_Rental(int productId,
        bool validateAttributeConditions,
        bool loadPicture, IFormCollection form)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            return new NullJsonResult();

        var errors = new List<string>();
        var attributeXml = await _productAttributeParser.ParseProductAttributesAsync(product, form, errors);

        //rental attributes
        DateTime? rentalStartDate = null;
        DateTime? rentalEndDate = null;
        string rentalStartDateSetOptions = "[new Date(2019,11,12), new Date(2019,11,22)]";
        string rentalEndDateSetOptions = "[new Date(2019,11,12), new Date(2019,11,22)]";

        if (product.IsRental)
            _productAttributeParser.ParseRentalDates(product, form, out rentalStartDate, out rentalEndDate);

        if (rentalStartDate < DateTime.Now.Date)
            rentalStartDate = DateTime.Now.Date;

        if (rentalStartDate != null)
        {

            if (rentalEndDate != null && rentalStartDate.Value > rentalEndDate.Value)
                rentalEndDate = null;

            if (product.RentalPriceLength != 9999)
            {
                switch (product.RentalPricePeriod)
                {
                    case RentalPricePeriod.Days:
                        rentalEndDate = rentalStartDate.Value.AddDays(product.RentalPriceLength);
                        break;
                    case RentalPricePeriod.Weeks:
                        rentalEndDate = rentalStartDate.Value.AddDays(product.RentalPriceLength * 7);
                        break;
                    case RentalPricePeriod.Months:
                        rentalEndDate = rentalStartDate.Value.AddMonths(product.RentalPriceLength);
                        break;
                    case RentalPricePeriod.Years:
                        rentalEndDate = rentalStartDate.Value.AddYears(product.RentalPriceLength);
                        break;
                    default:
                        throw new NopException("Not supported rental period");
                }
            }

            if (rentalEndDate == null)
            {
                var pa = _productAvailabilityService.GetNextProductAvailability(product.Id, rentalStartDate.Value);
                if (pa != null)
                {
                    if (pa.RelatedDate != rentalStartDate.Value)
                        errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.RentalDatesAdjusted"));

                    rentalStartDate = pa.RelatedDate;
                    rentalEndDate = pa.EndDate.AddDays(1);
                }
                else
                {
                    rentalStartDate = null;
                    rentalEndDate = null;
                }
            }

            if (rentalStartDate != null && rentalEndDate != null && rentalEndDate.Value >= rentalStartDate.Value)
            {

                int daySpan = Convert.ToInt32((rentalEndDate.Value - rentalStartDate.Value).TotalDays) + 1;
                int numberOfDays = _productAvailabilityService.GetTotalNumberOfDaysRental(product.Id, rentalStartDate.Value, daySpan, out decimal totalPrice);

                if (numberOfDays == 0 || numberOfDays < daySpan)
                {
                    var pa = _productAvailabilityService.GetNextProductAvailability(product.Id, rentalStartDate.Value);
                    if (pa != null)
                    {
                        rentalStartDate = pa.RelatedDate;

                        if (product.RentalPriceLength != 9999)
                        {
                            int requestedDays = 0;
                            switch (product.RentalPricePeriod)
                            {
                                case RentalPricePeriod.Days:
                                    rentalEndDate = rentalStartDate.Value.AddDays(product.RentalPriceLength);
                                    break;
                                case RentalPricePeriod.Weeks:
                                    rentalEndDate = rentalStartDate.Value.AddDays(product.RentalPriceLength * 7);
                                    break;
                                case RentalPricePeriod.Months:
                                    rentalEndDate = rentalStartDate.Value.AddMonths(product.RentalPriceLength);
                                    break;
                                case RentalPricePeriod.Years:
                                    rentalEndDate = rentalStartDate.Value.AddYears(product.RentalPriceLength);
                                    break;
                                default:
                                    throw new NopException("Not supported rental period");
                            }

                            requestedDays = Convert.ToInt32((rentalEndDate.Value - rentalStartDate.Value).TotalDays) + 1;
                            numberOfDays = _productAvailabilityService.GetTotalNumberOfDaysRental(product.Id, rentalStartDate.Value, daySpan, out totalPrice);
                            if (numberOfDays < requestedDays)
                            {
                                rentalStartDate = null;
                                rentalEndDate = null;
                            }
                        }
                        else
                            rentalEndDate = pa.EndDate;
                    }
                    else
                    {
                        rentalStartDate = null;
                        rentalEndDate = null;
                    }
                }
                else if (numberOfDays < daySpan)
                {
                    rentalEndDate = rentalStartDate.Value.AddDays(numberOfDays - 1);
                    errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.RentalDatesAdjusted"));
                }
            }
        }

        if (rentalStartDate == null || rentalEndDate == null)
        {
            errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.NoProductAvailability"));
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
            var finalPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());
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
            message = errors.Any() ? errors.ToArray() : null
        });
    }

    //handle product attribute selection event. this way we return new price, overridden gtin/sku/mpn
    //currently we use this method on the product details pages
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CustomProductDetails_AttributeChange_Appointment(int productId,
        bool validateAttributeConditions, bool loadPicture, IFormCollection form)
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            return new NullJsonResult();

        string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

        var errors = new List<string>();
        var attributeXml = await _productAttributeParser.ParseProductAttributesAsync(product, form, errors);

        //appointment attributes
        DateTime? appointmentStartDate = null;
        DateTime? appointmentEndDate = null;
        DateTime? appointmentSearchDate = null;
        int timeIndex = 0;
        int step = 0;
        string color = "OrangeRed";
        string appointmentTimeOptions = "clear";
        decimal productCost = 0;
        decimal price = 0;

        (appointmentStartDate, timeIndex, price) = await _productAvailabilityService.ParseAppointmentDetails1(product, form);

        var availabilities = new List<ProductAvailability>();
        if (appointmentStartDate.HasValue)
        {
            appointmentSearchDate = appointmentStartDate.Value.Date;
            (availabilities, appointmentStartDate, appointmentEndDate, step, color) =
                await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, appointmentSearchDate.Value);
        }

        if (appointmentStartDate == null || availabilities.Count() == 0)
        {
            // Get first available 

            appointmentStartDate = _productAvailabilityService.GetNextAppointmentAvailabilityDate(product.Id, appointmentSearchDate);
            if (appointmentStartDate.HasValue)
            {
                appointmentSearchDate = appointmentStartDate.Value.Date;
                (availabilities, appointmentStartDate, appointmentEndDate, step, color) =
                    await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, appointmentSearchDate.Value);
            }

            if (appointmentStartDate.HasValue)
                errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.AppointmentDateAdjusted"));
            else
                errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.NoAppointmentAvailability"));
        }

        if (appointmentStartDate != null && availabilities != null)
        {
            int count = 0;
            var sb = new StringBuilder();
            foreach (var a in availabilities)
            {
                if ((ProductAvailabilityStatus)a.Status == ProductAvailabilityStatus.Available)
                {
                    if (count == timeIndex)
                    {
                        productCost = a.ProductCost;
                        appointmentStartDate = a.RelatedDate;
                        appointmentEndDate = a.EndDate;
                    }
                    sb.Append("<button type=\"button\" class=\"btn btn-default\" id=\"");
                    sb.Append(count.ToString());
                    sb.Append("\">");
                    sb.Append(a.RelatedDate.ToString(shortTimePattern));
                    sb.Append("</button>");
                    count++;
                }
            }

            appointmentTimeOptions = sb.ToString();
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
        var priceStr = "";
        //base price
        var basepricepangv = "";
        decimal customerEntersPrice = 0;
        decimal finalPriceWithDiscount = 0;
        if (product.Price == 0)
            customerEntersPrice = productCost;

        if (await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES) && !product.CustomerEntersPrice)
        {
            var currentStore = await _storeContext.GetCurrentStoreAsync();
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            //we do not calculate price of "customer enters price" option is enabled
            var (finalPrice, _, _) = await _shoppingCartService.GetUnitPriceAsync(product,
                currentCustomer,
                currentStore,
                ShoppingCartType.ShoppingCart,
                1, attributeXml, customerEntersPrice,
                appointmentStartDate, appointmentEndDate, true);
            var (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, finalPrice);
            finalPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());
            priceStr = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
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
            priceStr,
            customerEntersPrice,
            appointmentStartDate,
            appointmentTimeOptions,
            appointmentEndDate,
            appointmentColor = color,
            basepricepangv,
            stockAvailability,
            enabledattributemappingids = enabledAttributeMappingIds.ToArray(),
            disabledattributemappingids = disabledAttributeMappingIds.ToArray(),
            pictureFullSizeUrl,
            pictureDefaultSizeUrl,
            isFreeShipping,
            message = errors.Any() ? errors.ToArray() : null
        });
        ;
    }

    //handle product attribute selection event. this way we return new price, overridden gtin/sku/mpn
    //currently we use this method on the product details pages
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CustomProductDetails_AttributeChange_GeneralEvent(int productId,
        bool validateAttributeConditions, bool loadPicture, IFormCollection form)
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            return new NullJsonResult();

        string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

        var errors = new List<string>();
        var attributeXml = await _productAttributeParser.ParseProductAttributesAsync(product, form, errors);

        //appointment attributes
        DateTime? appointmentStartDate = null;
        DateTime? appointmentEndDate = null;
        DateTime? appointmentSearchDate = null;
        int timeIndex = 0;
        int step = 0;
        string color = "OrangeRed";
        string appointmentTimeOptions = "clear";
        decimal productCost = 0;
        decimal price = 0;

        (appointmentStartDate, timeIndex, price) = await _productAvailabilityService.ParseAppointmentDetails1(product, form);

        var availabilities = new List<ProductAvailability>();
        if (appointmentStartDate.HasValue)
        {
            appointmentSearchDate = appointmentStartDate.Value.Date;
            (availabilities, appointmentStartDate, appointmentEndDate, step, color) =
                await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, appointmentSearchDate.Value);
        }

        if (appointmentStartDate == null || availabilities.Count() == 0)
        {
            // Get first available 

            appointmentStartDate = _productAvailabilityService.GetNextAppointmentAvailabilityDate(product.Id, appointmentSearchDate);
            if (appointmentStartDate.HasValue)
            {
                appointmentSearchDate = appointmentStartDate.Value.Date;
                (availabilities, appointmentStartDate, appointmentEndDate, step, color) =
                    await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, appointmentSearchDate.Value);
            }

            if (appointmentStartDate.HasValue)
                errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.AppointmentDateAdjusted"));
            else
                errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.NoAppointmentAvailability"));
        }

        if (appointmentStartDate != null && availabilities != null)
        {
            int count = 0;
            var sb = new StringBuilder();
            foreach (var a in availabilities)
            {
                if ((ProductAvailabilityStatus)a.Status == ProductAvailabilityStatus.Available)
                {
                    if (count == timeIndex)
                    {
                        productCost = a.ProductCost;
                        appointmentStartDate = a.RelatedDate;
                        appointmentEndDate = a.EndDate;
                    }
                    sb.Append("<button type=\"button\" class=\"btn btn-default\" id=\"");
                    sb.Append(count.ToString());
                    sb.Append("\">");
                    sb.Append(a.RelatedDate.ToString(shortTimePattern));
                    sb.Append("</button>");
                    count++;
                }
            }

            appointmentTimeOptions = sb.ToString();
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
        var priceStr = "";
        //base price
        var basepricepangv = "";
        decimal customerEntersPrice = 0;
        decimal finalPriceWithDiscount = 0;
        if (product.Price == 0)
            customerEntersPrice = productCost;

        if (await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES) && !product.CustomerEntersPrice)
        {
            var currentStore = await _storeContext.GetCurrentStoreAsync();
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            //we do not calculate price of "customer enters price" option is enabled
            var (finalPrice, _, _) = await _shoppingCartService.GetUnitPriceAsync(product,
                currentCustomer,
                currentStore,
                ShoppingCartType.ShoppingCart,
                1, attributeXml, customerEntersPrice,
                appointmentStartDate, appointmentEndDate, true);
            var (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, finalPrice);
            finalPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());
            priceStr = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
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
            priceStr,
            customerEntersPrice,
            appointmentStartDate,
            appointmentTimeOptions,
            appointmentEndDate,
            appointmentColor = color,
            basepricepangv,
            stockAvailability,
            enabledattributemappingids = enabledAttributeMappingIds.ToArray(),
            disabledattributemappingids = disabledAttributeMappingIds.ToArray(),
            pictureFullSizeUrl,
            pictureDefaultSizeUrl,
            isFreeShipping,
            message = errors.Any() ? errors.ToArray() : null
        });
        ;
    }

    //handle product attribute selection event. this way we return new price, overridden gtin/sku/mpn
    //currently we use this method on the product details pages
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CustomProductDetails_AttributeChange_OptionBooking1(int productId,
        bool validateAttributeConditions, bool loadPicture, IFormCollection form)
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            return new NullJsonResult();

        string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

        var errors = new List<string>();
        var attributeXml = await _productAttributeParser.ParseProductAttributesAsync(product, form, errors);

        //appointment attributes
        DateTime? appointmentStartDate = null;
        DateTime? appointmentEndDate = null;
        DateTime? appointmentSearchDate = null;
        int timeIndex = 0;
        int step = 0;
        string color = "OrangeRed";
        string appointmentTimeOptions = "clear";
        decimal productCost = 0;
        decimal price = 0;

        (appointmentStartDate, timeIndex, price) = await _productAvailabilityService.ParseAppointmentDetails1(product, form);

        var availabilities = new List<ProductAvailability>();
        if (appointmentStartDate.HasValue)
        {
            appointmentSearchDate = appointmentStartDate.Value.Date;
            (availabilities, appointmentStartDate, appointmentEndDate, step, color) =
                await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, appointmentSearchDate.Value);
        }

        if (appointmentStartDate == null || availabilities.Count() == 0)
        {
            // Get first available 

            appointmentStartDate = _productAvailabilityService.GetNextAppointmentAvailabilityDate(product.Id, appointmentSearchDate);

            if (appointmentStartDate.HasValue)
            {
                appointmentSearchDate = appointmentStartDate.Value.Date;
                (availabilities, appointmentStartDate, appointmentEndDate, step, color) =
                    await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, appointmentSearchDate.Value);
            }

            if (appointmentStartDate.HasValue)
                errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.AppointmentDateAdjusted"));
            else
                errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.NoAppointmentAvailability"));
        }

        if (appointmentStartDate != null && availabilities != null)
        {
            int count = 0;
            var sb = new StringBuilder();
            foreach (var a in availabilities)
            {
                if ((ProductAvailabilityStatus)a.Status == ProductAvailabilityStatus.Available)
                {
                    if (count == timeIndex)
                    {
                        productCost = a.ProductCost;
                        appointmentStartDate = a.RelatedDate;
                        appointmentEndDate = a.EndDate;
                    }
                    sb.Append("<button type=\"button\" class=\"btn btn-default\" id=\"");
                    sb.Append(count.ToString());
                    sb.Append("\">");
                    sb.Append(a.RelatedDate.ToString(shortTimePattern));
                    sb.Append("</button>");
                    count++;
                }
            }

            appointmentTimeOptions = sb.ToString();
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
        var priceStr = "";
        //base price
        var basepricepangv = "";
        decimal customerEntersPrice = 0;
        decimal finalPriceWithDiscount = 0;
        if (product.Price == 0)
            customerEntersPrice = productCost;

        if (await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES) && !product.CustomerEntersPrice)
        {
            var currentStore = await _storeContext.GetCurrentStoreAsync();
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            //we do not calculate price of "customer enters price" option is enabled
            var (finalPrice, _, _) = await _shoppingCartService.GetUnitPriceAsync(product,
                currentCustomer,
                currentStore,
                ShoppingCartType.ShoppingCart,
                1, attributeXml, customerEntersPrice,
                appointmentStartDate, appointmentEndDate, true);
            var (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, finalPrice);
            finalPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());

            // Weight is used as quantity 
            if (totalWeight != Decimal.Zero)
                finalPriceWithDiscount *= totalWeight;

            priceStr = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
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
            priceStr,
            customerEntersPrice,
            appointmentStartDate,
            appointmentTimeOptions,
            appointmentEndDate,
            appointmentColor = color,
            basepricepangv,
            stockAvailability,
            enabledattributemappingids = enabledAttributeMappingIds.ToArray(),
            disabledattributemappingids = disabledAttributeMappingIds.ToArray(),
            pictureFullSizeUrl,
            pictureDefaultSizeUrl,
            isFreeShipping,
            message = errors.Any() ? errors.ToArray() : null
        });
        ;
    }

    //handle product attribute selection event. this way we return new price, overridden gtin/sku/mpn
    //currently we use this method on the product details pages
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CustomProductDetails_AttributeChange_OptionBooking2(int productId, int optionProductId,
        bool validateAttributeConditions, bool loadPicture, IFormCollection form)
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            return new NullJsonResult();

        var optionProduct = await _productService.GetProductByIdAsync(optionProductId);
        if (product == null)
            return new NullJsonResult();

        string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

        var errors = new List<string>();
        var attributeXml = await _productAttributeParser.ParseProductAttributesAsync(optionProduct, form, errors);

        //appointment attributes
        DateTime? appointmentStartDate = null;
        DateTime? appointmentEndDate = null;
        int timeIndex = 0;
        decimal price = 0;
        DateTime? optionStartDate = null;
        int optionTimeIndex = 0;
        decimal optionPrice = 0;
        DateTime? appointmentSearchDate = null;
        int step = 0;
        string color = "OrangeRed";
        string appointmentTimeOptions = "clear";
        decimal productCost = 0;

        (appointmentStartDate, timeIndex, price, optionStartDate, optionTimeIndex, optionPrice) = await _productAvailabilityService.ParseAppointmentDetails2(product, optionProduct, form);

        var availabilities = new List<ProductAvailability>();
        if (optionStartDate.HasValue)
        {
            appointmentSearchDate = optionStartDate.Value.Date;
            (availabilities, optionStartDate, appointmentEndDate, step, color) =
                await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(optionProductId, appointmentSearchDate.Value);
        }
        else
        {
            if (appointmentStartDate.HasValue && !optionStartDate.HasValue)
                errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.OptionAfterSelection"));
        }

        if ((optionStartDate == null || availabilities.Count() == 0) && !errors.Any())
        {
            // Get first available 

            optionStartDate = _productAvailabilityService.GetNextAppointmentAvailabilityDate(product.Id, appointmentStartDate);

            if (optionStartDate.HasValue)
            {
                appointmentSearchDate = optionStartDate.Value.Date;
                (availabilities, optionStartDate, appointmentEndDate, step, color) =
                    await _productAvailabilityService.GetAllAppointmentAvailabilityOptionsForProductAsync(productId, appointmentSearchDate.Value);
            }

            if (optionStartDate.HasValue)
                errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.AppointmentDateAdjusted"));
            else
                errors.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AvailabilityStatus.NoAppointmentAvailability"));
        }

        if (optionStartDate != null && availabilities != null)
        {
            int count = 0;
            var sb = new StringBuilder();
            foreach (var a in availabilities)
            {
                if ((ProductAvailabilityStatus)a.Status == ProductAvailabilityStatus.Available)
                {
                    if (count == timeIndex)
                    {
                        productCost = a.ProductCost;
                        optionStartDate = a.RelatedDate;
                        appointmentEndDate = a.EndDate;
                    }
                    sb.Append("<button type=\"button\" class=\"btn btn-default\" id=\"");
                    sb.Append(count.ToString());
                    sb.Append("\">");
                    sb.Append(a.RelatedDate.ToString(shortTimePattern));
                    sb.Append("</button>");
                    count++;
                }
            }

            appointmentTimeOptions = sb.ToString();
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
        var priceStr = "";
        //base price
        var basepricepangv = "";
        decimal customerEntersPrice = 0;
        decimal finalPriceWithDiscount = 0;
        if (product.Price == 0)
            customerEntersPrice = productCost;

        if (await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES) && !product.CustomerEntersPrice)
        {
            var currentStore = await _storeContext.GetCurrentStoreAsync();
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            //we do not calculate price of "customer enters price" option is enabled
            var (finalPrice, _, _) = await _shoppingCartService.GetUnitPriceAsync(product,
                currentCustomer,
                currentStore,
                ShoppingCartType.ShoppingCart,
                1, attributeXml, customerEntersPrice,
                optionStartDate, appointmentEndDate, true);
            var (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, finalPrice);
            finalPriceWithDiscount = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, await _workContext.GetWorkingCurrencyAsync());
            priceStr = await _priceFormatter.FormatPriceAsync(finalPriceWithDiscount);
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
            priceStr,
            customerEntersPrice,
            optionStartDate,
            appointmentTimeOptions,
            appointmentEndDate,
            appointmentColor = color,
            basepricepangv,
            stockAvailability,
            enabledattributemappingids = enabledAttributeMappingIds.ToArray(),
            disabledattributemappingids = disabledAttributeMappingIds.ToArray(),
            pictureFullSizeUrl,
            pictureDefaultSizeUrl,
            isFreeShipping,
            message = errors.Any() ? errors.ToArray() : null
        });
        ;
    }

    //handle product attribute selection event. this way we return new price, overridden gtin/sku/mpn
    //currently we use this method on the product details pages
    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CustomProductDetails_AttributeChange_AccommodationOptions(int productId,
        bool validateAttributeConditions,
        bool loadPicture, IFormCollection form)
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            return new NullJsonResult();

        string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

        var errors = new List<string>();
        var attributeXml = await _productAttributeParser.ParseProductAttributesAsync(product, form, errors);

        //accommodation attributes
        DateTime? accommodationStartDate = null;
        DateTime? accommodationEndDate = null;
        decimal productCost = 0;
        //price
        var price = "";

        (accommodationStartDate, accommodationEndDate) = await _productAvailabilityService.GetProductAttributeAccommodationDatesAsync(product, form, errors);
        if (!accommodationStartDate.HasValue)
        {

            accommodationStartDate = DateTime.Now.Date;

            if (!accommodationStartDate.HasValue)
            {
                return Json(new
                {
                    success = false,
                    message = await _localizationService.GetResourceAsync("ShoppingCart.Rental.EnterStartDate")
                });
            }
        }
        if (!accommodationEndDate.HasValue)
        {
            accommodationEndDate = accommodationStartDate.Value.AddDays(1);

            if (!accommodationEndDate.HasValue)
            {
                return Json(new
                {
                    success = false,
                    message = await _localizationService.GetResourceAsync("ShoppingCart.Rental.EnterEndDate")
                });
            }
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

        //base price
        var basepricepangv = "";
        decimal customerEntersPrice = 0;
        decimal finalPriceWithDiscount = 0;
        if (product.Price == 0)
            customerEntersPrice = productCost;

        if (await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES) && !product.CustomerEntersPrice)
        {
            var currentStore = await _storeContext.GetCurrentStoreAsync();
            var currentCustomer = await _workContext.GetCurrentCustomerAsync();

            //we do not calculate price of "customer enters price" option is enabled
            var (finalPrice, _, _) = await _shoppingCartService.GetUnitPriceAsync(product,
                currentCustomer,
                currentStore,
                ShoppingCartType.ShoppingCart,
                1, attributeXml, customerEntersPrice,
                accommodationStartDate, accommodationEndDate, true);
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

        var productModel = await _productModelFactory.PrepareProductDetailsModelAsync(product, null, false);
        string html = await RenderPartialViewToStringAsync("_BookingProducts", productModel);

        return Json(new
        {
            gtin,
            mpn,
            sku,
            price,
            customerEntersPrice,
            accommodationStartDate,
            accommodationEndDate,
            basepricepangv,
            stockAvailability,
            enabledattributemappingids = enabledAttributeMappingIds.ToArray(),
            disabledattributemappingids = disabledAttributeMappingIds.ToArray(),
            pictureFullSizeUrl,
            pictureDefaultSizeUrl,
            isFreeShipping,
            message = errors.Any() ? errors.ToArray() : null
        });
    }

    #endregion

}
