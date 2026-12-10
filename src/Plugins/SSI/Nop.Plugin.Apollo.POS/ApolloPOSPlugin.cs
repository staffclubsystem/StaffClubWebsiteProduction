using Nop.Core;
using Nop.Data;
using Nop.Core.Domain.Cms;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Media;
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
using Nop.Services.Stores;

using Nop.Web.Framework.Infrastructure;

using Nop.Plugin.Apollo.POS.Services;
using Nop.Plugin.Apollo.POS.Settings;

namespace Nop.Plugin.Apollo.POS;

public class ApolloPOSPlugin : BasePlugin, IMiscPlugin
{

    #region Fields

    protected readonly IWorkContext _workContext;
    protected readonly IStoreService _storeService;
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
    protected readonly IApolloPOSInstallService _apolloPOSInstallService;
    protected readonly INotificationService _notificationService;
    protected readonly ApolloPOSSettings _apolloPOSSettings;
    protected readonly ApolloStatusColorSettings _apolloStatusColorSettings;
    protected readonly ApolloAccessSettings _apolloAccessSettings;
    protected readonly IEncryptionService _encryptionService;

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor

    public ApolloPOSPlugin(IWorkContext workContext, 
        IStoreService storeService,
        ILocalizationService localizationService,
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
        IApolloPOSInstallService apolloPOSInstallService,
        INotificationService notificationService,
        ApolloPOSSettings apolloPOSSettings,
        ApolloStatusColorSettings apolloStatusColorSettings,
        ApolloAccessSettings apolloAccessSettings,
        IEncryptionService encryptionService)            
    {
        _workContext = workContext;
        _storeService = storeService;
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
        _apolloPOSInstallService = apolloPOSInstallService;
        _notificationService = notificationService;
        _apolloPOSSettings = apolloPOSSettings;
        _apolloStatusColorSettings = apolloStatusColorSettings;
        _apolloAccessSettings = apolloAccessSettings;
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
        return _webHelper.GetStoreLocation() + "Admin/ApolloPOS/Configure";
    }

    public string GetWidgetViewComponentName(string widgetZone)
    {
        return "Apollo";
    }

    /// <summary>
    /// Install the plugin
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task InstallAsync()
    {
        var store = await _storeService.GetStoreByIdAsync(0);
        if (store == null)
            store = await _storeContext.GetCurrentStoreAsync();

        var publicKeyInstall = _systemHelper.DateToGuid(DateTime.Today.AddDays(14)).ToString();
        publicKeyInstall = publicKeyInstall.Substring(0, 27) + "A00001111"; // Access all Systems for Demo
        string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);
        string privateKeyInstall = _encryptionService.EncryptText(urlInstall, publicKeyInstall);

        var apolloPOSSettings = await _settingService.LoadSettingAsync<ApolloPOSSettings>();

        if (apolloPOSSettings.Enabled)
        {
            // Settings remain from last installation
            apolloPOSSettings.Enabled = false;
            await _settingService.SaveSettingAsync(apolloPOSSettings);
        }
        else
        {
            apolloPOSSettings.PublicKey = publicKeyInstall;
            apolloPOSSettings.PrivateKey = privateKeyInstall;
            apolloPOSSettings.Enabled = false;
            apolloPOSSettings.DeleteTablesOnUninstall = false;
            apolloPOSSettings.DeleteConfigurationDataOnUninstall = false;
            apolloPOSSettings.TestMode = false;
            apolloPOSSettings.AttachFileLocation = "~/wwwroot/images/uploaded/";
            apolloPOSSettings.DepositProductIds = string.Empty;
            apolloPOSSettings.DepositAmount = 0m;

            await _settingService.SaveSettingAsync(apolloPOSSettings);

            var apolloStatusColorSettings = new ApolloStatusColorSettings(); // Setup default colours
            await _settingService.SaveSettingAsync(apolloStatusColorSettings);

            var apolloAccessSettings = await _settingService.LoadSettingAsync<ApolloAccessSettings>();
            apolloAccessSettings.AccessAccommodation = false;
            apolloAccessSettings.AccessBooking = false;
            apolloAccessSettings.AccessAppointment = false;
            apolloAccessSettings.AccessRental = false;
            await _settingService.SaveSettingAsync(apolloAccessSettings);

            //locales
            await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
            {
                ["Plugin.Apollo.POS.Title"] = "Apollo",

                ["Plugin.Apollo.POS.Menu"] = "POS System",

                ["Plugin.Apollo.POS.Note.Restart"] = "Please restart the application once the configuration has been modified.",

                ["Plugin.Apollo.POS.PublicKey"] = "Licence Key",
                ["Plugin.Apollo.POS.PublicKey.Hint"] = "Enter the Licence Key supplied after plugin purchase",

                ["Plugin.Apollo.POS.PrivateKey"] = "Private Key",
                ["Plugin.Apollo.POS.PrivateKey.Hint"] = "Enter the Private Licence Key supplied via email after plugin purchase",

                ["Plugin.Apollo.POS.IsEnabled"] = "Plugin Enabled",
                ["Plugin.Apollo.POS.IsEnabled.Hint"] = "Check to enable the Point of Sale plugin.",

                ["Plugin.Apollo.POS.DeleteTablesOnUninstall"] = "Delete Tables on Uninstall",
                ["Plugin.Apollo.POS.DeleteTablesOnUninstall.Hint"] = "Select to Delete Tables when Plugin Uninstalled",

                ["Plugin.Apollo.POS.DeleteConfigurationDataOnUninstall"] = "Delete Configuration Data on Uninstall",
                ["Plugin.Apollo.POS.DeleteConfigurationDataOnUninstall.Hint"] = "Select to Delete Configuration Data and Templates when Plugin Uninstalled",

                ["Plugin.Apollo.POS.TestMode"] = "Test Mode",
                ["Plugin.Apollo.POS.TestMode.Hint"] = "Check to enable Testing Mode and Logging of Messages",

                ["Plugin.Apollo.POS.AttachFileLocation"] = "Attachment Files Directory Location",
                ["Plugin.Apollo.POS.AttachFileLocation.Hint"] = "Enter the directory location where files are stored e.g. ~/wwwroot/files/exportimport",

                ["Plugin.Apollo.POS.Configure"] = "Configure",
                ["Plugin.Apollo.POS.Manage"] = "Manage Configuration",

                ["Plugin.Apollo.POS.MenuImports.Settings"] = "Additional POS Menu Items",
                ["Plugin.Apollo.POS.MenuImports.Note"] = "Select live nopCommerce or plugin menu branches to add to the POS menu. Selecting a parent imports its currently visible children. Missing plugin selections are retained and restored automatically if the plugin returns.",
                ["Plugin.Apollo.POS.MenuImports.NoneAvailable"] = "No additional menu items are currently available for this administrator.",
                ["Plugin.Apollo.POS.MenuImports.Unavailable"] = "Currently unavailable",

                ["Plugin.Apollo.POS.Operations.Settings"] = "Operation Settings",
                ["Plugin.Apollo.POS.Operations.Note"] = "Configuration Data and Demonstration Products will be installed when a system is enabled for All Stores",

                ["Plugin.Apollo.POS.Configure.Settings"] = "Configuration Settings",
                ["Plugin.Apollo.POS.Settings.Note"] = "Enter the settings and click save. When upgrading and you wish to keep existing data then do not select the delete options below",

                ["Plugin.Apollo.POS.Configure.DemoVersion"] = "Demo Version has Expired - Please enter the Public and Private Keys",

                ["Plugin.Apollo.POS.Generate.LanguagePack"] = "Export Local Resources",
            });

            await _apolloPOSInstallService.InstallCommonAsync(true);
            await _apolloPOSInstallService.InstallPermissionsAsync(true);
            await _apolloPOSInstallService.InstallLocalisationAsync(true);
            await _apolloPOSInstallService.InstallTasksAsync(true);
        }

        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await _apolloPOSInstallService.InstallCommonAsync(true);
        await base.UpdateAsync(currentVersion, targetVersion);
    }

    /// <summary>
    /// Uninstall the plugin
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task UninstallAsync()
    {

        if (_apolloPOSSettings.DeleteConfigurationDataOnUninstall)
        {

        //    if (_apolloPOSSettings.BookingEnabled)
        //    {
        //        await _apolloPOSInstallService.InstallBookingProductsAsync(false);
        //        _apolloPOSSettings.BookingEnabled = false;
        //    }

        //    if (_apolloPOSSettings.AppointmentEnabled)
        //    {
        //        await _apolloPOSInstallService.InstallAppointmentProductsAsync(false);
        //        _apolloPOSSettings.AppointmentEnabled = false;
        //    }

        //    if (_apolloPOSSettings.RentalEnabled)
        //    {
        //        await _apolloPOSInstallService.InstallRentalProductsAsync(false);
        //        _apolloPOSSettings.RentalEnabled = false;
        //    }

            if (_apolloPOSSettings.Enabled)
            {
                await _apolloPOSInstallService.InstallLocalisationAsync(false);
                _apolloPOSSettings.Enabled = false;
            }

            await _apolloPOSInstallService.InstallCommonAsync(false);
            await _apolloPOSInstallService.InstallPermissionsAsync(false);
            await _apolloPOSInstallService.InstallTasksAsync(false);

            //locales
            await _localizationService.DeleteLocaleResourcesAsync("Plugin.Apollo.POS");

            await _settingService.DeleteSettingAsync<ApolloStatusColorSettings>();
            await _settingService.DeleteSettingAsync<ApolloAccessSettings>();
        }

        await base.UninstallAsync();
    }

    #endregion

}
