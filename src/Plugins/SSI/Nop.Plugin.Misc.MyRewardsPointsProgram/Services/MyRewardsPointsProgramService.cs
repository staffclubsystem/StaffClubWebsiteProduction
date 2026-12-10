using System;
using System.Globalization;
using System.Threading.Tasks;
using Nop.Core;
using Nop.Data;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Events;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Security;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Security;
using System.Linq;
using Nop.Services.Configuration;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Services
{
    public partial class MyRewardsPointsProgramService : IMyRewardsPointsProgramService
    {

        #region Fields

        protected readonly IEventPublisher _eventPublisher;
        protected readonly IRepository<Order> _orderRepository;
        protected readonly IRepository<OrderItem> _orderItemRepository;
        protected readonly IRepository<Product> _productRepository;
        protected readonly IOrderService _orderService;
        protected readonly IProductService _productService;
        protected readonly IProductAttributeService _productAttributeService;
        protected readonly IProductTemplateService _productTemplateService;
        protected readonly IStoreContext _storeContext;
        protected readonly IPermissionService _permissionService;
        protected readonly ILocalizationService _localizationService;
        protected readonly ILogger _logger;
        protected readonly IWorkContext _workContext;
        protected readonly IDateTimeHelper _dateTimeHelper;
        protected readonly IGenericAttributeService _genericAttributeService;
        protected readonly IAddressService _addressService;
        protected readonly MyRewardsPointsProgramSettings _myRewardsPointsProgramSettings;
        protected readonly IRepository<RewardPointsHistory> _rewardPointsHistoryRepository;
        protected readonly RewardPointsSettings _rewardPointsSettings;
        protected readonly IEncryptionService _encryptionService;
        protected readonly ISettingService _settingService;

        SystemHelper _systemHelper = new SystemHelper();

        #endregion

        #region Ctor

        public MyRewardsPointsProgramService(IEventPublisher eventPublisher,
            IRepository<Order> orderRepository,
            IRepository<OrderItem> orderItemRepository,
            IRepository<Product> productRepository,
            IOrderService orderService,
            IProductService productService,
            IProductAttributeService productAttributeService,
            IProductTemplateService productTemplateService,
            IStoreContext storeContext,
            IPermissionService permissionService,
            ILocalizationService localizationService,
            ILogger logger,
            IWorkContext workContext,
            IDateTimeHelper dateTimeHelper,
            IGenericAttributeService genericAttributeService,
            IAddressService addressService,
            MyRewardsPointsProgramSettings myRewardsPointsProgramSettings,
            IRepository<RewardPointsHistory> rewardPointsHistoryRepository,
            RewardPointsSettings rewardPointsSettings,
            IEncryptionService encryptionService,
            ISettingService settingService)
        {
            _eventPublisher = eventPublisher;
            _orderRepository = orderRepository;
            _orderItemRepository = orderItemRepository;
            _productRepository = productRepository;
            _orderService = orderService;
            _productService = productService;
            _productAttributeService = productAttributeService;
            _productTemplateService = productTemplateService;
            _storeContext = storeContext;
            _permissionService = permissionService;
            _localizationService = localizationService;
            _logger = logger;
            _workContext = workContext;
            _dateTimeHelper = dateTimeHelper;
            _genericAttributeService = genericAttributeService;
            _addressService = addressService;
            _myRewardsPointsProgramSettings = myRewardsPointsProgramSettings;
            _rewardPointsHistoryRepository = rewardPointsHistoryRepository;
            _rewardPointsSettings = rewardPointsSettings;
            _encryptionService = encryptionService;
            _settingService = settingService;
        }

        #endregion

        #region Methods

        public async Task<bool> AuthorizeAsync(SystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "")
        {
            var store = await _storeContext.GetCurrentStoreAsync();
            string dateInstall = DateTime.Now.Date.ToString();
            var demoDateInstall = DateTime.Parse(dateInstall).AddDays(14);
            Guid pKeyInstall = _systemHelper.DateToGuid(demoDateInstall);
            string publicKeyInstall = pKeyInstall.ToString();
            string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);
            string privateKeyInstall = _encryptionService.EncryptText(urlInstall, publicKeyInstall);

            string pKey = string.Empty;
            bool hasKey = false;
            string key = !string.IsNullOrEmpty(publicKey) ? publicKey : _myRewardsPointsProgramSettings.PublicKey;
            if (key != null)
            {
                if (key.ToString() == "25f9e6d8-d2a8-48fc-bd91-0b40745c092b") // System Access
                    hasKey = true;
                else if (key.ToString() != "25f9e6d8-d2a8-48fc-bd91-0b40745c092b")
                {
                    try
                    {
                        // Purchase Key
                        string sKey = _encryptionService.EncryptText("Licence", key);
                        pKey = (!string.IsNullOrEmpty(privateKey) ? privateKey : _myRewardsPointsProgramSettings.PrivateKey);
                        if (sKey != pKey)
                        {
                            _myRewardsPointsProgramSettings.PrivateKey = sKey;
                            await _settingService.SaveSettingAsync(_myRewardsPointsProgramSettings);
                            hasKey = true;
                        }
                        else if (sKey == pKey)
                        {
                            hasKey = true;
                        }
                    }
                    catch (Exception exc)
                    {
                        string message = string.Format("Error checking licence for Store {1} with PublicKey {2} and PrivateKey {3}",
                            "SSI.Misc.MyRewardsPointsProgram", urlInstall, key, pKey);
                        await _logger.ErrorAsync(message, exc);
                    }
                }
            }

            if (hasKey)
            {
                PermissionRecord acesss = _systemHelper.GetAccessPermission(requestedAccess);
                return await _permissionService.AuthorizeAsync(acesss);
            }

            return false;
        }

        /// <summary>
        /// Place log in system log
        /// </summary>
        public async Task MyRewardsPointsProgramServiceLog(LogLevel logLevel, string shortMessage, string fullMessage = "", Customer customer = null)
        {
            if (_myRewardsPointsProgramSettings.ErrorLogging)
            await _logger.InsertLogAsync(logLevel, shortMessage, fullMessage, customer);
        }

        public async Task<string> GetLocalisedShortDateFormat()
        {
            var language = await _workContext.GetWorkingLanguageAsync();
            string shortDatePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortDatePattern;
            string toShortFormat = "DD/MM/YYYY";  // Default pattern

            if (shortDatePattern.Contains("M/d/") || shortDatePattern.Contains("MM/dd/") ||
                shortDatePattern.Contains("M.d.") || shortDatePattern.Contains("MM.dd."))
            {
                // US or others cultures pattern
                toShortFormat = "MM/DD/YYYY";
            }

            return (toShortFormat);
        }

        public async Task<string> GetLocalisedLongDateFormat()
        {
            var language = await _workContext.GetWorkingLanguageAsync();

            string shortDatePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortDatePattern;
            string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

            string toLongFormat = "DD/MM/YYYY";  // Default pattern

            if (shortDatePattern.Contains("M/d/") || shortDatePattern.Contains("MM/dd/") ||
                shortDatePattern.Contains("M.d.") || shortDatePattern.Contains("MM.dd."))
            {
                //US or others cultures pattern
                toLongFormat = "MM/DD/YYYY";
            }

            if (shortTimePattern.Contains("h:"))
                toLongFormat += " " + "h:mm A";
            else if (shortTimePattern.Contains("H:"))
                toLongFormat += " " + "H:mm A";
            else
                toLongFormat += " " + "HH:mm A";

            return (toLongFormat);
        }

        public async Task<string> GetLocalisedDisplayLongDateFormat()
        {
            var language = await _workContext.GetWorkingLanguageAsync();

            string shortDatePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortDatePattern;
            string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

            string toDisplayFormat = "dd/MM/yyyy"; // Default pattern

            if (shortDatePattern.Contains("M/d/") || shortDatePattern.Contains("MM/dd/") ||
                shortDatePattern.Contains("M.d.") || shortDatePattern.Contains("MM.dd."))
            {
                //US or others cultures pattern
                toDisplayFormat = "MM/dd/yyyy";
            }

            if (shortTimePattern.Contains("h:"))
                toDisplayFormat += " " + "h:mm tt";
            else if (shortTimePattern.Contains("H:"))
                toDisplayFormat += " " + "H:mm tt";
            else
                toDisplayFormat += " " + "HH:mm tt";

            return (toDisplayFormat);
        }

        public async Task<string> GetLocalisedDisplayShortDateFormat()
        {
            var language = await _workContext.GetWorkingLanguageAsync();

            string shortDatePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortDatePattern;

            string toDisplayFormat = "dd/MM/yyyy"; // Default pattern

            if (shortDatePattern.Contains("M/d/") || shortDatePattern.Contains("MM/dd/") ||
                shortDatePattern.Contains("M.d.") || shortDatePattern.Contains("MM.dd."))
            {
                //US or others cultures pattern
                toDisplayFormat = "MM/dd/yyyy";
            }

            return (toDisplayFormat);
        }

        /// <summary>
        /// Get query to load reward points history for birthday
        /// </summary>
        /// <param name="customerId">Customer identifier; pass 0 to load all records</param>
        /// <param name="storeId">Store identifier; pass null to load all records</param>
        /// <param name="birthdate">Birth date</param>
        /// <param name="showNotActivated">Whether to load reward points that did not yet activated</param>
        /// <returns>
        /// A task that represents the asynchronous operation
        /// The task result contains the query to load reward points history
        /// </returns>
        public virtual IQueryable<RewardPointsHistory> GetRewardPointsForBirthdayQueryAsync(int customerId, int? storeId, string message)
        {
            var query = _rewardPointsHistoryRepository.Table;

            //filter by customer
            if (customerId > 0)
                query = query.Where(historyEntry => historyEntry.CustomerId == customerId);

            //filter by store
            if (!_rewardPointsSettings.PointsAccumulatedForAllStores && storeId > 0)
                query = query.Where(historyEntry => historyEntry.StoreId == storeId);

            query = query.Where(historyEntry => historyEntry.Message.ToLower().Contains(message.ToLower()));

            var lastYear = DateTime.UtcNow.AddYears(-1).AddDays(1);
            query = query.Where(historyEntry => historyEntry.CreatedOnUtc.Date > lastYear);

            return query;
        }


        /// <summary>
        /// Get reward points activation date
        /// </summary>
        /// <param name="settings">Reward points settings</param>
        /// <returns>Date and time or null for the instant activation</returns>
        public DateTime? GetRewardPointsActivationDate(RewardPointsSettings settings)
        {
            if (settings.ActivationDelay <= 0)
                return null;

            var delayPeriod = (RewardPointsActivatingDelayPeriod)settings.ActivationDelayPeriodId;
            var delayInHours = delayPeriod.ToHours(settings.ActivationDelay);

            return DateTime.UtcNow.AddHours(delayInHours);
        }

        #endregion

    }

}
