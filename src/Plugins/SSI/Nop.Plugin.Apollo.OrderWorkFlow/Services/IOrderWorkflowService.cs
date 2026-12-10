using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Web.Models.ShoppingCart;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

public partial interface IOrderWorkflowService
{

    #region Custom properties

    #endregion

    #region Methods

    public Task<bool> AuthorizeAsync(CoreSystemHelper.AccessMode requestedAccess, string publicKey = null, string privateKey = null);

    public Task<OrderWorkflowAccessSettings> LoadSystemAccessAsync();

    /// <summary>
    /// Add order note
    /// </summary>
    /// <param name="order">Order</param>
    /// <param name="note">Note text</param>
    public Task AddOrderNoteAsync(Order order, string note);

    public Task<bool> IsOrderWorkflowAsync(IList<ShoppingCartModel.ShoppingCartItemModel> items);

    public Task<bool> IsZeroValueProductAsync(int productId);

    public Task<bool> IsZeroValueProduct(IList<ShoppingCartModel.ShoppingCartItemModel> items);

    public Task<bool> IsZeroValueProductInCart();

    public Task<bool> IsOrderWorkflowCheckoutAttribute(ShoppingCartModel.CheckoutAttributeModel attribute);

    public bool IsOrderWorkflowCheckoutAttribute(Nop.Core.Domain.Orders.CheckoutAttribute attribute);

    public Task<bool> IsOrderWorkflowZeroValueCheckoutAttribute(ShoppingCartModel.CheckoutAttributeModel attribute);

    public bool IsOrderWorkflowZeroValueCheckoutAttribute(Nop.Core.Domain.Orders.CheckoutAttribute attribute);

    public Task<string> GetCustomerEmailDetails(OrderItem orderItem);

    public Task<string> GetCustomerFullNameDetails(OrderItem orderItem);

    public Task<string> GetProductNameAsync(int productId);

    #region Date Time Formats

    public Task<string> GetLocalisedDisplayTimeFormatAsync();

    public Task<string> GetLocalisedShortDateFormatAsync();


    public Task<string> GetLocalisedDisplayShortDateFormatAsync();

    public Task<string> GetLocalisedLongDateFormatAsync();

    public Task<string> GetLocalisedDisplayLongDateFormatAsync();

    public Task<string> GetLocalisedDateTimeAsync(DateTime datetime, Language lang, bool full = false);

    public Task<string> GetProductCalendarLocaleAsync();

    #endregion

    /// <summary>
    /// Gets all group products for type 
    /// </summary>
    /// <returns>Products</returns>
    public IList<Product> GetAllGroupProducts(CoreSystemHelper.SystemMode productTypeId, CoreSystemHelper.RecordType recordtypeId = 0, int vendorId = 0);

    /// <summary>
    /// Gets all associated products for type 
    /// </summary>
    /// <returns>Products</returns>
    public IList<Product> GetAllAssociatedProducts(CoreSystemHelper.SystemMode productTypeId,
        CoreSystemHelper.RecordType recordTypeId = 0, int vendorId = 0);

    public IList<Product> GetAllAssociatedOrderWorkflowProducts();

    /// <summary>
    /// Gets all associated products for type 
    /// </summary>
    /// <returns>Products</returns>
    public IList<Product> GetAllOrderWorkflowProducts(CoreSystemHelper.SystemMode type = 0, ProductType productType = 0, int vendorId = 0);

    #endregion

    #region Workflow selection

    // Selection, filtering, paging, and current-stage validation are provided by
    // IWorkflowOrderItemSelectionService. Keeping them outside this legacy service
    // prevents each workflow stage from maintaining its own ID-array query pipeline.

    #endregion

    #region Order Update Status

    public Task<bool> CanMarkOrderAsApprovedAsync(Order order);

    public Task MarkOrderAsApprovedAsync(Order order);

    public bool CanMarkOrderReturnedToBeChecked(Order order);

    public Task MarkOrderReturnedToBeChecked(Order order);

    public bool CanMarkOrderAsProcessedAsync(Order order);

    public Task MarkOrderAsProcessedAsync(Order order);

    public bool CanMarkOrderReturnedToBeProcessedAsync(Order order);

    public Task MarkOrderReturnedToBeProcessedAsync(Order order);

    public bool CanMarkOrderAsInTransitAsync(Order order);

    public Task MarkOrderAsInTransitAsync(Order order);

    #endregion

    #region Shipping

    /// <summary>
    /// Create or upadete shipping
    /// </summary>
    /// <param name="orderNumber"></param>
    /// <param name="carrier"></param>
    /// <param name="service"></param>
    /// <param name="trackingNumber"></param>
    public Task CreateOrUpdateShippingAsync(int orderNumber, string carrier, string service, string trackingNumber);

    public Task<List<Warehouse>> GetOrderItemShippingDetailsAsync(OrderItem orderItem);

    public Task<bool> HasOrderShipmentAsync(Order order);

    #endregion
}
