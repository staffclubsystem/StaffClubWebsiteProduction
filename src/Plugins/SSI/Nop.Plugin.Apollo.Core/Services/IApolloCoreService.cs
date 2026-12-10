using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Vendors;
using Nop.Services.Payments;
using Nop.Web.Models.ShoppingCart;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.Core.Services;

public partial interface IApolloCoreService
{

    #region Utility

    Task<bool> IsStoreTheme(string theme, string defaultValue = "DefaultClean");

    Task<string> GetStoreTheme(string defaultValue = "DefaultClean");

    Task<string> GetSupportedStoreTheme(string defaultValue = "DefaultClean");

    Task<string> GetRentalDescriptionAsync(OrderItem orderItem);

    Task<string> GetCustomerFullNameAsync();

    Task<string> GetCustomerFirstNameAsync();

    Task<string> GetCustomerLastNameAsync();

    Task<string> GetCustomerEmailDetailsAsync(OrderItem orderItem);

    Task<string> GetCustomerFullNameDetailsAsync(OrderItem orderItem);

    /// <summary>
    /// Get full name
    /// </summary>
    /// <param name="order">Order</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer full name
    /// </returns>
    Task<string> GetCustomerFullNameAsync(Order order);

    /// <summary>
    /// Check if multiple booking attributes are required
    /// </summary>
    /// <returns>
    /// bool true if they are used
    /// </returns>
    public bool UseBookingAttributesCheck();

    /// <summary>
    /// Prepare default item
    /// </summary>
    /// <param name="items">Available items</param>
    /// <param name="withSpecialDefaultItem">Whether to insert the first special item for the default value</param>
    /// <param name="defaultItemText">Default item text; pass null to use "All" text</param>
    /// <returns>A task that represents the asynchronous operation</returns> 
    Task PrepareDefaultItemAsync(IList<SelectListItem> items, bool withSpecialDefaultItem, string? defaultItemText = null);

    /// <summary>
    /// Prepare file name with date extension 
    /// </summary>
    /// <param name="fileDownloadName">File name</param>
    /// <param name="contentType">Mime contentType</param>/// 
    /// <returns>Report name</returns> 
    public string SaveFileDateExtension(string fileDownloadName, string contentType);

    /// <summary>
    /// Gets the hidden product attribute id list 
    /// </summary>
    /// <returns>List of ids</returns> 
    public Task<string> GetHiddenProductAttributeIds();

    /// <summary>
    /// Sets the hidden product attribute id list 
    /// </summary>
    /// <param name="productAttributeIds">Product attribute ids</param>
    /// <param name="overrideForStore">override flag</param>
    /// <returns>List of ids</returns> 
    public Task SetHiddenProductAttributeIds(string productAttributeIds);

    public Task<decimal> ConvertCostToCurrentStoreCurrency(decimal total = 0);

    #endregion

    #region Language Resources

    /// <summary>
    /// Export language resources to XML
    /// </summary>
    /// <param name="language">Language</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the result in XML format
    /// </returns>
    Task<string> ExportResourcesToXmlAsync(Language language, string resourceNamePrefix = "Plugin.Apollo.Core");

    #endregion

    #region Date Time Functions

    Task<string> GetLocalisedDisplayTimeFormatAsync();

    Task<string> GetLocalisedShortDateFormatAsync();

    Task<string> GetLocalisedDisplayShortDateFormatAsync();

    Task<string> GetLocalisedLongDateFormatAsync();

    Task<string> GetLocalisedDisplayLongDateFormatAsync();

    Task<string> GetLocalisedDateTimeAsync(DateTime datetime, Language lang, bool full = false);

    Task<string> GetProductLanguageLocaleAsync();

    Task<string> GetLocalisedTimeAsync(DateTime datetime, Language lang, bool full = false);

    Task<string> GetLocalisedDateAsync(DateTime datetime, Language lang);

    Task<string> GetTimeAsync(DateTime datetime, Language lang);

    Task<(DateTime? startDate, DateTime? endDate, int productType, int optionType)> ParseSearchDates(IFormCollection form);

    #endregion

    #region Methods

    Task<bool> AccessAuthorizeAsync(CoreSystemHelper.AccessMode requestedAccess, bool hasKey = true);

    Task<bool> AuthorizeAsync(CoreSystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "");

    /// <summary>
    /// Place log in system log
    /// </summary>
    Task ApolloLogAsync(LogLevel logLevel, string shortMessage, string fullMessage = "", Customer? customer = null);

    Task<string> CheckIfProductBookedAsync(IList<ShoppingCartItem> cart, int bookedProductId);

    Task<int> GetApolloSystemProductAsync(int productId);

    Task<int> GetApolloGetOptionBookingProductAsync(int productId);

    Task<bool> IsApolloEditableProductAsync(int productId);

    Task<bool> IsApolloSystemProductAsync(int productId);

    Task<bool> IsApolloProductAsync(int productId);

    public bool IsApolloProduct(Product product);

    public bool IsAccommodation(Product product);

    Task<bool> IsAccommodationAsync(int productId);

    public bool IsAccommodationOptions(Product product);

    Task<bool> IsAccommodationOptionsAsync(int productId);

    public bool IsReservationSite(Product product);

    Task<bool> IsReservationSiteAsync(int productId);

    Task<bool> DisplayAccommodationOptionsAsync(int groupProductId, int variantProductId);

    public bool IsAppointment(Product product);

    Task<bool> IsAppointmentAsync(int productId);

    public bool IsAppointmentEvent(Product product);

    Task<bool> IsAppointmentEventAsync(int productId);

    public bool IsOptionBooking(Product product);

    Task<bool> IsOptionBookingAsync(int productId);

    public bool IsBooking(Product product);

    Task<bool> IsBookingAsync(int productId);

    public bool IsRental(Product product);

    Task<bool> IsRentalAsync(int productId);

    public bool IsCalendarRental(Product product);

    Task<bool> IsCalendarRentalAsync(int productId);

    public bool IsInformation(Product product);

    Task<bool> IsInformationAsync(int productId);

    bool IsEventTicket(Product product);

    Task<bool> IsEventTicketAsync(int productId);

    Task<bool> IsEventTicketOrderAsync(IList<Order> orders);

    Task<bool> IsEventTicketOrderAsync(Order order);

    bool IsGeneralEvent(Product product);

    Task<bool> IsGeneralEventAsync(int productId);

    bool IsEVoucher(Product product);

    Task<bool> IsEVoucherAsync(int productId);

    Task<bool> IsEVoucherOrderAsync(IList<Order> orders);

    Task<bool> IsEVoucherOrderAsync(Order order);

    Task<bool> IsEVoucherOrderItemsAsync(IList<OrderItem> orderItems);

    bool IsRelatedProduct(int eventId);

    #endregion

    #region Family Events

    Task<bool> IsFamilyEventAsync(int productId);

    public bool IsFamilyEvent(Product product);

    #endregion

    #region Orders

    /// <summary>Generic attribute key for MYOB sync (legacy MYOBSyn).</summary>
    public const string OrderMyobSyncedAttribute = "Apollo.Order.MyobSynced";

    /// <summary>Generic attribute key for order approval (legacy IsApproved). Missing = approved.</summary>
    public const string OrderIsApprovedAttribute = "Apollo.Order.IsApproved";

    /// <summary>
    /// Payment method system names excluded from the Make Payment method picker.
    /// Maps legacy DEFERRED / PAYATEVENT / CASHTOCARETAKER keywords.
    /// </summary>
    public static readonly IReadOnlyList<string> MakePaymentExcludedSystemNames = new[]
    {
        "Payments.Deferred",
        "Payments.PayAtEvent",
        "Payments.CashToCaretaker",
    };

    /// <summary>
    /// Add order note
    /// </summary>
    /// <param name="order">Order</param>
    /// <param name="note">Note text</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    Task AddOrderNoteAsync(Order order, string note);

    Task<List<Order>> GetAllRecentOrders(int numberOfDays = 0);

    /// <summary>
    /// True when customer has a non-deleted unpaid order created within the last <paramref name="withinDays"/> (UTC).
    /// </summary>
    Task<bool> HasOutstandingUnpaidOrdersAsync(Customer customer, int withinDays = 1);

    /// <summary>
    /// Non-deleted customer orders created within the last <paramref name="withinDays"/> (UTC).
    /// </summary>
    Task<IList<Order>> GetCustomerRecentOrdersAsync(Customer customer, int withinDays = 1);

    /// <summary>
    /// True when <see cref="OrderIsApprovedAttribute"/> is set on the order.
    /// </summary>
    Task<bool> IsOrderApprovedAsync(Order order);

    /// <summary>
    /// True when <see cref="OrderIsApprovedAttribute"/> is set on the order.
    /// </summary>
    Task<bool> IsOrderApprovedAsync(int orderId);

    /// <summary>
    /// True when <see cref="OrderMyobSyncedAttribute"/> is set on the order.
    /// </summary>
    Task<bool> IsOrderMyobSyncedAsync(Order order);

    /// <summary>
    /// Storefront cancel gate: Paid/Cancelled plus MyobSynced check.
    /// </summary>
    Task<bool> CanCustomerCancelOrderAsync(Order order);

    /// <summary>
    /// Storefront Make Payment gate: Nop CanMarkOrderAsPaid + not MyobSynced + IsApproved (missing GA = approved).
    /// </summary>
    Task<bool> CanCustomerMakePaymentAsync(Order order);

    /// <summary>
    /// Process deferred payment on an existing order: run ProcessPaymentAsync with the supplied request,
    /// update the order's payment method and transaction fields, then call MarkOrderAsPaidAsync /
    /// CheckOrderStatusAsync to trigger paid side-effects.
    /// Returns an error string or empty string on success (mirrors legacy MakeDeferredPayment).
    /// </summary>
    Task<string> MakeDeferredPaymentAsync(Order order, ProcessPaymentRequest processPaymentRequest);

    #endregion

    #region Order Status

    /// <summary>
    /// Get custom order status
    /// </summary>
    /// <param name="order">Order</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    Task<string> GetCustomOrderStatusAsync(int status);

    /// <summary>
    /// Checks order status
    /// </summary>
    /// <param name="order">Order</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    Task CheckOrderStatusAsync(Order order, bool direction);

    /// <summary>
    /// Sets an order status
    /// </summary>
    /// <param name="order">Order</param>
    /// <param name="os">New order status</param>
    /// <param name="notifyCustomer">True to notify customer</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    Task SetOrderStatusAsync(Order order, CustomOrderStatus os, bool notifyCustomer);

    #endregion

    #region Order Workflow

    Task<bool> IsOrderWorkflowAsync(int productId);

    public bool IsOrderWorkflow(Product product);

    Task<bool> IsOrderWorkflowAsync(IList<ShoppingCartModel.ShoppingCartItemModel> items);

    Task<bool> IsOrderWorkflowCheckoutAttributeAsync(Nop.Core.Domain.Orders.CheckoutAttribute attribute);

    Task<List<Order>> GetAllAccommodationReminderOrders(int numberOfDays = 0);

    #endregion

    #region Product Routines

    /// <summary>
    /// Gets the short description of a product
    /// </summary>
    /// <param name="productId">Product identifier</param>
    /// <returns>Short description</returns>
    Task<string> GetProductShortDescriptionAsync(int productId);

    /// <summary>
    /// Gets all products for type, vendor and status
    /// </summary>
    /// <returns>Products</returns>
    public IList<Product> GetAllProducts(int productType = 0, int vendorId = 0, int categoryId = 0, bool showHidden = false);

    /// <summary>
    /// Gets all products for type, vendor and status
    /// </summary>
    /// <returns>Products</returns>
    public IList<Product> GetAllProductVariants(int productType = 0, int vendorId = 0, int productId = 0, bool showHidden = false);

    /// <summary>
    /// Gets all group products for type 
    /// </summary>
    /// <returns>Products</returns>
    public IList<Product> GetAllGroupProducts(CoreSystemHelper.SystemMode productTypeId, CoreSystemHelper.RecordType recordTypeId = 0, int vendorId = 0);

    /// <summary>
    /// Gets all associated products for type 
    /// </summary>
    /// <returns>Products</returns>
    public IList<Product> GetAllAssociatedProducts(CoreSystemHelper.SystemMode productTypeId, CoreSystemHelper.RecordType recordTypeId = 0, int vendorId = 0);

    /// <summary>
    /// Gets all associated products for type 
    /// </summary>
    /// <returns>Products</returns>
    public IList<Product> GetAllApolloProducts(CoreSystemHelper.SystemMode type = 0, int vendorId = 0, ProductType productType = 0);

    Task<string> GetProductNameAsync(int productId);

    Task<string> GetProductBookingTypeAsync(int productTypeId, bool addDescription = false);

    Task<int> GetProductBookingTypeByIdAsync(string bookingType);

    Task<List<ProductAttribute>> GetAllProductBookingTypesAsync();

    /// <summary>
    /// Gets associated apollo products
    /// </summary>
    /// <param name="parentGroupedProductId">Parent product identifier (used with grouped products)</param>
    /// <param name="storeId">Store identifier; 0 to load all records</param>
    /// <param name="vendorId">Vendor identifier; 0 to load all records</param>
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the products
    /// </returns>
    Task<IList<Product>> GetAssociatedApolloProductsAsync(int parentGroupedProductId,
        int storeId = 0, int vendorId = 0, bool showHidden = false);

    #endregion

    #region Product Attributes

    Task<bool> GetProductBookingSelectedAsync(int productId);

    Task<(decimal, int)> GetProductNumberOfDaysPriceAsync(Product product);

    Task<int> GetProductNumberOfDaysCountAsync(int productId);

    #endregion

    #region Email Routines

    Task<string> GetProductEmailAttachmentAsync(int productId);

    Task<List<string>> GetProductEmailDistributionListAsync(int productId);

    #endregion

    #region Shopping Cart

    #endregion

    #region Price Methods

    public Task<decimal> GetProductPriceAsync(Product product);

    public Task<decimal> GetProductPriceAsync(int productId, decimal productPrice);

    public Task<decimal> GetProductPrimaryStoreCurrencyPriceAsync(Product product);

    public Task<decimal> GetProductPrimaryStoreCurrencyPriceAsync(int productId, decimal productPrice);

    #endregion

    #region Settings

    public T GetApolloSystemSetting<T>(string key);

    Task<IList<string>> GetAllAppointmentDaysAsync();

    IList<DateTime> GetAllAppointmentSettingDate();

    DateTime GetAppointmentSettingDate(int day);

    int GetAppointmentDay(DateTime date);

    Task<string> GetAppointmentDayNameAsync(DateTime date);

    Task<ProductDefaultSettings> GetProductDefaultSettings(Vendor? vendor = null, int storeScope = 0);
    Task SetProductDefaultSettings(ProductDefaultSettings updatedSettings, int storeScope = 0, Vendor? vendor = null);

    ProductSystemModeDefaultSettings GetProductDefaultSettings(CoreSystemHelper.SystemMode systemMode);

    Task<ProductTypeExtension> SetProductDefaultSettings(CoreSystemHelper.SystemMode systemMode,
        ProductSystemModeDefaultSettings productSystemModeDefaultSettings);

    #endregion

    #region Vendor Methods

    public Task<string> GetVendorABNAsync(Vendor vendor);

    #endregion

    #region Checkout Attributes

    public Task<bool> IsEventTicketsAsync(IList<ShoppingCartModel.ShoppingCartItemModel> items);

    public Task<bool> IsEventTicketsInCartAsync();

    public Task<bool> IsEventTicketsCheckoutAttributeAsync(ShoppingCartModel.CheckoutAttributeModel attribute);

    public bool IsEventTicketsCheckoutAttribute(Nop.Core.Domain.Orders.CheckoutAttribute attribute);

    #endregion

}
