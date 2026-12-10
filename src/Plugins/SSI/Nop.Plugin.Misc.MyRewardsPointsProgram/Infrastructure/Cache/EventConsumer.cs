using System;
using System.Linq;
using System.Threading.Tasks;
using Nop.Core;
using Nop.Core.Domain.Blogs;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.News;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Shipping;
using Nop.Core.Events;
using Nop.Services.Blogs;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.News;
using Nop.Services.Orders;
using Nop.Services.Shipping;

using Nop.Plugin.Misc.MyRewardsPointsProgram.Services;
using DocumentFormat.OpenXml.EMMA;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Infrastructure.Cache
{
    /// <summary>
    /// Represents my rewards points program event consumer
    /// </summary>
    public partial class EventConsumer :
        IConsumer<BlogCommentApprovedEvent>,
        IConsumer<NewsCommentApprovedEvent>,
        IConsumer<ProductReviewApprovedEvent>,
        IConsumer<CustomerRegisteredEvent>,
        IConsumer<EmailSubscribedEvent>,
        IConsumer<OrderPaidEvent>,
        IConsumer<ShipmentSentEvent>,
        IConsumer<EntityInsertedEvent<ShoppingCartItem>>
    {

        #region Fields

        protected readonly ICustomerService _customerService;
        protected readonly IGenericAttributeService _genericAttributeService;
        protected readonly IOrderService _orderService;
        protected readonly IRewardPointService _rewardPointService;
        protected readonly IStoreContext _storeContext;
        protected readonly ILocalizationService _localizationService;
        protected readonly IMyRewardsPointsProgramService _myRewardsPointsProgramService;
        protected readonly MyRewardsPointsProgramSettings _myRewardsPointsProgramSettings;
        protected readonly RewardPointsForBlogCommentsSettings _rewardPointsSettingsForBlogComments;
        protected readonly RewardPointsForFastPurchaseSettings _rewardPointsSettingsForFastPurchase;
        protected readonly RewardPointsForFirstPurchaseSettings _rewardPointsSettingsForFirstPurchase;
        protected readonly RewardPointsForNewsCommentsSettings _rewardPointsSettingsForNewsComments;
        protected readonly RewardPointsForNewsletterSubscriptionsSettings _rewardPointsSettingsForNewsletterSubscriptions;
        protected readonly RewardPointsForProductReviewsSettings _rewardPointsSettingsForProductReviews;
        protected readonly RewardPointsForRegistrationSettings _rewardPointsForRegistrationSettings;
        protected readonly RewardPointsForShipmentSettings _rewardPointsForShipmentSettings;
        protected readonly IProductService _productService;
        protected readonly IBlogService _blogService;
        protected readonly INewsService _newsService;
        protected readonly IShoppingCartService _shoppingCartService;
        protected readonly IWorkContext _workContext;
        protected readonly IShipmentService _shipmentService;
        protected readonly IOrderTotalCalculationService _orderTotalCalculationService;

        #endregion

        #region Ctor

        public EventConsumer(ICustomerService customerService,
            IGenericAttributeService genericAttributeService,
            IOrderService orderService,
            IRewardPointService rewardPointService,
            IStoreContext storeContext,
            ILocalizationService localizationService,
            IMyRewardsPointsProgramService myRewardsPointsProgramService,
            MyRewardsPointsProgramSettings myRewardsPointsProgramSettings,
            RewardPointsForBlogCommentsSettings rewardPointsSettingsForBlogComments,
            RewardPointsForFastPurchaseSettings rewardPointsForFastPurchaseSettings,
            RewardPointsForFirstPurchaseSettings rewardPointsSettingsForFirstPurchase,
            RewardPointsForNewsCommentsSettings rewardPointsSettingsForNewsComments,
            RewardPointsForNewsletterSubscriptionsSettings rewardPointsSettingsForNewsletterSubscriptions,
            RewardPointsForProductReviewsSettings rewardPointsSettingsForProductReviews,
            RewardPointsForRegistrationSettings rewardPointsForRegistrationSettings,
            RewardPointsForShipmentSettings rewardPointsForShipmentSettings,
            IProductService productService,
            IBlogService blogService,
            INewsService newsService,
            IShoppingCartService shoppingCartService,
            IWorkContext workContext,
            IShipmentService shipmentService,
            IOrderTotalCalculationService orderTotalCalculationService)
        {
            _customerService = customerService;
            _genericAttributeService = genericAttributeService;
            _orderService = orderService;
            _rewardPointService = rewardPointService;
            _storeContext = storeContext;
            _localizationService = localizationService;
            _myRewardsPointsProgramService = myRewardsPointsProgramService;
            _myRewardsPointsProgramSettings = myRewardsPointsProgramSettings;
            _rewardPointsSettingsForBlogComments = rewardPointsSettingsForBlogComments;
            _rewardPointsSettingsForFastPurchase = rewardPointsForFastPurchaseSettings;
            _rewardPointsSettingsForFirstPurchase = rewardPointsSettingsForFirstPurchase;
            _rewardPointsSettingsForNewsComments = rewardPointsSettingsForNewsComments;
            _rewardPointsSettingsForNewsletterSubscriptions = rewardPointsSettingsForNewsletterSubscriptions;
            _rewardPointsSettingsForProductReviews = rewardPointsSettingsForProductReviews;
            _rewardPointsForRegistrationSettings = rewardPointsForRegistrationSettings;
            _rewardPointsForShipmentSettings = rewardPointsForShipmentSettings;
            _productService = productService;
            _blogService = blogService;
            _newsService = newsService;
            _shoppingCartService = shoppingCartService;
            _workContext = workContext;
            _shipmentService = shipmentService;
            _orderTotalCalculationService = orderTotalCalculationService;   
        }

        #endregion

        #region Utilities

        #endregion

        #region Methods

        #region Blog comments

        /// Blog Comment Approved event
        /// </summary>
        /// <param name="eventMessage">Event message</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task HandleEventAsync(BlogCommentApprovedEvent blogCommentEvent)
        {
            if (!_myRewardsPointsProgramSettings.Enabled || !_rewardPointsSettingsForBlogComments.IsEnabled)
                return;

            var customer = await _customerService.GetCustomerByIdAsync(blogCommentEvent.BlogComment.CustomerId);
            if (customer == null)
                return;

            //setup key values
            int storeId = blogCommentEvent.BlogComment.StoreId;
            int keyValue = blogCommentEvent.BlogComment.BlogPostId;
            string key = "CustomerAwardedForBlogComment-" + keyValue.ToString();

            //reward user only for the first approving
            var attribute = await _genericAttributeService.GetAttributeAsync<int>(customer, key, storeId);
            if (attribute == keyValue)
                return;

            int points = _rewardPointsSettingsForBlogComments.Points;

            //check whether delay is set
            var activationDate = _myRewardsPointsProgramService.GetRewardPointsActivationDate(_rewardPointsSettingsForBlogComments);

            //add reward points for approved blog post comment
            string itemNote = "Blog Comment";
            var item = await _blogService.GetBlogPostByIdAsync(keyValue);
            if (item != null)
                itemNote = item.Title;

            //get message for the current customer
            var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;
            var message = await _rewardPointsSettingsForBlogComments.GetLocalizedSetting(settings => settings.Message, languageId, storeId);

            //whether points validity is set
            DateTime? endDate = null;
            if (_rewardPointsSettingsForBlogComments.PointsValidity.HasValue)
            {
                if (_rewardPointsSettingsForBlogComments.PointsValidity.Value > 0)
                    endDate = (DateTime.UtcNow).AddDays(_rewardPointsSettingsForBlogComments.PointsValidity.Value);
            }

            //add reward points for approved blog post comment
            await _rewardPointService.AddRewardPointsHistoryEntryAsync(customer, points, storeId, string.Format(message, itemNote), activatingDate: activationDate, endDate: endDate);

            //mark that customer was already awarded for the comment
            await _genericAttributeService.SaveAttributeAsync(customer, key, keyValue, storeId);

        }

        #endregion

        #region News comments

        /// News Comment Approved vent
        /// </summary>
        /// <param name="eventMessage">Event message</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task HandleEventAsync(NewsCommentApprovedEvent newsCommentEvent)
        {
            if (!_myRewardsPointsProgramSettings.Enabled || !_rewardPointsSettingsForNewsComments.IsEnabled)
                return;

            var customer = await _customerService.GetCustomerByIdAsync(newsCommentEvent.NewsComment.CustomerId);
            if (customer == null)
                return;

            //setup key values
            int storeId = newsCommentEvent.NewsComment.StoreId;
            int keyValue = newsCommentEvent.NewsComment.NewsItemId;
            string key = "CustomerAwardedForNewsComment-" + keyValue.ToString();

            //reward user only for the first approving
            var attribute = await _genericAttributeService.GetAttributeAsync<int>(customer, key, storeId);
            if (attribute == keyValue)
                return;

            int points = _rewardPointsSettingsForNewsComments.Points;

            //check whether delay is set
            var activationDate = _myRewardsPointsProgramService.GetRewardPointsActivationDate(_rewardPointsSettingsForNewsComments);

            //add reward points for approved news comment
            string itemNote = "News Comment";
            var item = await _newsService.GetNewsByIdAsync(keyValue);
            if (item != null)
                itemNote = item.Title;

            //get message for the current customer
            var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;
            var message = await _rewardPointsSettingsForNewsComments.GetLocalizedSetting(settings => settings.Message, languageId, storeId);

            //whether points validity is set
            DateTime? endDate = null;
            if (_rewardPointsSettingsForNewsComments.PointsValidity.HasValue)
            {
                if (_rewardPointsSettingsForNewsComments.PointsValidity.Value > 0)
                    endDate = (DateTime.UtcNow).AddDays(_rewardPointsSettingsForNewsComments.PointsValidity.Value);
            }

            //add reward points for approved news comment
            await _rewardPointService.AddRewardPointsHistoryEntryAsync(customer, points, storeId, string.Format(message, itemNote), activatingDate: activationDate, endDate: endDate);

            //mark that customer was already awarded for the comment
            await _genericAttributeService.SaveAttributeAsync(customer, key, keyValue, storeId);
        }

        #endregion

        #region Product reviews

        /// Product Review Approved event
        /// </summary>
        /// <param name="eventMessage">Event message</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task HandleEventAsync(ProductReviewApprovedEvent productReviewEvent)
        { 
            if (!_myRewardsPointsProgramSettings.Enabled || !_rewardPointsSettingsForProductReviews.IsEnabled)
                return;

            var customer = await _customerService.GetCustomerByIdAsync(productReviewEvent.ProductReview.CustomerId);
            if (customer == null)
                return;

            //setup key values
            int storeId = productReviewEvent.ProductReview.StoreId;
            int keyValue = productReviewEvent.ProductReview.ProductId;
            string key = "CustomerAwardedForProductReview-" + keyValue.ToString();

            //reward user only for the first approving
            var attribute = await _genericAttributeService.GetAttributeAsync<int>(customer, key, storeId);
            if (attribute == keyValue)
                return;

            int points = _rewardPointsSettingsForProductReviews.Points;

            //check whether delay is set
            var activationDate = _myRewardsPointsProgramService.GetRewardPointsActivationDate(_rewardPointsSettingsForProductReviews);

            //get message for the current customer
            var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;
            var message = await _rewardPointsSettingsForProductReviews.GetLocalizedSetting(settings => settings.Message, languageId, productReviewEvent.ProductReview.StoreId);

            string itemNote = "Product Review";
            var item = await _productService.GetProductByIdAsync(productReviewEvent.ProductReview.ProductId);
            if (item != null)
                itemNote = await _localizationService.GetLocalizedAsync(item, x => x.Name, languageId);

            //whether points validity is set
            DateTime? endDate = null;
            if (_rewardPointsSettingsForProductReviews.PointsValidity.HasValue)
            {
                if (_rewardPointsSettingsForProductReviews.PointsValidity.Value > 0)
                    endDate = (DateTime.UtcNow).AddDays(_rewardPointsSettingsForProductReviews.PointsValidity.Value);
            }

            //add reward points for approved product review
            await _rewardPointService.AddRewardPointsHistoryEntryAsync(customer, points, storeId, string.Format(message, itemNote), activatingDate: activationDate, endDate: endDate);

            //mark that customer was already awarded for the comment
            await _genericAttributeService.SaveAttributeAsync(customer, key, keyValue, storeId);

        }

        #endregion

        #region Registration

        /// Customer Registered event
        /// </summary>
        /// <param name="eventMessage">Event message</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task HandleEventAsync(CustomerRegisteredEvent registeredEvent)
        {
            var store = await _storeContext.GetCurrentStoreAsync();

            if (!_myRewardsPointsProgramSettings.Enabled || !_rewardPointsForRegistrationSettings.IsEnabled)
                return;

            if (registeredEvent.Customer == null)
                return;

            //check whether delay is set
            var activationDate = _myRewardsPointsProgramService.GetRewardPointsActivationDate(_rewardPointsForRegistrationSettings);

            //get message for the current customer
            var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;
            var message = await _rewardPointsForRegistrationSettings.GetLocalizedSetting(settings => settings.Message, languageId, store.Id);

            //whether points validity is set
            DateTime? endDate = null;
            if (_rewardPointsForRegistrationSettings.PointsValidity.HasValue)
            {
                if (_rewardPointsForRegistrationSettings.PointsValidity.Value > 0)
                    endDate = (DateTime.UtcNow).AddDays(_rewardPointsForRegistrationSettings.PointsValidity.Value);
            }

            //add reward points for approved product review
            await _rewardPointService.AddRewardPointsHistoryEntryAsync(registeredEvent.Customer, _rewardPointsForRegistrationSettings.Points,
                store.Id, message, activatingDate: activationDate, endDate: endDate);
        }

        #endregion

        #region Email subscriptions

        /// Email Subscribed event
        /// </summary>
        /// <param name="eventMessage">Event message</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task HandleEventAsync(EmailSubscribedEvent subscribedEvent)
        {
            if (!_rewardPointsSettingsForNewsletterSubscriptions.IsEnabled)
                return;

            //find customer
            var customer = await _customerService.GetCustomerByEmailAsync(subscribedEvent.Subscription.Email);
            if (customer == null)
                return;

            //setup key values
            int storeId = subscribedEvent.Subscription.StoreId;
            int keyValue = subscribedEvent.Subscription.StoreId;
            string key = "CustomerAwardedForSubscription-" + keyValue.ToString();

            //reward user only for the first approving
            var attribute = await _genericAttributeService.GetAttributeAsync<int>(customer, key, storeId);
            if (attribute == keyValue)
                return;

            int points = _rewardPointsSettingsForNewsletterSubscriptions.Points;

            //check whether delay is set
            var activationDate = _myRewardsPointsProgramService.GetRewardPointsActivationDate(_rewardPointsSettingsForNewsletterSubscriptions);

            //get message for the current customer
            var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;
            var message = await _rewardPointsSettingsForNewsletterSubscriptions.GetLocalizedSetting(settings => settings.Message, languageId, storeId);

            string itemNote = "Newsletter Subscription for StoreId: " + storeId.ToString();

            //whether points validity is set
            DateTime? endDate = null;
            if (_rewardPointsSettingsForNewsletterSubscriptions.PointsValidity.HasValue)
            {
                if (_rewardPointsSettingsForNewsletterSubscriptions.PointsValidity.Value > 0)
                    endDate = (DateTime.UtcNow).AddDays(_rewardPointsSettingsForNewsletterSubscriptions.PointsValidity.Value);
            }

            //add reward points for approved product review
            await _rewardPointService.AddRewardPointsHistoryEntryAsync(customer, points, storeId, string.Format(message, itemNote), activatingDate: activationDate, endDate: endDate);

            //mark that customer was already awarded for the comment
            await _genericAttributeService.SaveAttributeAsync(customer, key, keyValue, storeId);
        }

        #endregion

        #region Fast purchase

        /// Entity Inserted <ShoppingCartItem> event
        /// </summary>
        /// <param name="eventMessage">Event message</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task HandleEventAsync(EntityInsertedEvent<ShoppingCartItem> insertedShoppingCartItem)
        {
            if (!_myRewardsPointsProgramSettings.Enabled || !_rewardPointsSettingsForFastPurchase.IsEnabled)
                return;

            var customer = await _customerService.GetCustomerByIdAsync(insertedShoppingCartItem.Entity.CustomerId);
            if (customer == null)
                return;

            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, insertedShoppingCartItem.Entity.StoreId);
            if (cart.Count(item => item.StoreId == insertedShoppingCartItem.Entity.StoreId) > 1)
                return;

            //record time of the first adding shopping cart item
            await _genericAttributeService.SaveAttributeAsync<DateTime?>(customer, "PurchaseStartTime", DateTime.UtcNow, insertedShoppingCartItem.Entity.StoreId);
        }

        #endregion

        #region First purchase

        /// Order Paid event
        /// </summary>
        /// <param name="eventMessage">Event message</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task HandleEventAsync(OrderPaidEvent orderPaidEvent)
        {
            var customer = await _customerService.GetCustomerByIdAsync(orderPaidEvent.Order.CustomerId);
            if (customer == null)
                return;

            //reward points for the first purchase
            if (!_myRewardsPointsProgramSettings.Enabled || _rewardPointsSettingsForFirstPurchase.IsEnabled)
            {
                //check whether this order is the first
                var paidOrders = await _orderService.SearchOrdersAsync(customerId: customer.Id, psIds: new[] { (int)PaymentStatus.Paid }.ToList());
                if (!(_rewardPointsSettingsForFirstPurchase.AllEvents && _rewardPointsSettingsForFirstPurchase.AllEvents) && 
                    paidOrders.TotalCount > 1)
                    return;

                //check whether delay is set
                var activationDate = _myRewardsPointsProgramService.GetRewardPointsActivationDate(_rewardPointsSettingsForFirstPurchase);

                //get message for the current customer
                var message = await _rewardPointsSettingsForFirstPurchase.GetLocalizedSetting(settings => settings.Message,
                    orderPaidEvent.Order.CustomerLanguageId, orderPaidEvent.Order.StoreId);

                if ((_rewardPointsSettingsForFirstPurchase.AllEvents && _rewardPointsSettingsForFirstPurchase.AllEvents) && paidOrders.TotalCount > 1)
                    message = message.Replace("the first", "an order");

                //whether points validity is set
                DateTime? endDate = null;
                if (_rewardPointsSettingsForFirstPurchase.PointsValidity.HasValue)
                {
                    if (_rewardPointsSettingsForFirstPurchase.PointsValidity.Value > 0)
                        endDate = (DateTime.UtcNow).AddDays(_rewardPointsSettingsForFirstPurchase.PointsValidity.Value);
                }

                //add reward points for the first purchase
                await _rewardPointService.AddRewardPointsHistoryEntryAsync(customer, _rewardPointsSettingsForFirstPurchase.Points,
                    orderPaidEvent.Order.StoreId, message, activatingDate: activationDate, endDate: endDate);
            }

            //reward points for the fast purchase
            if (!_myRewardsPointsProgramSettings.Enabled || _rewardPointsSettingsForFastPurchase.IsEnabled)
            {
                //get start time of purchase
                var purchaseStartTime = await _genericAttributeService.GetAttributeAsync<DateTime?>(customer, "PurchaseStartTime", orderPaidEvent.Order.StoreId);
                if (!purchaseStartTime.HasValue)
                    return;

                //setup key values
                int storeId = orderPaidEvent.Order.StoreId;
                int points = _rewardPointsSettingsForFastPurchase.Points;

                //clear start time
                await _genericAttributeService.SaveAttributeAsync<DateTime?>(customer, "PurchaseStartTime", null, storeId);

                //compare the time of purchase with the set time span
                if (DateTime.UtcNow.Subtract(purchaseStartTime.Value) > TimeSpan.FromMinutes(_rewardPointsSettingsForFastPurchase.Minutes ?? 0))
                    return;

                //check whether delay is set
                var activationDate = _myRewardsPointsProgramService.GetRewardPointsActivationDate(_rewardPointsSettingsForFastPurchase);

                //get message for the current customer
                var message = await _rewardPointsSettingsForFastPurchase.GetLocalizedSetting(settings => settings.Message,
                    orderPaidEvent.Order.CustomerLanguageId, storeId);

                //whether points validity is set
                DateTime? endDate = null;
                if (_rewardPointsSettingsForFastPurchase.PointsValidity.HasValue)
                {
                    if (_rewardPointsSettingsForFastPurchase.PointsValidity.Value > 0)
                        endDate = (DateTime.UtcNow).AddDays(_rewardPointsSettingsForFastPurchase.PointsValidity.Value);
                }

                //add reward points for the first purchase
                await _rewardPointService.AddRewardPointsHistoryEntryAsync(customer, points, storeId, message, activatingDate: activationDate, endDate: endDate);
            }
        }

        #endregion

        #region Shipment

        /// Shipment Sent event
        /// </summary>
        /// <param name="eventMessage">Event message</param>
        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task HandleEventAsync(ShipmentSentEvent shipmentSentEvent)
        {
            //reward points for the first purchase
            if (!_myRewardsPointsProgramSettings.Enabled || _rewardPointsForShipmentSettings.IsEnabled)
            {
                if (shipmentSentEvent.Shipment == null)
                    return;

                var shipment = await _shipmentService.GetShipmentByIdAsync(shipmentSentEvent.Shipment.Id);
                if (shipment == null)
                    return;

                var order = await _orderService.GetOrderByIdAsync(shipment.OrderId);
                if (order != null)
                {

                    var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
                    if (customer == null)
                        return;

                    //setup key values
                    int storeId = order.StoreId;
                    int pointsForPurchases = _rewardPointsForShipmentSettings.Points;

                    decimal pointsForPurchasesAmount = 0;
                    if (_rewardPointsForShipmentSettings.Amount.HasValue)
                        pointsForPurchasesAmount = _rewardPointsForShipmentSettings.Amount.Value;

                    if (pointsForPurchases > 0 && pointsForPurchasesAmount != 0)
                    {
                        //check whether delay is set
                        var activationDate = _myRewardsPointsProgramService.GetRewardPointsActivationDate(_rewardPointsForShipmentSettings);

                        var totalForRewardPoints = _orderTotalCalculationService
                            .CalculateApplicableOrderTotalForRewardPoints(order.OrderShippingInclTax, order.OrderTotal);

                        var points = (int)Math.Truncate(totalForRewardPoints / pointsForPurchasesAmount) * pointsForPurchases;
                        if (points == 0)
                            return;

                        //get message for the current customer
                        var message = await _rewardPointsForShipmentSettings.GetLocalizedSetting(settings => settings.Message,
                            order.CustomerLanguageId, storeId);

                        //whether points validity is set
                        DateTime? endDate = null;
                        if (_rewardPointsForShipmentSettings.PointsValidity.HasValue)
                        {
                            if (_rewardPointsForShipmentSettings.PointsValidity.Value > 0)
                                endDate = (DateTime.UtcNow).AddDays(_rewardPointsForShipmentSettings.PointsValidity.Value);
                        }

                        //add reward points for the first purchase
                        await _rewardPointService.AddRewardPointsHistoryEntryAsync(customer, points, storeId, message, activatingDate: activationDate, endDate: endDate);
                    }

                }
            }
        }

        #endregion

        #endregion
    }
}
