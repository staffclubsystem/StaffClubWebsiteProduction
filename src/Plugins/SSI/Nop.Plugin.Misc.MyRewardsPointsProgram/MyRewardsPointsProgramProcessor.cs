using Microsoft.AspNetCore.Routing;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Core.Domain.Cms;
using Nop.Core.Domain.Security;
using Nop.Data;
using Nop.Services.Blogs;
using Nop.Services.Catalog;
using Nop.Services.Cms;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.News;
using Nop.Services.Logging;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.ScheduleTasks;
using Nop.Web.Framework.Infrastructure;
using Task = System.Threading.Tasks.Task;

using Nop.Plugin.Misc.MyRewardsPointsProgram.Services;
using Nop.Plugin.Misc.MyRewardsPointsProgram.Components;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram
{
    /// <summary>
    /// Represents my rewards points program processor
    /// </summary>
    public class MyRewardsPointsProgramProcessor : BasePlugin, IMiscPlugin, IWidgetPlugin
    {
        #region Constants

        private const string MY_REWARDS_POINTS_PROGRAM_TASK_TYPE = "Nop.Plugin.Misc.MyRewardsPointsProgram.Services.MyRewardsPointsProgramTask, Nop.Plugin.Misc.MyRewardsPointsProgram";

        #endregion

        #region Fields

        protected readonly IStaticCacheManager _cacheManager;
        protected readonly IBlogService _blogService;
        protected readonly ICustomerService _customerService;
        protected readonly IGenericAttributeService _genericAttributeService;
        protected readonly ILanguageService _languageService;
        protected readonly ILocalizedEntityService _localizedEntityService;
        protected readonly ILocalizationService _localizationService;
        protected readonly INewsLetterSubscriptionService _newsLetterSubscriptionService;
        protected readonly INewsService _newsService;
        protected readonly IProductService _productService;
        protected readonly IProductReviewService _productReviewService;
        protected readonly IRewardPointsOnDateSettingsService _rewardPointsOnDateSettingsService;
        protected readonly IScheduleTaskService _scheduleTaskService;
        protected readonly ISettingService _settingService;
        protected readonly IWebHelper _webHelper;
        protected readonly IWorkContext _workContext;
        protected readonly IPermissionService _permissionService;
        protected readonly IStoreContext _storeContext;
        protected readonly WidgetSettings _widgetSettings;
        protected readonly ILogger _logger;
        protected readonly IEncryptionService _encryptionService;
        protected readonly IRepository<PermissionRecord> _permissionRecordRepository;
        protected readonly IMyRewardsPointsProgramService _myRewardsPointsProgramService;

        SystemHelper _systemHelper = new SystemHelper();

        #endregion

        #region Ctor

        public MyRewardsPointsProgramProcessor(IStaticCacheManager cacheManager,
            IBlogService blogService,
            ICustomerService customerService,
            IGenericAttributeService genericAttributeService,
            ILanguageService languageService,
            ILocalizedEntityService localizedEntityService,
            ILocalizationService localizationService,
            INewsLetterSubscriptionService newsLetterSubscriptionService,
            INewsService newsService,
            IProductService productService,
            IProductReviewService productReviewService,
            IRewardPointsOnDateSettingsService rewardPointsOnDateSettingsService,
            IScheduleTaskService scheduleTaskService,
            ISettingService settingService,
            IWebHelper webHelper,
            IWorkContext workContext,
            IPermissionService permissionService,
            IStoreContext storeContext,
            WidgetSettings widgetSettings,
            ILogger logger,
            IEncryptionService encryptionService,
            IRepository<PermissionRecord> permissionRecordRepository,
            IMyRewardsPointsProgramService myRewardsPointsProgramService)
        {
            _cacheManager = cacheManager;
            _blogService = blogService;
            _customerService = customerService;
            _genericAttributeService = genericAttributeService;
            _languageService = languageService;
            _localizedEntityService = localizedEntityService;
            _localizationService = localizationService;
            _newsLetterSubscriptionService = newsLetterSubscriptionService;
            _newsService = newsService;
            _productService = productService;
            _productReviewService = productReviewService;
            _rewardPointsOnDateSettingsService = rewardPointsOnDateSettingsService;
            _scheduleTaskService = scheduleTaskService;
            _settingService = settingService;
            _webHelper = webHelper;
            _workContext = workContext;
            _permissionService = permissionService;
            _storeContext = storeContext;
            _widgetSettings = widgetSettings;
            _logger = logger;
            _encryptionService = encryptionService;
            _permissionRecordRepository = permissionRecordRepository;
            _myRewardsPointsProgramService = myRewardsPointsProgramService;
        }

        #endregion
        
        #region Methods
        
        /// <summary>
        /// Gets a route for plugin configuration
        /// </summary>
        /// <param name="actionName">Action name</param>
        /// <param name="controllerName">Controller name</param>
        /// <param name="routeValues">Route values</param>
        public void GetConfigurationRoute(out string actionName, out string controllerName, out RouteValueDictionary routeValues)
        {
            actionName = "Configure";
            controllerName = "MyRewardsPointsProgram";
            routeValues = new RouteValueDictionary { { "Namespaces", "Nop.Plugin.Misc.MyRewardsPointsProgram.Controllers" }, { "area", null } };
        }

        public override string GetConfigurationPageUrl()
        {
            return $"{_webHelper.GetStoreLocation()}Admin/MyRewardsPointsProgram/Configure";
        }

        /// <summary>
        /// Install the plugin
        /// </summary>
        /// <returns>A task that represents the asynchronous operation</returns>
        public override async Task InstallAsync()
        {
            var store = await _storeContext.GetCurrentStoreAsync();
            string dateInstall = DateTime.Now.Date.ToString();
            var demoDateInstall = DateTime.Parse(dateInstall).AddDays(14);
            Guid pKeyInstall = _systemHelper.DateToGuid(demoDateInstall);
            string publicKeyInstall = pKeyInstall.ToString();
            string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);
            string privateKeyInstall = _encryptionService.EncryptText(urlInstall, publicKeyInstall);

            string message = string.Format("Installing plugin {0} for Store {1} with PublicKey {2} and PrivateKey {3}",
                "SSI.Misc.MyRewardsPointsProgram", urlInstall, publicKeyInstall, privateKeyInstall);

            await _logger.InformationAsync(message);

            var myRewardsPointsProgramSettings = new MyRewardsPointsProgramSettings
            {
                PublicKey = publicKeyInstall,
                PrivateKey = privateKeyInstall,
                Enabled = false,
                ErrorLogging = false
            };

            await _settingService.SaveSettingAsync(myRewardsPointsProgramSettings);

            await _settingService.SaveSettingAsync(new RewardPointsForBlogCommentsSettings
            {
                Message = "Earned promotion for the comment to blog post {0}",
                PointsValidity = 0,
                AllEvents = false
            });

            await _settingService.SaveSettingAsync(new RewardPointsForFastPurchaseSettings
            {
                Message = "Earned promotion for the fast purchase",
                Minutes = 15,
                PointsValidity = 0,
                AllEvents = false
            });

            await _settingService.SaveSettingAsync(new RewardPointsForFirstPurchaseSettings
            {
                Message = "Earned promotion for the first purchase",
                PointsValidity = 0,
                AllEvents = false
            });

            await _settingService.SaveSettingAsync(new RewardPointsForNewsCommentsSettings
            {
                Message = "Earned promotion for the comment to news {0}",
                PointsValidity = 0,
                AllEvents = false
            });

            await _settingService.SaveSettingAsync(new RewardPointsForNewsletterSubscriptionsSettings
            {
                Message = "Earned promotion for the newsletter subscription",
                PointsValidity = 0,
                AllEvents = false
            });

            await _settingService.SaveSettingAsync(new RewardPointsForProductReviewsSettings
            {
                Message = "Earned promotion for the review to product {0}",
                PointsValidity = 0,
                AllEvents = false
            });

            await _settingService.SaveSettingAsync(new RewardPointsForRegistrationSettings
            {
                Message = "Earned promotion for the registration",
                PointsValidity = 0,
                AllEvents = false
            });

            await _settingService.SaveSettingAsync(new RewardPointsForShipmentSettings
            {
                Message = "Earned promotion for shipment",
                Amount = new Decimal(10),
                PointsValidity = 0,
                AllEvents = false
            });

            await _settingService.SaveSettingAsync(new RewardPointsForBirthdaySettings
            {
                Message = "Earned promotion for birthday",
                PointsValidity = 0,
                AllEvents = false
            });

            //task for awarding on specific dates
            if (await _scheduleTaskService.GetTaskByTypeAsync(MY_REWARDS_POINTS_PROGRAM_TASK_TYPE) == null)
            {
                await _scheduleTaskService.InsertTaskAsync(new ScheduleTask
                {
                    Enabled = true,
                    Name = "My rewards points program task",
                    Seconds = 3600,
                    Type = MY_REWARDS_POINTS_PROGRAM_TASK_TYPE
                });
            }

            //locales
            await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
            {
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.PublicKey"] = "Licence Key",
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.PublicKey.Hint"] = "Enter the Enter the Licence Key supplied after plugin purchase",
                
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.PrivateKey"] = "Private Key",
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.PrivateKey.Hint"] = "Enter the Private Licence Key supplied via email after plugin purchase",

                ["Plugins.Misc.MyRewardsPointsProgram.Note"] = "You can Enable the system - Use permissions Settings to allow access to menu functions",
                ["Plugins.Misc.MyRewardsPointsProgram.IsEnabled"] = "Plugin Enabled",
                ["Plugins.Misc.MyRewardsPointsProgram.IsEnabled.Hint"] = "Check to enable the My Rewards plugin.",

                ["Plugins.Misc.MyRewardsPointsProgram.Customer"] = "Customer Rewards",
                ["Plugins.Misc.MyRewardsPointsProgram.Product"] = "Product Rewards",
                ["Plugins.Misc.MyRewardsPointsProgram.Order"] = "Order Rewards",
                ["Plugins.Misc.MyRewardsPointsProgram.Function"] = "Function Rewards",

                ["Plugins.Misc.MyRewardsPointsProgram.Fields.ActivatePointsImmediately"] = "Activate points immediately",
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.ActivatePointsImmediately.Hint"] = "Activates bonus points immediately after their calculation",

                ["Plugins.Misc.MyRewardsPointsProgram.Fields.ActivationDelay"] = "Reward points activation",
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.ActivationDelay.Hint"] = "Specify how many days (hours) must elapse before earned points become active.",

                ["Plugins.Misc.MyRewardsPointsProgram.Fields.IsEnabled"] = "Enabled",
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.IsEnabled.Hint"] = "Check to enable reward points program.",

                ["Plugins.Misc.MyRewardsPointsProgram.Fields.Message"] = "Message",
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.Message.Hint"] = "Enter the message for reward points history.",

                ["Plugins.Misc.MyRewardsPointsProgram.Fields.Points"] = "Points",
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.Points.Hint"] = "Specify number of awarded points",

                ["Plugins.Misc.MyRewardsPointsProgram.ForBlogComments"] = "Reward points for blog post comments",
                ["Plugins.Misc.MyRewardsPointsProgram.ForBlogComments.Hint"] = "Points are awarded after a customer left a comment on a blog post and it has been approved by store owner.",

                ["Plugins.Misc.MyRewardsPointsProgram.Fields.AllEvents"] = "All Events",
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.AllEvents.Hint"] = "For some points awarded there is a criteria - Selecting all events will override the criteria e.g. First Order is then for all orders not just the first",

                ["Plugins.Misc.MyRewardsPointsProgram.Fields.PointsValidity"] = "Points Validity",
                ["Plugins.Misc.MyRewardsPointsProgram.Fields.PointsValidity.Hint"] = "Specify number of days when the points awarded for purchases will be valid.",

                ["Plugins.Misc.MyRewardsPointsProgram.ForFastPurchase"] = "Reward points for a fast purchase",
                ["Plugins.Misc.MyRewardsPointsProgram.ForFastPurchase.Hint"] = "Points are awarded after an order is paid within a certain time period after a customer adds a product to the cart.",

                ["Plugins.Misc.MyRewardsPointsProgram.ForFastPurchase.Fields.Minutes"] = "Minutes",
                ["Plugins.Misc.MyRewardsPointsProgram.ForFastPurchase.Fields.Minutes.Hint"] = "Specify the time interval in minutes during which the user must complete a purchase.",

                ["Plugins.Misc.MyRewardsPointsProgram.ForFirstPurchase"] = "Reward points for the first purchase",
                ["Plugins.Misc.MyRewardsPointsProgram.ForFirstPurchase.Hint"] = "Points are awarded after a customer makes their first purchase in the online store. (Select All Events to make it active for all Purchases)",

                ["Plugins.Misc.MyRewardsPointsProgram.ForShipment"] = "Reward points for order shipment",
                ["Plugins.Misc.MyRewardsPointsProgram.ForShipment.Hint"] = "Points are awarded after a customer order shipment is sent.",

                ["Plugins.Misc.MyRewardsPointsProgram.ForShipment.Fields.Amount"] = "Per Dollar Amount",
                ["Plugins.Misc.MyRewardsPointsProgram.ForShipment.Fields.Amount.Hint"] = "Points are awarded as a Per Dollar Amount.",

                ["Plugins.Misc.MyRewardsPointsProgram.ForBirthday"] = "Reward points for customer birthday",
                ["Plugins.Misc.MyRewardsPointsProgram.ForBirthday.Hint"] = "Points are awarded on the day of a customer birthdate.",

                ["Plugins.Misc.MyRewardsPointsProgram.ForNewsComments"] = "Reward points for news comments",
                ["Plugins.Misc.MyRewardsPointsProgram.ForNewsComments.Hint"] = "Points are awarded after a customer left a comment on a news item and it has been approved by store owner.",
                
                ["Plugins.Misc.MyRewardsPointsProgram.ForNewsletterSubscriptions"] = "Reward points for newsletter subscriptions",
                ["Plugins.Misc.MyRewardsPointsProgram.ForNewsletterSubscriptions.Hint"] = "Points are awarded after a customer subscribed to a newsletter.",
                
                ["Plugins.Misc.MyRewardsPointsProgram.ForProductReviews"] = "Reward points for product reviews",
                ["Plugins.Misc.MyRewardsPointsProgram.ForProductReviews.Hint"] = "Points are awarded after a customer left a review to for a product and it has been approved by store owner.",
                
                ["Plugins.Misc.MyRewardsPointsProgram.ForRegistration"] = "Reward points for the registration",
                ["Plugins.Misc.MyRewardsPointsProgram.ForRegistration.Hint"] = "Points are awarded after a customer registers.",
                
                ["Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate"] = "Reward points on specific date",
                ["Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.AddNew"] = "Add new reward points on specific date settings",
                ["Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Edit"] = "Edit reward points on specific date settings",
                ["Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.AwardingDate"] = "Date/Time for awarding",
                ["Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.AwardingDate.Hint"] = "Specify date and time of awarding in UTC",
                ["Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.CustomerRole"] = "Customer role",
                ["Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.CustomerRole.Hint"] = "Select customer role for which the settings will be available.",
                ["Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.Store"] = "Store",
                ["Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.Store.Hint"] = "Option to limit this settings to a certain store.",
                ["Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Hint"] = "It’s possible to award points on specific dates, for examples holidays. Customers will receive a message notification about that. That functionality can be limited by customer roles and stores.",
                
                ["Plugins.Misc.MyRewardsPointsProgram.Menu"] = "My Rewards System",
                ["Plugins.Misc.MyRewardsPointsProgram.Manage"] = "Manage",
                ["Plugins.Misc.MyRewardsPointsProgram.Configure"] = "Configure",
            });

            var permissions = new List<PermissionRecord>();

            PermissionRecord displayStock = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.ManageMyRewards);
            var permissionRecord = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == displayStock.Name);
            if (permissionRecord == null || permissionRecord.Count() == 0)
            {
                await _permissionRecordRepository.InsertAsync(displayStock);
                permissions.Add(displayStock);
            }

            var customerRole = (await _customerService.GetAllCustomerRolesAsync()).Where(cr => cr.Name == "Administrators").FirstOrDefault();
            if (customerRole != null)
            {
                foreach (var permission in permissions)
                {
                    var mapping = await _permissionService.GetMappingByPermissionRecordIdAsync(permission.Id);
                    if (mapping != null && mapping.Count() == 0)
                    {
                        var prcrm = new PermissionRecordCustomerRoleMapping { CustomerRoleId = customerRole.Id, PermissionRecordId = permission.Id };
                        await _permissionService.InsertPermissionRecordCustomerRoleMappingAsync(prcrm);
                    }
                }

                await _cacheManager.ClearAsync();
            }

            if (!_widgetSettings.ActiveWidgetSystemNames.Contains("Misc.MyRewardsPointsProgram"))
            {
                _widgetSettings.ActiveWidgetSystemNames.Add("Misc.MyRewardsPointsProgram");
                await _settingService.SaveSettingAsync(_widgetSettings);
            }

            await base.InstallAsync();
        }

        /// <summary>
        /// Uninstall the plugin
        /// </summary>
        /// <returns>A task that represents the asynchronous operation</returns>
        public override async Task UninstallAsync()
        {
            //generic attributes
            var onDateSettings = await _rewardPointsOnDateSettingsService.GetAllRewardPointsOnDateSettings();
            foreach (var onDateSetting in onDateSettings)
                await _genericAttributeService.SaveAttributeAsync(onDateSetting, "CustomerAwardedForNewsComment", string.Empty, onDateSetting.StoreId);

            var blogComments = await _blogService.GetAllCommentsAsync();
            foreach(var comment in blogComments)
                await _genericAttributeService.SaveAttributeAsync(comment, "CustomerAwardedForBlogComment", string.Empty, comment.StoreId);

            var newsComments = await _newsService.GetAllCommentsAsync();
            foreach (var comment in newsComments)
                await _genericAttributeService.SaveAttributeAsync(comment, "CustomerAwardedForNewsComment", string.Empty, comment.StoreId);

            var productReviews = await _productReviewService.GetAllProductReviewsAsync(0, null);
            foreach (var review in productReviews)
                await _genericAttributeService.SaveAttributeAsync(review, "CustomerAwardedForProductReview", string.Empty, review.StoreId);

            var newsLetterSubscriptions = await _newsLetterSubscriptionService.GetAllNewsLetterSubscriptionsAsync();
            foreach (var newsLetterSubscription in newsLetterSubscriptions)
                await _genericAttributeService.SaveAttributeAsync(newsLetterSubscription, "CustomerAwardedForSubscription", string.Empty, newsLetterSubscription.StoreId);

            var customers = await _customerService.GetAllCustomersAsync();
            foreach (var customer in customers)
            {
                var attribute = (await _genericAttributeService.GetAttributesForEntityAsync(customer.Id, "Customer")).Where(attribute => attribute.Key.Equals("PurchaseStartTime"));
                await _genericAttributeService.DeleteAttributesAsync(attribute.ToList());
            }

            //localized properties
            var localizedSettings = new[] 
            {
                await _settingService.GetSettingAsync("RewardPointsForBlogCommentsSettings.Message"),
                await _settingService.GetSettingAsync("RewardPointsForFastPurchaseSettings.Message"),
                await _settingService.GetSettingAsync("RewardPointsForFirstPurchaseSettings.Message"),
                await _settingService.GetSettingAsync("RewardPointsForNewsCommentsSettings.Message"),
                await _settingService.GetSettingAsync("RewardPointsForNewsletterSubscriptionsSettings.Message"),
                await _settingService.GetSettingAsync("RewardPointsForProductReviewsSettings.Message"),
                await _settingService.GetSettingAsync("RewardPointsForShipment.Message"),
                await _settingService.GetSettingAsync("RewardPointsForBirthday.Message")
            }.Where(setting => setting != null).ToList();

            var lanuguages = await _languageService.GetAllLanguagesAsync(true);
            foreach (var language in lanuguages)
            {
                localizedSettings.ForEach(setting => _localizedEntityService.SaveLocalizedValueAsync(setting, x => x.Value, string.Empty, language.Id));
                foreach (var onDateSetting in onDateSettings)
                    await _localizedEntityService.SaveLocalizedValueAsync(onDateSetting, x => x.Message, string.Empty, language.Id);
            }

            //settings
            await _settingService.DeleteSettingAsync<RewardPointsForBlogCommentsSettings>();
            await _settingService.DeleteSettingAsync<RewardPointsForFastPurchaseSettings>();
            await _settingService.DeleteSettingAsync<RewardPointsForFirstPurchaseSettings>();
            await _settingService.DeleteSettingAsync<RewardPointsForNewsCommentsSettings>();
            await _settingService.DeleteSettingAsync<RewardPointsForNewsletterSubscriptionsSettings>();
            await _settingService.DeleteSettingAsync<RewardPointsForProductReviewsSettings>();
            await _settingService.DeleteSettingAsync<RewardPointsForRegistrationSettings>();
            await _settingService.DeleteSettingAsync<RewardPointsForShipmentSettings>();
            await _settingService.DeleteSettingAsync<RewardPointsForBirthdaySettings>();

            //scheduled task
            var task = await _scheduleTaskService.GetTaskByTypeAsync(MY_REWARDS_POINTS_PROGRAM_TASK_TYPE);
            if (task != null)
                await _scheduleTaskService.DeleteTaskAsync(task);

            //locales
            await _localizationService.DeleteLocaleResourcesAsync("Plugins.Misc.MyRewardsPointsProgram");

            var record = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == "ManageMyRewards");
            if (record == null)
                await _permissionRecordRepository.DeleteAsync(record.FirstOrDefault());

            //settings
            if (_widgetSettings.ActiveWidgetSystemNames.Contains("Misc.MyRewardsPointsProgram"))
            {
                _widgetSettings.ActiveWidgetSystemNames.Remove("Misc.MyRewardsPointsProgram");
                await _settingService.SaveSettingAsync(_widgetSettings);
            }

            await _settingService.DeleteSettingAsync<MyRewardsPointsProgramSettings>();

            await base.UninstallAsync();
        }

        #endregion

        #region Widgets

        /// <summary>
        /// Gets widget zones where this widget should be rendered
        /// </summary>
        /// <returns>Widget zones</returns>
        public Task<IList<string>> GetWidgetZonesAsync()
        {
            return Task.FromResult<IList<string>>(
                new List<string> {
                    PublicWidgetZones.Footer
                }
            );
        }

        /// <summary>
        /// Gets a type of a view component for displaying widget
        /// </summary>
        /// <param name="widgetZone">Name of the widget zone</param>
        /// <returns>View component type</returns>
        public Type GetWidgetViewComponent(string widgetZone)
        {
            return typeof(WidgetsMyRewardsPointsProgramViewComponent);
        }

        /// <summary>
        /// Gets a value indicating whether to hide this plugin on the widget list page in the admin area
        /// </summary>
        public bool HideInWidgetList => false;

        #endregion

    }


}
