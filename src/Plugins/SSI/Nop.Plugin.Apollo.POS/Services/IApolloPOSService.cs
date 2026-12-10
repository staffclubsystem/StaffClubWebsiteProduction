using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Services.Shipping;

using Nop.Plugin.Apollo.POS.Domain;

namespace Nop.Plugin.Apollo.POS.Services;

public partial interface IApolloPOSService
{

    #region Methods

    Task<bool> AuthorizeAsync(SystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "");

    /// <summary>
    /// Place log in system log
    /// </summary>
    Task ApolloLogAsync(LogLevel logLevel, string shortMessage, string fullMessage = "", Customer? customer = null);

    #endregion

    #region Members

    /// <summary>
    /// Gets all member roles
    /// </summary>
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer roles
    /// </returns>
    Task<IList<CustomerRole>> GetAllMemberRolesAsync(bool showHidden = false);

    #endregion

    #region System Mode

    /// <summary>
    /// Gets all system modes
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="availableSystemModes">available system modes as select list</param> 
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    Task<IList<SelectListItem>> GetAllSystemModesAsync(Customer customer,
         IList<SelectListItem>? availableSystemModes = null, bool showHidden = false);

    /// <summary>
    /// Gets the default system mode for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    Task<string> GetDefaultSystemModeAsync(Customer customer);

    #endregion

    #region Payment Methods

    /// <summary>
    /// Gets the list of all payment methods
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="availablePaymentMethods">available payment methods as select list</param> 
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list of payment methods
    /// </returns>
    Task<IList<SelectListItem>> GetAllPaymentMethodsAsync(Customer customer,
        IList<SelectListItem>? availablePaymentMethods = null, bool selectSaved = false, bool showHidden = false);

    /// <summary>
    /// Gets the default payment method for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    Task<string> GetDefaultPaymentMethodAsync(Customer customer);

    /// <summary>
    /// Saves the payment method
    /// </summary>
    /// <param name="customer">Load records allowed only to a specified customer; pass null to ignore ACL permissions</param>
    /// <param name="selectedPaymentMethod">The payment method</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// </returns>
    Task SavePaymentMethodAsync(Customer customer, string? selectedPaymentMethod = null);

    #endregion

    #region Shipping Methods

    /// <summary>
    /// Gets the list of shipping methods
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="availableShippingMethods">available shipping methods as select list</param> 
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list of shipping methods
    /// </returns>
    Task<IList<SelectListItem>> GetAllShippingMethodsAsync(Customer customer,
        IList<SelectListItem>? availableShippingMethods = null, bool showHidden = false);

    /// <summary>
    /// Gets the default shipping method for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    Task<string> GetDefaultShippingMethodAsync(Customer customer);

    /// <summary>
    /// Gets the list of shipping delivery methods
    /// </summary>
    /// <param name="customerId">Customer identifier</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    Task<IList<SelectListItem>> GetShippingMethodsListAsync(int customerId);

    /// <summary>
    /// Gets the list of shipping delivery method options
    /// </summary>
    /// <param name="customerId">Customer identifier</param>
    /// <param name="selectedShippingMethod">Selected shipping method</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    Task<List<string>> GetShippingMethodsOptionNamesAsync(int customerId, string selectedShippingMethod);

    Task<GetShippingOptionResponse> GetShippingOptionResponse(IList<ShoppingCartItem> cart, Address address, Customer customer);

    /// <summary>
    /// Gets the default shipping method option for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    Task<ShippingOption> GetDefaultShippingMethodOptionAsync(Customer customer);

    /// <summary>
    /// Saves the shipping option
    /// </summary>
    /// <param name="cart">Shopping cart</param>
    /// <param name="customer">Load records allowed only to a specified customer; pass null to ignore ACL permissions</param>
    /// <param name="shippingMethod">shipping method</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// </returns>
    Task SaveShippingOptionAsync(IList<ShoppingCartItem> cart, Customer customer, string? shippingMethod = null);

    #endregion

    #region Category

    /// <summary>
    /// Gets the default category selection for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    Task<int> GetSelectedShoppingCartCategoryId(Customer customer);

    Task SaveSelectedShoppingCartCategoryId(Customer customer, int categoryId = 0);

    #endregion

    #region Product

    /// <summary>
    /// Gets all products for type, vendor and status
    /// </summary>
    /// <returns>Products</returns>
    Task<IList<Product>> GetAllProducts(int productType = 0, int vendorId = 0, int categoryId = 0, bool showHidden = false);

    /// <summary>
    /// Gets all product variants for type, vendor and status
    /// </summary>
    /// <returns>Products</returns>
    Task<IList<Product>> GetAllProductVariants(int productType = 0, int vendorId = 0, int productId = 0, bool showHidden = false);

    /// <summary>
    /// Gets the default product selection for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    Task<int> GetSelectedShoppingCartProductId(Customer customer);

    Task SaveSelectedShoppingCartProductId(Customer customer, int productId = 0);

    /// <summary>
    /// Gets the default product variant selection for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    Task<int> GetSelectedShoppingCartProductVariantId(Customer customer);

    Task SaveSelectedShoppingCartProductVariantId(Customer customer, int productVariantId = 0);

    #endregion

    #region Pickup Points

    /// <summary>
    /// Gets the list of pickup points for a store 
    /// </summary>
    /// <param name="storeId">Store identifier</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    List<StorePickupPoint> GetAllStorePickupPoints(int storeId = 0);

    /// <summary>
    /// Saves the pickup option
    /// </summary>
    /// <param name="customer">Load records allowed only to a specified customer; pass null to ignore ACL permissions</param>
    /// <param name="pickupPoint">The pickup option</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// </returns>
    Task SavePickupOptionAsync(Customer customer, string? selectedPickupPoint = null);

    #endregion

}