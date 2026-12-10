using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Vendors;
using Nop.Services;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Discounts;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Seo;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Framework.Factories;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.Reservation.Models;
using Nop.Plugin.Apollo.Reservation.Services;
using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Factories;

public partial class AccommodationModelFactory : IAccommodationModelFactory
{

    #region Fields

    protected readonly IWorkContext _workContext;
    protected readonly CatalogSettings _catalogSettings;
    protected readonly IAclSupportedModelFactory _aclSupportedModelFactory;
    protected readonly ICategoryService _categoryService;
    protected readonly IDiscountService _discountService;
    protected readonly IDiscountSupportedModelFactory _discountSupportedModelFactory;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILocalizedModelFactory _localizedModelFactory;
    protected readonly IProductService _productService;
    protected readonly IStoreMappingSupportedModelFactory _storeMappingSupportedModelFactory;
    protected readonly IUrlRecordService _urlRecordService;
    protected readonly IStoreContext _storeContext;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly ISettingService _settingService;
    protected readonly INotificationService _notificationService;
    protected readonly VendorSettings _vendorSettings;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IReservationService _reservationService;
    protected readonly IReservationAvailabilityService _reservationAvailabilityService;
    protected readonly IProductTypeExtensionsFactory _productTypeExtensionsFactory;

    #endregion

    #region Ctor

    public AccommodationModelFactory(IWorkContext workContext,
        CatalogSettings catalogSettings,
        IAclSupportedModelFactory aclSupportedModelFactory,
        ICategoryService categoryService,
        IDiscountService discountService,
        IDiscountSupportedModelFactory discountSupportedModelFactory,
        ILocalizationService localizationService,
        ILocalizedModelFactory localizedModelFactory,
        IProductService productService,
        IStoreMappingSupportedModelFactory storeMappingSupportedModelFactory,
        IUrlRecordService urlRecordService,
        IStoreContext storeContext,
        IProductAttributeService productAttributeService,
        ISettingService settingService,
        INotificationService notificationService,
        VendorSettings vendorSettings,
        IApolloCoreService apolloCoreService,
        IReservationService reservationService,
        IReservationAvailabilityService reservationAvailabilityService,
        IProductTypeExtensionsFactory productTypeExtensionsFactory)
    {
        _workContext = workContext;
        _catalogSettings = catalogSettings;
        _aclSupportedModelFactory = aclSupportedModelFactory;
        _categoryService = categoryService;
        _discountService = discountService;
        _discountSupportedModelFactory = discountSupportedModelFactory;
        _localizationService = localizationService;
        _localizedModelFactory = localizedModelFactory;
        _productService = productService;
        _storeMappingSupportedModelFactory = storeMappingSupportedModelFactory;
        _urlRecordService = urlRecordService;
        _storeContext = storeContext;
        _productAttributeService = productAttributeService;
        _settingService = settingService;
        _notificationService = notificationService;
        _vendorSettings = vendorSettings;
        _apolloCoreService = apolloCoreService; 
        _reservationService = reservationService;
        _reservationAvailabilityService = reservationAvailabilityService;
        _productTypeExtensionsFactory = productTypeExtensionsFactory;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    /// <summary>
    /// Prepare Configuration model
    /// </summary>
    /// <param name="configModel">Accommodation model</param>
    /// <returns>Accommodation model</returns>
    public async Task<ConfigureModel> PrepareConfigurationModel(ConfigureModel model)
    {

        ArgumentNullException.ThrowIfNull(model);

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();         
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloReservationSettings>(storeScope);
        var apolloAccessSettings = await _settingService.LoadSettingAsync<ApolloAccessSettings>(storeScope);

        bool access = await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Configure, apolloConfigSettings.PublicKey, apolloConfigSettings.PrivateKey);

        model.Enabled = apolloConfigSettings.Enabled;
        if (model.Enabled)
        {
            if (!access)
                model.Enabled = false;
        }

        model.PublicKey = apolloConfigSettings.PublicKey;
        model.PrivateKey = apolloConfigSettings.PrivateKey;
        
        model.AccommodationEnabled = apolloConfigSettings.AccommodationEnabled;
        model.AccommodationAccessEnabled = apolloAccessSettings.AccessAccommodation ? "" : "none";

        model.BookingEnabled = apolloConfigSettings.BookingEnabled;
        model.BookingAccessEnabled = apolloAccessSettings.AccessBooking ? "" : "none";

        model.AppointmentEnabled = apolloConfigSettings.AppointmentEnabled;
        model.AppointmentAccessEnabled = apolloAccessSettings.AccessAppointment ? "" : "none";

        model.RentalEnabled = apolloConfigSettings.RentalEnabled;
        model.RentalAccessEnabled = apolloAccessSettings.AccessRental ? "" : "none";

        model.ActiveStoreScopeConfiguration = storeScope;
        
        if (!String.IsNullOrEmpty(apolloConfigSettings.ProductAttributeIds))
            model.ProductAttributeIds = apolloConfigSettings.ProductAttributeIds.Split(',').Select(int.Parse).ToList();
        
        if (!String.IsNullOrEmpty(apolloConfigSettings.RoomTypeIds))
            model.RoomTypeIds = apolloConfigSettings.RoomTypeIds.Split(',').Select(int.Parse).ToList();
        
        model.MaximumNumberOfNights = apolloConfigSettings.MaximumNumberOfNights;
        model.DeleteTablesOnUninstall = apolloConfigSettings.DeleteTablesOnUninstall;
        model.DeleteConfigurationDataOnUninstall = apolloConfigSettings.DeleteConfigurationDataOnUninstall;
        model.TestMode = apolloConfigSettings.TestMode;
        model.AttachFileLocation = apolloConfigSettings.AttachFileLocation;
        model.AccommodationURLPattern = apolloConfigSettings.AccommodationURLPattern;
        model.BookingURLPattern = apolloConfigSettings.BookingURLPattern;
        model.AppointmentURLPattern = apolloConfigSettings.AppointmentURLPattern;
        model.RentalURLPattern = apolloConfigSettings.RentalURLPattern;
        model.UseCustomTemplatesAjaxCart = apolloConfigSettings.UseCustomTemplatesAjaxCart;
        model.OnlyBookOneProductType = apolloConfigSettings.OnlyBookOneProductType;
        model.SeparateProductBookings = apolloConfigSettings.SeparateProductBookings;
        model.DisplayQuantityEntry = apolloConfigSettings.DisplayQuantityEntry;
        model.DisplayCustomerCalendar = apolloConfigSettings.DisplayCustomerCalendar;
        model.DisplayCartAfterAddingProduct = apolloConfigSettings.DisplayCartAfterAddingProduct;
        model.AutomaticallyCancelOrders = apolloConfigSettings.AutomaticallyCancelOrders;
        model.SendOrderReminders = apolloConfigSettings.SendOrderReminders;
        model.OrderReminderDays = apolloConfigSettings.OrderReminderDays;
        model.ReminderCheckTime = apolloConfigSettings.ReminderCheckTime;
        model.GroupPriceDoNotDisplayZero = apolloConfigSettings.GroupPriceDoNotDisplayZero;
        model.BookingsAllowMultipleAttributes = apolloConfigSettings.BookingsAllowMultipleAttributes;
        model.BeforeEndBookings = apolloConfigSettings.BeforeEndBookings;
        model.UseDateSelector = apolloConfigSettings.UseDateSelector;
        model.DefaultStartLeadtime = apolloConfigSettings.DefaultStartLeadtime;
        model.DefaultEndLeadtime = apolloConfigSettings.DefaultEndLeadtime;
        model.DefaultLookaheadDays = apolloConfigSettings.DefaultLookaheadDays;
        model.CustomBookingFormStyles = apolloConfigSettings.CustomBookingFormStyles;

        // Prepare available product attributes
        model.AvailableProductAttributes = (await _productAttributeService.GetAllProductAttributesAsync()).Select(productAttribute => new SelectListItem
        {
            Text = productAttribute.Name,
            Value = productAttribute.Id.ToString()
        }).ToList();
        var notUsed = new SelectListItem
        {
            Text = "Not Used",
            Value = "0"
        };
        model.AvailableProductAttributes.Add(notUsed);

        // Prepare room type product attributes
        model.AvailableRoomTypes = (await _productAttributeService.GetAllProductAttributesAsync()).Select(productAttribute => new SelectListItem
        {
            Text = productAttribute.Name,
            Value = productAttribute.Id.ToString()
        }).ToList();

        model.ActiveStoreScopeConfiguration = storeScope;
        if (storeScope > 0)
        {
            model.Enabled_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.Enabled, storeScope);
            model.AccommodationEnabled_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.AccommodationEnabled, storeScope);
            model.BookingEnabled_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.BookingEnabled, storeScope);
            model.AppointmentEnabled_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.AppointmentEnabled, storeScope);
            model.RentalEnabled_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.RentalEnabled, storeScope);
            model.MaximumNumberOfNights_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.MaximumNumberOfNights, storeScope);
            model.RoomTypeId_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.RoomTypeIds, storeScope);
            model.AttachFileLocation_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.AttachFileLocation, storeScope);
            model.OnlyBookOneProductType_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.OnlyBookOneProductType, storeScope);
            model.SeparateProductBookings_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.SeparateProductBookings, storeScope);
            model.DisplayQuantityEntry_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DisplayQuantityEntry, storeScope);
            model.DisplayCustomerCalendar_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DisplayCustomerCalendar, storeScope);
            model.DisplayCartAfterAddingProduct_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DisplayCartAfterAddingProduct, storeScope);
            model.AutomaticallyCancelOrders_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.AutomaticallyCancelOrders, storeScope);
            model.SendOrderReminders_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.SendOrderReminders, storeScope);
            model.OrderReminderDays_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.OrderReminderDays, storeScope);
            model.GroupPriceDoNotDisplayZero_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.GroupPriceDoNotDisplayZero, storeScope);
            model.ReminderCheckTime_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.ReminderCheckTime, storeScope);
            model.BookingsAllowMultipleAttributes_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.BookingsAllowMultipleAttributes, storeScope);
            model.UseDateSelector_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.UseDateSelector, storeScope);
            model.DefaultStartLeadtime_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DefaultStartLeadtime, storeScope);
            model.DefaultEndLeadtime_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DefaultEndLeadtime, storeScope);
            model.DefaultLookaheadDays_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DefaultLookaheadDays, storeScope);
            model.CustomBookingFormStyles_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.CustomBookingFormStyles, storeScope);
        }

        if (!access)
        {
            string notification = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Configure.DemoVersion");
            _notificationService.ErrorNotification(notification);
        }

        return model;
    }

    /// <summary>
    /// Prepare Management model
    /// </summary>
    /// <param name="Management">Management model</param>
    /// <returns>Management model</returns>
    public async Task<ManagementModel> PrepareManagementModel(ManagementModel model)
    {

        ArgumentNullException.ThrowIfNull(model);

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(storeScope);

        model.AppointmentProductConfigurationSearchModel = await ProductAppointmentConfigurationSearchModel(storeScope);
        model.AppointmentProductDefaultSettingsModel = await PrepareAppointmentProductDefaultSettingsModel(storeScope);

        model.GeneralEventProductDefaultSettingsModel = await PrepareGeneralEventProductDefaultSettingsModel(storeScope);

        return model;
    }

    /// <summary>
    /// Prepare Accommodation model
    /// </summary>
    /// <param name="accommodationModel">Accommodation model</param>
    /// <returns>Accommodation model</returns>
    public virtual async Task<AccommodationModel> PrepareAccommodationModelAsync(AccommodationModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        //a vendor should have access only to his products
        model.IsLoggedInAsVendor = await _workContext.GetCurrentVendorAsync() != null;
        model.AllowVendorsToImportProducts = _vendorSettings.AllowVendorsToImportProducts;
        model.AvailableStatus = Enum.GetValues<ProductAvailabilityStatus>()
            .Select(e => new SelectListItem
            {
                Text = e.ToString(),
                Value = ((int)e).ToString()
            }).ToList();

        return model;
    }

    public virtual AppointmentProductConfigurationModel PrepareAccommodationAvailabilityEditModel(AppointmentProductConfigurationModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        return model;
    }


    public async Task<AppointmentProductConfigurationSearchModel> ProductAppointmentConfigurationSearchModel(int storeScope)
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        //common settings
        var searchModel = new AppointmentProductConfigurationSearchModel();

        var productDefaultSettings = _apolloCoreService.GetProductDefaultSettings(CoreSystemHelper.SystemMode.Appointment);

        var groupedProducts = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.Appointment, CoreSystemHelper.RecordType.Configuration, vendorId);

        if (groupedProducts != null)
        {
            searchModel.AvailableGroupProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectGroupProduct") });
            foreach (var gp in groupedProducts)
                searchModel.AvailableGroupProducts.Add(new SelectListItem { Value = gp.Id.ToString(), Text = gp.Name });

            searchModel.AvailableAssociatedProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectAssociateProduct") });

            //prepare page parameters
            searchModel.SetGridPageSize();
        }

        return searchModel;
    }

    public async Task<AppointmentProductDefaultSettingsModel> PrepareAppointmentProductDefaultSettingsModel(int storeScope, Vendor? vendor = null)
    {
        //common settings
        var model = new AppointmentProductDefaultSettingsModel();

        var settings = _apolloCoreService.GetProductDefaultSettings(CoreSystemHelper.SystemMode.Appointment);

        //some of specific settings
        model.ActiveStoreScopeConfiguration = storeScope;
        model.AppointmentAvailabilityStartDate = settings.AvailabilityStartDate.ToShortTimeString();
        model.AppointmentAvailabilityEndDate = settings.AvailabilityEndDate.ToShortTimeString();
        model.AppointmentDuration = settings.AvailabilityDuration;
        model.AppointmentQuantity = settings.Quantity;

        return model;
    }


    public async Task<GeneralEventProductDefaultSettingsModel> PrepareGeneralEventProductDefaultSettingsModel(int storeScope, Vendor? vendor = null)
    {
        //common settings
        var model = new GeneralEventProductDefaultSettingsModel();

        var settings = _apolloCoreService.GetProductDefaultSettings(CoreSystemHelper.SystemMode.GeneralEvent);

        //some of specific settings
        model.ActiveStoreScopeConfiguration = storeScope;
        model.GeneralEventAvailabilityStartDate = settings.AvailabilityStartDate.ToShortTimeString();
        model.GeneralEventAvailabilityEndDate = settings.AvailabilityEndDate.ToShortTimeString();
        model.GeneralEventDuration = settings.AvailabilityDuration;
        model.GeneralEventQuantity = settings.Quantity;

        return model;
    }

    #endregion

}
