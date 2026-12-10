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
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Framework.Infrastructure;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Services;

public class ApolloReservationPlugin : BasePlugin, IApolloCorePlugin
{

    #region Constants

    protected readonly int _maximumNumberOfReservations = 28;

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
    protected readonly IReservationInstallService _accommodationInstallService;
    protected readonly INotificationService _notificationService;
    protected readonly ApolloReservationSettings _apolloReservationSettings;
    protected readonly ApolloStatusColorSettings _apolloStatusColorSettings;
    protected readonly ApolloAccessSettings _apolloAccessSettings;
    protected readonly IEncryptionService _encryptionService;

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor

    public ApolloReservationPlugin(IWorkContext workContext,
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
        IReservationInstallService accommodationInstallService,
        INotificationService notificationService,
        ApolloReservationSettings apolloReservationSettings,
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
        _apolloCoreService = apolloCoreService;
        _accommodationInstallService = accommodationInstallService;
        _notificationService = notificationService;
        _apolloReservationSettings = apolloReservationSettings;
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
        return _webHelper.GetStoreLocation() + "Admin/ApolloReservation/Configure";
    }

    public string GetWidgetViewComponentName(string widgetZone)
    {
        return "ApolloReservation";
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
        publicKeyInstall = publicKeyInstall.Substring(0, 27) + "A00001111"; // Access all Systems for Demo
        string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);
        string privateKeyInstall = _encryptionService.EncryptText(urlInstall, publicKeyInstall);

        string message = string.Format("Installing plugin {0} for Store {1} with PublicKey {2} and PrivateKey {3}",
            SystemHelper.ApolloDefaults.SystemName, urlInstall, publicKeyInstall, privateKeyInstall);

        var apolloReservationSettings = await _settingService.LoadSettingAsync<ApolloReservationSettings>();

        if (apolloReservationSettings.Enabled)
        {
            // Settings remain from last installation
            apolloReservationSettings.Enabled = false;
            await _settingService.SaveSettingAsync(apolloReservationSettings);
        }
        else
        {
            apolloReservationSettings.PublicKey = publicKeyInstall;
            apolloReservationSettings.PrivateKey = privateKeyInstall;
            apolloReservationSettings.Enabled = false;
            apolloReservationSettings.AccommodationEnabled = false;
            apolloReservationSettings.AccommodationURLPattern = "accommodation";
            apolloReservationSettings.BookingEnabled = false;
            apolloReservationSettings.BookingURLPattern = "booking";
            apolloReservationSettings.AppointmentEnabled = false;
            apolloReservationSettings.AppointmentURLPattern = "appointment";
            apolloReservationSettings.RentalEnabled = false;
            apolloReservationSettings.RentalURLPattern = "rental";
            apolloReservationSettings.MaximumNumberOfNights = _maximumNumberOfReservations;
            apolloReservationSettings.DeleteTablesOnUninstall = false;
            apolloReservationSettings.DeleteConfigurationDataOnUninstall = false;
            apolloReservationSettings.TestMode = false;
            apolloReservationSettings.AttachFileLocation = "~/wwwroot/images/uploaded/";
            apolloReservationSettings.UseCustomTemplatesAjaxCart = false;
            apolloReservationSettings.DisplayQuantityEntry = true;
            apolloReservationSettings.DisplayCustomerCalendar = true;
            apolloReservationSettings.SupportedStoreThemes = "Emporium,Motion,Kingdom"; // "Brooklyn,Pacific,Prisma";
            apolloReservationSettings.DisplayCartAfterAddingProduct = true;
            apolloReservationSettings.GroupPriceDoNotDisplayZero = true;
            apolloReservationSettings.AutomaticallyCancelOrders = false;
            apolloReservationSettings.SendOrderReminders = false;
            apolloReservationSettings.OrderReminderDays = 5;
            apolloReservationSettings.SeparateProductBookings = false;
            apolloReservationSettings.ReportType = "1";
            apolloReservationSettings.LogoSize = 200f;
            apolloReservationSettings.SalesSearchFromDays = -7;
            apolloReservationSettings.DisplayGroupProductName = true;
            apolloReservationSettings.ReminderCheckTime = "09:00";
            apolloReservationSettings.FontFileName = "Calibri Regular.ttf";
            apolloReservationSettings.BeforeEndBookings = false;
            apolloReservationSettings.DefaultStartLeadtime = 0; // Days
            apolloReservationSettings.DefaultEndLeadtime = 0; // Days
            apolloReservationSettings.DefaultLookaheadDays = 0; // Days
            apolloReservationSettings.UseDateSelector = false;
            apolloReservationSettings.CustomBookingFormStyles = ".BookingCart-div { background-color: #ffa; color: #007bff; } .Booking-div-Header { color: #ffffff; } .add-to-cart { background-color: #ffa; } .select-date { background-color: #ffa; } .select-date:hover, .add-to-cart:hover { background-color: #ffff00; }";

            //apolloReservationSettings.ProductAttributeIds = "";

            await _settingService.SaveSettingAsync(apolloReservationSettings);

            var apolloStatusColorSettings = new ApolloStatusColorSettings(); // Setup default colours
            await _settingService.SaveSettingAsync(apolloStatusColorSettings);

            var apolloAccessSettings = await _settingService.LoadSettingAsync<ApolloAccessSettings>();
            apolloAccessSettings.AccessAccommodation = false;
            apolloAccessSettings.AccessBooking = false;
            apolloAccessSettings.AccessAppointment = false;
            apolloAccessSettings.AccessRental = false;
            await _settingService.SaveSettingAsync(apolloAccessSettings);

            var productDefaultSettings = new ProductDefaultSettings();

            productDefaultSettings.AvailabilityStartDate = DateTime.Parse("01/01/2000 09:00:00");
            productDefaultSettings.AvailabilityEndDate = DateTime.Parse("01/01/2000 15:00:00");
            productDefaultSettings.AvailabilityDuration = 30;
            productDefaultSettings.Quantity = 1;

            await _settingService.SaveSettingAsync(productDefaultSettings);

            //locales
            await _localizationService.AddOrUpdateLocaleResourceAsync(GetPluginResources());

            await _accommodationInstallService.InstallCommonAsync(true);
            await _accommodationInstallService.InstallPermissionsAsync(true);
            await _accommodationInstallService.InstallLocalisationAsync(true);
            await _accommodationInstallService.InstallTasksAsync(true);
        }

        await base.InstallAsync();
    }

    /// <summary>
    /// Uninstall the plugin
    /// </summary>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task UninstallAsync()
    {

        if (_apolloReservationSettings.DeleteConfigurationDataOnUninstall)
        {
            if (_apolloReservationSettings.AccommodationEnabled)
            {
                await _accommodationInstallService.InstallAccommodationProductsAsync(false);
                _apolloReservationSettings.AccommodationEnabled = false;
            }

            if (_apolloReservationSettings.BookingEnabled)
            {
                await _accommodationInstallService.InstallBookingProductsAsync(false);
                _apolloReservationSettings.BookingEnabled = false;
            }

            if (_apolloReservationSettings.AppointmentEnabled)
            {
                await _accommodationInstallService.InstallAppointmentProductsAsync(false);
                _apolloReservationSettings.AppointmentEnabled = false;
            }

            if (_apolloReservationSettings.RentalEnabled)
            {
                await _accommodationInstallService.InstallRentalProductsAsync(false);
                _apolloReservationSettings.RentalEnabled = false;
            }

            if (_apolloReservationSettings.Enabled)
            {
                await _accommodationInstallService.InstallLocalisationAsync(false);
                _apolloReservationSettings.Enabled = false;
            }

            await _accommodationInstallService.InstallCommonAsync(false);
            await _accommodationInstallService.InstallPermissionsAsync(false);
            await _accommodationInstallService.InstallTasksAsync(false);

            //locales
            await _localizationService.DeleteLocaleResourcesAsync("Plugin.Apollo.Reservation");

            await _settingService.DeleteSettingAsync<ApolloStatusColorSettings>();
            await _settingService.DeleteSettingAsync<ApolloAccessSettings>();
            await _settingService.DeleteSettingAsync<ProductDefaultSettings>();
        }

        await base.UninstallAsync();
    }

    public IDictionary<string, string> GetPluginResources()
    {

        var list = new Dictionary<string, string>
        {
            ["Plugin.Apollo.Reservation.Title"] = "ApolloReservation",

            ["Plugin.Apollo.Reservation.Note.Restart"] = "Please restart the application once the configuration has been modified.",

            ["Plugin.Apollo.Reservation.PublicKey"] = "License Key",
            ["Plugin.Apollo.Reservation.PublicKey.Hint"] = "Enter the License Key supplied after plugin purchase",

            ["Plugin.Apollo.Reservation.PrivateKey"] = "Private Key",
            ["Plugin.Apollo.Reservation.PrivateKey.Hint"] = "Enter the Private License Key supplied via email after plugin purchase",

            ["Plugin.Apollo.Reservation.IsEnabled"] = "Plugin Enabled",
            ["Plugin.Apollo.Reservation.IsEnabled.Hint"] = "Check to enable the Accommodation plugin.",

            ["Plugin.Apollo.Reservation.AccommodationIsEnabled"] = "Calendar System Enabled",
            ["Plugin.Apollo.Reservation.AccommodationIsEnabled.Hint"] = "Check to enable the Calendar System and load the default configuration",
            ["Plugin.Apollo.Reservation.AccommodationURLPattern"] = "Calendar URL Pattern",
            ["Plugin.Apollo.Reservation.AccommodationURLPattern.Hint"] = "Enter the URL pattern token for Calendar Products",

            ["Plugin.Apollo.Reservation.BookingIsEnabled"] = "Calendar Booking System Enabled",
            ["Plugin.Apollo.Reservation.BookingIsEnabled.Hint"] = "Check to enable the Calendar Booking System and load the default configuration",
            ["Plugin.Apollo.Reservation.BookingURLPattern"] = "Calendar Booking URL Pattern",
            ["Plugin.Apollo.Reservation.BookingURLPattern.Hint"] = "Enter the URL pattern token for Calendar Event Booking Products",

            ["Plugin.Apollo.Reservation.AppointmentIsEnabled"] = "Appointment System Enabled",
            ["Plugin.Apollo.Reservation.AppointmentIsEnabled.Hint"] = "Check to enable the Appointment System and load the default configuration",
            ["Plugin.Apollo.Reservation.AppointmentURLPattern"] = "Appointment URL Pattern",
            ["Plugin.Apollo.Reservation.AppointmentURLPattern.Hint"] = "Enter the URL pattern token for Appointment Products",

            ["Plugin.Apollo.Reservation.RentalIsEnabled"] = "Rental System Enabled",
            ["Plugin.Apollo.Reservation.RentalIsEnabled.Hint"] = "Check to enable the Rental System and load the default configuration",
            ["Plugin.Apollo.Reservation.RentalURLPattern"] = "Rental URL Pattern",
            ["Plugin.Apollo.Reservation.RentalURLPattern.Hint"] = "Enter the URL pattern token for Rental Products",

            ["Plugin.Apollo.Reservation.AppointmentSelectStartDate"] = "Please select the date",
            ["Plugin.Apollo.Reservation.AppointmentSelectStartDate.Hint"] = "Enter the Start Date for the Appointment",

            ["Plugin.Apollo.Reservation.AppointmentSelectTime"] = "Please select the time",
            ["Plugin.Apollo.Reservation.AppointmentSelectTime.Hint"] = "Enter the Start Time for the Appointment",

            ["Plugin.Apollo.Reservation.ProductAttribute"] = "Hidden Product Attribute",
            ["Plugin.Apollo.Reservation.ProductAttribute.Hint"] = "Select Product Attributes which are Hidden in the Booking form",

            ["Plugin.Apollo.Reservation.RoomType"] = "Available Room Types",
            ["Plugin.Apollo.Reservation.RoomType.Hint"] = "Select the Room Type Product Attributes available for the search",

            ["Plugin.Apollo.Reservation.MaximumNumberOfNights"] = "Maximum Number of Nights",
            ["Plugin.Apollo.Reservation.MaximumNumberOfNights.Hint"] = "Select Maximum Number of Nights allowed to book for Accommodation",

            ["Plugin.Apollo.Reservation.DeleteTablesOnUninstall"] = "Delete Tables on Uninstall",
            ["Plugin.Apollo.Reservation.DeleteTablesOnUninstall.Hint"] = "Select to Delete Tables when Plugin Uninstalled",

            ["Plugin.Apollo.Reservation.DeleteConfigurationDataOnUninstall"] = "Delete Configuration Data on Uninstall",
            ["Plugin.Apollo.Reservation.DeleteConfigurationDataOnUninstall.Hint"] = "Select to Delete Configuration Data and Templates when Plugin Uninstalled",

            ["Plugin.Apollo.Reservation.TestMode"] = "Test Mode",
            ["Plugin.Apollo.Reservation.TestMode.Hint"] = "Check to enable Testing Mode and Logging of Messages",

            ["Plugin.Apollo.Reservation.AttachFileLocation"] = "Attachment Files Directory Location",
            ["Plugin.Apollo.Reservation.AttachFileLocation.Hint"] = "Enter the directory location where files are stored e.g. ~/wwwroot/files/exportimport",

            ["Plugin.Apollo.Reservation.SeparateProductBookings"] = "Separate Product Bookings",
            ["Plugin.Apollo.Reservation.SeparateProductBookings.Hint"] = "When this option is selected orders items are split into separate line items and grouped by price",

            ["Plugin.Apollo.Reservation.BookingsAllowMultipleAttributes"] = "Bookings Multiple Attributes",
            ["Plugin.Apollo.Reservation.BookingsAllowMultipleAttributes.Hint"] = "When this option is selected the booking form allows multiple option selection",

            ["Plugin.Apollo.Reservation.OnlyBookOneProductType"] = "One Product Type",
            ["Plugin.Apollo.Reservation.OnlyBookOneProductType.Hint"] = "When you select this option only one product type variant can be booked in an order",

            ["Plugin.Apollo.Reservation.DisplayCartAfterAddingProduct"] = "Display cart after adding a product",
            ["Plugin.Apollo.Reservation.DisplayCartAfterAddingProduct.Hint"] = "If checked, a customer will be taken to the shopping cart page immediately after adding an Apollo product to their cart. If unchecked, a customer will stay on the same page from which the product was added to the cart.",

            ["Plugin.Apollo.Reservation.UseCustomTemplatesAjaxCart"] = "Use NopTemplates Ajax Cart",
            ["Plugin.Apollo.Reservation.UseCustomTemplatesAjaxCart.Hint"] = "Select this option if you are using the Nop-Templates Ajax Cart Plugin",

            ["Plugin.Apollo.Reservation.DisplayQuantityEntry"] = "Display Quantity Entry",
            ["Plugin.Apollo.Reservation.DisplayQuantityEntry.Hint"] = "Select this option if you wish to display the Quantity Entry field for Bookings",

            ["Plugin.Apollo.Reservation.DisplayCustomerCalendar"] = "Display Customer Calendar",
            ["Plugin.Apollo.Reservation.DisplayCustomerCalendar.Hint"] = "Select this option if you wish to display the Calendar in the Customer Account",

            ["Plugin.Apollo.Reservation.AutomaticallyCancelOrders"] = "Automatically Cancel Orders",
            ["Plugin.Apollo.Reservation.AutomaticallyCancelOrders.Hint"] = "Select this option if you want unpaid Apollo Orders to be cancelled after 24 hours",

            ["Plugin.Apollo.Reservation.SendOrderReminders"] = "Send Order Reminders",
            ["Plugin.Apollo.Reservation.SendOrderReminders.Hint"] = "Select this option if you to send reminders to customer for their bookings",

            ["Plugin.Apollo.Reservation.BeforeEndBookings"] = "Before End Bookings",
            ["Plugin.Apollo.Reservation.BeforeEndBookings.Hint"] = "Select this option if you allow the customer to book after an availability start date and before the end date",

            ["Plugin.Apollo.Reservation.OrderReminderDays"] = "Reminder Days",
            ["Plugin.Apollo.Reservation.OrderReminderDays.Hint"] = "Set the number of days before the booking to send a reminder",

            ["Plugin.Apollo.Reservation.ReminderCheckTime"] = "Reminder Send Time",
            ["Plugin.Apollo.Reservation.ReminderCheckTime.Hint"] = "Set the time the reminders are sent in 24hr format e.g. 09:00 or 18:00",

            ["Plugin.Apollo.Reservation.GroupPriceDoNotDisplayZero"] = "Group Price Dont Display Zero",
            ["Plugin.Apollo.Reservation.GroupPriceDoNotDisplayZero.Hint"] = "Select this option if you do not want the Group Product Price in categories to be displayed as zero when theare are no availabilities",

            ["Plugin.Apollo.Reservation.ReportFirstNameProductAttributeId"] = "Report First Name Attribute",
            ["Plugin.Apollo.Reservation.ReportFirstNameProductAttributeId.Hint"] = "Select the attribute for Reporting Participant First Name",

            ["Plugin.Apollo.Reservation.ReportLastNameProductAttributeId"] = "Report Last Name Attribute",
            ["Plugin.Apollo.Reservation.ReportLastNameProductAttributeId.Hint"] = "Select the attribute for Reporting Participant Last Name",

            ["Plugin.Apollo.Reservation.AppointmentSelectStartDate"] = "Please select the date",
            ["Plugin.Apollo.Reservation.AppointmentSelectStartDate.Hint"] = "Enter the Start Date for the Appointment",

            ["Plugin.Apollo.Reservation.SelectOneWayOrReturn"] = "Please select the option One Way or Return Crossing",
            ["Plugin.Apollo.Reservation.OneWay"] = "One Way Crossing",
            ["Plugin.Apollo.Reservation.Return"] = "Return Crossing",
            ["Plugin.Apollo.Reservation.FerryCrossingBooking"] = "One Way Crossing Booking",
            ["Plugin.Apollo.Reservation.ReturnServiceBooking"] = "Return Crossing Booking",
            ["Plugin.Apollo.Reservation.OptionAfterSelection"] = "Select a return Date that is after the leaving Date",

            ["Plugin.Apollo.Reservation.Menu"] = "Apollo Reservations",
            ["Plugin.Apollo.Reservation.Calendar"] = "Booking Calendar",
            ["Plugin.Apollo.Reservation.Booking"] = "Events Calendar",
            ["Plugin.Apollo.Reservation.Appointment"] = "Appointment Calendar",
            ["Plugin.Apollo.Reservation.Rental"] = "Rental Calendar",
            ["Plugin.Apollo.Reservation.ApolloSales"] = "Sales",
            ["Plugin.Apollo.Reservation.Configure"] = "Configure",
            ["Plugin.Apollo.Reservation.Manage"] = "Manage Configuration",

            ["Plugin.Apollo.Reservation.Operations.Settings"] = "Operation Settings",
            ["Plugin.Apollo.Reservation.Operations.Note"] = "Configuration Data and Demonstration Products will be installed when a system (Accommodation, Bookings, Appointments or Rentals) is enabled for All Stores. To display the Demonstration Products in other stores manually adjust the Product and Category Records. Ensure the End Date Attribute Display Order is Higher than Start Date in Product Attributes",

            ["Plugin.Apollo.Reservation.Configure.Settings"] = "Configuration Settings",
            ["Plugin.Apollo.Reservation.Settings.Note"] = "Enter the settings and click save. When upgrading and you wish to keep existing data then do not select the delete options below",

            ["Plugin.Apollo.Reservation.Configure.AppointmentSettings"] = "Appointment Configuration",
            ["Plugin.Apollo.Reservation.Configure.ProductSettings"] = "Apollo Product Configuration",
            ["Plugin.Apollo.Reservation.Configure.DemoVersion"] = "Demo Version has Expired - Please enter the License Key",

            ["Plugin.Apollo.Reservation.Configure.GeneralEventSettings"] = "General Event Configuration",

            ["Plugin.Apollo.Reservation.Generate.LanguagePack"] = "Export Local Resources",

        };

        return list;
    }

    #endregion

}