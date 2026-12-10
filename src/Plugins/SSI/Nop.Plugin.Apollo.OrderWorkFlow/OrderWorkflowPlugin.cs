using Nop.Core;
using Nop.Data;
using Nop.Core.Domain.Cms;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Seo;
using Nop.Core.Domain.Stores;
using Nop.Core.Domain.Tax;
using Nop.Core.Infrastructure;
using Nop.Core.Domain.Messages;

using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Plugins;
using Nop.Services.Security;

using Nop.Web.Framework.Infrastructure;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.OrderWorkflow.Services;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;

namespace Nop.Plugin.Apollo.OrderWorkflow
{
    public class OrderWorkflowPlugin : BasePlugin, IMiscPlugin
    {

        int _maximumNumofOrders = 10;

        #region Fields

        protected readonly ILocalizationService _localizationService;
        protected readonly ISettingService _settingService;
        protected readonly IWebHelper _webHelper;
        protected readonly WidgetSettings _widgetSettings;
        protected readonly INopFileProvider _fileProvider;
        protected readonly IStoreContext _storeContext;
        protected readonly IRepository<EmailAccount> _emailAccountRepository;
        protected readonly IRepository<MessageTemplate> _messageTemplateRepository;
        protected readonly IRepository<Store> _storeRepository;
        protected readonly IRepository<Picture> _pictureRepository;
        protected readonly IRepository<Product> _productRepository;
        protected readonly IRepository<ProductAttribute> _productAttributeRepository;
        protected readonly IRepository<ProductTag> _productTagRepository;
        protected readonly IRepository<ProductTemplate> _productTemplateRepository;
        protected readonly IRepository<RelatedProduct> _relatedProductRepository;
        protected readonly IRepository<Category> _categoryRepository;
        protected readonly IRepository<CategoryTemplate> _categoryTemplateRepository;
        protected readonly IRepository<TaxCategory> _taxCategoryRepository;
        protected readonly IRepository<UrlRecord> _urlRecordRepository;
        protected readonly IOrderWorkflowService _orderWorkflowService;
        protected readonly IPermissionService _permissionService;
        protected readonly IOrderWorkflowInstallService _apolloInstallService;
        protected readonly IRepository<PermissionRecord> _permissionRecordRepository;
        protected readonly IWorkContext _workContext;
        protected readonly INotificationService _notificationService;
        protected readonly IOrderWorkflowInstallService _orderWorkflowInstallService;
        protected readonly OrderWorkflowAccessSettings _orderWorkflowAccessSettings;
        protected readonly OrderWorkflowSettings _orderWorkflowSettings;
        protected readonly IEncryptionService _encryptionService;

        SystemHelper _systemHelper = new SystemHelper();

        #endregion

        #region Ctor
        public OrderWorkflowPlugin(ILocalizationService localizationService,
            ISettingService settingService,
            IWebHelper webHelper,
            WidgetSettings widgetSettings,
            INopFileProvider fileProvider,
            IStoreContext storeContext,
            IRepository<EmailAccount> emailAccountRepository,
            IRepository<MessageTemplate> messageTemplateRepository,
            IRepository<Store> storeRepository,
            IRepository<Picture> pictureRepository,
            IRepository<Product> productRepository,
            IRepository<ProductAttribute> productAttributeRepository,
            IRepository<ProductTag> productTagRepository,
            IRepository<ProductTemplate> productTemplateRepository,
            IRepository<RelatedProduct> relatedProductRepository,
            IRepository<Category> categoryRepository,
            IRepository<CategoryTemplate> categoryTemplateRepository,
            IRepository<TaxCategory> taxCategoryRepository,
            IRepository<UrlRecord> urlRecordRepository,
            IOrderWorkflowService orderWorkflowService,
            IPermissionService permissionService,
            IOrderWorkflowInstallService apolloInstallService,
            IRepository<PermissionRecord> permissionRecordRepository,
            IWorkContext workContext,
            INotificationService notificationService,
            IOrderWorkflowInstallService orderWorkflowInstallService,
            OrderWorkflowAccessSettings orderWorkflowAccessSettings,
            OrderWorkflowSettings orderWorkflowSettings,
            IEncryptionService encryptionService)
            
        {
            _localizationService = localizationService;
            _settingService = settingService;
            _webHelper = webHelper;
            _widgetSettings = widgetSettings;
            _fileProvider = fileProvider;
            _emailAccountRepository = emailAccountRepository;
            _messageTemplateRepository = messageTemplateRepository;
            _storeContext = storeContext;
            _storeRepository = storeRepository;
            _pictureRepository = pictureRepository;
            _productRepository = productRepository;
            _productAttributeRepository = productAttributeRepository;
            _productTagRepository = productTagRepository;
            _productTemplateRepository = productTemplateRepository;
            _relatedProductRepository = relatedProductRepository;
            _categoryRepository = categoryRepository;
            _categoryTemplateRepository = categoryTemplateRepository;
            _taxCategoryRepository = taxCategoryRepository;
            _urlRecordRepository = urlRecordRepository;
            _orderWorkflowService = orderWorkflowService;
            _permissionService = permissionService;
            _apolloInstallService = apolloInstallService;
            _permissionRecordRepository = permissionRecordRepository;
            _workContext = workContext;
            _notificationService = notificationService;
            _orderWorkflowInstallService = orderWorkflowInstallService;
            _orderWorkflowAccessSettings = orderWorkflowAccessSettings;
            _orderWorkflowSettings = orderWorkflowSettings;
            _encryptionService = encryptionService;
        }

        #endregion

        #region Methods

        public IList<string> GetWidgetZones()
        {
            return new List<string> { PublicWidgetZones.HomepageTop };
        }

        public override string GetConfigurationPageUrl()
        {
            return _webHelper.GetStoreLocation() + "Admin/OrderWorkflow/Configure";
        }

        public string GetWidgetViewComponentName(string widgetZone)
        {
            return "OrderWorkflow";
        }

        /// <summary>
        /// Install the plugin
        /// </summary>
        /// <returns>A task that represents the asynchronous operation</returns>
        public override async Task InstallAsync()
        {
            string dateInstall = DateTime.Now.Date.ToString();
            var demoDateInstall = DateTime.Parse(dateInstall).AddDays(14);
            Guid pKeyInstall = _systemHelper.DateToGuid(demoDateInstall);
            string publicKeyInstall = pKeyInstall.ToString();
            publicKeyInstall = publicKeyInstall.Substring(0, 27) + "A00010000"; // Access OrderWorkflow System for Demo
            string urlInstall = _systemHelper.GetDomainNameFromHost((await _storeContext.GetCurrentStoreAsync()).Url);
            string privateKeyInstall = _encryptionService.EncryptText(urlInstall, publicKeyInstall);

            string message = string.Format("Installing plugin {0} for Store {1} with PublicKey {2} and PrivateKey {3}",
                SystemHelper.OrderWorkflowDefaults.SystemName, urlInstall, publicKeyInstall, privateKeyInstall);

            var orderWorkflowAccessSettings = await _settingService.LoadSettingAsync<OrderWorkflowAccessSettings>();
            orderWorkflowAccessSettings.AccessOrderWorkflow = false;
            await _settingService.SaveSettingAsync(orderWorkflowAccessSettings);

            var orderWorkflowInstallSettings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>();

            bool settingsExist = await _settingService.SettingExistsAsync(orderWorkflowInstallSettings, x => x.DeleteTablesOnUninstall, 0);

            if (!settingsExist)
            {
                orderWorkflowInstallSettings.PublicKey = publicKeyInstall;
                orderWorkflowInstallSettings.PrivateKey = privateKeyInstall;
                orderWorkflowInstallSettings.Enabled = false;
                orderWorkflowInstallSettings.OrderWorkflowEnabled = false;
                orderWorkflowInstallSettings.OrderWorkflowURLPattern = "workflow";
                orderWorkflowInstallSettings.MaximumNumofNights = _maximumNumofOrders;
                orderWorkflowInstallSettings.DeleteTablesOnUninstall = false;
                orderWorkflowInstallSettings.ProductAttributeIds = string.Empty;
                orderWorkflowInstallSettings.AttachFileLocation = "~/wwwroot/images/uploaded/";
                orderWorkflowInstallSettings.UseCheckoutAttributes = false;
                orderWorkflowInstallSettings.TestMode = false;
                orderWorkflowInstallSettings.SalesProductExtensionTypeIds = ((int)CoreSystemHelper.SystemMode.OrderWorkflow).ToString();
                orderWorkflowInstallSettings.ProcessingProductExtensionTypeIds = ((int)CoreSystemHelper.SystemMode.OrderWorkflow).ToString();
                orderWorkflowInstallSettings.DeliveryProductExtensionTypeIds = ((int)CoreSystemHelper.SystemMode.OrderWorkflow).ToString();
                orderWorkflowInstallSettings.FamilyEventsSalesProductExtensionTypeIds = ((int)CoreSystemHelper.SystemMode.FamilyEvents).ToString();
                orderWorkflowInstallSettings.ReservationSalesProductExtensionTypeIds = ((int)CoreSystemHelper.SystemMode.Calendar).ToString();

                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.PublicKey);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.PrivateKey);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.Enabled);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.TestMode);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.OrderWorkflowEnabled);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.OrderWorkflowURLPattern);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.MaximumNumofNights);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.DeleteTablesOnUninstall);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.ProductAttributeIds);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.AttachFileLocation);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.SalesProductExtensionTypeIds);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.ProcessingProductExtensionTypeIds);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.DeliveryProductExtensionTypeIds);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.FamilyEventsSalesProductExtensionTypeIds);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.ReservationSalesProductExtensionTypeIds);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.DaysUntilFirstPaymentReminder);
                await _settingService.SaveSettingAsync(orderWorkflowInstallSettings, x => x.DaysBetweenPaymentReminders);

                //locales
                var resourcesList = new Dictionary<string, string>
                {
                    ["Plugin.Apollo.OrderWorkflow.Title"] = "Order Workflow System",
                    ["Plugin.Apollo.OrderWorkflow.Note.Restart"] = "Please restart the application once a configure has been modified.",
                    ["Plugin.Apollo.OrderWorkflow.Note"] = "Sample Data will be installed when a system (Order Workflow) is enabled for All Stores. To display the demonstration data in other stores manually adjust the Product and Category Records. Ensure the End Date Attribute Display Order is Higher than Start Date in Product Attributes",

                    ["Plugin.Apollo.OrderWorkflow.PublicKey"] = "Licence Key",
                    ["Plugin.Apollo.OrderWorkflow.PublicKey.Hint"] = "Please enter the Access Key provided",

                    ["Plugin.Apollo.OrderWorkflow.PrivateKey"] = "Licence Key",
                    ["Plugin.Apollo.OrderWorkflow.PrivateKey.Hint"] = "Enter the Private Licence Key supplied via email after plugin purchase",

                    ["Plugin.Apollo.OrderWorkflow.IsEnabled"] = "Plugin Enabled",
                    ["Plugin.Apollo.OrderWorkflow.IsEnabled.Hint"] = "Check to enable the OrderWorkflow plugin.",

                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowIsEnabled"] = "OrderWorkflow System Enabled",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowIsEnabled.Hint"] = "Check to enable the Booking System and load the default configuration",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowURLPattern"] = "OrderWorkflow URL Pattern",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowURLPattern.Hint"] = "Enter the URL pattern token for Order Workflow Products",

                    ["Plugin.Apollo.OrderWorkflow.ProductAttribute"] = "Hidden Product Attribute",
                    ["Plugin.Apollo.OrderWorkflow.ProductAttribute.Hint"] = "Select Product Attributes which are Hidden in the Booking form",

                    ["Plugin.Apollo.OrderWorkflow.CheckoutAttribute"] = "Checkout Attributes",
                    ["Plugin.Apollo.OrderWorkflow.CheckoutAttribute.Hint"] = "Select Checkout Attributes which are associated with Order Workflow Products",
                    ["Plugin.Apollo.OrderWorkflow.ZeroValueCheckoutAttribute"] = "Zero Value Checkout Attributes",
                    ["Plugin.Apollo.OrderWorkflow.ZeroValueCheckoutAttribute.Hint"] = "Select Checkout Attributes which are associated with zero value Products",
                    ["Plugin.Apollo.OrderWorkflow.CheckoutAttribute.NoCheckoutAttributesAvailable"] = "No Checkout Attributes are available for selection",

                    ["Plugin.Apollo.OrderWorkflow.MaximumNumofNights"] = "Maximum Number of Orders",
                    ["Plugin.Apollo.OrderWorkflow.MaximumNumofNights.Hint"] = "Select Maximum Number of Orders to display",

                    ["Plugin.Apollo.OrderWorkflow.DeleteTablesOnUninstall"] = "Delete Tables on Uninstall",
                    ["Plugin.Apollo.OrderWorkflow.DeleteTablesOnUninstall.Hint"] = "Select to Delete Tables when Plugin Uninstalled",

                    ["Plugin.Apollo.OrderWorkflow.DeleteConfigurationDataOnUninstall"] = "Delete Configuration Data on Uninstall",
                    ["Plugin.Apollo.OrderWorkflow.DeleteConfigurationDataOnUninstall.Hint"] = "Select to Delete Configuration Data and Templates when Plugin Uninstalled",

                    ["Plugin.Apollo.OrderWorkflow.AttachFileLocation"] = "Attachment Files Directory Location",
                    ["Plugin.Apollo.OrderWorkflow.AttachFileLocation.Hint"] = "Enter the directory location where files are stored e.g. ~/wwwroot/files/exportimport",

                    ["Plugin.Apollo.OrderWorkflow.SalesProductExtensionTypes"] = "Sales Product Extension Types",
                    ["Plugin.Apollo.OrderWorkflow.SalesProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Sales workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                    ["Plugin.Apollo.OrderWorkflow.ProcessingProductExtensionTypes"] = "Processing Product Extension Types",
                    ["Plugin.Apollo.OrderWorkflow.ProcessingProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Processing workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                    ["Plugin.Apollo.OrderWorkflow.DeliveryProductExtensionTypes"] = "Delivery Product Extension Types",
                    ["Plugin.Apollo.OrderWorkflow.DeliveryProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Delivery workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                    ["Plugin.Apollo.OrderWorkflow.FamilyEventsSalesProductExtensionTypes"] = "Family Events Sales Product Extension Types",
                    ["Plugin.Apollo.OrderWorkflow.FamilyEventsSalesProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Family Events Sales workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                    ["Plugin.Apollo.OrderWorkflow.ReservationSalesProductExtensionTypes"] = "Reservation Sales Product Extension Types",
                    ["Plugin.Apollo.OrderWorkflow.ReservationSalesProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Reservation Sales workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",

                    ["Plugin.Apollo.OrderWorkflow.Menu"] = "Order Workflow System",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowSales"] = "Order Sales",
                    ["Plugin.Apollo.OrderWorkflow.FamilyEventsSales"] = "Family Events Sales",
                    ["Plugin.Apollo.OrderWorkflow.ReservationSales"] = "Reservation Sales",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowProcess"] = "Process Orders",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowDelivery"] = "Order Delivery",
                    ["Plugin.Apollo.OrderWorkflow.Configure"] = "Configure System",
                    ["Plugin.Apollo.OrderWorkflow.Manage"] = "Manage System",

                    ["Plugin.Apollo.OrderWorkflow.Configure.Settings"] = "Plugin Configuration",
                    ["Plugin.Apollo.OrderWorkflow.Configure.ProductSettings"] = "Product Configuration",
                    ["Plugin.Apollo.OrderWorkflow.FamilyTickets.Export"] = "Export Family Tickets",
                    ["Plugin.Apollo.OrderWorkflow.FamilyTickets.Export.Selected"] = "Export Family Tickets (Selected)",

                    ["Plugin.Apollo.OrderWorkflow.DaysUntilFirstPaymentReminder"] = "Days until first payment reminder",
                    ["Plugin.Apollo.OrderWorkflow.DaysUntilFirstPaymentReminder.Hint"] = "Wait this many days after the order is placed before emailing the member about unpaid balance.",
                    ["Plugin.Apollo.OrderWorkflow.DaysBetweenPaymentReminders"] = "Days between payment reminders",
                    ["Plugin.Apollo.OrderWorkflow.DaysBetweenPaymentReminders.Hint"] = "If still unpaid, wait this many days after the last reminder before emailing again.",

                };

                await _localizationService.AddOrUpdateLocaleResourceAsync(resourcesList);

                await _orderWorkflowInstallService.InstallPermissionsAsync(true);
                await _orderWorkflowInstallService.EnsurePaymentNotificationArtifactsAsync();

            }

            await base.InstallAsync();

        }

        /// <summary>
        /// Apply settings and localization introduced by the configurable workflow-stage type lists.
        /// </summary>
        public override async Task UpdateAsync(string currentVersion, string targetVersion)
        {
            var orderWorkflowSettings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>();

            if (!await _settingService.SettingExistsAsync(orderWorkflowSettings, x => x.SalesProductExtensionTypeIds, 0))
                await _settingService.SaveSettingAsync(orderWorkflowSettings, x => x.SalesProductExtensionTypeIds);

            if (!await _settingService.SettingExistsAsync(orderWorkflowSettings, x => x.ProcessingProductExtensionTypeIds, 0))
                await _settingService.SaveSettingAsync(orderWorkflowSettings, x => x.ProcessingProductExtensionTypeIds);

            if (!await _settingService.SettingExistsAsync(orderWorkflowSettings, x => x.DeliveryProductExtensionTypeIds, 0))
                await _settingService.SaveSettingAsync(orderWorkflowSettings, x => x.DeliveryProductExtensionTypeIds);

            if (!await _settingService.SettingExistsAsync(orderWorkflowSettings, x => x.FamilyEventsSalesProductExtensionTypeIds, 0))
                await _settingService.SaveSettingAsync(orderWorkflowSettings, x => x.FamilyEventsSalesProductExtensionTypeIds);

            if (!await _settingService.SettingExistsAsync(orderWorkflowSettings, x => x.ReservationSalesProductExtensionTypeIds, 0))
                await _settingService.SaveSettingAsync(orderWorkflowSettings, x => x.ReservationSalesProductExtensionTypeIds);

            if (!await _settingService.SettingExistsAsync(orderWorkflowSettings, x => x.DaysUntilFirstPaymentReminder, 0))
            {
                orderWorkflowSettings.DaysUntilFirstPaymentReminder = 4;
                await _settingService.SaveSettingAsync(orderWorkflowSettings, x => x.DaysUntilFirstPaymentReminder);
            }

            if (!await _settingService.SettingExistsAsync(orderWorkflowSettings, x => x.DaysBetweenPaymentReminders, 0))
            {
                orderWorkflowSettings.DaysBetweenPaymentReminders = 3;
                await _settingService.SaveSettingAsync(orderWorkflowSettings, x => x.DaysBetweenPaymentReminders);
            }

            await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
            {
                ["Plugin.Apollo.OrderWorkflow.SalesProductExtensionTypes"] = "Sales Product Extension Types",
                ["Plugin.Apollo.OrderWorkflow.SalesProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Sales workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                ["Plugin.Apollo.OrderWorkflow.ProcessingProductExtensionTypes"] = "Processing Product Extension Types",
                ["Plugin.Apollo.OrderWorkflow.ProcessingProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Processing workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                ["Plugin.Apollo.OrderWorkflow.DeliveryProductExtensionTypes"] = "Delivery Product Extension Types",
                ["Plugin.Apollo.OrderWorkflow.DeliveryProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Delivery workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                ["Plugin.Apollo.OrderWorkflow.FamilyEventsSalesProductExtensionTypes"] = "Family Events Sales Product Extension Types",
                ["Plugin.Apollo.OrderWorkflow.FamilyEventsSalesProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Family Events Sales workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                ["Plugin.Apollo.OrderWorkflow.ReservationSalesProductExtensionTypes"] = "Reservation Sales Product Extension Types",
                ["Plugin.Apollo.OrderWorkflow.ReservationSalesProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Reservation Sales workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                ["Plugin.Apollo.OrderWorkflow.FamilyEventsSales"] = "Family Events Sales",
                ["Plugin.Apollo.OrderWorkflow.ReservationSales"] = "Reservation Sales",
                ["Plugin.Apollo.OrderWorkflow.FamilyTickets.Export"] = "Export Family Tickets",
                ["Plugin.Apollo.OrderWorkflow.FamilyTickets.Export.Selected"] = "Export Family Tickets (Selected)",
                ["Plugin.Apollo.OrderWorkflow.DaysUntilFirstPaymentReminder"] = "Days until first payment reminder",
                ["Plugin.Apollo.OrderWorkflow.DaysUntilFirstPaymentReminder.Hint"] = "Wait this many days after the order is placed before emailing the member about unpaid balance.",
                ["Plugin.Apollo.OrderWorkflow.DaysBetweenPaymentReminders"] = "Days between payment reminders",
                ["Plugin.Apollo.OrderWorkflow.DaysBetweenPaymentReminders.Hint"] = "If still unpaid, wait this many days after the last reminder before emailing again."
            });

            await _orderWorkflowInstallService.EnsurePaymentNotificationArtifactsAsync();

            await base.UpdateAsync(currentVersion, targetVersion);
        }

        /// <summary>
        /// Uninstall the plugin
        /// </summary>
        /// <returns>A task that represents the asynchronous operation</returns>
        public override async Task UninstallAsync()
        {
            //locales

            var orderWorkflowUninstallSettings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>();

            if (_orderWorkflowSettings.DeleteConfigurationDataOnUninstall)
            {

                if (_orderWorkflowSettings.Enabled)
                {
                    await _orderWorkflowInstallService.InstallLocalisationAsync(false);
                    _orderWorkflowSettings.Enabled = false;
                }

                await _apolloInstallService.InstallLocalisationAsync(false);
                await _apolloInstallService.InstallPermissionsAsync(false);

                //locales
                var resourcesList = new Dictionary<string, string>
                {
                    ["Plugin.Apollo.OrderWorkflow.Title"] = "Order Workflow System",
                    ["Plugin.Apollo.OrderWorkflow.Note.Restart"] = "Please restart the application once a configure has been modified.",
                    ["Plugin.Apollo.OrderWorkflow.Note"] = "Sample Data will be installed when a system (Order Workflow) is enabled for All Stores. To display the demonstration data in other stores manually adjust the Product and Category Records. Ensure the End Date Attribute Display Order is Higher than Start Date in Product Attributes",

                    ["Plugin.Apollo.OrderWorkflow.PublicKey"] = "Public Key",
                    ["Plugin.Apollo.OrderWorkflow.PublicKey.Hint"] = "Please enter the Access Key provided",

                    ["Plugin.Apollo.OrderWorkflow.PrivateKey"] = "Private Key",
                    ["Plugin.Apollo.OrderWorkflow.PrivateKey.Hint"] = "Enter the Private Licence Key supplied via email after plugin purchase",

                    ["Plugin.Apollo.OrderWorkflow.IsEnabled"] = "Plugin Enabled",
                    ["Plugin.Apollo.OrderWorkflow.IsEnabled.Hint"] = "Check to enable the OrderWorkflow plugin.",

                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowIsEnabled"] = "OrderWorkflow System Enabled",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowIsEnabled.Hint"] = "Check to enable the Booking System and load the default configuration",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowURLPattern"] = "OrderWorkflow URL Pattern",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowURLPattern.Hint"] = "Enter the URL pattern token for Order Workflow Products",

                    ["Plugin.Apollo.OrderWorkflow.ProductAttribute"] = "Hidden Product Attribute",
                    ["Plugin.Apollo.OrderWorkflow.ProductAttribute.Hint"] = "Select Product Attributes which are Hidden in the Booking form",

                    ["Plugin.Apollo.OrderWorkflow.CheckoutAttribute"] = "Checkout Attributes",
                    ["Plugin.Apollo.OrderWorkflow.CheckoutAttribute.Hint"] = "Select Checkout Attributes which are associated with Order Workflow Products",
                    ["Plugin.Apollo.OrderWorkflow.ZeroValueCheckoutAttribute"] = "Zero Value Checkout Attributes",
                    ["Plugin.Apollo.OrderWorkflow.ZeroValueCheckoutAttribute.Hint"] = "Select Checkout Attributes which are associated with zero value Products",
                    ["Plugin.Apollo.OrderWorkflow.CheckoutAttribute.NoCheckoutAttributesAvailable"] = "No Checkout Attributes are available for selection",

                    ["Plugin.Apollo.OrderWorkflow.MaximumNumofNights"] = "Maximum Number of Orders",
                    ["Plugin.Apollo.OrderWorkflow.MaximumNumofNights.Hint"] = "Select Maximum Number of Orders to display",

                    ["Plugin.Apollo.OrderWorkflow.DeleteTablesOnUninstall"] = "Delete Tables on Uninstall",
                    ["Plugin.Apollo.OrderWorkflow.DeleteTablesOnUninstall.Hint"] = "Select to Delete Tables when Plugin Uninstalled",

                    ["Plugin.Apollo.OrderWorkflow.DeleteConfigurationDataOnUninstall"] = "Delete Configuration Data on Uninstall",
                    ["Plugin.Apollo.OrderWorkflow.DeleteConfigurationDataOnUninstall.Hint"] = "Select to Delete Configuration Data and Templates when Plugin Uninstalled",

                    ["Plugin.Apollo.OrderWorkflow.AttachFileLocation"] = "Attachment Files Directory Location",
                    ["Plugin.Apollo.OrderWorkflow.AttachFileLocation.Hint"] = "Enter the directory location where files are stored e.g. ~/wwwroot/files/exportimport",

                    ["Plugin.Apollo.OrderWorkflow.SalesProductExtensionTypes"] = "Sales Product Extension Types",
                    ["Plugin.Apollo.OrderWorkflow.SalesProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Sales workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                    ["Plugin.Apollo.OrderWorkflow.ProcessingProductExtensionTypes"] = "Processing Product Extension Types",
                    ["Plugin.Apollo.OrderWorkflow.ProcessingProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Processing workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                    ["Plugin.Apollo.OrderWorkflow.DeliveryProductExtensionTypes"] = "Delivery Product Extension Types",
                    ["Plugin.Apollo.OrderWorkflow.DeliveryProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Delivery workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                    ["Plugin.Apollo.OrderWorkflow.FamilyEventsSalesProductExtensionTypes"] = "Family Events Sales Product Extension Types",
                    ["Plugin.Apollo.OrderWorkflow.FamilyEventsSalesProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Family Events Sales workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",
                    ["Plugin.Apollo.OrderWorkflow.ReservationSalesProductExtensionTypes"] = "Reservation Sales Product Extension Types",
                    ["Plugin.Apollo.OrderWorkflow.ReservationSalesProductExtensionTypes.Hint"] = "Select the Apollo Product Extension Types displayed in the Reservation Sales workflow view. Select AccessAll to display all otherwise eligible product orders, including products with no Product Extension Type record.",

                    ["Plugin.Apollo.OrderWorkflow.Menu"] = "Order Workflow System",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowSales"] = "Order Sales",
                    ["Plugin.Apollo.OrderWorkflow.FamilyEventsSales"] = "Family Events Sales",
                    ["Plugin.Apollo.OrderWorkflow.ReservationSales"] = "Reservation Sales",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowProcess"] = "Process Orders",
                    ["Plugin.Apollo.OrderWorkflow.OrderWorkflowDelivery"] = "Order Delivery",
                    ["Plugin.Apollo.OrderWorkflow.Configure"] = "Configure System",
                    ["Plugin.Apollo.OrderWorkflow.Manage"] = "Manage System",

                    ["Plugin.Apollo.OrderWorkflow.Configure.Settings"] = "Plugin Configuration",
                    ["Plugin.Apollo.OrderWorkflow.Configure.ProductSettings"] = "Product Configuration",

                };

                foreach (var item in resourcesList)
                    await _localizationService.DeleteLocaleResourceAsync(item.Key);

                await _settingService.DeleteSettingAsync<OrderWorkflowAccessSettings>();
                await _settingService.DeleteSettingAsync<OrderWorkflowSettings>();
            }
                
            await base.UninstallAsync();
        }

        #endregion

    }
}
