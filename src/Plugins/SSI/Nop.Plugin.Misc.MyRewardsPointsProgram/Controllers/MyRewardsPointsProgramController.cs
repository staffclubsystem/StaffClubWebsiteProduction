using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;

using Nop.Plugin.Misc.MyRewardsPointsProgram.Domain;
using Nop.Plugin.Misc.MyRewardsPointsProgram.Models;
using Nop.Plugin.Misc.MyRewardsPointsProgram.Services;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Controllers
{
    public class MyRewardsPointsProgramController : BasePluginController
    {
        #region Fields

        protected readonly ICustomerService _customerService;
        protected readonly ILanguageService _languageService;
        protected readonly ILocalizationService _localizationService;
        protected readonly ILocalizedEntityService _localizedEntityService;
        protected readonly ISettingService _settingService;
        protected readonly IStoreService _storeService;
        protected readonly IStoreContext _storeContext;
        protected readonly IRewardPointsOnDateSettingsService _rewardPointsOnDateSettingsService;
        protected readonly IPermissionService _permissionService;
        protected readonly INotificationService _notificationService;
        protected readonly IDateTimeHelper _dateTimeHelper;
        protected readonly IStaticCacheManager _cacheManager;
        protected readonly IMyRewardsPointsProgramService _myRewardsPointsProgramService;
        protected readonly ILogger _logger;

        SystemHelper _systemHelper = new SystemHelper();

        #endregion

        #region Ctor

        public MyRewardsPointsProgramController(ICustomerService customerService,
            ILanguageService languageService,
            ILocalizationService localizationService,
            ILocalizedEntityService localizedEntityService,
            ISettingService settingService,
            IStoreService storeService,
            IStoreContext storeContext,
            IRewardPointsOnDateSettingsService rewardPointsOnDateSettingsService,
            IPermissionService permissionService,
            INotificationService notificationService,
            IDateTimeHelper dateTimeHelper,
            IStaticCacheManager cacheManager,
            IMyRewardsPointsProgramService myRewardsPointsProgramService,
            ILogger logger)
        {
            _customerService = customerService;
            _languageService = languageService;
            _localizationService = localizationService;
            _localizedEntityService = localizedEntityService;
            _settingService = settingService;
            _storeService = storeService;
            _storeContext = storeContext;
            _rewardPointsOnDateSettingsService = rewardPointsOnDateSettingsService;
            _permissionService = permissionService;
            _notificationService = notificationService;
            _dateTimeHelper = dateTimeHelper;
            _cacheManager = cacheManager;
            _myRewardsPointsProgramService = myRewardsPointsProgramService;
            _logger = logger;
        }

        #endregion

        #region Utilities

        [NonAction]
        protected async Task<RewardPointsModel> PrepareModel(RewardPointsSettings settings, int storeScope, string title, string description)
        {
            //common settings
            var model = settings.ToSettingsModel<RewardPointsModel>();

            //some of specific settings
            model.ActiveStoreScopeConfiguration = storeScope;
            model.ActivatePointsImmediately = settings.ActivationDelay <= 0;
            model.Title = title;
            model.Description = description;

            //localization. no multi-store support for localization yet
            await AddLocalesAsync(_languageService, model.Locales, async (locale, languageId) =>
                locale.Message = await settings.GetLocalizedSetting(x => x.Message, languageId, 0, false, false));

            //overridable per store settings
            if (storeScope > 0)
            {
                model.IsEnabled_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.IsEnabled, storeScope);
                model.Points_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.Points, storeScope);
                model.AllEvents_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.AllEvents, storeScope);
                model.ActivationDelay_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.ActivationDelay, storeScope);
                model.Message_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.Message, storeScope);
                model.Minutes_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.Minutes, storeScope);
                model.Amount_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.Amount, storeScope);
                model.PointsValidity_OverrideForStore = await _settingService.SettingExistsAsync(settings, x => x.PointsValidity, storeScope);
            }

            return model;
        }

        [NonAction]
        protected async void SaveSettings(RewardPointsSettings settings, RewardPointsModel model, int storeScope)
        {
            //common settings
            settings = model.ToSettings(settings);

            //some of specific settings
            if (model.ActivatePointsImmediately)
                settings.ActivationDelay = 0;

            /* We do not clear cache after each setting update.
             * This behavior can increase performance because cached settings will not be cleared 
             * and loaded from database after each update */
            await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.IsEnabled, model.IsEnabled_OverrideForStore, storeScope, false);
            await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.Points, model.Points_OverrideForStore, storeScope, false);
            await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.AllEvents, model.AllEvents_OverrideForStore, storeScope, false);
            await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.ActivationDelay, model.ActivationDelay_OverrideForStore, storeScope, false);
            await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.ActivationDelayPeriodId, model.ActivationDelay_OverrideForStore, storeScope, false);
            await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.Message, model.Message_OverrideForStore, storeScope, false);
            await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.Amount, model.Amount_OverrideForStore, storeScope, false);
            await _settingService.SaveSettingOverridablePerStoreAsync(settings, x => x.PointsValidity, model.PointsValidity_OverrideForStore, storeScope, false);

            //localization. no multi-store support for localization yet
            foreach (var localized in model.Locales)
                await settings.SaveLocalizedSetting(x => x.Message, localized.LanguageId, localized.Message);

        }

        #endregion

        #region Methods

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        public async Task<IActionResult> Configure()
        {

            //load settings for a chosen store scope
            var store = await _storeContext.GetCurrentStoreAsync();
            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var myRewardsPointsProgramSettings = await _settingService.LoadSettingAsync<MyRewardsPointsProgramSettings>(storeScope);

            bool access = await _myRewardsPointsProgramService.AuthorizeAsync(SystemHelper.AccessMode.Configure, 
                myRewardsPointsProgramSettings.PublicKey, myRewardsPointsProgramSettings.PrivateKey);

            var model = new ConfigurationModel();

            model.Enabled = myRewardsPointsProgramSettings.Enabled;
            model.ActiveStoreScopeConfiguration = storeScope;
            model.PrivateKey = myRewardsPointsProgramSettings.PrivateKey;
            model.PublicKey = myRewardsPointsProgramSettings.PublicKey;

            if (model.Enabled)
            {
                if (!access)
                    model.Enabled = false;
            }

            if (storeScope > 0)
            {
                model.Enabled_OverrideForStore = await _settingService.SettingExistsAsync(myRewardsPointsProgramSettings, x => x.Enabled, storeScope);
            }

            if (!access)
                _notificationService.ErrorNotification("Demo Version has Expired - Please enter the Licence Key");

            return View("~/Plugins/SSI.Misc.MyRewardsPointsProgram/Views/Configure.cshtml", model);
        }

        [HttpPost]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        [AutoValidateAntiforgeryToken]
        /// <returns>A task that represents the asynchronous operation</returns>
        public async Task<IActionResult> Configure(ConfigurationModel model)
        {
            if (!ModelState.IsValid)
                return await Configure();

            //load settings for a chosen store scope
            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var myRewardsPointsProgramSettings = await _settingService.LoadSettingAsync<MyRewardsPointsProgramSettings>(storeScope);

            myRewardsPointsProgramSettings.Enabled = model.Enabled;
            myRewardsPointsProgramSettings.PublicKey = model.PublicKey;

            bool modelEnabled = model.Enabled;
            if (modelEnabled)
            {
                bool access = await _myRewardsPointsProgramService.AuthorizeAsync(SystemHelper.AccessMode.Configure, model.PublicKey, model.PrivateKey);
                if (!access)
                    myRewardsPointsProgramSettings.Enabled = model.Enabled = modelEnabled = false;
            }

            await _settingService.SaveSettingAsync(myRewardsPointsProgramSettings, x => x.PublicKey, 0, false);
         
            await _settingService.SaveSettingOverridablePerStoreAsync(myRewardsPointsProgramSettings, x => x.Enabled, model.Enabled_OverrideForStore, storeScope, false);

            var settingsForShipment = await _settingService.LoadSettingAsync<RewardPointsForShipmentSettings>(storeScope);
            if (settingsForShipment.Amount == null)
                settingsForShipment.Amount = 10;
            await _settingService.SaveSettingAsync<RewardPointsForShipmentSettings>(settingsForShipment, storeScope);

            //now clear settings cache
            await _cacheManager.ClearAsync();

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

            return await Configure();
        }

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        public async Task<IActionResult> ManageMyRewards()
        {

            if (!await _myRewardsPointsProgramService.AuthorizeAsync(SystemHelper.AccessMode.ManageMyRewards))
                return AccessDeniedView();

            var stores = await _storeService.GetAllStoresAsync();

            var model = new MyRewardsPointsProgramModel
            {
                //check for multistore
                IsMultistore = stores.Count > 1
            };

            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();

            //prepare models
            model.ForBlogComments = await PrepareModel(await _settingService.LoadSettingAsync<RewardPointsForBlogCommentsSettings>(storeScope), storeScope,
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForBlogComments"),
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForBlogComments.Hint"));

            model.ForNewsComments = await PrepareModel(await _settingService.LoadSettingAsync<RewardPointsForNewsCommentsSettings>(storeScope), storeScope,
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForNewsComments"),
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForNewsComments.Hint"));

            model.ForNewsletterSubscriptions = await PrepareModel(await _settingService.LoadSettingAsync<RewardPointsForNewsletterSubscriptionsSettings>(storeScope), storeScope,
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForNewsletterSubscriptions"),
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForNewsletterSubscriptions.Hint"));

            model.ForProductReviews = await PrepareModel(await _settingService.LoadSettingAsync<RewardPointsForProductReviewsSettings>(storeScope), storeScope,
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForProductReviews"),
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForProductReviews.Hint"));

            model.ForRegistration = await PrepareModel(await _settingService.LoadSettingAsync<RewardPointsForRegistrationSettings>(storeScope), storeScope,
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForRegistration"),
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForRegistration.Hint"));

            var settingsForFastPurchase = await _settingService.LoadSettingAsync<RewardPointsForFastPurchaseSettings>(storeScope);
            model.ForFastPurchase = await PrepareModel(settingsForFastPurchase, storeScope,
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForFastPurchase"),
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForFastPurchase.Hint"));

            if (settingsForFastPurchase.Minutes == null)
                settingsForFastPurchase.Minutes = 0;
            model.ForFastPurchase.Minutes = settingsForFastPurchase.Minutes;
            model.ForFastPurchase.Minutes_OverrideForStore = storeScope > 0 && 
                await _settingService.SettingExistsAsync(settingsForFastPurchase, x => x.Minutes, storeScope);

            var settingsForFirstPurchase = await _settingService.LoadSettingAsync<RewardPointsForFirstPurchaseSettings>(storeScope);
            model.ForFirstPurchase = await PrepareModel(settingsForFirstPurchase, storeScope,
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForFirstPurchase"),
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForFirstPurchase.Hint"));

            //if (settingsForFirstPurchase.AllEvents == null)
            //    settingsForFirstPurchase.AllEvents = false;
            model.ForFirstPurchase.AllEvents = settingsForFirstPurchase.AllEvents;

            model.ForFirstPurchase.AllEvents_OverrideForStore = storeScope > 0 && 
                await _settingService.SettingExistsAsync(settingsForFirstPurchase, x => x.AllEvents, storeScope);

            var settingsForShipment = await _settingService.LoadSettingAsync<RewardPointsForShipmentSettings>(storeScope);
            model.ForShipment = await PrepareModel(await _settingService.LoadSettingAsync<RewardPointsForShipmentSettings>(storeScope), storeScope,
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForShipment"),
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForShipment.Hint"));

            if (settingsForShipment.Amount == null)
                settingsForShipment.Amount = 0;
            model.ForShipment.Amount = settingsForShipment.Amount;
            model.ForShipment.Amount_OverrideForStore = storeScope > 0 &&
                await _settingService.SettingExistsAsync(settingsForShipment, x => x.Amount, storeScope);

            model.ForBirthday = await PrepareModel(await _settingService.LoadSettingAsync<RewardPointsForBirthdaySettings>(storeScope), storeScope,
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForBirthday"),
                await _localizationService.GetResourceAsync("Plugins.Misc.MyRewardsPointsProgram.ForBirthday.Hint"));

            return View("~/Plugins/SSI.Misc.MyRewardsPointsProgram/Views/ManageMyRewards.cshtml", model);
        }

        [HttpPost]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        public async Task<IActionResult> ManageMyRewards(MyRewardsPointsProgramModel model)
        {
            if (!ModelState.IsValid)
                return await ManageMyRewards();

            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();

            //save settings
            SaveSettings(await _settingService.LoadSettingAsync<RewardPointsForBlogCommentsSettings>(storeScope), model.ForBlogComments, storeScope);
            SaveSettings(await _settingService.LoadSettingAsync<RewardPointsForFirstPurchaseSettings>(storeScope), model.ForFirstPurchase, storeScope);
            SaveSettings(await _settingService.LoadSettingAsync<RewardPointsForNewsCommentsSettings>(storeScope), model.ForNewsComments, storeScope);
            SaveSettings(await _settingService.LoadSettingAsync<RewardPointsForNewsletterSubscriptionsSettings>(storeScope), model.ForNewsletterSubscriptions, storeScope);
            SaveSettings(await _settingService.LoadSettingAsync<RewardPointsForProductReviewsSettings>(storeScope), model.ForProductReviews, storeScope);
            SaveSettings(await _settingService.LoadSettingAsync<RewardPointsForRegistrationSettings>(storeScope), model.ForRegistration, storeScope);
            SaveSettings(await _settingService.LoadSettingAsync<RewardPointsForShipmentSettings>(storeScope), model.ForShipment, storeScope);
            SaveSettings(await _settingService.LoadSettingAsync<RewardPointsForBirthdaySettings>(storeScope), model.ForBirthday, storeScope);

            var rewardPointsForFastPurchaseSettings = await _settingService.LoadSettingAsync<RewardPointsForFastPurchaseSettings>(storeScope);
            SaveSettings(rewardPointsForFastPurchaseSettings, model.ForFastPurchase, storeScope);
            rewardPointsForFastPurchaseSettings.Minutes = model.ForFastPurchase.Minutes;
            await _settingService.SaveSettingOverridablePerStoreAsync(rewardPointsForFastPurchaseSettings, x => x.Minutes, model.ForFastPurchase.Minutes_OverrideForStore, storeScope, false);

            var rewardPointsForFirstPurchaseSettings = await _settingService.LoadSettingAsync<RewardPointsForFirstPurchaseSettings>(storeScope);
            SaveSettings(rewardPointsForFirstPurchaseSettings, model.ForFirstPurchase, storeScope);
            rewardPointsForFastPurchaseSettings.AllEvents = model.ForFirstPurchase.AllEvents;
            await _settingService.SaveSettingOverridablePerStoreAsync(rewardPointsForFirstPurchaseSettings, x => x.Minutes, model.ForFirstPurchase.AllEvents_OverrideForStore, storeScope, false);

            var rewardPointsForShipmentSettings = await _settingService.LoadSettingAsync<RewardPointsForShipmentSettings>(storeScope);
            SaveSettings(rewardPointsForShipmentSettings, model.ForShipment, storeScope);
            rewardPointsForShipmentSettings.Amount = model.ForShipment.Amount;
            await _settingService.SaveSettingOverridablePerStoreAsync(rewardPointsForFirstPurchaseSettings, x => x.Amount, model.ForShipment.Amount_OverrideForStore, storeScope, false);

                        //now clear settings cache
            await _settingService.ClearCacheAsync();

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

            return await ManageMyRewards();
        }

        #region Reward points on specific dates

        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        public async Task<IActionResult> RewardPointsOnDateList(RewardPointsOnDateSearchModel searchModel)
        {
            //prepare model
            var model = await PrepareRewardPointsOnDateListModel(searchModel);

            return Json(model);
        }

        public async Task<RewardPointsOnDateListModel> PrepareRewardPointsOnDateListModel(RewardPointsOnDateSearchModel searchModel)
        {
            var allSettings = await _rewardPointsOnDateSettingsService.GetAllRewardPointsOnDateSettings(pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);

            var model = await new RewardPointsOnDateListModel().PrepareToGridAsync(searchModel, allSettings, () =>
            {
                //fill in model values from the entity

                return allSettings.SelectAwait(async settings =>
                {
                    //prepare common settings
                    var model = settings.ToSettingsModel<RewardPointsOnDateModel>();

                    //some of specific settings
                    if (model.StoreId > 0)
                    {
                        var store = await _storeService.GetStoreByIdAsync(model.StoreId);
                        model.Store = store != null ? store.Name : "Deleted";
                    }
                    else
                        model.Store = await _localizationService.GetResourceAsync("Admin.Common.All");

                    if (model.CustomerRoleId > 0)
                    {
                        var role = await _customerService.GetCustomerRoleByIdAsync(model.CustomerRoleId);
                        model.CustomerRole = role != null ? role.Name : "Deleted";
                    }
                    else
                        model.CustomerRole = await _localizationService.GetResourceAsync("Admin.Common.All");

                    return model;

                });

            });

            return model;
        }

        public async Task<IActionResult> RewardPointsOnDateCreateOrUpdate(int id)
        {

            var model = new RewardPointsOnDateModel();
            var settings = await _rewardPointsOnDateSettingsService.GetRewardPointsOnDateSettingsById(id);

            if (settings != null)
            {
                settings.AwardingDateUtc = await _dateTimeHelper.ConvertToUserTimeAsync(settings.AwardingDateUtc, DateTimeKind.Utc);
                model = settings.ToSettingsModel<RewardPointsOnDateModel>();

                //localization
                await AddLocalesAsync(_languageService, model.Locales, async (locale, languageId) =>
                {
                    locale.Message = await _localizationService.GetLocalizedAsync(settings, x => x.Message, languageId, false, false);
                });
            }
            else
            {
                await AddLocalesAsync(_languageService, model.Locales);
                model.AwardingDateUtc = await _dateTimeHelper.ConvertToUserTimeAsync(DateTime.UtcNow, DateTimeKind.Utc);
            }

            //stores
            model.AvailableStores.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" });
            foreach (var store in await _storeService.GetAllStoresAsync())
                model.AvailableStores.Add(new SelectListItem { Text = store.Name, Value = store.Id.ToString() });

            //customer roles
            model.AvailableCustomerRoles.Add(new SelectListItem { Text = await _localizationService.GetResourceAsync("Admin.Common.All"), Value = "0" });
            foreach (var role in await _customerService.GetAllCustomerRolesAsync(true))
                model.AvailableCustomerRoles.Add(new SelectListItem { Text = role.Name, Value = role.Id.ToString() });

            return View("~/Plugins/SSI.Misc.MyRewardsPointsProgram/Views/CreateOrUpdateRewardPointsOnDateSettings.cshtml", model);
        }

        [HttpPost]
        public async Task<IActionResult> RewardPointsOnDateCreateOrUpdate(string btnId, RewardPointsOnDateModel model)
        {

            var settings = await _rewardPointsOnDateSettingsService.GetRewardPointsOnDateSettingsById(model.Id);
            if (settings != null)
            {
                //update existing settings
                settings = model.ToSettings(settings);
                settings.AwardingDateUtc = _dateTimeHelper.ConvertToUtcTime(settings.AwardingDateUtc);
                await _rewardPointsOnDateSettingsService.UpdateRewardPointsOnDateSettings(settings);
            }
            else
            {
                //create new settings
                settings = model.ToSettings(new RewardPointsOnDateSettings());
                settings.AwardingDateUtc = _dateTimeHelper.ConvertToUtcTime(settings.AwardingDateUtc);
                await _rewardPointsOnDateSettingsService.InsertRewardPointsOnDateSettings(settings);
            }

            //localization
            foreach (var localized in model.Locales)
                await _localizedEntityService.SaveLocalizedValueAsync(settings, x => x.Message, localized.Message, localized.LanguageId);

            ViewBag.RefreshPage = true;
            ViewBag.btnId = btnId;

            return View("~/Plugins/SSI.Misc.MyRewardsPointsProgram/Views/CreateOrUpdateRewardPointsOnDateSettings.cshtml", model);
        }

        [HttpPost]
        [AuthorizeAdmin]
        [Area(AreaNames.ADMIN)]
        public async Task<IActionResult> RewardPointsOnDateDelete(int id)
        {
            var settings = await _rewardPointsOnDateSettingsService.GetRewardPointsOnDateSettingsById(id);
            if (settings != null)
                await _rewardPointsOnDateSettingsService.DeleteRewardPointsOnDateSettings(settings);

            return new NullJsonResult();
        }

        #endregion

        #endregion
    }
}