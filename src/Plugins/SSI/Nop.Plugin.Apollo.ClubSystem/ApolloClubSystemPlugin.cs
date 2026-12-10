using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Cms;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Seo;
using Nop.Core.Domain.Stores;
using Nop.Core.Domain.Tax;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Cms;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Framework.Infrastructure;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.ClubSystem.Settings;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Components;
using Nop.Plugin.Apollo.ClubSystem.Components;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class ApolloClubSystemPlugin : BasePlugin, IApolloCorePlugin, IWidgetPlugin
{

    #region Constants


    #endregion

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
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IClubSystemInstallService _clubSystemInstallService;
    protected readonly INotificationService _notificationService;
    protected readonly ApolloClubSystemSettings _apolloClubSystemSettings;
    protected readonly ApolloStatusColorSettings _apolloStatusColorSettings;
    protected readonly IEncryptionService _encryptionService;

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor

    public ApolloClubSystemPlugin(IWorkContext workContext,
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
        IApolloCoreService apolloCoreService,
        IClubSystemInstallService clubSystemInstallService,
        INotificationService notificationService,
        ApolloClubSystemSettings apolloClubSystemSettings,
        ApolloStatusColorSettings apolloStatusColorSettings,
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
        _apolloCoreService = apolloCoreService;
        _clubSystemInstallService = clubSystemInstallService;
        _notificationService = notificationService;
        _apolloClubSystemSettings = apolloClubSystemSettings;
        _apolloStatusColorSettings = apolloStatusColorSettings;
        _encryptionService = encryptionService;
    }

    #endregion

    #region Methods

    public bool HideInWidgetList => true;

    public Task<IList<string>> GetWidgetZonesAsync()
    {
        return Task.FromResult<IList<string>>(new List<string>
        {
            AdminWidgetZones.CustomerDetailsButtons,
            AdminWidgetZones.CustomerRoleDetailsButtons,
            FamilyRegistrationDefaults.FamilyEventAttendeeWidgetZone
        });
    }

    public Type GetWidgetViewComponent(string widgetZone)
    {
        if (widgetZone == AdminWidgetZones.CustomerDetailsButtons)
            return typeof(ClubCustomerMakeAssociateViewComponent);

        if (widgetZone == AdminWidgetZones.CustomerRoleDetailsButtons)
            return typeof(CustomerRoleMailingLabelButtonViewComponent);

        if (string.Equals(widgetZone, FamilyRegistrationDefaults.FamilyEventAttendeeWidgetZone, StringComparison.OrdinalIgnoreCase))
            return typeof(FamilyMemberSelectorViewComponent);

        return null;
    }

    public override string GetConfigurationPageUrl()
    {
        return _webHelper.GetStoreLocation() + "Admin/ApolloClubSystem/Configure";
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

        string dateInstall = DateTime.Now.Date.ToString();
        var demoDateInstall = DateTime.Parse(dateInstall).AddDays(14);
        Guid pKeyInstall = _systemHelper.DateToGuid(demoDateInstall);
        string publicKeyInstall = pKeyInstall.ToString();
        string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);
        string privateKeyInstall = _encryptionService.EncryptText(urlInstall, publicKeyInstall);

        string message = string.Format("Installing plugin {0} for Store {1} with PublicKey {2} and PrivateKey {3}",
            SystemHelper.ApolloClubSystemDefaults.SystemName, urlInstall, publicKeyInstall, privateKeyInstall);

        var apolloClubSystemSettings = await _settingService.LoadSettingAsync<ApolloClubSystemSettings>();

        if (apolloClubSystemSettings.Enabled)
        {
            // Settings remain from last installation
            apolloClubSystemSettings.Enabled = false;
            await _settingService.SaveSettingAsync(apolloClubSystemSettings);
        }
        else
        {
            apolloClubSystemSettings.PublicKey = publicKeyInstall;
            apolloClubSystemSettings.PrivateKey = privateKeyInstall;
            apolloClubSystemSettings.Enabled = false;
            apolloClubSystemSettings.TestMode = false;

            await _settingService.SaveSettingAsync(apolloClubSystemSettings);

            //locales
            await _localizationService.AddOrUpdateLocaleResourceAsync(GetPluginResources());

            await _clubSystemInstallService.InstallCommonAsync(true);
            await _clubSystemInstallService.InstallLocalisationAsync(true);
        }

        await _clubSystemInstallService.SyncMembershipPluginDataAsync();

        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(PluginDescriptor.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(PluginDescriptor.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await _clubSystemInstallService.SyncMembershipPluginDataAsync();
        await _clubSystemInstallService.EnsureFamilyRegistrationDataAsync();

        await _localizationService.AddOrUpdateLocaleResourceAsync(GetPluginResources());

        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(PluginDescriptor.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(PluginDescriptor.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await base.UpdateAsync(currentVersion, targetVersion);
    }

    /// <summary>
    /// Uninstall the plugin
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task UninstallAsync()
    {

        if (_apolloClubSystemSettings.DeleteConfigurationDataOnUninstall)
        {

            if (_apolloClubSystemSettings.Enabled)
            {
                await _clubSystemInstallService.InstallLocalisationAsync(false);
                _apolloClubSystemSettings.Enabled = false;
            }

            await _clubSystemInstallService.InstallCommonAsync(false);

            //locales
            await _localizationService.DeleteLocaleResourcesAsync("Plugin.Apollo.ClubSystem");
        }

        await base.UninstallAsync();
    }

    public IDictionary<string, string> GetPluginResources()
    {

        var list = new Dictionary<string, string>
        {
            ["Plugin.Apollo.ClubSystem.Title"] = "ApolloClubSystem",

            ["ShoppingCart.PurchaseDailyLimit"] = "You can purchase no more than {0} of this product per day.",
            ["ShoppingCart.PurchaseWeeklyLimit"] = "You can purchase no more than {0} of this product per week.",
            ["ShoppingCart.PurchaseMonthlyLimit"] = "You can purchase no more than {0} of this product per month.",
            ["ShoppingCart.PurchaseYearlyLimit"] = "You can purchase no more than {0} of this product per year.",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Title"] = "Purchase limits",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Daily"] = "Daily purchase limit",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Daily.Hint"] = "Enter the daily purchase limit. Use 0 for no limit.",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Weekly"] = "Weekly purchase limit",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Weekly.Hint"] = "Enter the weekly purchase limit. Use 0 for no limit.",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Monthly"] = "Monthly purchase limit",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Monthly.Hint"] = "Enter the monthly purchase limit. Use 0 for no limit.",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Yearly"] = "Yearly purchase limit",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Yearly.Hint"] = "Enter the yearly purchase limit. Use 0 for no limit.",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.InvalidRange"] = "Purchase limits must be between 0 and 99999.",

            ["Plugin.Apollo.ClubSystem.MultiVariantSelect.AddToCart"] = "Add to cart",
            ["Plugin.Apollo.ClubSystem.MultiVariantSelect.Quantity"] = "Qty",
            ["Plugin.Apollo.ClubSystem.MultiVariantSelect.NoQuantitySelected"] = "Please enter a quantity for at least one item.",
            ["Plugin.Apollo.ClubSystem.MultiVariantSelect.NoItemsAvailable"] = "There are no items available to purchase for this product.",

            ["Plugin.Apollo.ClubSystem.Note.Restart"] = "Please restart the application once the configuration has been modified.",

            ["Plugin.Apollo.ClubSystem.PublicKey"] = "License Key",
            ["Plugin.Apollo.ClubSystem.PublicKey.Hint"] = "Enter the License Key supplied after plugin purchase",

            ["Plugin.Apollo.ClubSystem.PrivateKey"] = "Private Key",
            ["Plugin.Apollo.ClubSystem.PrivateKey.Hint"] = "Enter the Private License Key supplied via email after plugin purchase",

            ["Plugin.Apollo.ClubSystem.IsEnabled"] = "Plugin Enabled",
            ["Plugin.Apollo.ClubSystem.IsEnabled.Hint"] = "Check to enable the Staff Club plugin.",

            ["Plugin.Apollo.ClubSystem.IsEnabled"] = "Club System Enabled",
            ["Plugin.Apollo.ClubSystem.IsEnabled.Hint"] = "Check to enable the Club System and load the default configuration",

            ["Plugin.Apollo.ClubSystem.DeleteTablesOnUninstall"] = "Delete Tables on Uninstall",
            ["Plugin.Apollo.ClubSystem.DeleteTablesOnUninstall.Hint"] = "Select to Delete Tables when Plugin Uninstalled",

            ["Plugin.Apollo.ClubSystem.DeleteConfigurationDataOnUninstall"] = "Delete Configuration Data on Uninstall",
            ["Plugin.Apollo.ClubSystem.DeleteConfigurationDataOnUninstall.Hint"] = "Select to Delete Configuration Data and Templates when Plugin Uninstalled",

            ["Plugin.Apollo.ClubSystem.TestMode"] = "Test Mode",
            ["Plugin.Apollo.ClubSystem.TestMode.Hint"] = "Check to enable Testing Mode and Logging of Messages",

            ["Plugin.Apollo.ClubSystem.Menu"] = "Apollo Club System",
            ["Plugin.Apollo.ClubSystem.Configure"] = "Configure",
            ["Plugin.Apollo.ClubSystem.Manage"] = "Manage",
            ["Plugin.Apollo.ClubSystem.Admin.Configuration.Manage"] = "Manage Configuration",

            ["Plugin.Apollo.ClubSystem.Operations.Settings"] = "Operation Settings",
            ["Plugin.Apollo.ClubSystem.Operations.Note"] = "Configuration Data and Demonstration Products will be installed when a system is enabled for All Stores. To display the Demonstration Products in other stores manually adjust the Product and Category Records.",

            ["Plugin.Apollo.ClubSystem.Configure.Settings"] = "Configuration Settings",
            ["Plugin.Apollo.ClubSystem.Settings.Note"] = "Enter the settings and click save. When upgrading and you wish to keep existing data then do not select the delete options below",

            ["Plugin.Apollo.ClubSystem.Configure.DemoVersion"] = "Demo Version has Expired - Please enter the License Key",

            ["Plugin.Apollo.ClubSystem.Generate.LanguagePack"] = "Export Local Resources",

            ["Plugin.Apollo.ClubSystem.HrImport.Title"] = "HR member import",
            ["Plugin.Apollo.ClubSystem.HrImport.File"] = "Excel file",
            ["Plugin.Apollo.ClubSystem.HrImport.Submit"] = "Import from Excel",
            ["Plugin.Apollo.ClubSystem.HrImport.UseDetailsSheet"] = "Import employee address details (GMCLUBLB 1 sheet)",
            ["Plugin.Apollo.ClubSystem.HrImport.Success"] = "HR member import completed successfully.",
            ["Plugin.Apollo.ClubSystem.HrImport.ColumnsHint"] = "Activity sheet: CLUBWEB 1 — Staff Member, First Name, Surname, Birth Date, Start Date, Code, End Date, Arrears Amount, Pay Location, Division, Resp Centr, Last Day of Duty. Details sheet: GMCLUBLB 1 — Emp, Employee, Address, Suburb, Post, State.",

            ["Plugin.Apollo.ClubSystem.Orders.RecentOrders"] = "Recent orders",
            ["Plugin.Apollo.ClubSystem.Orders.OrderNumber"] = "Order number",
            ["Plugin.Apollo.ClubSystem.Orders.OrderStatus"] = "Order status",
            ["Plugin.Apollo.ClubSystem.Orders.OrderDate"] = "Order date",
            ["Plugin.Apollo.ClubSystem.Orders.OrderTotal"] = "Order total",
            ["Plugin.Apollo.ClubSystem.Orders.OrderDetails"] = "Details",
            ["Plugin.Apollo.ClubSystem.Orders.MakePayment"] = "Make payment",
            ["Plugin.Apollo.ClubSystem.Orders.Cancel"] = "Cancel",

            ["Plugin.Apollo.ClubSystem.MakePayment.Title"] = "Make payment",
            ["Plugin.Apollo.ClubSystem.MakePayment.OrderSummary"] = "Order summary",
            ["Plugin.Apollo.ClubSystem.MakePayment.SelectMethod"] = "Select a payment method",
            ["Plugin.Apollo.ClubSystem.MakePayment.NoMethods"] = "No payment methods are currently available.",
            ["Plugin.Apollo.ClubSystem.MakePayment.ConfirmPayment"] = "Confirm payment",

            ["Plugin.Apollo.ClubSystem.EVoucher.Tab"] = "eVouchers",
            ["Plugin.Apollo.ClubSystem.EVoucher.AutoAllocate"] = "Auto allocate",
            ["Plugin.Apollo.ClubSystem.EVoucher.AutoAllocate.Hint"] = "When checked, available barcodes are allocated when the order is paid.",
            ["Plugin.Apollo.ClubSystem.EVoucher.SkuList"] = "eVoucher products",
            ["Plugin.Apollo.ClubSystem.EVoucher.SkuList.Hint"] = "Select the products whose SKUs are used for eVoucher import sheets and admin filters. Product names are shown; SKUs are saved.",

            ["FamilyMember.Adult"] = "Adult",
            ["FamilyMember.Child"] = "Child",
            ["FamilyMember.AdultFormat"] = "Adult: {0}",
            ["FamilyMember.ChildFormat"] = "Child: {0} ({1}) Age: {2}",
            ["FamilyMember.GenderMale"] = "Boy",
            ["FamilyMember.GenderFemale"] = "Girl",
            ["FamilyMember.Name"] = "Full name",
            ["FamilyMember.DOB"] = "Date of birth",
            ["FamilyMember.Add"] = "Add name",
            ["FamilyMember.AddMe"] = "Add me",
            ["FamilyMember.Reset"] = "Reset list",
            ["FamilyMember.SectionTitle"] = "Who is attending?",
            ["FamilyMember.SectionHint"] = "Add each adult and child coming to the party.",
            ["FamilyMember.TypeLabel"] = "Attendee type",
            ["FamilyMember.GenderLabel"] = "Gender",
            ["FamilyMember.ListTitle"] = "Attendees",
            ["FamilyMember.ListEmpty"] = "No attendees added yet.",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.Title"] = "Family Products",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.Subheading"] = "Family registration",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.ChildCutoffYears"] = "Child age cutoff (years)",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.ChildCutoffYears.Hint"] = "Maximum age stored as Child (sex + age). Ages above this use Adult format (name only).",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.PartyCutOffDate"] = "Kids Christmas Party date",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.PartyCutOffDate.Hint"] = "As-of date used when calculating child age for presents (not today's date).",

            ["Plugin.Apollo.ClubSystem.MailingLabels.Print"] = "Print PDF mailing labels",
            ["Plugin.Apollo.ClubSystem.MailingLabels.NoLabels"] = "No mailing labels to print for this customer role.",

        };

        return list;
    }

    #endregion

}