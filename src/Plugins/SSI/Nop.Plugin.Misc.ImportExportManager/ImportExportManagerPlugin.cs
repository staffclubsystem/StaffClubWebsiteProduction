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
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Web.Framework.Infrastructure;

using Nop.Plugin.Misc.ImportExportManager.Settings;
using Nop.Plugin.Misc.ImportExportManager.Services;

namespace Nop.Plugin.Misc.ImportExportManager;

public class ImportExportManagerPlugin : BasePlugin, IMiscPlugin
{

    #region Fields

    protected readonly ILocalizationService _localizationService;
    protected readonly ISettingService _settingService;
    protected readonly IWebHelper _webHelper;
    protected readonly WidgetSettings _widgetSettings;
    protected readonly INopFileProvider _fileProvider;
    protected readonly IStoreContext _storeContext;
    protected readonly IEncryptionService _encryptionService;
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
    protected readonly IPermissionService _permissionService;
    protected readonly IRepository<PermissionRecord> _permissionRecordRepository;
    protected readonly IWorkContext _workContext;
    protected readonly INotificationService _notificationService;
    protected readonly ILogger _logger;
    protected readonly IImportExportManagerService _importExportManagerService;
    protected readonly IImportExportManagerInstallService _importExportManagerInstallService;

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor
    public ImportExportManagerPlugin(ILocalizationService localizationService,
        ISettingService settingService,
        IWebHelper webHelper,
        WidgetSettings widgetSettings,
        INopFileProvider fileProvider,
        IStoreContext storeContext,
        IEncryptionService encryptionService,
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
        IPermissionService permissionService,
        IRepository<PermissionRecord> permissionRecordRepository,
        IWorkContext workContext,
        INotificationService notificationService,
        ILogger logger,
        IImportExportManagerService importExportManagerService,
        IImportExportManagerInstallService importExportManagerInstallService)
        
    {
        _localizationService = localizationService;
        _settingService = settingService;
        _webHelper = webHelper;
        _widgetSettings = widgetSettings;
        _fileProvider = fileProvider;
        _emailAccountRepository = emailAccountRepository;
        _messageTemplateRepository = messageTemplateRepository;
        _storeContext = storeContext;
        _encryptionService = encryptionService;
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
        _permissionService = permissionService;
        _permissionRecordRepository = permissionRecordRepository;
        _workContext = workContext;
        _notificationService = notificationService;
        _logger = logger;
        _importExportManagerService = importExportManagerService;
        _importExportManagerInstallService = importExportManagerInstallService;
    }

    #endregion

    #region Methods

    public IList<string> GetWidgetZones()
    {
        return new List<string> { PublicWidgetZones.HomepageTop };
    }

    public override string GetConfigurationPageUrl()
    {
        return _webHelper.GetStoreLocation() + "Admin/ImportExportManager/Configure";
    }

    public string GetWidgetViewComponentName(string widgetZone)
    {
        return "ImportExportManager";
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
            "SSI.Misc.ImportExportManager", urlInstall, publicKeyInstall, privateKeyInstall);

        await _logger.InformationAsync(message);

        var installSettings = await _settingService.LoadSettingAsync<ImportExportManagerSettings>();

        installSettings.PublicKey = publicKeyInstall;
        installSettings.PrivateKey = privateKeyInstall;
        installSettings.Enabled = false;
        installSettings.TestMode = false;
        installSettings.ImportExportURLPattern = "items";
        installSettings.ErrorLogging = false;
        installSettings.ShippingProductsList = "Courier;Australia post;Express Post - Australia Post";

        await _settingService.SaveSettingAsync(installSettings, x => x.PublicKey);
        await _settingService.SaveSettingAsync(installSettings, x => x.PrivateKey);
        await _settingService.SaveSettingAsync(installSettings, x => x.Enabled);
        await _settingService.SaveSettingAsync(installSettings, x => x.ErrorLogging);
        await _settingService.SaveSettingAsync(installSettings, x => x.ImportExportURLPattern);

        await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
        {
            ["Plugins.Misc.ImportExportManager.Title"] = "Import Export Manager",

            ["Plugins.Misc.ImportExportManager.Note.Restart"] = @"
                    This plugin overrides the existing export and import functions and the website application will need to be restarted after install to load this version of the plugin.",

            ["Plugins.Misc.ImportExportManager.Note"] = @"
	                <br /><p><strong> With this plugin you can:</strong></p>
                        <ul>
                            <li>Export and Import Products - Including Product Attribute Combinations in Multiline Product Format</li>
                            <li>Export and Import Customers - In Flat File Customer Format</li>
                            <li>Export and Import Orders - In both Flat File Order Format and Multiline Order Format</li>
                            <li>Export and Import Categories - In Flat File Category Format</li>
                        </ul>
                    <br />
                    <p>The <strong>filename </strong>is use to deturmine to import type</p>
                        <ul>
                            <li>If the filename contains the text <strong>order</strong> then the file will be&nbsp;imported as <strong>orders</strong></li>
                            <li>If the filename contains the text <strong>customer</strong> then the file will be imported as <strong>customers</strong></li>
                            <li>If the filename contains the text <strong>product</strong> then it will be imported as products</li>
                            <li>If the filename contains the text <strong>categories</strong> then it will be imported as categories</li>
                        </ul>
                        <br />
                        <p> Refer to the manual for more informaion about import formats </p>
                    <br />",

            ["Plugins.Misc.ImportExportManager.PublicKey"] = "Licence Key",
            ["Plugins.Misc.ImportExportManager.PublicKey.Hint"] = "Enter the Enter the Licence Key supplied after plugin purchase",

            ["Plugins.Misc.ImportExportManager.PrivateKey"] = "Private Key",
            ["Plugins.Misc.ImportExportManager.PrivateKey.Hint"] = "Enter the Private Licence Key supplied via email after plugin purchase",

            ["Plugins.Misc.ImportExportManager.IsEnabled"] = "Plugin Enabled",
            ["Plugins.Misc.ImportExportManager.IsEnabled.Hint"] = "Check to enable the Configuration plugin.",

            ["Plugins.Misc.ImportExportManager.TestMode"] = "Test Mode Enabled",
            ["Plugins.Misc.ImportExportManager.TestMode.Hint"] = "Check to enable the test mode to log operation information and details.",

            ["Plugins.Misc.ImportExportManager.ShippingProductsList"] = "Shipping Products List",
            ["Plugins.Misc.ImportExportManager.ShippingProductsList.Hint"] = "The list of products which will be considered shipping products for calculation shippings costs on orders.",

            ["Plugins.Misc.ImportExportManager.ImportExportURLPattern"] = "Configration URL Pattern",
            ["Plugins.Misc.ImportExportManager.ImportExportURLPattern.Hint"] = "Enter the URL pattern token for Configration Products",

            ["Plugins.Misc.ImportExportManager.Configure.Settings"] = "Plugin Configuration",

            ["Plugins.Misc.ImportExportManager.Configure"] = "Configure",
            ["Plugins.Misc.ImportExportManager.Orders.Imported"] = "Orders file have been imported successfully with {0} Records added",
            ["Plugins.Misc.ImportExportManager.Customers.Imported"] = "Customers file have been imported successfully with {0} Records added",
            ["Plugins.Misc.ImportExportManager.Categories.Imported"] = "Categories file have been imported successfully with {0} Records added",
            ["Plugins.Misc.ImportExportManager.Products.Imported"] = "Products file have been imported successfully with {0} Records added",

            ["Plugins.Misc.ImportExportManager.ActivityLog.CustomersImported"] = "Customers have been imported (Number in File = {0})",
            ["Plugins.Misc.ImportExportManager.ActivityLog.OrdersImported"] = "Orders have been imported (Number in File = {0})",
            ["Plugins.Misc.ImportExportManager.ActivityLog.ProductsImported"] = "Products have been imported (Number in File = {0})",
            ["Plugins.Misc.ImportExportManager.ActivityLog.CategoriesImported"] = "Categories have been imported (Number in File = {0})",

            ["Plugins.Misc.ImportExportManager.Menu"] = "Import Export Manager",
            ["Plugins.Misc.ImportExportManager.ExportCustomers"] = "Export Customers",
            ["Plugins.Misc.ImportExportManager.ExportOrders"] = "Export Orders",
            ["Plugins.Misc.ImportExportManager.ExportProducts"] = "Export Products",
            ["Plugins.Misc.ImportExportManager.ExportCategories"] = "Export Categories",              
            ["Plugins.Misc.ImportExportManager.Manage"] = "Manage",
            ["Plugins.Misc.ImportExportManager.ImportOrders.SampleExcel"] = "Sample Orders Import Excel",
            ["Plugins.Misc.ImportExportManager.ImportCustomers.SampleExcel"] = "Sample Customers Import Excel",
            ["Plugins.Misc.ImportExportManager.ImportCategories.SampleExcel"] = "Sample Categories Import Excel",
            ["Plugins.Misc.ImportExportManager.ImportOrdersFlatFile.SampleExcel"] = "Sample Orders Flat File Import Excel",
            ["Plugins.Misc.ImportExportManager.ImportProducts.SampleExcel"] = "Sample Products Import Excel",
            ["Plugins.Misc.ImportExportManager.ImportFromExcelTip"] = "Uploaded File Date Formate must be dd/MM/yyyy in Short Date Format",
            ["Plugins.Misc.ImportExportManager.ExcelFileUploadTip"] = "The excel file will be exported in Formated Import File Format",

        }); ;

        await _importExportManagerInstallService.InstallPermissionsAsync(true);

        await _importExportManagerInstallService.InstallLocalisationAsync(true);

        await base.InstallAsync();

    }

    /// <summary>
    /// Uninstall the plugin
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task UninstallAsync()
    {

        var ininstallSettings = await _settingService.LoadSettingAsync<ImportExportManagerSettings>();

        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Misc.ImportExportManager");

        await _importExportManagerInstallService.InstallPermissionsAsync(false);

        await _importExportManagerInstallService.InstallLocalisationAsync(false);

        await base.UninstallAsync();
    }

    #endregion

}
