using DocumentFormat.OpenXml.EMMA;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Shipping;
using Nop.Core.Http.Extensions;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.POS.Components;
using Nop.Plugin.Apollo.POS.Models;
using Nop.Services.Catalog;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Web.Areas.Admin.Controllers;
using Nop.Web.Areas.Admin.Models.Customers;
using Nop.Web.Components;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Infrastructure.Cache;
using Nop.Web.Models.Catalog;
using Nop.Web.Models.Checkout;
using Nop.Web.Models.Media;
using Nop.Web.Models.ShoppingCart;

namespace Nop.Plugin.Apollo.POS.Controllers;

public partial class MemberController : BaseAdminController
{

    #region Fields

    #endregion

    #region Ctor

    #endregion

    #region Utilities 

    [HttpGet]
    public virtual async Task<IActionResult> GetProductWarnings(IFormCollection form)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        int quantity = 0;
        int productId = 0;
        int productVariantId = 0;
        decimal price = decimal.Zero;
        foreach (var formKey in form.Keys)
        {
            if (formKey.Equals($"ProductId", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out productId);
            }
            else if (formKey.Equals($"ProductVariantId", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out productVariantId);
            }
            else if (formKey.Equals($"Quantity", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out quantity);
            }
            //else if (formKey.Equals($"Price", StringComparison.InvariantCultureIgnoreCase))
            //{
            //    decimal.TryParse(form[formKey], out price);
            //}
        }

        if (productVariantId != 0)
            productId = productVariantId;

        var addToCartWarnings = new List<string>();

        var product = await _productService.GetProductByIdAsync(productId);

        //we can add only simple products
        if (product.ProductType != ProductType.SimpleProduct)
            addToCartWarnings.Add("Only simple products could be added to the cart");

        //update existing shopping cart item
        //var updateCartItemId = 0;
        //foreach (var formKey in form.Keys)
        //    if (formKey.Equals($"addtocart_{product.Id}.UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
        //    {
        //        _ = int.TryParse(form[formKey], out updateCartItemId);
        //        break;
        //    }

        //ShoppingCartItem updateCartItem = null;
        //if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        //{
        //    //search with the same cart type as specified
        //    var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        //    updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

        //    if (updateCartItem != null && product.Id != updateCartItem.ProductId)
        //        addToCartWarnings.Add("This product does not match a passed shopping cart item identifier");
        //}

        //if (quantity < product.OrderMinimumQuantity)
        //    addToCartWarnings.Add(string.Format(await _localizationService.GetResourceAsync("ShoppingCart.MinimumQuantity"), product.OrderMinimumQuantity));

        //if (quantity > product.OrderMaximumQuantity)
        //    addToCartWarnings.Add(string.Format(await _localizationService.GetResourceAsync("ShoppingCart.MaximumQuantity"), product.OrderMaximumQuantity));

        //customer entered price
        //var customerEnteredPriceConverted = await _productAttributeParser.ParseCustomerEnteredPriceAsync(product, form);

        //if (customerEnteredPriceConverted == 0)
        //{
        //    // else if price entered in shopping cart different to product price use entered price 
        //    if (price != product.Price)
        //        customerEnteredPriceConverted = price;
        //}

        //product and gift card attributes
        var attributes = await _productAttributeParser.ParseProductAttributesAsync(product, form, addToCartWarnings);

        //rental attributes
        _productAttributeParser.ParseRentalDates(product, form, out var rentalStartDate, out var rentalEndDate);

        var cartType = ShoppingCartType.ShoppingCart;

        //return result
        return Json(addToCartWarnings);

    }

    public virtual async Task<List<string>> AddProductToCart(Customer customer, Product product, int storeId,
        IFormCollection form, string? attributesXml = null)
    {
        var cartType = ShoppingCartType.ShoppingCart;

        var addToCartWarnings = new List<string>();

        //update existing shopping cart item
        var updateCartItemId = 0;
        foreach (var formKey in form.Keys)
            if (formKey.Equals($"addtocart_{product.Id}.UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
            {
                _ = int.TryParse(form[formKey], out updateCartItemId);
                break;
            }

        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            var store = await _storeContext.GetCurrentStoreAsync();
            //search with the same cart type as specified
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            if (cart == null)
                throw new ArgumentException("No shopping cart found for the customer");

            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem != null && product.Id != updateCartItem.ProductId)
                addToCartWarnings.Add("This product does not match a passed shopping cart item identifier");
        }

        //entered quantity
        int quantity = 0;
        decimal price = 0;
        foreach (var formKey in form.Keys)
        {
            if (formKey.Equals($"Quantity", StringComparison.InvariantCultureIgnoreCase))
                int.TryParse(form[formKey], out quantity);
            else if (formKey.Equals($"Price", StringComparison.InvariantCultureIgnoreCase))
                decimal.TryParse(form[formKey], out price);
        }

        if (quantity < product.OrderMinimumQuantity)
            addToCartWarnings.Add(string.Format(await _localizationService.GetResourceAsync("ShoppingCart.MinimumQuantity"), product.OrderMinimumQuantity));

        if (quantity > product.OrderMaximumQuantity)
            addToCartWarnings.Add(string.Format(await _localizationService.GetResourceAsync("ShoppingCart.MaximumQuantity"), product.OrderMaximumQuantity));

        //customer entered price
        var customerEnteredPriceConverted = await _productAttributeParser.ParseCustomerEnteredPriceAsync(product, form);

        if (customerEnteredPriceConverted == 0)
        {
            // else if price entered in shopping cart different to product price use entered price 
            if (price != product.Price)
                customerEnteredPriceConverted = price;
        }

        //product and gift card attributes
        var attributes = await _productAttributeParser.ParseProductAttributesAsync(product, form, addToCartWarnings);

        //rental attributes
        _productAttributeParser.ParseRentalDates(product, form, out var rentalStartDate, out var rentalEndDate);

        if (!addToCartWarnings.Any())
        {
            await SaveItemAsync(customer, updateCartItem, addToCartWarnings, product,
                cartType, attributes, customerEnteredPriceConverted, rentalStartDate, rentalEndDate, quantity);
        }

        //return result
        return await GetProductToCartDetailsAsync(customer, addToCartWarnings, cartType, product);

    }

    protected virtual async Task SaveItemAsync(Customer customer, ShoppingCartItem? updateCartItem, List<string> addToCartWarnings,
        Product product, ShoppingCartType cartType, string attributes, decimal customerEnteredPriceConverted,
        DateTime? rentalStartDate, DateTime? rentalEndDate, int quantity)
    {

        var store = await _storeContext.GetCurrentStoreAsync();
        if (updateCartItem == null)
        {
            //add to the cart
            addToCartWarnings.AddRange(await _shoppingCartService.AddToCartAsync(customer,
                product, cartType, store.Id,
                attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate, quantity, true));
        }
        else
        {
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, updateCartItem.ShoppingCartType, store.Id);

            var otherCartItemWithSameParameters = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(
                cart, updateCartItem.ShoppingCartType, product, attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate);
            if (otherCartItemWithSameParameters != null &&
                otherCartItemWithSameParameters.Id == updateCartItem.Id)
            {
                //ensure it's some other shopping cart item
                otherCartItemWithSameParameters = null;
            }
            //update existing item
            addToCartWarnings.AddRange(await _shoppingCartService.UpdateShoppingCartItemAsync(customer,
                updateCartItem.Id, attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate, quantity + (otherCartItemWithSameParameters?.Quantity ?? 0), true));
            if (otherCartItemWithSameParameters != null && !addToCartWarnings.Any())
            {
                //delete the same shopping cart item (the other one)
                await _shoppingCartService.DeleteShoppingCartItemAsync(otherCartItemWithSameParameters);
            }
        }
    }

    protected virtual async Task<List<string>> GetProductToCartDetailsAsync(Customer customer, List<string> addToCartWarnings, ShoppingCartType cartType, Product product)
    {
        if (addToCartWarnings.Any())
            return addToCartWarnings;

        //added to the cart
        var store = await _storeContext.GetCurrentStoreAsync();

        //activity log

        string message = string.Format(await _localizationService.GetResourceAsync("ActivityLog.PublicStore.AddToShoppingCart"), product.Name);
        await _customerActivityService.InsertActivityAsync("PublicStore.AddToShoppingCart", message, product);

        _notificationService.SuccessNotification(message);

        return addToCartWarnings;
    }


    #endregion

    #region POS Shopping Cart

    [HttpPost]
    public virtual async Task<IActionResult> GetCartList(CustomerShoppingCartSearchModel searchModel)
    {
        //try to get a customer with the specified id
        var customer = await _customerService.GetCustomerByIdAsync(searchModel.CustomerId)
            ?? throw new ArgumentException("No customer found with the specified id");

        //prepare model
        var model = await _memberModelFactory.PrepareMemberShoppingCartListModelAsync(searchModel, customer);

        return Json(model);
    }

    private async Task<string?> GetComplexProductSelectionUrlAsync(Customer customer, Product product, int storeId, int? productVariantId = null)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(product);

        var returnUrl = Url.Action("Edit", "Member", new { area = "Admin", id = customer.Id });
        if (string.IsNullOrWhiteSpace(returnUrl))
            return null;

        var currentCustomer = await _workContext.GetCurrentCustomerAsync();
        var initiatingCustomer = _workContext.OriginalCustomerIfImpersonated ?? currentCustomer;
        if (initiatingCustomer == null)
            return null;

        var launch = await _specialProductSelectionService.TryCreateLaunchAsync(new ComplexProductSelectionRequest(
            product.Id,
            productVariantId,
            customer.Id,
            initiatingCustomer.Id,
            storeId,
            returnUrl,
            "Apollo.POS"));

        return launch?.LaunchUrl;
    }

    public async Task<IActionResult> GetProductsByCategoryId(int customerId, int categoryId)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        var result = new List<SelectListModel>();

        await _genericAttributeService.SaveAttributeAsync<int>(customer, ApolloPOSDefaults.SelectedShoppingCartCategoryId, categoryId, store.Id);

        var products = await _apolloPOSService.GetAllProducts(categoryId: categoryId, showHidden: false);

        if (products.Any())
        {
            var query = products.OrderBy(x => x.Name);

            foreach (var ap in query)
            {
                result.Insert(0, new SelectListModel
                {
                    id = ap.Id,
                    name = ap.Name
                });
            }

            result.Insert(0, new SelectListModel
            {
                id = 0,
                name = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.Product")
            });
        }
        else
        {
            result.Insert(0, new SelectListModel
            {
                id = 0,
                name = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.NoProduct")
            });
        }

        return Json(result.ToList());

    }

    public async Task<IActionResult> GetProductVariantsByProductId(int customerId, int productId)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        int orderMinimumQuantity = 0;
        decimal price = decimal.Zero;
        var result = new List<SelectListModel>();
        var productList = new List<SelectListModel>();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            await _apolloPOSService.SaveSelectedShoppingCartProductId(customer, productId);

            var frontEndSelectionUrl = await GetComplexProductSelectionUrlAsync(customer, product, store.Id);
            if (!string.IsNullOrWhiteSpace(frontEndSelectionUrl))
            {
                return Json(new
                {
                    productList,
                    orderMinimumQuantity,
                    price,
                    frontEndSelectionUrl
                });
            }

            var productVariants = await _apolloPOSService.GetAllProductVariants(productId: productId, showHidden: false);

            if (productVariants.Any())
            {
                var query = productVariants.OrderBy(x => x.Name);

                foreach (var ap in query)
                {
                    result.Insert(0, new SelectListModel
                    {
                        id = ap.Id,
                        name = ap.Name,
                    });
                }

                if (!query.Any())
                {
                    result.Insert(0, new SelectListModel
                    {
                        id = 0,
                        name = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.NoProductVariant")
                    });
                }
                else
                {
                    result.Insert(0, new SelectListModel
                    {
                        id = 0,
                        name = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.ProductVariant")
                    });
                }
            }
            else
            {
                result.Insert(0, new SelectListModel
                {
                    id = 0,
                    name = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.NoProductVariant")
                });

                orderMinimumQuantity = product.OrderMinimumQuantity;
                price = product.Price;
            }

            productList = result.ToList();

            return Json(new { productList, orderMinimumQuantity, price });
        }

        return Json(result.ToList());

    }

    [IgnoreAntiforgeryToken]
    [HttpPost]
    public async Task<IActionResult> GetProductAttributesByProductId([FromQuery] int customerId, [FromQuery] int productId, [FromBody] List<string> productWarnings, [FromQuery] int updateCartItemId = 0)
    {
        var product = await _productService.GetProductByIdAsync(productId);

        var model = new ProductDetailsModel();

        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, storeId: store.Id);

        var shoppingCartItem = cart.FirstOrDefault(sci => sci.Id == updateCartItemId);

        model = await _customProductModelFactory.PrepareGroupedProductDetailsModelAsync(product, new List<Product>(), shoppingCartItem, false, true);

        if (model.ProductAttributes.Count == 0)
            return new EmptyResult();

        if (productWarnings != null)
            ViewData["ProductWarnings"] = productWarnings;

        //return View("~/Plugins/SSI.Apollo.POS/Views/Shared/_ProductAttributes.cshtml", model);
        return PartialView("~/Plugins/SSI.Apollo.POS/Views/Shared/_ProductAttributes.cshtml", model);
    }

    protected async Task<IList<int>> RecreateCartFromOrderAsync(int orderId)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (order == null)
            throw new ArgumentException("Order not found");

        var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
        if (customer == null)
            throw new ArgumentException("Customer not found");

        var currentCustomer = await _workContext.GetCurrentCustomerAsync();
        if (currentCustomer == null)
            throw new ArgumentException("Current customer not found");

        var orderItems = await _orderService.GetOrderItemsAsync(orderId);
        var result = new List<int>();

        try
        {
            foreach (var orderItem in orderItems)
            {
                var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
                if (product == null)
                    continue;

                var shoppingCartItem = new ShoppingCartItem
                {
                    StoreId = order.StoreId,
                    ShoppingCartTypeId = (int)ShoppingCartType.ShoppingCart,
                    CustomerId = currentCustomer.Id,
                    ProductId = product.Id,
                    CustomerEnteredPrice = orderItem.UnitPriceExclTax,
                    Quantity = orderItem.Quantity,
                    AttributesXml = orderItem.AttributesXml,
                    RentalStartDateUtc = orderItem.RentalStartDateUtc,
                    RentalEndDateUtc = orderItem.RentalEndDateUtc,
                    CreatedOnUtc = DateTime.UtcNow
                };

                await _shoppingCartItemRepository.InsertAsync(shoppingCartItem);
                result.Add(shoppingCartItem.Id);
            }

            return result;
        }
        catch
        {
            foreach (var id in result)
                await _shoppingCartService.DeleteShoppingCartItemAsync(id, false);

            throw;
        }
    }

    [HttpGet]
    [IgnoreAntiforgeryToken]
    public virtual async Task<IActionResult> GetPaymentInfoForm(int orderId)
    {
        try
        {
            //validation
            if (_orderSettings.CheckoutDisabled)
                throw new Exception(await _localizationService.GetResourceAsync("Checkout.Disabled"));

            if (orderId == 0)
                return Json(new { error = 1, message = "Order ID is required" });

            var order = await _orderService.GetOrderByIdAsync(orderId);
            if (order == null || order.Deleted)
                return Json(new { error = 1, message = "Order not found" });

            var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
            if (customer == null || customer.Deleted)
                return Json(new { error = 1, message = "Customer not found" });

            var store = await _storeContext.GetCurrentStoreAsync();
            if (order.StoreId != store.Id)
                return Json(new { error = 1, message = "Order does not belong to the current store" });

            var paymentMethodSystemName = await _genericAttributeService.GetAttributeAsync<string>(customer,
                NopCustomerDefaults.SelectedPaymentMethodAttribute, store.Id);

            //payment method 
            if (string.IsNullOrEmpty(paymentMethodSystemName))
                throw new Exception("Selected payment method can't be parsed");

            var paymentMethodInst = await _paymentPluginManager
                .LoadPluginBySystemNameAsync(paymentMethodSystemName, customer, store.Id);
            if (!_paymentPluginManager.IsPluginActive(paymentMethodInst))
                throw new Exception("Selected payment method can't be parsed");

            return await LoadPaymentInfoForm(paymentMethodInst, orderId);
        }
        catch (Exception exc)
        {
            await _logger.WarningAsync(exc.Message, exc, await _workContext.GetCurrentCustomerAsync());

            return Json(new { error = 1, message = exc.Message });
        }
    }

    protected virtual async Task<JsonResult> LoadPaymentInfoForm(IPaymentMethod paymentMethod, int orderId)
    {
        if (paymentMethod.SkipPaymentInfo ||
            (paymentMethod.PaymentMethodType == PaymentMethodType.Redirection && _paymentSettings.SkipPaymentInfoStepForRedirectionPaymentMethods))
        {
            //skip payment info page
            return Json(new
            {
                update_section = new UpdateSectionJsonModel
                {
                    name = "payment-info",
                    html = string.Empty
                }
            });
        }

        // Some payment plug-ins require the current customer's cart while preparing their UI.
        // Recreate only the order items and always remove exactly those temporary rows.
        var shoppingCartItemIds = await RecreateCartFromOrderAsync(orderId);

        try
        {
            var paymentInfoModel = await _checkoutModelFactory.PreparePaymentInfoModelAsync(paymentMethod);

            return Json(new
            {
                update_section = new UpdateSectionJsonModel
                {
                    name = "payment-info",
                    html = await RenderPartialViewToStringAsync("~/Plugins/SSI.Apollo.POS/Views/Checkout/OpcPaymentInfo.cshtml", paymentInfoModel)
                }
            });
        }
        finally
        {
            foreach (var id in shoppingCartItemIds)
                await _shoppingCartService.DeleteShoppingCartItemAsync(id, false);
        }
    }

    public virtual async Task<IActionResult> OpcCompleteRedirectionPayment(int orderId)
    {
        Customer customer = null;

        try
        {
            var order = await _orderService.GetOrderByIdAsync(orderId);
            if (order == null || order.Deleted)
                return RedirectToRoute("Homepage");

            customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
            if (customer == null || customer.Deleted)
                return RedirectToRoute("Homepage");

            //validation
            if (!_orderSettings.OnePageCheckoutEnabled)
                return RedirectToRoute("Homepage");

            if (await _customerService.IsGuestAsync(customer) && !_orderSettings.AnonymousCheckoutAllowed)
                return Challenge();

            //get the order
            var store = await _storeContext.GetCurrentStoreAsync();
            if (order.StoreId != store.Id)
                return RedirectToRoute("Homepage");

            var paymentMethod = await _paymentPluginManager
                .LoadPluginBySystemNameAsync(order.PaymentMethodSystemName, customer, store.Id);
            if (paymentMethod == null)
                return RedirectToRoute("Homepage");
            if (paymentMethod.PaymentMethodType != PaymentMethodType.Redirection)
                return RedirectToRoute("Homepage");

            //ensure that order has been just placed
            if ((DateTime.UtcNow - order.CreatedOnUtc).TotalMinutes > 3)
                return RedirectToRoute("Homepage");

            //Redirection will not work on one page checkout page because it's AJAX request.
            //That's why we process it here
            var postProcessPaymentRequest = new PostProcessPaymentRequest
            {
                Order = order
            };

            await _paymentService.PostProcessPaymentAsync(postProcessPaymentRequest);

            if (_webHelper.IsRequestBeingRedirected || _webHelper.IsPostBeingDone)
            {
                //redirection or POST has been done in PostProcessPayment
                return Empty;
            }

            //if no redirection has been done (to a third-party payment page)
            //theoretically it's not possible
            return RedirectToAction("Completed", "Member", new { orderId = orderId });
        }
        catch (Exception exc)
        {
            await _logger.WarningAsync(exc.Message, exc, customer);
            return RedirectToRoute("Homepage");
        }
    }

    public virtual async Task<IActionResult> Completed(int orderId)
    {
        //validation
        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (order == null || order.Deleted)
            return RedirectToRoute("Homepage");

        var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
        if (customer == null || customer.Deleted)
            return RedirectToRoute("Homepage");

        var store = await _storeContext.GetCurrentStoreAsync();
        if (order.StoreId != store.Id)
            return RedirectToRoute("Homepage");

        if (await _customerService.IsGuestAsync(customer) && !_orderSettings.AnonymousCheckoutAllowed)
            return Challenge();

        return RedirectToAction("Edit", new { id = customer.Id });
    }

    #endregion

    #region Save Values

    public async Task<IActionResult> SaveProductVariantId(int customerId, int productVariantId)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        int orderMinimumQuantity = 0;
        decimal price = decimal.Zero;
        var result = new List<SelectListModel>();

        if (customer == null)
            return Json(result.ToList());

        var productVariant = await _productService.GetProductByIdAsync(productVariantId);
        if (productVariant != null)
        {
            await _apolloPOSService.SaveSelectedShoppingCartProductVariantId(customer, productVariantId);

            orderMinimumQuantity = productVariant.OrderMinimumQuantity;
            price = productVariant.Price;

            // For a selected child variant, retain both identities in the handoff:
            // - parent grouped product: complex-product scope
            // - child product variant: exact POS selection
            var complexProduct = productVariant;

            if (productVariant.ParentGroupedProductId > 0)
                complexProduct = await _productService.GetProductByIdAsync(productVariant.ParentGroupedProductId);

            if (complexProduct != null)
            {
                var frontEndSelectionUrl = await GetComplexProductSelectionUrlAsync(
                    customer,
                    complexProduct,
                    store.Id,
                    productVariantId);

                if (!string.IsNullOrWhiteSpace(frontEndSelectionUrl))
                    return Json(new { orderMinimumQuantity, price, frontEndSelectionUrl });
            }

            return Json(new { orderMinimumQuantity, price });
        }

        return Json(result.ToList());
    }

    public async Task<IActionResult> SaveSystemMode(int customerId, int systemModeId)
    {
        //save settings
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        var systemModes = await _apolloPOSService.GetAllSystemModesAsync(customer);
        var systemMode = systemModes.Where(s => s.Value == systemModeId.ToString()).FirstOrDefault();

        if (customer != null && systemMode != null)
        {
            await _genericAttributeService.SaveAttributeAsync<string>(customer, ApolloPOSDefaults.POSCheckoutSystemMode, "Customer", store.Id);
        }

        return Json(new { Result = true });
    }

    public async Task<IActionResult> SavePaymentMethod(int customerId, string paymentMethodId)
    {
        //save settings
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        var paymentMethods = await _apolloPOSService.GetAllPaymentMethodsAsync(customer, selectSaved: false);
        var paymentMethod = paymentMethods.Where(s => s.Value == paymentMethodId).FirstOrDefault();

        if (customer != null && paymentMethod != null)
        {
            await _genericAttributeService.SaveAttributeAsync(customer,
                ApolloPOSDefaults.SelectedPaymentMethod, paymentMethod.Value, store.Id);
        }

        return Json(new { Result = true });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public virtual async Task<IActionResult> SavePaymentInfo(IFormCollection form, int customerId = 0)
    {
        try
        {
            //validation
            if (_orderSettings.CheckoutDisabled)
                throw new Exception(await _localizationService.GetResourceAsync("Checkout.Disabled"));

            var customer = await _customerService.GetCustomerByIdAsync(customerId);
            if (customer == null || customer.Deleted)
                return Json(new { error = 1, message = "Customer not found" });

            var store = await _storeContext.GetCurrentStoreAsync();

            var paymentMethodSystemName = await _genericAttributeService.GetAttributeAsync<string>(customer,
                NopCustomerDefaults.SelectedPaymentMethodAttribute, store.Id);
            var paymentMethod = await _paymentPluginManager
                                    .LoadPluginBySystemNameAsync(paymentMethodSystemName, customer, store.Id)
                                        ?? throw new Exception("Payment method is not selected");

            var warnings = await paymentMethod.ValidatePaymentFormAsync(form);
            foreach (var warning in warnings)
                ModelState.AddModelError("", warning);
            if (ModelState.IsValid)
            {
                //get payment info
                var paymentInfo = await paymentMethod.GetPaymentInfoAsync(form);

                //session save
                await HttpContext.Session.SetAsync("OrderPaymentInfo", paymentInfo);

                _notificationService.SuccessNotification("Payment successful");

                return Json(new
                {
                    success = true,
                    redirect = $"{_webHelper.GetStoreLocation}/Admin/Member/Edit/{customerId}"
                });
            }

            //If we got this far, something failed, redisplay form
            var paymentInfoModel = await _checkoutModelFactory.PreparePaymentInfoModelAsync(paymentMethod);

            return Json(new
            {
                update_section = new UpdateSectionJsonModel
                {
                    name = "payment-info",
                    html = await RenderPartialViewToStringAsync("~/Plugins/SSI.Apollo.POS/Views/Checkout/OpcPaymentInfo.cshtml", paymentInfoModel)
                }
            });
        }
        catch (Exception exc)
        {
            await _logger.WarningAsync(exc.Message, exc, await _workContext.GetCurrentCustomerAsync());
            return Json(new { error = 1, message = exc.Message });
        }
    }

    public async Task<IActionResult> SaveShippingMethod(int customerId, string shippingMethodStr)
    {
        //save settings
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        var result = new List<object>();

        //var shippingMethods = await _apolloPOSService.GetAllShippingMethodsAsync(customer);

        if (string.IsNullOrEmpty(shippingMethodStr))
        {
            result.Insert(0, new
            {
                value = string.Empty,
                text = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.ShippingMethodOption")
            });

            return Json(result.ToList());
        }
        else
        {

            var shippingMethods = await _shippingPluginManager.LoadActivePluginsAsync(customer, store.Id);
            var pickupProviders = await _pickupPluginManager.LoadActivePluginsAsync(customer, store.Id);

            var separator = "___";
            var splitShippingMethod = shippingMethodStr.Split(separator);

            if (splitShippingMethod[0].IsNullOrEmpty())
                return Json(new { Result = false });

            var shippingType = splitShippingMethod[0];
            var pluginSystemName = splitShippingMethod[1];

            //var shippingMethod = shippingMethods.Where(s => s.Id == shippingMethodId).FirstOrDefault();

            //var shippingMethod = shippingMethods.Where(sm => sm.PluginDescriptor.SystemName.Equals());
            var selectedShippingMethodName = shippingType.Equals("Pickup") ? pickupProviders.FirstOrDefault(pp => pp.PluginDescriptor.SystemName.Equals(pluginSystemName))?.PluginDescriptor.SystemName
                : shippingMethods.FirstOrDefault(sm => sm.PluginDescriptor.SystemName.Equals(pluginSystemName))?.PluginDescriptor.SystemName;

            //var selectedShippingMethod = shippingMethod == null ? null : shippingMethod;
            //var selectedShippingMethodName = selectedShippingMethod?.Name;

            if (!string.IsNullOrEmpty(selectedShippingMethodName))
            {
                if (customer != null)
                {
                    await _genericAttributeService.SaveAttributeAsync<string>(customer, ApolloPOSDefaults.SelectedShippingMethod,
                        selectedShippingMethodName, store.Id);

                    // Clear the Shipping Option
                    await _genericAttributeService.SaveAttributeAsync<ShippingOption>(customer, ApolloPOSDefaults.SelectedShippingMethodOption, null, store.Id);

                    var shippingAddress = await _customerService.GetCustomerShippingAddressAsync(customer);
                    var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

                    // panorazzi
                    var getShippingOptionResponse = await _apolloPOSService.GetShippingOptionResponse(cart, shippingAddress, customer);
                    var shippingMethodsOptionsList = getShippingOptionResponse.ShippingOptions.Where(so => so.ShippingRateComputationMethodSystemName.Equals(selectedShippingMethodName)).ToList();
                    // panorazzi

                    // panorazzi
                    var pickupPointsProviders = await _pickupPluginManager.LoadActivePluginsAsync(customer, store.Id);
                    if (shippingType.Equals("Pickup"))
                    {
                        foreach (var pickupPointsProvider in pickupPointsProviders)
                        {
                            if (selectedShippingMethodName.Equals(pickupPointsProvider.PluginDescriptor.SystemName))
                            {
                                var storePickupPoints = _apolloPOSService.GetAllStorePickupPoints();
                                foreach (var pickupPoint in storePickupPoints)
                                    result.Insert(0, new
                                    {
                                        value = $"Pickup___{pickupPoint.Name}___{pickupPointsProvider.PluginDescriptor.SystemName}",
                                        text = pickupPoint.Name
                                    });
                            }
                        }
                    }
                    else
                    {
                        // Check to use default Delivery Methods
                        if (shippingMethodsOptionsList.Count() == 0)
                        {
                            int displayOrder = 1;
                            var shippingOptionList = await _apolloPOSService.GetShippingMethodsOptionNamesAsync(customer.Id, "Delivery Methods");

                            foreach (var shippingMethodOption in shippingOptionList)
                            {
                                var shippingOption = new ShippingOption();
                                shippingOption.Name = shippingMethodOption;
                                shippingOption.DisplayOrder = displayOrder++;
                                shippingOption.TransitDays = 1;
                                shippingOption.Description = shippingMethodOption;
                                shippingOption.IsPickupInStore = false;
                                shippingOption.ShippingRateComputationMethodSystemName = selectedShippingMethodName;

                                shippingMethodsOptionsList.Add(shippingOption);
                            }
                        }

                        foreach (var shippingMethodsOption in shippingMethodsOptionsList)
                        {
                            result.Insert(0, new
                            {
                                value = $"Delivery___{shippingMethodsOption.Name}___{shippingMethodsOption.ShippingRateComputationMethodSystemName}",
                                text = shippingMethodsOption.Name
                            });
                        }
                    }
                    // panorazzi

                    if (pickupPointsProviders != null && pickupPointsProviders.Any(p => p.PluginDescriptor.SystemName.Equals(selectedShippingMethodName)))
                    {
                        await _apolloPOSService.SaveShippingOptionAsync(cart, customer); // Clear shipping option 
                                                                                         //await _apolloPOSService.SavePickupOptionAsync(customer, selectedShippingMethodName);
                    }
                    else
                    {
                        await _apolloPOSService.SavePickupOptionAsync(customer); // Clear pickup point
                                                                                 //await _apolloPOSService.SaveShippingOptionAsync(cart, customer, shippingMethodOption.Name);
                    }

                    // delivery method system name may not clash with pickup point system name

                    result.Insert(0, new
                    {
                        value = string.Empty,
                        text = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.ShippingMethodOption")
                    });

                }

                return Json(result.ToList());

            }
        }

        return Json(new { Result = true });

    }

    public async Task<IActionResult> SaveShippingMethodOption(int customerId, string selectedShippingMethodOption)
    {
        //save settings
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        //parse selected method 
        if (string.IsNullOrEmpty(selectedShippingMethodOption))
            throw new Exception("Selected shipping method can't be parsed");

        var separator = "___";
        var splittedOption = selectedShippingMethodOption.Split(separator, StringSplitOptions.RemoveEmptyEntries);
        if (splittedOption.Length != 3)
            throw new Exception("Selected shipping method can't be parsed");

        var shippingType = splittedOption[0];
        var selectedName = splittedOption[1];
        var shippingRateComputationMethodSystemName = splittedOption[2];

        var shippingMethods = await _shippingPluginManager.LoadActivePluginsAsync(customer, store.Id);
        var pickupProviders = await _pickupPluginManager.LoadActivePluginsAsync(customer, store.Id);

        var selectedShippingMethod = await _apolloPOSService.GetDefaultShippingMethodAsync(customer);

        if (shippingType.Equals("Delivery"))
        {
            var shippingMethod = shippingMethods.Where(s => s.PluginDescriptor.SystemName.Equals(shippingRateComputationMethodSystemName)).FirstOrDefault();

            var shippingMethodsOptionsList = new List<ShippingOption>();

            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

            var shippingAddress = await _customerService.GetCustomerShippingAddressAsync(customer) ?? await (await _customerService.GetAddressesByCustomerIdAsync(customer.Id))
                //enabled for the current store
                .FirstOrDefaultAwaitAsync(async a => a.CountryId == null || await _storeMappingService.AuthorizeAsync(await _countryService.GetCountryByAddressAsync(a)));

            var getShippingOptionResponse = await _apolloPOSService.GetShippingOptionResponse(cart, shippingAddress, customer);

            if (getShippingOptionResponse.Success)
                shippingMethodsOptionsList = getShippingOptionResponse.ShippingOptions
                    .Where(so => so.ShippingRateComputationMethodSystemName == shippingRateComputationMethodSystemName).ToList();


            // Check to use default Delivery Methods
            if (shippingMethodsOptionsList.Count() == 0)
            {
                int displayOrder = 1;
                var shippingOptionList = await _apolloPOSService.GetShippingMethodsOptionNamesAsync(customer.Id, "Delivery Methods");

                foreach (var shippingMethodOption in shippingOptionList)
                {
                    var shippingOption = new ShippingOption();
                    shippingOption.Name = shippingMethodOption;
                    shippingOption.DisplayOrder = displayOrder++;
                    shippingOption.TransitDays = 1;
                    shippingOption.Description = shippingMethodOption;
                    shippingOption.IsPickupInStore = false;
                    shippingOption.ShippingRateComputationMethodSystemName = shippingRateComputationMethodSystemName;

                    shippingMethodsOptionsList.Add(shippingOption);
                }
            }

            if (shippingMethodsOptionsList != null && (shippingMethodsOptionsList.Count() > 0))
            {
                var shippingMethodOption = shippingMethodsOptionsList.Find((so => !string.IsNullOrEmpty(so.Name) && so.Name.Equals(selectedName,
                    StringComparison.InvariantCultureIgnoreCase)));
                if (shippingMethodOption != null)
                {
                    await _genericAttributeService.SaveAttributeAsync<ShippingOption>(customer,
                        ApolloPOSDefaults.SelectedShippingMethodOption, shippingMethodOption, store.Id);
                }
            }
        }
        else
        {
            var pickupPointsProviders = await _pickupPluginManager.LoadActivePluginsAsync(customer, store.Id);

            await _apolloPOSService.SavePickupOptionAsync(customer, selectedName);
        }

        return Json(new { Result = true });

    }

    #endregion

    #region Shopping cart

    //handle product attribute selection event. this way we return new price, overridden gtin/sku/mpn
    //currently we use this method on the product details pages
    [HttpPost]
    public virtual async Task<IActionResult> ProductDetails_AttributeChange(int productId, bool validateAttributeConditions,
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
        var price = string.Empty;
        //base price
        var basepricepangv = string.Empty;
        if (!product.CustomerEntersPrice && await _permissionService.AuthorizeAsync(StandardPermission.PublicStore.DISPLAY_PRICES))
        {
            var currentStore = await _storeContext.GetCurrentStoreAsync();
            int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
            var currentCustomer = await _customerService.GetCustomerByIdAsync(customerId);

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
            productId,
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
            pictureIds,
            isFreeShipping,
            message = errors.Any() ? errors.ToArray() : null
        });
    }

    [HttpPost]
    public virtual async Task<IActionResult> CheckoutAttributeChange(IFormCollection form, bool isEditable)
    {
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        //save selected attributes
        await ParseAndSaveCheckoutAttributesAsync(cart, form);
        var attributeXml = await _genericAttributeService.GetAttributeAsync<string>(customer,
            NopCustomerDefaults.CheckoutAttributes, store.Id);

        //conditions
        var enabledAttributeIds = new List<int>();
        var disabledAttributeIds = new List<int>();
        var excludeShippableAttributes = !await _shoppingCartService.ShoppingCartRequiresShippingAsync(cart);
        var attributes = await _checkoutAttributeService.GetAllAttributesAsync(_staticCacheManager, _storeMappingService, store.Id, excludeShippableAttributes);
        foreach (var attribute in attributes)
        {
            var conditionMet = await _checkoutAttributeParser.IsConditionMetAsync(attribute.ConditionAttributeXml, attributeXml);
            if (conditionMet.HasValue)
            {
                if (conditionMet.Value)
                    enabledAttributeIds.Add(attribute.Id);
                else
                    disabledAttributeIds.Add(attribute.Id);
            }
        }

        //update blocks

        var overriddenModel = new POSShoppingCartModel();
        overriddenModel.Customer = customer;
        overriddenModel.ShoppingCartModel = await _memberModelFactory.PrepareShoppingCartModelAsync(customer, overriddenModel.ShoppingCartModel, cart, isEditable);

        var ordetotalssectionhtml = await RenderViewComponentToStringAsync(typeof(AdminOrderTotalsViewComponent), new { isEditable, overriddenModel });

        var selectedcheckoutattributesssectionhtml = await RenderViewComponentToStringAsync(typeof(SelectedCheckoutAttributesViewComponent));

        return Json(new
        {
            ordetotalssectionhtml,
            selectedcheckoutattributesssectionhtml,
            enabledattributeids = enabledAttributeIds.ToArray(),
            disabledattributeids = disabledAttributeIds.ToArray()
        });
    }

    [HttpPost]
    public virtual async Task<IActionResult> DisplayProductAttributes(IFormCollection form, bool isEditable)
    {
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        return ViewComponent(typeof(AdminPOSDisplayProduct));
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public virtual async Task<IActionResult> UploadFileProductAttribute(int attributeId)
    {
        var attribute = await _productAttributeService.GetProductAttributeMappingByIdAsync(attributeId);
        if (attribute == null || attribute.AttributeControlType != AttributeControlType.FileUpload)
        {
            return Json(new
            {
                success = false,
                downloadGuid = Guid.Empty
            });
        }

        var httpPostedFile = await Request.GetFirstOrDefaultFileAsync();
        if (httpPostedFile == null)
        {
            return Json(new
            {
                success = false,
                message = "No file uploaded",
                downloadGuid = Guid.Empty
            });
        }

        var fileBinary = await _downloadService.GetDownloadBitsAsync(httpPostedFile);

        var qqFileNameParameter = "qqfilename";
        var fileName = httpPostedFile.FileName;
        if (string.IsNullOrEmpty(fileName) && await Request.IsFormKeyExistsAsync(qqFileNameParameter))
            fileName = await Request.GetFormValueAsync(qqFileNameParameter);
        //remove path (passed in IE)
        fileName = _fileProvider.GetFileName(fileName);

        var contentType = httpPostedFile.ContentType;

        var fileExtension = _fileProvider.GetFileExtension(fileName);
        if (!string.IsNullOrEmpty(fileExtension))
            fileExtension = fileExtension.ToLowerInvariant();

        if (attribute.ValidationFileMaximumSize.HasValue)
        {
            //compare in bytes
            var maxFileSizeBytes = attribute.ValidationFileMaximumSize.Value * 1024;
            if (fileBinary.Length > maxFileSizeBytes)
            {
                //when returning JSON the mime-type must be set to text/plain
                //otherwise some browsers will pop-up a "Save As" dialog.
                return Json(new
                {
                    success = false,
                    message = string.Format(await _localizationService.GetResourceAsync("ShoppingCart.MaximumUploadedFileSize"), attribute.ValidationFileMaximumSize.Value),
                    downloadGuid = Guid.Empty
                });
            }
        }

        var download = new Download
        {
            DownloadGuid = Guid.NewGuid(),
            UseDownloadUrl = false,
            DownloadUrl = string.Empty,
            DownloadBinary = fileBinary,
            ContentType = contentType,
            //we store filename without extension for downloads
            Filename = _fileProvider.GetFileNameWithoutExtension(fileName),
            Extension = fileExtension,
            IsNew = true
        };
        await _downloadService.InsertDownloadAsync(download);

        //when returning JSON the mime-type must be set to text/plain
        //otherwise some browsers will pop-up a "Save As" dialog.
        return Json(new
        {
            success = true,
            message = await _localizationService.GetResourceAsync("ShoppingCart.FileUploaded"),
            downloadUrl = Url.RouteUrl("DownloadGetFileUpload", new { downloadId = download.DownloadGuid }),
            downloadGuid = download.DownloadGuid
        });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public virtual async Task<IActionResult> UploadFileCheckoutAttribute(int attributeId)
    {
        var attribute = await _checkoutAttributeService.GetAttributeByIdAsync(attributeId);
        if (attribute == null || attribute.AttributeControlType != AttributeControlType.FileUpload)
        {
            return Json(new
            {
                success = false,
                downloadGuid = Guid.Empty
            });
        }

        var httpPostedFile = await Request.GetFirstOrDefaultFileAsync();
        if (httpPostedFile == null)
        {
            return Json(new
            {
                success = false,
                message = "No file uploaded",
                downloadGuid = Guid.Empty
            });
        }

        var fileBinary = await _downloadService.GetDownloadBitsAsync(httpPostedFile);

        var qqFileNameParameter = "qqfilename";
        var fileName = httpPostedFile.FileName;
        if (string.IsNullOrEmpty(fileName) && await Request.IsFormKeyExistsAsync(qqFileNameParameter))
            fileName = await Request.GetFormValueAsync(qqFileNameParameter);
        //remove path (passed in IE)
        fileName = _fileProvider.GetFileName(fileName);

        var contentType = httpPostedFile.ContentType;

        var fileExtension = _fileProvider.GetFileExtension(fileName);
        if (!string.IsNullOrEmpty(fileExtension))
            fileExtension = fileExtension.ToLowerInvariant();

        if (attribute.ValidationFileMaximumSize.HasValue)
        {
            //compare in bytes
            var maxFileSizeBytes = attribute.ValidationFileMaximumSize.Value * 1024;
            if (fileBinary.Length > maxFileSizeBytes)
            {
                //when returning JSON the mime-type must be set to text/plain
                //otherwise some browsers will pop-up a "Save As" dialog.
                return Json(new
                {
                    success = false,
                    message = string.Format(await _localizationService.GetResourceAsync("ShoppingCart.MaximumUploadedFileSize"), attribute.ValidationFileMaximumSize.Value),
                    downloadGuid = Guid.Empty
                });
            }
        }

        var download = new Download
        {
            DownloadGuid = Guid.NewGuid(),
            UseDownloadUrl = false,
            DownloadUrl = string.Empty,
            DownloadBinary = fileBinary,
            ContentType = contentType,
            //we store filename without extension for downloads
            Filename = _fileProvider.GetFileNameWithoutExtension(fileName),
            Extension = fileExtension,
            IsNew = true
        };
        await _downloadService.InsertDownloadAsync(download);

        //when returning JSON the mime-type must be set to text/plain
        //otherwise some browsers will pop-up a "Save As" dialog.
        return Json(new
        {
            success = true,
            message = await _localizationService.GetResourceAsync("ShoppingCart.FileUploaded"),
            downloadUrl = Url.RouteUrl("DownloadGetFileUpload", new { downloadId = download.DownloadGuid }),
            downloadGuid = download.DownloadGuid
        });
    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired("POSupdatecart")]
    public virtual async Task<IActionResult> UpdateCart(IFormCollection form)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (customer == null)
            return RedirectToAction("Edit", new { id = customer.Id });

        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        //get identifiers of items to remove
        var itemIdsToRemove = form["POSremovefromcart"]
            .SelectMany(value => value.Split(_separator, StringSplitOptions.RemoveEmptyEntries))
            .Select(idString => int.TryParse(idString, out var id) ? id : 0)
            .Distinct().ToList();

        var products = (await _productService.GetProductsByIdsAsync(cart.Select(item => item.ProductId).Distinct().ToArray()))
            .ToDictionary(item => item.Id, item => item);

        //get order items with changed quantity
        var itemsWithNewQuantity = cart.Select(item => new
        {
            //try to get a new quantity for the item, set 0 for items to remove
            NewQuantity = itemIdsToRemove.Contains(item.Id) ? 0 : int.TryParse(form[$"itemquantity{item.Id}"], out var quantity) ? quantity : item.Quantity,
            Item = item,
            Product = products.TryGetValue(item.ProductId, out var value) ? value : null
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

        //try to update cart items with new quantities and get warnings
        var warnings = await orderedCart.SelectAwait(async cartItem => new
        {
            ItemId = cartItem.Item.Id,
            Warnings = await _shoppingCartService.UpdateShoppingCartItemAsync(customer,
                cartItem.Item.Id, cartItem.Item.AttributesXml, cartItem.Item.CustomerEnteredPrice,
                cartItem.Item.RentalStartDateUtc, cartItem.Item.RentalEndDateUtc, cartItem.NewQuantity, true)
        }).ToListAsync();

        //updated cart
        cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        //parse and save checkout attributes
        await ParseAndSaveCheckoutAttributesAsync(cart, form);

        //prepare model
        bool isEditable = true;
        var model = new POSShoppingCartModel();
        model.ShoppingCartModel = await _memberModelFactory.PrepareShoppingCartModelAsync(customer, model.ShoppingCartModel, cart, isEditable);

        //update current warnings
        foreach (var warningItem in warnings.Where(warningItem => warningItem.Warnings.Any()))
        {
            //find shopping cart item model to display appropriate warnings
            var itemModel = model.ShoppingCartModel.Items.FirstOrDefault(item => item.Id == warningItem.ItemId);
            if (itemModel != null)
                itemModel.Warnings = warningItem.Warnings.Concat(itemModel.Warnings).Distinct().ToList();
        }

        return RedirectToAction("Edit", new { id = customer.Id });
    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired("POSaddtocart")]
    public virtual async Task<IActionResult> AddToCart(IFormCollection form)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (customer == null)
            return RedirectToAction("List");

        int quantity = 0;
        int productId = 0;
        int productVariantId = 0;
        foreach (var formKey in form.Keys)
        {
            if (formKey.Equals($"ProductId", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out productId);
            }
            else if (formKey.Equals($"ProductVariantId", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out productVariantId);
            }
            else if (formKey.Equals($"Quantity", StringComparison.InvariantCultureIgnoreCase))
            {
                int.TryParse(form[formKey], out quantity);
            }
        }

        if (productVariantId != 0)
            productId = productVariantId;

        string? attributesXml = null;
        var warnings = new List<string>();

        if (productId != 0)
        {
            var product = await _productService.GetProductByIdAsync(productId);

            //we can add only simple products
            if (product.ProductType != ProductType.SimpleProduct)
                warnings.Add("Only simple products could be added to the cart");
            else
            {
                var productVariants = await _apolloPOSService.GetAllProductVariants(productId: product.Id, showHidden: false);
                if (productVariants != null && productVariants.Count() != 0)
                    warnings.Add("Select the Product Option");
            }

            if (!warnings.Any() && product != null)
            {
                warnings.AddRange(await AddProductToCart(customer, product, store.Id, form, attributesXml));
            }
        }
        else
        {
            warnings.Add("Please select a Product");
        }

        if (warnings.Any())
            return RedirectToAction("Edit", new { id = customer.Id, productId = productId, productWarnings = warnings });
        else
            await RestartCheckout(form, false);

        return RedirectToAction("Edit", new { id = customer.Id });
    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired("POSeditcartitem")]
    public virtual async Task<IActionResult> EditCartItem(IFormCollection form)
    {
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (customer == null)
            return RedirectToAction("Edit");

        var updateCartItemId = 0;

        foreach (var formKey in form.Keys)
        {
            if (formKey.Equals($"AddToCart.UpdatedShoppingCartItemId", StringComparison.InvariantCultureIgnoreCase))
            {
                _ = int.TryParse(form[formKey], out updateCartItemId);
            }
        }

        ShoppingCartItem? updateCartItem = null;

        Product product = null;

        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            var store = await _storeContext.GetCurrentStoreAsync();
            //search with the same cart type as specified
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

            if (cart == null)
            {
                _notificationService.ErrorNotification("Shopping cart not found");
                return RedirectToAction("Edit", new { id = customer.Id });
            }

            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem == null)
            {
                _notificationService.ErrorNotification("Shopping cart item not found");
                return RedirectToAction("Edit", new { id = customer.Id });
            }

            product = await _productService.GetProductByIdAsync(updateCartItem.ProductId);

            if (product == null)
            {
                _notificationService.ErrorNotification("Product not found");
                return RedirectToAction("Edit", new { id = customer.Id });
            }

            if (updateCartItem != null && product.Id != updateCartItem.ProductId)
            {
                return Json(new
                {
                    success = false,
                    message = "This product does not match a passed shopping cart item identifier"
                });
            }
        }
        else
        {
            _notificationService.ErrorNotification("Shopping cart item not found or editing is not allowed");
            return RedirectToAction("Edit", new { id = customer.Id });
        }

        var addToCartWarnings = new List<string>();

        //customer entered price
        var customerEnteredPriceConverted = updateCartItem.CustomerEnteredPrice;

        //entered quantity
        var quantity = updateCartItem.Quantity;

        //product and gift card attributes
        var attributes = await _productAttributeParser.ParseProductAttributesAsync(product, form, addToCartWarnings);

        //rental attributes
        _productAttributeParser.ParseRentalDates(product, form, out var rentalStartDate, out var rentalEndDate);

        var cartType = updateCartItem?.ShoppingCartType ?? ShoppingCartType.ShoppingCart;

        await SaveItemAsync(updateCartItem, addToCartWarnings, product, cartType, attributes, customerEnteredPriceConverted, rentalStartDate, rentalEndDate, quantity);

        if (addToCartWarnings.Any())
        {
            foreach (var warning in addToCartWarnings)
                _notificationService.ErrorNotification(warning);
        }

        return RedirectToAction("Edit", new { id = customer.Id });
    }

    protected virtual async Task SaveItemAsync(ShoppingCartItem updateCartItem, List<string> addToCartWarnings, Product product,
        ShoppingCartType cartType, string attributes, decimal customerEnteredPriceConverted, DateTime? rentalStartDate,
        DateTime? rentalEndDate, int quantity)
    {
        var customer = await _customerService.GetCustomerByIdAsync(updateCartItem.CustomerId);
        var store = await _storeContext.GetCurrentStoreAsync();
        if (updateCartItem == null)
        {
            //add to the cart
            addToCartWarnings.AddRange(await _shoppingCartService.AddToCartAsync(customer,
                product, cartType, store.Id,
                attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate, quantity, true));
        }
        else
        {
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, updateCartItem.ShoppingCartType, store.Id);

            var otherCartItemWithSameParameters = await _shoppingCartService.FindShoppingCartItemInTheCartAsync(
                cart, updateCartItem.ShoppingCartType, product, attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate);
            if (otherCartItemWithSameParameters != null &&
                otherCartItemWithSameParameters.Id == updateCartItem.Id)
            {
                //ensure it's some other shopping cart item
                otherCartItemWithSameParameters = null;
            }
            //update existing item
            addToCartWarnings.AddRange(await _shoppingCartService.UpdateShoppingCartItemAsync(customer,
                updateCartItem.Id, attributes, customerEnteredPriceConverted,
                rentalStartDate, rentalEndDate, quantity + (otherCartItemWithSameParameters?.Quantity ?? 0), true));
            if (otherCartItemWithSameParameters != null && !addToCartWarnings.Any())
            {
                //delete the same shopping cart item (the other one)
                await _shoppingCartService.DeleteShoppingCartItemAsync(otherCartItemWithSameParameters);
            }
        }
    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired("POScheckout")]
    public virtual async Task<IActionResult> StartCheckout(IFormCollection form)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (customer == null)
            return RedirectToAction("Edit", new { id = customer.Id });

        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        if (!cart.Any())
            _notificationService.ErrorNotification("Your cart is empty");

        if (cart.Count() > 0)
        {
            var paymentMethod = await _apolloPOSService.GetDefaultPaymentMethodAsync(customer);

            string selectPaymentMethod = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.PaymentMethod");
            if (paymentMethod == null || paymentMethod.Equals(selectPaymentMethod))
            {
                return RedirectToAction("Edit", new { id = customer.Id, paymentMethodRequired = true });
            }

            await _apolloPOSService.SavePaymentMethodAsync(customer, paymentMethod);

            var shippingMethod = await _apolloPOSService.GetDefaultShippingMethodAsync(customer);
            string selectShippingMethod = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.ShippingMethod");
            if (shippingMethod == null || shippingMethod.Equals(selectShippingMethod))
            {
                return RedirectToAction("Edit", new { id = customer.Id, shippingMethodRequired = true });
            }

            var shippingMethodOption = await _apolloPOSService.GetDefaultShippingMethodOptionAsync(customer);

            string selectShippingMethodOption = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.ShippingMethodOption");

            if (shippingMethodOption == null || shippingMethodOption.Equals(selectShippingMethodOption))
            {
                return RedirectToAction("Edit", new { id = customer.Id, shippingMethodOptionRequired = true });
            }

            if (shippingMethod != null && shippingMethod.Contains("Pickup"))
            {
                await _apolloPOSService.SaveShippingOptionAsync(cart, customer); // Clear shipping option 
                await _apolloPOSService.SavePickupOptionAsync(customer, shippingMethodOption.Name);
            }
            else
            {
                await _apolloPOSService.SavePickupOptionAsync(customer); // Clear pickup point
                await _apolloPOSService.SaveShippingOptionAsync(cart, customer, shippingMethodOption.Name);
            }

            //parse and save checkout attributes
            await ParseAndSaveCheckoutAttributesAsync(cart, form);

            //validate attributes
            var checkoutAttributes = await _genericAttributeService.GetAttributeAsync<string>(customer,
                NopCustomerDefaults.CheckoutAttributes, store.Id);
            var checkoutAttributeWarnings = await _shoppingCartService.GetShoppingCartWarningsAsync(cart, checkoutAttributes, true);
            if (checkoutAttributeWarnings.Any())
            {
                //something wrong, redisplay the page with warnings
                var model = new POSShoppingCartModel();
                model.ShoppingCartModel = await _memberModelFactory.PrepareShoppingCartModelAsync(customer, model.ShoppingCartModel, cart, validateCheckoutAttributes: true);
                return RedirectToAction("Edit", new { id = customer.Id });
            }

            var processPaymentRequest = new ProcessPaymentRequest();
            processPaymentRequest.StoreId = store.Id;
            processPaymentRequest.CustomerId = customer.Id;
            processPaymentRequest.PaymentMethodSystemName = await _genericAttributeService.GetAttributeAsync<string>(customer,
                NopCustomerDefaults.SelectedPaymentMethodAttribute, store.Id);

            var placeOrderResult = await _posOrderWorkflowService.CreatePendingOrderAsync(processPaymentRequest);
            if (!placeOrderResult.Success || placeOrderResult.PlacedOrder is null)
            {
                foreach (var error in placeOrderResult.Errors)
                    _notificationService.ErrorNotification(error);

                return RedirectToAction("Edit", new { id = customer.Id });
            }

            return RedirectToAction("Edit", new { id = customer.Id, orderId = placeOrderResult.PlacedOrder.Id });

        }

        return RedirectToAction("Edit", new { id = customer.Id });
    }

    [HttpPost]
    public virtual async Task<IActionResult> Payment(IFormCollection form, string orderId)
    {
        int customerId = int.TryParse(form["Customer.Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        int orderIdInt = int.TryParse(orderId, out int id2) ? id2 : 0;
        var order = await _orderService.GetOrderByIdAsync(orderIdInt);

        try
        {
            //validation
            if (_orderSettings.CheckoutDisabled)
                throw new Exception(await _localizationService.GetResourceAsync("Checkout.Disabled"));

            if (order == null)
                return RedirectToAction("Edit", new { id = customer.Id });

            var store = await _storeContext.GetCurrentStoreAsync();
            //var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

            //if (!cart.Any())
            //    throw new Exception("Your cart is empty");

            var paymentMethodSystemName = await _genericAttributeService.GetAttributeAsync<string>(customer,
                ApolloPOSDefaults.SelectedPaymentMethod, store.Id); // ToDo
            var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(paymentMethodSystemName, customer, store.Id)
                                ?? throw new Exception("Payment method is not selected");

            var warnings = await paymentMethod.ValidatePaymentFormAsync(form);
            foreach (var warning in warnings)
                ModelState.AddModelError("", warning);
            if (ModelState.IsValid)
            {
                //get payment info
                var paymentInfo = await paymentMethod.GetPaymentInfoAsync(form);
                ////set previous order GUID (if exists)
                //await _paymentService.GenerateOrderGuidAsync(paymentInfo);
                paymentInfo.OrderGuid = order.OrderGuid;
                paymentInfo.StoreId = store.Id;
                paymentInfo.CustomerId = customer.Id;
                paymentInfo.PaymentMethodSystemName = await _genericAttributeService.GetAttributeAsync<string>(customer,
                    NopCustomerDefaults.SelectedPaymentMethodAttribute, store.Id);
                paymentInfo.CustomerId = order.CustomerId;
                paymentInfo.OrderTotal = order.OrderTotal;

                //session save
                await HttpContext.Session.SetAsync("OrderPaymentInfo", paymentInfo);

                // execute payment info logic

                var placeOrderResult = await _posOrderWorkflowService.ApplyPaymentAsync(paymentInfo);

                if (placeOrderResult.Success)
                {
                    await HttpContext.Session.SetAsync<ProcessPaymentRequest>("OrderPaymentInfo", null);
                    var postProcessPaymentRequest = new PostProcessPaymentRequest
                    {
                        Order = placeOrderResult.PlacedOrder
                    };

                    await _paymentService.PostProcessPaymentAsync(postProcessPaymentRequest);

                    //await RestartCheckout(form, true);

                    // reset payment method
                    await _genericAttributeService.SaveAttributeAsync<string>(customer, ApolloPOSDefaults.SelectedPaymentMethod, null, store.Id);
                    _notificationService.SuccessNotification("Payment was successful");

                    // delete temp cart

                    var currentCustomer = await _workContext.GetCurrentCustomerAsync();
                    await _shoppingCartService.ClearShoppingCartAsync(currentCustomer, store.Id);

                    return Json(new
                    {
                        success = true,
                        redirect = $"{_webHelper.GetStoreLocation()}Admin/Member/Edit/{customerId}"
                    });
                }
                else
                {
                    foreach (var error in placeOrderResult.Errors)
                    {
                        _notificationService.ErrorNotification(error);
                    }

                    return Json(new
                    {
                        success = false,
                        redirect = $"{_webHelper.GetStoreLocation()}Admin/Member/Edit/{customerId}"
                    });
                }

                return RedirectToAction("Edit", new { id = customer.Id, orderId = order.Id });
            }
            //If we got this far, something failed, redisplay form
            var paymentInfoModel = await _checkoutModelFactory.PreparePaymentInfoModelAsync(paymentMethod);
            return (Json(new
            {
                update_section = new UpdateSectionJsonModel
                {
                    name = "payment-info",
                    html = await RenderPartialViewToStringAsync("~/Plugins/SSI.Apollo.POS/Views/Checkout/OpcPaymentInfo.cshtml", paymentInfoModel)
                }
            }));
        }
        catch (Exception exc)
        {
            await _logger.WarningAsync(exc.Message, exc, customer);
            _notificationService.ErrorNotification(exc.Message);
            return (Json(new { error = 1, message = exc.Message }));
        }
    }

    public async Task<IActionResult> MakePaymentFunction(int id)
    {
        //try to get an order with the specified id
        var order = await _orderService.GetOrderByIdAsync(id);
        if (order == null)
            throw new ArgumentException("Order not found");

        var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
        if (customer == null)
            throw new ArgumentException("Customer not found");

        if (order.PaymentStatus == PaymentStatus.Paid) //ToDo: Add setting
        {
            await _genericAttributeService.SaveAttributeAsync<string>(customer, NopCustomerDefaults.SelectedPaymentMethodAttribute, null, order.StoreId);

            var error = await _localizationService.GetResourceAsync("Plugins.Shipping.Manager.Sales.Fields.Ispay");
            _notificationService.ErrorNotification(error);

            return RedirectToAction("Edit", new { id = customer.Id });
        }

        var paymentMethod = await _apolloPOSService.GetDefaultPaymentMethodAsync(customer);
        var selectPaymentMethod = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.PaymentMethod");
        if (string.IsNullOrWhiteSpace(paymentMethod) ||
            paymentMethod == "0" ||
            paymentMethod.Equals(selectPaymentMethod, StringComparison.Ordinal))
        {
            return RedirectToAction("Edit", new { id = customer.Id, paymentMethodRequired = true });
        }

        await _genericAttributeService.SaveAttributeAsync<string>(customer, NopCustomerDefaults.SelectedPaymentMethodAttribute,
            paymentMethod, order.StoreId);

        return RedirectToAction("Edit", new { id = customer.Id, orderId = order.Id });

    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired("POSrestart")]
    public virtual async Task<IActionResult> RestartCheckout(IFormCollection form, bool resetCart = true)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (customer == null)
            return RedirectToAction("List");

        if (resetCart)
        {
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            if (cart.Count() > 0)
                await _shoppingCartService.ClearShoppingCartAsync(customer, store.Id);

            await _genericAttributeService.SaveAttributeAsync<string>(customer, ApolloPOSDefaults.SelectedPaymentMethod, null, store.Id);
            await _genericAttributeService.SaveAttributeAsync<string>(customer, ApolloPOSDefaults.SelectedShippingMethod, null, store.Id);
            await _genericAttributeService.SaveAttributeAsync<ShippingOption>(customer, ApolloPOSDefaults.SelectedShippingMethodOption, null, store.Id);
        }

        await _genericAttributeService.SaveAttributeAsync<string>(customer, ApolloPOSDefaults.SelectedShoppingCartCategoryId, null, store.Id);
        await _genericAttributeService.SaveAttributeAsync<string>(customer, ApolloPOSDefaults.SelectedShoppingCartProductId, null, store.Id);
        await _genericAttributeService.SaveAttributeAsync<string>(customer, ApolloPOSDefaults.SelectedShoppingCartProductVariantId, null, store.Id);

        // ToDo: Do the checkout 
        return RedirectToAction("Edit", new { id = customer.Id });
    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired("POSfunction")]
    public virtual async Task<IActionResult> Function(IFormCollection form)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Customers.CUSTOMERS_IMPERSONATION))
            return AccessDeniedView();

        var store = await _storeContext.GetCurrentStoreAsync();
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (customer == null)
            return RedirectToAction("List");

        if (!customer.Active)
        {
            _notificationService.WarningNotification(
                await _localizationService.GetResourceAsync("Admin.Customers.Customers.Impersonate.Inactive"));
            return RedirectToAction("Edit", customer.Id);
        }

        //ensure that a non-admin user cannot impersonate as an administrator
        //otherwise, that user can simply impersonate as an administrator and gain additional administrative privileges
        var currentCustomer = await _workContext.GetCurrentCustomerAsync();
        if (!await _customerService.IsAdminAsync(currentCustomer) && await _customerService.IsAdminAsync(customer))
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Customers.Customers.NonAdminNotImpersonateAsAdminError"));
            return RedirectToAction("Edit", customer.Id);
        }

        //activity log
        await _customerActivityService.InsertActivityAsync("Impersonation.Started",
            string.Format(await _localizationService.GetResourceAsync("ActivityLog.Impersonation.Started.StoreOwner"), customer.Email, customer.Id), customer);
        await _customerActivityService.InsertActivityAsync(customer, "Impersonation.Started",
            string.Format(await _localizationService.GetResourceAsync("ActivityLog.Impersonation.Started.Customer"), currentCustomer.Email, currentCustomer.Id), currentCustomer);

        //ensure login is not required
        customer.RequireReLogin = false;
        await _customerService.UpdateCustomerAsync(customer);
        await _genericAttributeService.SaveAttributeAsync<int?>(currentCustomer, NopCustomerDefaults.ImpersonatedCustomerIdAttribute, customer.Id);

        return RedirectToAction("Index", "Home", new { area = string.Empty });
    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired("POSapplydiscountcouponcode")]
    public virtual async Task<IActionResult> ApplyDiscountCoupon(string discountcouponcode, IFormCollection form)
    {
        //trim
        if (discountcouponcode != null)
            discountcouponcode = discountcouponcode.Trim();

        //cart
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (customer == null)
            return RedirectToAction("List");
        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        //parse and save checkout attributes
        await ParseAndSaveCheckoutAttributesAsync(cart, form);

        var model = new POSShoppingCartModel();
        if (!string.IsNullOrWhiteSpace(discountcouponcode))
        {
            //we find even hidden records here. this way we can display a user-friendly message if it's expired
            var discounts = (await _discountService.GetAllDiscountsAsync(couponCode: discountcouponcode, showHidden: true))
                .Where(d => d.RequiresCouponCode)
                .ToList();
            if (discounts.Any())
            {
                var userErrors = new List<string>();
                var anyValidDiscount = await discounts.AnyAwaitAsync(async discount =>
                {
                    var validationResult = await _discountService.ValidateDiscountAsync(discount, customer, [discountcouponcode]);
                    userErrors.AddRange(validationResult.Errors);

                    return validationResult.IsValid;
                });

                if (anyValidDiscount)
                {
                    //valid
                    await _customerService.ApplyDiscountCouponCodeAsync(customer, discountcouponcode);
                    model.ShoppingCartModel.DiscountBox.Messages.Add(await _localizationService.GetResourceAsync("ShoppingCart.DiscountCouponCode.Applied"));
                    model.ShoppingCartModel.DiscountBox.IsApplied = true;
                }
                else
                {
                    if (userErrors.Any())
                        //some user errors
                        model.ShoppingCartModel.DiscountBox.Messages = userErrors;
                    else
                        //general error text
                        model.ShoppingCartModel.DiscountBox.Messages.Add(await _localizationService.GetResourceAsync("ShoppingCart.DiscountCouponCode.WrongDiscount"));
                }
            }
            else
                //discount cannot be found
                model.ShoppingCartModel.DiscountBox.Messages.Add(await _localizationService.GetResourceAsync("ShoppingCart.DiscountCouponCode.CannotBeFound"));
        }
        else
            //empty coupon code
            model.ShoppingCartModel.DiscountBox.Messages.Add(await _localizationService.GetResourceAsync("ShoppingCart.DiscountCouponCode.Empty"));

        model.ShoppingCartModel = await _memberModelFactory.PrepareShoppingCartModelAsync(customer, model.ShoppingCartModel, cart);

        return RedirectToAction("Edit", new { id = customer.Id });
    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired("POSapplygiftcardcouponcode")]
    public virtual async Task<IActionResult> ApplyGiftCard(string giftcardcouponcode, IFormCollection form)
    {
        //trim
        if (giftcardcouponcode != null)
            giftcardcouponcode = giftcardcouponcode.Trim();

        //cart
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (customer == null)
            return RedirectToAction("List");
        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        //parse and save checkout attributes
        await ParseAndSaveCheckoutAttributesAsync(cart, form);

        var model = new POSShoppingCartModel();
        if (!await _shoppingCartService.ShoppingCartIsRecurringAsync(cart))
        {
            if (!string.IsNullOrWhiteSpace(giftcardcouponcode))
            {
                var giftCard = (await _giftCardService.GetAllGiftCardsAsync(giftCardCouponCode: giftcardcouponcode)).FirstOrDefault();
                var isGiftCardValid = giftCard != null && await _giftCardService.IsGiftCardValidAsync(giftCard);
                if (isGiftCardValid)
                {
                    await _customerService.ApplyGiftCardCouponCodeAsync(customer, giftcardcouponcode);
                    model.ShoppingCartModel.GiftCardBox.Message = await _localizationService.GetResourceAsync("ShoppingCart.GiftCardCouponCode.Applied");
                    model.ShoppingCartModel.GiftCardBox.IsApplied = true;
                }
                else
                {
                    model.ShoppingCartModel.GiftCardBox.Message = await _localizationService.GetResourceAsync("ShoppingCart.GiftCardCouponCode.WrongGiftCard");
                    model.ShoppingCartModel.GiftCardBox.IsApplied = false;
                }
            }
            else
            {
                model.ShoppingCartModel.GiftCardBox.Message = await _localizationService.GetResourceAsync("ShoppingCart.GiftCardCouponCode.WrongGiftCard");
                model.ShoppingCartModel.GiftCardBox.IsApplied = false;
            }
        }
        else
        {
            model.ShoppingCartModel.GiftCardBox.Message = await _localizationService.GetResourceAsync("ShoppingCart.GiftCardCouponCode.DontWorkWithAutoshipProducts");
            model.ShoppingCartModel.GiftCardBox.IsApplied = false;
        }

        model.ShoppingCartModel = await _memberModelFactory.PrepareShoppingCartModelAsync(customer, model.ShoppingCartModel, cart);

        return RedirectToAction("Edit", new { id = customer.Id });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public virtual async Task<IActionResult> GetEstimateShipping(EstimateShippingModel model, IFormCollection form)
    {
        if (model == null)
            model = new EstimateShippingModel();

        var errors = new List<string>();

        if (!_shippingSettings.EstimateShippingCityNameEnabled && string.IsNullOrEmpty(model.ZipPostalCode))
            errors.Add(await _localizationService.GetResourceAsync("Shipping.EstimateShipping.ZipPostalCode.Required"));

        if (_shippingSettings.EstimateShippingCityNameEnabled && string.IsNullOrEmpty(model.City))
            errors.Add(await _localizationService.GetResourceAsync("Shipping.EstimateShipping.City.Required"));

        if (model.CountryId == null || model.CountryId == 0)
            errors.Add(await _localizationService.GetResourceAsync("Shipping.EstimateShipping.Country.Required"));

        if (errors.Count > 0)
            return Json(new
            {
                Success = false,
                Errors = errors
            });

        var store = await _storeContext.GetCurrentStoreAsync();
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        //parse and save checkout attributes
        await ParseAndSaveCheckoutAttributesAsync(cart, form);

        var result = await _memberModelFactory.PrepareEstimateShippingResultModelAsync(cart, model, true);

        return Json(result);
    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired(FormValueRequirement.StartsWith, "POSremovediscount-")]
    public virtual async Task<IActionResult> RemoveDiscountCoupon(IFormCollection form)
    {
        var model = new POSShoppingCartModel();

        //get discount identifier
        var discountId = 0;
        foreach (var formValue in form.Keys)
            if (formValue.StartsWith("POSremovediscount-", StringComparison.InvariantCultureIgnoreCase))
                discountId = Convert.ToInt32(formValue["POSremovediscount-".Length..]);
        var discount = await _discountService.GetDiscountByIdAsync(discountId);
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (discount != null)
            await _customerService.RemoveDiscountCouponCodeAsync(customer, discount.CouponCode);

        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        model.ShoppingCartModel = await _memberModelFactory.PrepareShoppingCartModelAsync(customer, model.ShoppingCartModel, cart);

        return RedirectToAction("Edit", new { id = customer.Id });
    }

    [HttpPost, ActionName("Edit")]
    [FormValueRequired(FormValueRequirement.StartsWith, "POSremovegiftcard-")]
    public virtual async Task<IActionResult> RemoveGiftCardCode(IFormCollection form)
    {
        var model = new POSShoppingCartModel();

        //get gift card identifier
        var giftCardId = 0;
        foreach (var formValue in form.Keys)
            if (formValue.StartsWith("POSremovegiftcard-", StringComparison.InvariantCultureIgnoreCase))
                giftCardId = Convert.ToInt32(formValue["POSremovegiftcard-".Length..]);
        var gc = await _giftCardService.GetGiftCardByIdAsync(giftCardId);
        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;
        var customer = await _customerService.GetCustomerByIdAsync(customerId);
        if (gc != null)
            await _customerService.RemoveGiftCardCouponCodeAsync(customer, gc.GiftCardCouponCode);

        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

        model.ShoppingCartModel = await _memberModelFactory.PrepareShoppingCartModelAsync(customer, model.ShoppingCartModel, cart);

        return RedirectToAction("Edit", new { id = customer.Id });
    }

    [HttpPost]
    public virtual async Task<IActionResult> SelectShippingOption([FromQuery] string name, [FromQuery] EstimateShippingModel model, IFormCollection form)
    {
        if (model == null)
            model = new EstimateShippingModel();

        var errors = new List<string>();
        if (string.IsNullOrEmpty(model.ZipPostalCode) && !_shippingSettings.EstimateShippingCityNameEnabled)
            errors.Add(await _localizationService.GetResourceAsync("Shipping.EstimateShipping.ZipPostalCode.Required"));

        if (model.CountryId == null || model.CountryId == 0)
            errors.Add(await _localizationService.GetResourceAsync("Shipping.EstimateShipping.Country.Required"));

        if (errors.Count > 0)
            return Json(new
            {
                success = false,
                errors = errors
            });

        int customerId = int.TryParse(form["Id"], out int id) ? id : 0;

        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        var store = await _storeContext.GetCurrentStoreAsync();
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        //parse and save checkout attributes
        await ParseAndSaveCheckoutAttributesAsync(cart, form);

        var shippingOptions = new List<ShippingOption>();
        ShippingOption? selectedShippingOption = null;

        if (!string.IsNullOrWhiteSpace(name))
        {
            //find shipping options
            //performance optimization. try cache first
            shippingOptions = await _genericAttributeService.GetAttributeAsync<List<ShippingOption>>(customer,
                NopCustomerDefaults.OfferedShippingOptionsAttribute, store.Id);

            if (shippingOptions == null || !shippingOptions.Any())
            {
                var address = new Address
                {
                    CountryId = model.CountryId,
                    StateProvinceId = model.StateProvinceId,
                    ZipPostalCode = model.ZipPostalCode,
                };

                //not found? let's load them using shipping service
                var getShippingOptionResponse = await _shippingService.GetShippingOptionsAsync(cart, address,
                    customer, storeId: store.Id);

                if (getShippingOptionResponse.Success)
                    shippingOptions = getShippingOptionResponse.ShippingOptions.ToList();
                else
                    foreach (var error in getShippingOptionResponse.Errors)
                        errors.Add(error);
            }
        }

        if (shippingOptions == null || !shippingOptions.Any())
            errors.Add(await _localizationService.GetResourceAsync("Shipping.EstimateShippingPopUp.ShippingOption.NotFound"));
        else
        {
            var foundShippingOption = shippingOptions.Find(so => !string.IsNullOrEmpty(so.Name) && so.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase));
            selectedShippingOption = foundShippingOption ?? new ShippingOption();

            if (selectedShippingOption == null)
                errors.Add(await _localizationService.GetResourceAsync("Shipping.EstimateShippingPopUp.ShippingOption.IsNotFound"));
        }

        if (errors.Count > 0)
            return Json(new
            {
                success = false,
                errors = errors
            });

        //reset pickup point
        await _genericAttributeService.SaveAttributeAsync<PickupPoint>(customer,
            NopCustomerDefaults.SelectedPickupPointAttribute, null, store.Id);

        //cache shipping option
        await _genericAttributeService.SaveAttributeAsync(customer,
            NopCustomerDefaults.SelectedShippingOptionAttribute, selectedShippingOption, store.Id);

        var overriddenModel = new POSShoppingCartModel();
        overriddenModel.Customer = customer;
        overriddenModel.ShoppingCartModel = await _memberModelFactory.PrepareShoppingCartModelAsync(customer, overriddenModel.ShoppingCartModel, cart);

        var orderTotalsSectionHtml = await RenderViewComponentToStringAsync(typeof(AdminOrderTotalsViewComponent), new { isEditable = true, overriddenModel });

        return Json(new
        {
            success = true,
            ordertotalssectionhtml = orderTotalsSectionHtml
        });

    }

    #endregion

}
