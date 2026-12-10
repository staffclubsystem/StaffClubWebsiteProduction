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

using Nop.Services.Cms;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Services.Stores;

using Nop.Web.Framework.Infrastructure;

using Nop.Plugin.Apollo.Core.Components;
using Nop.Plugin.Apollo.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.Core;

public class ApolloCorePlugin : BasePlugin, IApolloCorePlugin, IWidgetPlugin
{

    #region Fields

    CoreSystemHelper _systemHelper = new CoreSystemHelper();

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
    protected readonly INotificationService _notificationService;
    protected readonly ApolloCoreSettings _apolloCoreSettings;
    protected readonly IEncryptionService _encryptionService;
    protected readonly IShippingMethodsService _shippingMethodsService;

    #endregion

    #region Ctor

    public ApolloCorePlugin(IWorkContext workContext, 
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
        INotificationService notificationService,
        ApolloCoreSettings apolloCoreSettings,
        IEncryptionService encryptionService,
        IShippingMethodsService shippingMethodsService)            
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
        _notificationService = notificationService;
        _apolloCoreSettings = apolloCoreSettings;
        _encryptionService = encryptionService;
        _shippingMethodsService = shippingMethodsService;
    }

    #endregion

    #region Methods

    public bool HideInWidgetList => true;

    public Task<IList<string>> GetWidgetZonesAsync()
    {
        // Admin only — mailing label button on Order Edit. Do not register public zones
        // without a matching GetWidgetViewComponent (HomepageTop caused null componentType crash).
        return Task.FromResult<IList<string>>(new List<string>
        {
            AdminWidgetZones.OrderDetailsButtons
        });
    }

    public Type GetWidgetViewComponent(string widgetZone)
    {
        if (widgetZone == AdminWidgetZones.OrderDetailsButtons)
            return typeof(OrderMailingLabelButtonViewComponent);

        return null;
    }

    public override string GetConfigurationPageUrl()
    {
        return _webHelper.GetStoreLocation() + "Admin/ApolloCore/Configure";
    }

    /// <summary>
    /// Legacy sync method name kept for IApolloCorePlugin callers.
    /// </summary>
    public IList<string> GetWidgetZones()
    {
        return GetWidgetZonesAsync().GetAwaiter().GetResult().ToList();
    }

    public string GetWidgetViewComponentName(string widgetZone)
    {
        return widgetZone == AdminWidgetZones.OrderDetailsButtons
            ? nameof(OrderMailingLabelButtonViewComponent)
            : "ApolloCore";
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
        publicKeyInstall = publicKeyInstall.Substring(0, 27) + "A00000000"; // Access all Systems for Demo
        string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);
        string privateKeyInstall = _encryptionService.EncryptText(urlInstall, publicKeyInstall);

        string message = string.Format("Installing plugin {0} for Store {1} with PublicKey {2} and PrivateKey {3}",
            CoreSystemHelper.ApolloDefaults.SystemName, urlInstall, publicKeyInstall, privateKeyInstall);

        var apolloCoreSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>();

        if (apolloCoreSettings.Enabled)
        {
            // Settings remain from last installation
            apolloCoreSettings.Enabled = false;
            await _settingService.SaveSettingAsync(apolloCoreSettings);
        }
        else
        {
            apolloCoreSettings.PublicKey = publicKeyInstall;
            apolloCoreSettings.PrivateKey = privateKeyInstall;
            apolloCoreSettings.Enabled = false;
            apolloCoreSettings.DeleteTablesOnUninstall = false;
            apolloCoreSettings.DeleteConfigurationDataOnUninstall = false;
            apolloCoreSettings.TestMode = false;
            apolloCoreSettings.ProductAttributeIds = "";
            apolloCoreSettings.AttachFileLocation = "~/wwwroot/images/uploaded/";
            apolloCoreSettings.UseCustomTemplatesAjaxCart = false;
            apolloCoreSettings.DisplayQuantityEntry = true;
            apolloCoreSettings.DisplayCustomerCalendar = true;
            apolloCoreSettings.SupportedStoreThemes = "Emporium,Motion,Kingdom"; // "Brooklyn,Pacific,Prisma";
            apolloCoreSettings.DisplayCartAfterAddingProduct = true;
            apolloCoreSettings.GroupPriceDoNotDisplayZero = true;
            apolloCoreSettings.AutomaticallyCancelOrders = false;
            apolloCoreSettings.SendOrderReminders = false;
            apolloCoreSettings.OrderReminderDays = 5;
            apolloCoreSettings.SeparateProductBookings = false;
            apolloCoreSettings.ReportType = "1";
            apolloCoreSettings.LogoSize = 200f;
            apolloCoreSettings.SalesSearchFromDays = -7;
            apolloCoreSettings.DisplayGroupProductName = true;
            apolloCoreSettings.ReminderCheckTime = "09:00";
            apolloCoreSettings.SystemLogDefaultRunTime = "07:00";
            apolloCoreSettings.FontFileName = "Calibri Regular.ttf";
            apolloCoreSettings.BeforeEndBookings = false;
            apolloCoreSettings.DefaultStartLeadtime = 0; // Days
            apolloCoreSettings.DefaultEndLeadtime = 0; // Days
            apolloCoreSettings.DefaultLookaheadDays = 0; // Days
            apolloCoreSettings.UseDateSelector = false;
            apolloCoreSettings.CampaignCss = @".apollo-campaign{width:100%;max-width:700px;margin:0 auto;color:#123b5b;font-family:Arial,Helvetica,sans-serif;font-size:15px;line-height:1.5}.apollo-campaign-header{padding:32px 30px;color:#fff;background-color:#075a9d}.apollo-campaign-eyebrow{margin:0 0 8px;color:#fff;font-size:12px;font-weight:700;letter-spacing:2px;text-transform:uppercase}.apollo-campaign-title{margin:0;color:#fff;font-size:30px;line-height:1.2;font-weight:700}.apollo-campaign-intro{margin:12px 0 0;color:#fff;font-size:15px;line-height:1.6}.apollo-campaign-content{margin-top:20px}.apollo-campaign-welcome{margin:0 0 20px;padding:22px 24px;color:#123b5b;background-color:#dff3f8;border:1px solid #c4e5ee;font-size:15px;line-height:1.6}.apollo-campaign-welcome p{margin:0 0 12px}.apollo-campaign-products{width:100%}.campaign-product-spacer{font-size:1px;line-height:1px}.campaign-product{background-color:#fff;border:1px solid #d8e9f1}.campaign-product-image{display:block;width:550px;max-width:550px;height:464px;border:0;margin:0 auto}.campaign-product-body{padding:20px 22px 22px}.campaign-product-title{margin:0 0 10px;color:#063b76;font-size:22px;line-height:1.25;font-weight:700}.campaign-product-description{color:#45667b;font-size:15px;line-height:1.6}.campaign-product-description p{margin:0 0 12px}.campaign-product-link-wrap{margin:18px 0 0}.campaign-product-link{display:block;padding:15px 28px;color:#000;background-color:#47d7ac;border:1px solid #47d7ac;border-radius:8px;font-family:'Helvetica Neue',Helvetica,Arial,Verdana,sans-serif;font-size:14px;font-weight:700;font-style:normal;text-decoration:none;text-align:center;direction:ltr;letter-spacing:1px}.apollo-campaign-footer{margin-top:20px;padding:20px 24px;color:#54728a;background-color:#f4f9fb;border:1px solid #d8e9f1;font-size:12px;line-height:1.6;text-align:center}.apollo-campaign-footer p{margin:0 0 12px}.apollo-campaign-footer-links{font-size:13px;font-weight:700}.apollo-campaign-footer a{color:#087fc0;text-decoration:none}";

            await _settingService.SaveSettingAsync(apolloCoreSettings);

            //locales

            var localResources = GetPluginResources();
            await _localizationService.AddOrUpdateLocaleResourceAsync(localResources);

        }

        await EnsureMailingLabelSettingsAsync();
        await EnsureCoreWidgetActiveAsync();

        await base.InstallAsync();
    }

    public override async Task UpdateAsync(string currentVersion, string targetVersion)
    {
        await EnsureMailingLabelSettingsAsync();
        await EnsureCoreWidgetActiveAsync();
        await _localizationService.AddOrUpdateLocaleResourceAsync(GetPluginResources());

        await base.UpdateAsync(currentVersion, targetVersion);
    }

    private async Task EnsureCoreWidgetActiveAsync()
    {
        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(PluginDescriptor.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(PluginDescriptor.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }
    }

    private async Task EnsureMailingLabelSettingsAsync()
    {
        await EnsureSettingAsync("MailingLabels.Page.Width", "3.54");
        await EnsureSettingAsync("MailingLabels.Page.Height", "1.14");
        await EnsureSettingAsync("MailingLabels.Margin.Top", "0.05");
        await EnsureSettingAsync("MailingLabels.Margin.Left", "0.2");
        await EnsureSettingAsync("MailingLabels.Margin.Bottom", "0");
        await EnsureSettingAsync("MailingLabels.Margin.Right", "0.2");

        // Seed per-shipping-method label line toggles by method name (legacy {id}.Country|Address2|State).
        var methods = await _shippingMethodsService.GetAllShippingMethodsAsync();
        foreach (var method in methods)
        {
            var name = method.Name ?? string.Empty;
            var isAusPost = name.Contains("Australia Post", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("AusPost", StringComparison.OrdinalIgnoreCase) ||
                            name.Contains("Mailed", StringComparison.OrdinalIgnoreCase);
            var isWorkLocation = name.Contains("Internal Mail", StringComparison.OrdinalIgnoreCase) ||
                                 name.Contains("Pickup", StringComparison.OrdinalIgnoreCase) ||
                                 name.Contains("Depot", StringComparison.OrdinalIgnoreCase);

            if (isAusPost)
            {
                await EnsureSettingAsync($"{method.Id}.Country", "False");
                await EnsureSettingAsync($"{method.Id}.Address2", "True");
                await EnsureSettingAsync($"{method.Id}.State", "True");
            }
            else if (isWorkLocation)
            {
                await EnsureSettingAsync($"{method.Id}.Country", "True");
                await EnsureSettingAsync($"{method.Id}.Address2", "False");
                await EnsureSettingAsync($"{method.Id}.State", "False");
            }
        }
    }

    private async Task EnsureSettingAsync(string key, string value)
    {
        var existing = await _settingService.GetSettingAsync(key, storeId: 0, loadSharedValueIfNotFound: false);
        if (existing == null)
            await _settingService.SetSettingAsync(key, value);
    }

    /// <summary>
    /// Uninstall the plugin
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task UninstallAsync()
    {

        if (_apolloCoreSettings.DeleteConfigurationDataOnUninstall)
        {
            //locales
            await _localizationService.DeleteLocaleResourcesAsync("Plugin.Apollo.Core");
        }

        await base.UninstallAsync();
    }

    public IDictionary<string, string> GetPluginResources()
    {

        var resourcesList = new Dictionary<string, string>
        {

            ["Plugin.Apollo.Core.Title"] = "Apollo Core",

            ["Plugin.Apollo.Core.Note.Restart"] = "Please restart the application once the configuration has been modified",

            ["Plugin.Apollo.Core.PublicKey"] = "License Key",

            ["Plugin.Apollo.Core.PublicKey.Hint"] = "Enter the License Key supplied after plugin purchase",

            ["Plugin.Apollo.Core.PrivateKey"] = "Private Key",

            ["Plugin.Apollo.Core.PrivateKey.Hint"] = "Enter the Private License Key supplied via email after plugin purchase",

            ["Plugin.Apollo.Core.IsEnabled"] = "Plugin Enabled",
            ["Plugin.Apollo.Core.IsEnabled.Hint"] = "Check to enable the Core plugin",

            ["Plugin.Apollo.Core.Address.Fields.WorkLocation"] = "Work Location",
            ["Plugin.Apollo.Core.Address.Fields.SelectWorkLocation"] = "Select Work Location",
            ["Plugin.Apollo.Core.Address.Fields.Suburb"] = "Suburb",

            ["Plugin.Apollo.Core.ProductSelectStartDate"] = "Please select the date",
            ["Plugin.Apollo.Core.ProductSelectStartDate.Hint"] = "Enter the Start Date for the Appointment",

            ["Plugin.Apollo.Core.ProductSelectTime"] = "Please select the time",
            ["Plugin.Apollo.Core.ProductSelectTime.Hint"] = "Enter the Start Time for the Appointment",

            ["Plugin.Apollo.Core.ProductAttribute"] = "Hidden Product Attribute",
            ["Plugin.Apollo.Core.ProductAttribute.Hint"] = "Select Product Attributes which are Hidden in the Booking form",

            ["Plugin.Apollo.Core.OptionType"] = "Available Room Types",
            ["Plugin.Apollo.Core.OptionType.Hint"] = "Select the Room Type Product Attributes available for the search",

            ["Plugin.Apollo.Core.MaximumNumberOfNights"] = "Maximum Number of Nights",
            ["Plugin.Apollo.Core.MaximumNumberOfNights.Hint"] = "Select Maximum Number of Nights allowed to book for Accommodation",

            ["Plugin.Apollo.Core.DeleteTablesOnUninstall"] = "Delete Tables on Uninstall",
            ["Plugin.Apollo.Core.DeleteTablesOnUninstall.Hint"] = "Select to Delete Tables when Plugin Uninstalled",

            ["Plugin.Apollo.Core.DeleteConfigurationDataOnUninstall"] = "Delete Configuration Data on Uninstall",
            ["Plugin.Apollo.Core.DeleteConfigurationDataOnUninstall.Hint"] = "Select to Delete Configuration Data and Templates when Plugin Uninstalled",

            ["Plugin.Apollo.Core.TestMode"] = "Test Mode",
            ["Plugin.Apollo.Core.TestMode.Hint"] = "Check to enable Testing Mode and Logging of Messages",

            ["Plugin.Apollo.Core.AttachFileLocation"] = "Attachment Files Directory Location",
            ["Plugin.Apollo.Core.AttachFileLocation.Hint"] = "Enter the directory location where files are stored e.g. ~/wwwroot/files/exportimport",

            ["Plugin.Apollo.Core.SeparateProductBookings"] = "Separate Product Bookings",
            ["Plugin.Apollo.Core.SeparateProductBookings.Hint"] = "When this option is selected orders items are split into separate line items and grouped by price",

            ["Plugin.Apollo.Core.ProductsAllowMultipleAttributes"] = "Bookings Multiple Attributes",
            ["Plugin.Apollo.Core.ProductsAllowMultipleAttributes.Hint"] = "When this option is selected the booking form allows multiple option selection",

            ["Plugin.Apollo.Core.OnlyBookOneProductType"] = "One Product Type",
            ["Plugin.Apollo.Core.OnlyBookOneProductType.Hint"] = "When you select this option only one product type variant can be booked in an order",

            ["Plugin.Apollo.Core.DisplayCartAfterAddingProduct"] = "Display cart after adding a product",
            ["Plugin.Apollo.Core.DisplayCartAfterAddingProduct.Hint"] = "If checked, a customer will be taken to the shopping cart page immediately after adding an Apollo product to their cart. If unchecked, a customer will stay on the same page from which the product was added to the cart",

            ["Plugin.Apollo.Core.UseCustomTemplatesAjaxCart"] = "Use Custom Ajax Cart",
            ["Plugin.Apollo.Core.UseCustomTemplatesAjaxCart.Hint"] = "Select this option if you are using the Nop-Templates or NopStation Ajax Cart Plugin",

            ["Plugin.Apollo.Core.DisplayQuantityEntry"] = "Display Quantity Entry",
            ["Plugin.Apollo.Core.DisplayQuantityEntry.Hint"] = "Select this option if you wish to display the Quantity Entry field for Bookings",

            ["Plugin.Apollo.Core.DisplayCustomerCalendar"] = "Display Customer Calendar",
            ["Plugin.Apollo.Core.DisplayCustomerCalendar.Hint"] = "Select this option if you wish to display the Calendar in the Customer Account",

            ["Plugin.Apollo.Core.AutomaticallyCancelOrders"] = "Automatically Cancel Orders",
            ["Plugin.Apollo.Core.AutomaticallyCancelOrders.Hint"] = "Select this option if you want unpaid Apollo Orders to be cancelled after 24 hours",

            ["Plugin.Apollo.Core.SendOrderReminders"] = "Send Order Reminders",
            ["Plugin.Apollo.Core.SendOrderReminders.Hint"] = "Select this option if you to send reminders to customer for their bookings",

            ["Plugin.Apollo.Core.SystemLogDefaultRunTime"] = "System log report time",
            ["Plugin.Apollo.Core.SystemLogDefaultRunTime.Hint"] = "Daily time for the Apollo Core system log analysis report in 24-hour format, e.g. 07:00",

            ["Plugin.Apollo.Core.BeforeEndBookings"] = "Before End Bookings",
            ["Plugin.Apollo.Core.BeforeEndBookings.Hint"] = "Select this option if you allow the customer to book after an availability start date and before the end date",

            ["Plugin.Apollo.Core.OrderReminderDays"] = "Reminder Days",
            ["Plugin.Apollo.Core.OrderReminderDays.Hint"] = "Set the number of days before the booking to send a reminder",

            ["Plugin.Apollo.Core.AssociateMembershipProductId"] = "Associate Membership product Id",
            ["Plugin.Apollo.Core.AssociateMembershipProductId.Hint"] = "Catalog product Id used for Associate Membership renewals and invoice emails",

            ["Plugin.Apollo.Core.AssociateInvoiceLeadPeriodDays"] = "Associate invoice lead days",
            ["Plugin.Apollo.Core.AssociateInvoiceLeadPeriodDays.Hint"] = "Create Associate Membership renewal invoices this many days before the next payment date (default 14)",

            ["Plugin.Apollo.Core.ReminderCheckTime"] = "Default Time",
            ["Plugin.Apollo.Core.ReminderCheckTime.Hint"] = "Set the time the reminders are sent in 24hr format e.g. 09:00 or 18:00",

            ["Plugin.Apollo.Core.GroupPriceDoNotDisplayZero"] = "Group Price Dont Display Zero",
            ["Plugin.Apollo.Core.GroupPriceDoNotDisplayZero.Hint"] = "Select this option to display the product price as blank when the price is zero",

            ["Plugin.Apollo.Core.ShoppingCart.UnpaidOrderCheckoutDisabled"] = "Checkout is unavailable while you have a recent unpaid order. Please complete payment or cancel that order first.",

            ["Plugin.Apollo.Core.MailingLabels.Print"] = "Print PDF mailing labels",
            ["Plugin.Apollo.Core.MailingLabels.NoLabels"] = "No mailing labels to print.",
            ["Plugin.Apollo.Core.MailingLabels.ShippingNotRequired"] = "Mailing labels are not available when shipping is not required.",
            ["PdfMailingLabels.Customer"] = "Customer",
            ["PdfMailingLabels.Order"] = "Order No.",
            ["PdfPackagingSlip.Order"] = "Order No.",

            ["Plugin.Apollo.Core.CustomerRoles.CustomersRoleDetails"] = "Customer Role Details",
            ["Plugin.Apollo.Core.CustomerRoles.CustomersInRole"] = "Customers in this Role",

            ["Plugin.Apollo.Core.Menu.GenericAttributes"] = "Generic Attributes",
            ["Plugin.Apollo.Core.GenericAttributes"] = "Generic Attributes",
            ["Plugin.Apollo.Core.GenericAttributes.AddNew"] = "Add Generic Attribute",
            ["Plugin.Apollo.Core.GenericAttributes.Edit"] = "Edit Generic Attribute",
            ["Plugin.Apollo.Core.GenericAttributes.BackToList"] = "back to generic attribute list",
            ["Plugin.Apollo.Core.GenericAttributes.Search.KeyGroup"] = "Key group",
            ["Plugin.Apollo.Core.GenericAttributes.Search.KeyGroup.Hint"] = "Search by key group (entity type).",
            ["Plugin.Apollo.Core.GenericAttributes.Search.Key"] = "Key",
            ["Plugin.Apollo.Core.GenericAttributes.Search.Key.Hint"] = "Search by attribute key.",
            ["Plugin.Apollo.Core.GenericAttributes.Search.EntityId"] = "Entity ID",
            ["Plugin.Apollo.Core.GenericAttributes.Search.EntityId.Hint"] = "Search by the ID of the entity the attribute belongs to.",
            ["Plugin.Apollo.Core.GenericAttributes.Search.StoreId"] = "Store ID",
            ["Plugin.Apollo.Core.GenericAttributes.Search.StoreId.Hint"] = "Search by store ID. Use 0 for shared attributes.",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.EntityId"] = "Entity ID",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.EntityId.Hint"] = "The ID of the entity this generic attribute belongs to.",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.KeyGroup"] = "Key group",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.KeyGroup.Hint"] = "The entity type name used by nopCommerce, for example Customer, Order or Product.",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.Key"] = "Key",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.Key.Hint"] = "The generic attribute key.",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.Value"] = "Value",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.Value.Hint"] = "The stored generic attribute value.",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.StoreId"] = "Store ID",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.StoreId.Hint"] = "The store ID. Use 0 for attributes shared across all stores.",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.CreatedOrUpdatedDateUTC"] = "Created / updated (UTC)",
            ["Plugin.Apollo.Core.GenericAttributes.Fields.CreatedOrUpdatedDateUTC.Hint"] = "The UTC date and time the generic attribute was last created or updated.",
            ["Plugin.Apollo.Core.CampaignCss"] = "Campaign CSS",
            ["Plugin.Apollo.Core.CampaignCss.Hint"] = "CSS used to style Campaign content and generated product blocks in CKEditor.",

        };

        return resourcesList;
    }

    #endregion
}
