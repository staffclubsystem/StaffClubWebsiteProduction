using System;
using System.Collections.Generic;
using System.Linq;
using Nop.Core;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Stores;
using Nop.Services.ScheduleTasks;

using Nop.Plugin.Misc.MyRewardsPointsProgram.Domain;
using Nop.Services.Configuration;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Services
{
    /// <summary>
    /// Represents task for my rewards points program
    /// </summary>
    public partial class MyRewardsPointsProgramTask : IScheduleTask
    {
        #region Fields

        protected readonly IWorkContext _workContext;
        protected readonly ICustomerService _customerService;
        protected readonly CustomerSettings _customerSettings;
        protected readonly IGenericAttributeService _genericAttributeService;
        protected readonly IRewardPointsOnDateSettingsService _rewardPointsOnDateSettingsService;
        protected readonly IRewardPointService _rewardPointService;
        protected readonly IStoreService _storeService;
        protected readonly ILocalizationService _localizationService;
        protected readonly Core.Domain.Customers.RewardPointsSettings _rewardPointsSettings;
        protected readonly IStoreContext _storeContext;
        protected readonly ISettingService _settingService;
        protected readonly IMyRewardsPointsProgramService _myRewardsPointsProgramService;
        protected readonly RewardPointsForBirthdaySettings _rewardPointsForBirthdaySettings;

        #endregion

        #region Ctor

        public MyRewardsPointsProgramTask(IWorkContext workContext,
            ICustomerService customerService,
            CustomerSettings customerSettings,
            IGenericAttributeService genericAttributeService,
            IRewardPointsOnDateSettingsService rewardPointsOnDateSettingsService,
            IRewardPointService rewardPointService,
            IStoreService storeService,
            ILocalizationService localizationService,
            Core.Domain.Customers.RewardPointsSettings rewardPointsSettings,
            IStoreContext storeContext,
            ISettingService settingService,
            IMyRewardsPointsProgramService myRewardsPointsProgramService,
            RewardPointsForBirthdaySettings rewardPointsForBirthdaySettings)
        {
            _workContext = workContext;
            _customerService = customerService;
            _customerSettings = customerSettings;
            _genericAttributeService = genericAttributeService;
            _rewardPointsOnDateSettingsService = rewardPointsOnDateSettingsService;
            _rewardPointService = rewardPointService;
            _storeService = storeService;
            _localizationService = localizationService;
            _rewardPointsSettings = rewardPointsSettings;
            _storeContext = storeContext;
            _settingService = settingService;
            _myRewardsPointsProgramService = myRewardsPointsProgramService;
            _rewardPointsForBirthdaySettings = rewardPointsForBirthdaySettings; 
        }

        #endregion

        #region Methods

        /// <summary>
        /// Executes a task
        /// </summary>
        public async System.Threading.Tasks.Task ExecuteAsync()
        {
            var store = await _storeContext.GetCurrentStoreAsync();
            var stores = await _storeService.GetAllStoresAsync();

            //find all settings of reward points that were to be awarded to the current date
            var allPastAwardedPointsSettings = await _rewardPointsOnDateSettingsService.GetAllRewardPointsOnDateSettings(date: DateTime.UtcNow);

            //get not yet awarded
            var notAwarded = new List<RewardPointsOnDateSettings>();

            foreach (var attribute in allPastAwardedPointsSettings)
            {
                var found = await _genericAttributeService.GetAttributeAsync<bool>(attribute, "CustomersAwardedOnDate");
                if (!found)
                    notAwarded.Add(attribute);
            }

            //and now award it
            foreach (var settings in notAwarded)
            {
                //find users with appropriate customer roles
                var customerRoles = settings.CustomerRoleId > 0 ? new[] { settings.CustomerRoleId } : null;
                var customers = await _customerService.GetAllCustomersAsync(customerRoleIds: customerRoles);

                //get stores for which current awarding is actual
                var storeIds = settings.StoreId > 0 || _rewardPointsSettings.PointsAccumulatedForAllStores
                    ? new[] { settings.StoreId > 0 ? settings.StoreId : store.Id }.ToList()
                    : stores.Select(store => store.Id).ToList();

                foreach (var storeId in storeIds)
                {
                    foreach (var customer in customers)
                    {
                        //get localized message for appropriate customer
                        var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;
                        var message = await _localizationService.GetLocalizedAsync(settings, setting => setting.Message, languageId);

                        //add reward points on specific date
                        await _rewardPointService.AddRewardPointsHistoryEntryAsync(customer, settings.Points, storeId, message);
                    }
                }

                //reward only once for each settings
                await _genericAttributeService.SaveAttributeAsync(settings, "CustomersAwardedOnDate", true);
            }

            if (_customerSettings.DateOfBirthEnabled)
            {
                var day = DateTime.UtcNow.Day;
                var month = DateTime.UtcNow.Month;

                var customersForBirthday = await _customerService.GetAllCustomersAsync(dayOfBirth: day, monthOfBirth: month);
                foreach (var customer in customersForBirthday)
                {
                    if (customer.DateOfBirth.HasValue)
                    {
                        //add reward points on birth date
                        var settings = await _settingService.LoadSettingAsync<RewardPointsForBirthdaySettings>(store.Id);

                        //get message for the current customer
                        var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;
                        var message = await _rewardPointsForBirthdaySettings.GetLocalizedSetting(settings => settings.Message, languageId, store.Id);
                        if (string.IsNullOrEmpty(message))
                            message = settings.Message;

                        var rewards = _myRewardsPointsProgramService.GetRewardPointsForBirthdayQueryAsync(customer.Id, store.Id, message);
                        if (rewards != null && rewards.Count() == 0)
                        {
                            //check whether delay is set
                            var activationDate = _myRewardsPointsProgramService.GetRewardPointsActivationDate(settings);

                            //whether points validity is set
                            DateTime? endDate = null;
                            if (_rewardPointsForBirthdaySettings.PointsValidity.HasValue)
                            {
                                if (_rewardPointsForBirthdaySettings.PointsValidity.Value > 0)
                                    endDate = (DateTime.UtcNow).AddDays(_rewardPointsForBirthdaySettings.PointsValidity.Value);
                            }

                            await _rewardPointService.AddRewardPointsHistoryEntryAsync(customer, settings.Points, store.Id, message, activatingDate: activationDate, endDate: endDate);
                        }
                    }
                }
            }

            #endregion
        }
    }
}
