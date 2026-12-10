using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;
using Nop.Web.Areas.Admin.Models.Customers;
using Nop.Web.Framework.Models;
using Nop.Web.Models.ShoppingCart;

using Nop.Plugin.Apollo.POS.Models;

namespace Nop.Plugin.Apollo.POS.Factories;

/// <summary>
/// Represents the member model factory
/// </summary>
public partial interface IMemberModelFactory
{

    #region Methods

    /// <summary>
    /// Prepare member search model
    /// </summary>
    /// <param name="searchModel">Member search model</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the member search model
    /// </returns>
    Task<MemberSearchModel> PrepareMemberSearchModelAsync(MemberSearchModel searchModel);

    /// <summary>
    /// Prepare paged member list model
    /// </summary>
    /// <param name="searchModel">Member search model</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the member list model
    /// </returns>
    Task<CustomerListModel> PrepareMemberListModelAsync(MemberSearchModel searchModel);

    /// <summary>
    /// Prepare member model
    /// </summary>
    /// <param name="model">Member model</param>
    /// <param name="member">Member</param>
    /// <param name="excludeProperties">Whether to exclude populating of some properties of model</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the member model
    /// </returns>
    Task<CustomerModel> PrepareMemberModelAsync(CustomerModel model, Customer member, bool excludeProperties = false);

    /// <summary>
    /// Prepare paged customer address list model
    /// </summary>
    /// <param name="searchModel">Customer address search model</param>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer address list model
    /// </returns>
    Task<CustomerAddressListModel> PrepareCustomerAddressListModelAsync(CustomerAddressSearchModel searchModel, Customer customer);

    /// <summary>
    /// Prepare paged customer order list model
    /// </summary>
    /// <param name="searchModel">Customer order search model</param>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer order list model
    /// </returns>
    Task<CustomerOrderListModel> PrepareCustomerOrderListModelAsync(CustomerOrderSearchModel searchModel, Customer customer);

    /// <summary>
    /// Prepare selected and all available customer roles for the passed model
    /// </summary>
    /// <param name="model">Model</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public Task PrepareModelMemberRolesAsync<TModel>(TModel model) where TModel : IAclSupportedModel;

    #endregion

    #region Current shopping cart

    /// <summary>
    /// Prepare paged customer shopping cart list model
    /// </summary>
    /// <param name="searchModel">Customer shopping cart search model</param>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer shopping cart list model
    /// </returns>
    public Task<CustomerShoppingCartListModel> PrepareMemberShoppingCartListModelAsync(CustomerShoppingCartSearchModel searchModel,
        Customer customer);

    /// <summary>
    /// Prepare the shopping cart model
    /// </summary>
    /// <param name="customerId">Customer identifier</param>
    /// <param name="model">Shopping cart model</param>
    /// <param name="cart">List of the shopping cart item</param>
    /// <param name="isEditable">Whether model is editable</param>
    /// <param name="validateCheckoutAttributes">Whether to validate checkout attributes</param>
    /// <param name="prepareAndDisplayOrderReviewData">Whether to prepare and display order review data</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the shopping cart model
    /// </returns>
    public Task<ShoppingCartModel> PrepareShoppingCartModelAsync(Customer customer, ShoppingCartModel model,
        IList<ShoppingCartItem> cart, bool isEditable = true,
        bool validateCheckoutAttributes = false,
        bool prepareAndDisplayOrderReviewData = false);

    /// <summary>
    /// Prepare the estimate shipping result model
    /// </summary>
    /// <param name="cart">List of the shopping cart item</param>
    /// <param name="request">Request to get shipping options</param>
    /// <param name="cacheShippingOptions">Indicates whether to cache offered shipping options</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the estimate shipping result model
    /// </returns>
    public Task<EstimateShippingResultModel> PrepareEstimateShippingResultModelAsync(IList<ShoppingCartItem> cart, EstimateShippingModel request, bool cacheShippingOptions);

    /// <summary>
    /// Prepare the order totals model
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="cart">List of the shopping cart item</param>
    /// <param name="isEditable">Whether model is editable</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the order totals model
    /// </returns>
    public Task<OrderTotalsModel> PrepareOrderTotalsModelAsync(Customer customer, IList<ShoppingCartItem> cart, bool isEditable);

    /// <summary>
    /// Prepare the estimate shipping model
    /// </summary>
    /// <param name="cart">List of the shopping cart item</param>
    /// <param name="setEstimateShippingDefaultAddress">Whether to use customer default shipping address for estimating</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the estimate shipping model
    /// </returns>
    public Task<EstimateShippingModel> PrepareEstimateShippingModelAsync(Customer customer, IList<ShoppingCartItem> cart, bool setEstimateShippingDefaultAddress = true);

    #endregion

    }