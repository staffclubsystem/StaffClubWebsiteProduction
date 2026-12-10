using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Affiliates;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Seo;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Services.Affiliates;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Models.Payments;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;
using IProductModelFactory = Nop.Web.Factories.IProductModelFactory;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.Reservation.Domain;
using Nop.Plugin.Apollo.Reservation.ExportImport;
using Nop.Plugin.Apollo.Reservation.Factories;
using Nop.Plugin.Apollo.Reservation.Models;
using Nop.Plugin.Apollo.Reservation.Services;
using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Controllers;

public class ApolloReservationController : BasePluginController
{

    #region Fields

    protected readonly IWorkContext _workContext;
    protected readonly IStoreService _storeService;
    protected readonly ICustomerService _customerService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IPermissionService _permissionService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;
    protected readonly IProductService _productService;
    protected readonly IProductModelFactory _productModelFactory;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly INopDataProvider _dataProvider;
    protected readonly IOrderService _orderService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IPaymentService _paymentService;
    protected readonly IPaymentModelFactory _paymentModelFactory;
    protected readonly ILogger _logger;
    protected readonly ICustomerActivityService _customerActivityService;
    protected readonly IOrderProcessingService _orderProcessingService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly OrderSettings _orderSettings;
    protected readonly IOrderModelFactory _orderModelFactory;
    protected readonly ShoppingCartSettings _shoppingCartSettings;
    protected readonly IUrlRecordService _urlRecordService;
    protected readonly IProductTemplateService _productTemplateService;
    protected readonly INotificationService _notificationService;
    protected readonly IPluginService _pluginService;
    protected readonly IPaymentPluginManager _paymentPluginManager;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly ICategoryService _categoryService;
    protected readonly IStaticCacheManager _cacheManager;
    protected readonly IRecentlyViewedProductsService _recentlyViewedProductsService;
    protected readonly IRepository<UrlRecord> _urlRecordRepository;   
    protected readonly INopFileProvider _fileProvider;
    protected readonly IProductAttributeParser _productAttributeParser;
    protected readonly ICustomProductModelFactory _customProductModelFactory;
    protected readonly IRepository<LocaleStringResource> _lsrRepository;
    protected readonly IAffiliateService _affiliateService;
    protected readonly IRepository<ProductAvailability> _reservationAvailabilityRepository;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IComplexProductSelectionService _specialProductSelectionService;
    protected readonly IReservationInstallService _accommodationInstallService;
    protected readonly IReservationService _reservationService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IReservationAvailabilityService _reservationAvailabilityService;
    protected readonly IReservationPdfService _accommodationPdfService;
    protected readonly IReservationExportImportManager _apolloExportImportManager;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly IAccommodationModelFactory _accommodationModelFactory;
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly IProductTypeExtensionsFactory _productTypeExtensionsFactory;
    protected readonly IReservationCoreSettingsSyncService _reservationCoreSettingsSyncService;
    protected readonly ApolloReservationSettings _apolloReservationSettings;
    protected readonly ApolloAccessSettings _apolloAccessSettings;

    #endregion

    #region Ctor

    public ApolloReservationController(IWorkContext workContext,
        IStoreService storeService,
        ICustomerService customerService,
        ILocalizationService localizationService,
        IPermissionService permissionService,
        ISettingService settingService,
        IStoreContext storeContext,
        IProductService productService,
        IProductModelFactory productModelFactory,
        IHttpContextAccessor httpContextAccessor,
        IPriceFormatter priceFormatter,
        ICurrencyService currencyService,
        IProductAttributeService productAttributeService,
        INopDataProvider dataProvider,
        IDateTimeHelper dateTimeHelper,
        ILogger logger,
        ICustomerActivityService customerActivityService,
        IOrderProcessingService orderProcessingService,
        IOrderService orderService,
        IGenericAttributeService genericAttributeService,
        IPaymentService paymentService,
        IPaymentModelFactory paymentModelFactory,
        OrderSettings orderSettings,
        IOrderModelFactory orderModelFactory,
        ShoppingCartSettings shoppingCartSettings,
        IUrlRecordService urlRecordService,
        IProductTemplateService productTemplateService,
        INotificationService notificationService,
        IPluginService pluginService,
        IPaymentPluginManager paymentPluginManager,
        IShoppingCartService shoppingCartService,
        ICategoryService categoryService,
        IStaticCacheManager cacheManager,
        IRecentlyViewedProductsService recentlyViewedProductsService,
        IRepository<UrlRecord> urlRecordRepository,
        INopFileProvider fileProvider,
        IProductAttributeParser productAttributeParser,
        ICustomProductModelFactory customProductModelFactory,
        IRepository<LocaleStringResource> lsrRepository,
        IAffiliateService affiliateService,
        IRepository<ProductAvailability> reservationAvailabilityRepository,
        IApolloCoreService apolloCoreService,
        IComplexProductSelectionService specialProductSelectionService,
        IReservationInstallService accommodationInstallService,
        IReservationService reservationService,
        IReservationPdfService accommodationPdfService,
        IProductAvailabilityService productAvailabilityService,
        IReservationAvailabilityService reservationAvailabilityService,
        IReservationExportImportManager apolloExportImportManager,
        IProductOrderMappingService productOrderMappingService,
        IAccommodationModelFactory accommodationModelFactory,
        IProductTypeExtensionsService productTypeExtensionsService,
        IProductTypeExtensionsFactory productTypeExtensionsFactory,
        IReservationCoreSettingsSyncService reservationCoreSettingsSyncService ,
        ApolloReservationSettings apolloReservationSettings,
        ApolloAccessSettings apolloAccessSettings)
    {
        _workContext = workContext;
        _storeService = storeService;
        _customerService = customerService;
        _localizationService = localizationService;
        _permissionService = permissionService;
        _settingService = settingService;
        _storeContext = storeContext;
        _productService = productService;
        _productModelFactory = productModelFactory;
        _httpContextAccessor = httpContextAccessor;
        _priceFormatter = priceFormatter;
        _productAttributeService = productAttributeService;
        _dataProvider = dataProvider;
        _orderService = orderService;
        _paymentService = paymentService;
        _paymentModelFactory = paymentModelFactory;
        _dateTimeHelper = dateTimeHelper;
        _logger = logger;
        _apolloExportImportManager = apolloExportImportManager;
        _customerActivityService = customerActivityService;
        _orderProcessingService = orderProcessingService;
        _genericAttributeService = genericAttributeService;
        _accommodationPdfService = accommodationPdfService;
        _orderSettings = orderSettings;
        _orderModelFactory = orderModelFactory;
        _shoppingCartSettings = shoppingCartSettings;
        _urlRecordService = urlRecordService;
        _productTemplateService = productTemplateService;
        _notificationService = notificationService;
        _pluginService = pluginService;
        _paymentPluginManager = paymentPluginManager;
        _shoppingCartService = shoppingCartService;
        _categoryService = categoryService;
        _cacheManager = cacheManager;
        _recentlyViewedProductsService = recentlyViewedProductsService;
        _urlRecordRepository = urlRecordRepository;
        _fileProvider = fileProvider;
        _productAttributeParser = productAttributeParser;
        _customProductModelFactory = customProductModelFactory;
        _lsrRepository = lsrRepository;
        _affiliateService = affiliateService;
        _reservationAvailabilityRepository = reservationAvailabilityRepository;
        _apolloCoreService = apolloCoreService;
        _specialProductSelectionService = specialProductSelectionService;
        _accommodationInstallService = accommodationInstallService;
        _reservationService = reservationService;
        _productOrderMappingService = productOrderMappingService;
        _accommodationModelFactory = accommodationModelFactory;
        _productTypeExtensionsService = productTypeExtensionsService;
        _productTypeExtensionsFactory = productTypeExtensionsFactory;
        _productAvailabilityService = productAvailabilityService;
        _reservationAvailabilityService = reservationAvailabilityService;
        _reservationCoreSettingsSyncService = reservationCoreSettingsSyncService;
        _apolloReservationSettings = apolloReservationSettings;
        _apolloAccessSettings = apolloAccessSettings;

    }

    #endregion

    #region Utility

    protected async Task LogEditOrder(int orderId)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId);

        await _customerActivityService.InsertActivityAsync("EditOrder",
            string.Format(await _localizationService.GetResourceAsync("ActivityLog.EditOrder"), order.CustomOrderNumber), order);
    }

    #endregion

    #region Configure Methods

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Configure()
    {
        var model = new ConfigureModel();

        await _reservationService.LoadSystemAccessAsync();

        model = await _accommodationModelFactory.PrepareConfigurationModel(model);

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<IActionResult> Configure(ConfigureModel model)
    {

        var errors = ModelState.Values.Where(v => v.Errors.Count > 0);

        if (!ModelState.IsValid)
            return await Configure();

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloReservationSettings>(storeScope);

        var apolloAccessSettings = await _settingService.LoadSettingAsync<ApolloAccessSettings>();

        bool install = apolloConfigSettings.Enabled;
        bool enabled = model.Enabled;
        if (!enabled)
        {
            bool access = await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Configure, model.PublicKey, model.PrivateKey);
            if (!access)
                model.Enabled = enabled = false;
        }
        else
        {
            await _accommodationInstallService.InstallTasksAsync(true);
        }

        bool modelEnabled = apolloConfigSettings.Enabled;
        bool modelAccommodationEnabled = apolloConfigSettings.AccommodationEnabled;
        bool modelBookingEnabled = apolloConfigSettings.BookingEnabled;
        bool modelAppointmentEnabled = apolloConfigSettings.AppointmentEnabled;
        bool modelRentalEnabled = apolloConfigSettings.RentalEnabled;

        apolloConfigSettings.PublicKey = model.PublicKey;

        apolloConfigSettings.Enabled = model.Enabled;

        apolloConfigSettings.AccommodationEnabled = model.AccommodationEnabled;
        apolloConfigSettings.BookingEnabled = model.BookingEnabled;
        apolloConfigSettings.AppointmentEnabled = model.AppointmentEnabled;
        apolloConfigSettings.RentalEnabled = model.RentalEnabled;

        apolloConfigSettings.MaximumNumberOfNights = model.MaximumNumberOfNights;
        apolloConfigSettings.DeleteTablesOnUninstall = model.DeleteTablesOnUninstall;
        apolloConfigSettings.DeleteConfigurationDataOnUninstall = model.DeleteConfigurationDataOnUninstall;
        apolloConfigSettings.TestMode = model.TestMode;
        apolloConfigSettings.AttachFileLocation = model.AttachFileLocation;
        apolloConfigSettings.AccommodationURLPattern = model.AccommodationURLPattern;
        apolloConfigSettings.BookingURLPattern = model.BookingURLPattern;
        apolloConfigSettings.AppointmentURLPattern = model.AppointmentURLPattern;
        apolloConfigSettings.RentalURLPattern = model.RentalURLPattern;
        apolloConfigSettings.UseCustomTemplatesAjaxCart = model.UseCustomTemplatesAjaxCart;
        apolloConfigSettings.DisplayQuantityEntry = model.DisplayQuantityEntry;
        apolloConfigSettings.DisplayCustomerCalendar = model.DisplayCustomerCalendar;
        apolloConfigSettings.OnlyBookOneProductType = model.OnlyBookOneProductType;
        apolloConfigSettings.DisplayCartAfterAddingProduct = model.DisplayCartAfterAddingProduct;
        apolloConfigSettings.SeparateProductBookings = model.SeparateProductBookings;
        apolloConfigSettings.AutomaticallyCancelOrders = model.AutomaticallyCancelOrders;
        apolloConfigSettings.SendOrderReminders = model.SendOrderReminders;
        apolloConfigSettings.BeforeEndBookings = model.BeforeEndBookings;
        apolloConfigSettings.OrderReminderDays = model.OrderReminderDays;
        apolloConfigSettings.ReminderCheckTime = model.ReminderCheckTime;
        apolloConfigSettings.GroupPriceDoNotDisplayZero = model.GroupPriceDoNotDisplayZero;
        apolloConfigSettings.BookingsAllowMultipleAttributes = model.BookingsAllowMultipleAttributes;
        apolloConfigSettings.ReportFirstNameProductAttributeId = model.ReportFirstNameProductAttributeId;
        apolloConfigSettings.ReportLastNameProductAttributeId = model.ReportLastNameProductAttributeId;
        apolloConfigSettings.UseDateSelector = model.UseDateSelector;
        apolloConfigSettings.DefaultStartLeadtime = model.DefaultStartLeadtime;
        apolloConfigSettings.DefaultEndLeadtime = model.DefaultEndLeadtime;
        apolloConfigSettings.DefaultLookaheadDays = model.DefaultLookaheadDays;
        apolloConfigSettings.CustomBookingFormStyles = model.CustomBookingFormStyles;

        var str = string.Empty;
        if (model.ProductAttributeIds != null && model.ProductAttributeIds.Count() > 0)
        {
            str = string.Join(",", model.ProductAttributeIds);
        }
        apolloConfigSettings.ProductAttributeIds = str;
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.ProductAttributeIds, model.ProductAttributeId_OverrideForStore, storeScope, true);

        str = string.Empty;
        if (model.RoomTypeIds != null && model.RoomTypeIds.Count() > 0)
        {
            str = string.Join(",", model.RoomTypeIds);
        }
        apolloConfigSettings.RoomTypeIds = str;
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.RoomTypeIds, model.RoomTypeId_OverrideForStore, storeScope, false);

        // Default Store Settings
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.PublicKey, 0, false);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.DeleteTablesOnUninstall);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.DeleteConfigurationDataOnUninstall);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.TestMode);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.UseCustomTemplatesAjaxCart);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.ReportFirstNameProductAttributeId);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.ReportLastNameProductAttributeId);

        // Multi Store Shared Settings
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.Enabled, model.Enabled_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.AccommodationEnabled, model.AccommodationEnabled_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.BookingEnabled, model.BookingEnabled_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.AppointmentEnabled, model.AppointmentEnabled_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.RentalEnabled, model.RentalEnabled_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.MaximumNumberOfNights, model.MaximumNumberOfNights_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.AttachFileLocation, model.AttachFileLocation_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.AccommodationURLPattern, model.AccommodationEnabled_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.BookingURLPattern, model.BookingEnabled_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.AppointmentURLPattern, model.AppointmentEnabled_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.RentalURLPattern, model.RentalEnabled_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.OnlyBookOneProductType, model.OnlyBookOneProductType_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.SeparateProductBookings, model.SeparateProductBookings_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DisplayQuantityEntry, model.DisplayQuantityEntry_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DisplayCartAfterAddingProduct, model.DisplayCartAfterAddingProduct_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DisplayCustomerCalendar, model.DisplayCustomerCalendar_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.AutomaticallyCancelOrders, model.AutomaticallyCancelOrders_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.SendOrderReminders, model.SendOrderReminders_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.OrderReminderDays, model.OrderReminderDays_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.BeforeEndBookings, model.BeforeEndBookings_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.ReminderCheckTime, model.ReminderCheckTime_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.GroupPriceDoNotDisplayZero, model.GroupPriceDoNotDisplayZero_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.OnlyBookOneProductType, model.OnlyBookOneProductType_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DisplayQuantityEntry, model.DisplayQuantityEntry_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.BookingsAllowMultipleAttributes, model.BookingsAllowMultipleAttributes_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.UseDateSelector, model.UseDateSelector_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DefaultStartLeadtime, model.DefaultStartLeadtime_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DefaultEndLeadtime, model.DefaultEndLeadtime_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DefaultLookaheadDays, model.DefaultLookaheadDays_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.CustomBookingFormStyles, model.CustomBookingFormStyles_OverrideForStore, storeScope, true);

        // Only install sample data for Default Store

        await _reservationService.LoadSystemAccessAsync();

        if (storeScope == 0)
        {
            if (modelEnabled && !apolloConfigSettings.Enabled)
            {

            }
            else if (!modelEnabled && apolloConfigSettings.Enabled)
            {
                await _accommodationInstallService.InstallLocalisationAsync(false);
                await _accommodationInstallService.InstallLocalisationAsync(true);
                if (string.IsNullOrEmpty(apolloConfigSettings.ProductAttributeIds))
                    await _accommodationInstallService.InstallCommonAsync(true);
            }

            if (apolloConfigSettings.Enabled)
            {
                if (modelAccommodationEnabled && !apolloConfigSettings.AccommodationEnabled)
                    await _accommodationInstallService.InstallAccommodationProductsAsync(false);
                else if (!modelAccommodationEnabled && apolloConfigSettings.AccommodationEnabled && apolloAccessSettings.AccessAccommodation)
                    await _accommodationInstallService.InstallAccommodationProductsAsync(true);

                if (modelBookingEnabled && !apolloConfigSettings.BookingEnabled)
                    await _accommodationInstallService.InstallBookingProductsAsync(false);
                else if (!modelBookingEnabled && apolloConfigSettings.BookingEnabled && apolloAccessSettings.AccessBooking)
                    await _accommodationInstallService.InstallBookingProductsAsync(true);

                if (modelAppointmentEnabled && !apolloConfigSettings.AppointmentEnabled)
                    await _accommodationInstallService.InstallAppointmentProductsAsync(false);
                else if (!modelAppointmentEnabled && apolloConfigSettings.AppointmentEnabled && apolloAccessSettings.AccessAppointment)
                    await _accommodationInstallService.InstallAppointmentProductsAsync(true);

                if (modelRentalEnabled && !apolloConfigSettings.RentalEnabled)
                    await _accommodationInstallService.InstallRentalProductsAsync(false);
                else if (!modelRentalEnabled && apolloConfigSettings.RentalEnabled && apolloAccessSettings.AccessRental)
                    await _accommodationInstallService.InstallRentalProductsAsync(true);
            }
        }

        // Updated core shared settings
        await _reservationCoreSettingsSyncService.SyncToCoreSettingsAsync(apolloConfigSettings, storeScope);

        //now clear settings cache
        await _cacheManager.ClearAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await Configure();
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("Configure")]
    [FormValueRequired("Generate")]

    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<IActionResult> Generate(ConfigureModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_LANGUAGES))
            return AccessDeniedView();

        try
        {
            var xml = await _apolloCoreService.ExportResourcesToXmlAsync(await _workContext.GetWorkingLanguageAsync(), "Plugin.Apollo.Reservation");
            return File(Encoding.UTF8.GetBytes(xml), "application/xml", "Apollo_language_pack.xml");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("Configure");
        }
    }

    #endregion

    #region Manage Methods

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Manage()
    {
        var model = new ManagementModel();

        model = await _accommodationModelFactory.PrepareManagementModel(model);

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Manage/Manage.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Manage(ConfigureModel model)
    {

        if (await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
        {
            if (!ModelState.IsValid)
                return await Manage();

            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloReservationSettings>(storeScope);

        }

        return await Manage();
    }

    #endregion

    #region AccommodationFront

    private const string AFFILIATE_ID_QUERY_PARAMETER_NAME = "affiliateid";
    private const string AFFILIATE_FRIENDLYURLNAME_QUERY_PARAMETER_NAME = "affiliate";

    private async Task<ComplexProductSelectionHandoff?> GetComplexProductSelectionHandoffAsync(string? token, int productId)
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var handoff = await _specialProductSelectionService.GetActiveHandoffAsync(token, ReservationComplexProductSelectionProvider.PROVIDER_SYSTEMNAME);
        if (handoff == null)
            return null;

        if (handoff.ProductId == productId || handoff.ProductVariantId == productId)
            return handoff;

        var product = await _productService.GetProductByIdAsync(productId);
        return product?.ParentGroupedProductId == handoff.ProductId || product?.ParentGroupedProductId == handoff.ProductVariantId
            ? handoff
            : null;
    }

    public async Task<IActionResult> AccommodationFront(string seName, int updateCartItemId = 0, string? handoff = null)
    {
        if (string.IsNullOrEmpty(seName))
            throw new ArgumentNullException("No product found with the specified SeName");

        var vendor = await _workContext.GetCurrentVendorAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        var affiliate = new Affiliate();
        if (_httpContextAccessor?.HttpContext != null)
        { 
            //check request query parameters
            var request = _httpContextAccessor.HttpContext.Request ?? null;
            if (request?.Query != null && request.Query.Any())
            { 
                var affiliateIds = request.Query[AFFILIATE_ID_QUERY_PARAMETER_NAME];

                if (int.TryParse(affiliateIds.FirstOrDefault(), out var affiliateId) && affiliateId > 0 && affiliateId != customer.AffiliateId)
                    affiliate = await _affiliateService.GetAffiliateByIdAsync(affiliateId);

                //try to find by friendly name
                var affiliateNames = request.Query[AFFILIATE_FRIENDLYURLNAME_QUERY_PARAMETER_NAME];
                var affiliateName = affiliateNames.FirstOrDefault();
                if (!string.IsNullOrEmpty(affiliateName))
                    affiliate = await _affiliateService.GetAffiliateByFriendlyUrlNameAsync(affiliateName);

                if (affiliate != null)
                {
                    //update affiliate identifier
                    customer.AffiliateId = affiliate.Id;
                    await _customerService.UpdateCustomerAsync(customer);
                }
            }
        }

        var urlRecord = await _urlRecordService.GetBySlugAsync(seName);
        if (urlRecord == null)
            return RedirectToRoute("HomePage");

        //update existing shopping cart or wishlist item?
        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);
        }

        var product = await _productService.GetProductByIdAsync(urlRecord.EntityId);
        if (product != null)
        {
            var specialProductHandoff = await GetComplexProductSelectionHandoffAsync(handoff, product.Id);
            if (!string.IsNullOrWhiteSpace(handoff) && specialProductHandoff == null)
                return RedirectToRoute("HomePage");

            //visible individually : //ToDo
            if (product.VisibleIndividually && product.ParentGroupedProductId != 0 && updateCartItemId == 0)
            {
                //is this one an associated products?
                var parentGroupedProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
                if (parentGroupedProduct == null)
                    return RedirectToRoute("HomePage");

                if (await _reservationService.GetProductCalendarMultiselectAsync(product.ParentGroupedProductId))
                    product = parentGroupedProduct;
            }

            //availability dates
            var available = _productService.ProductIsAvailable(product);
            if (available)
            {
                //save as recently viewed
                await _recentlyViewedProductsService.AddProductToRecentlyViewedListAsync(product.Id);

                //display "edit" (manage) link
                if (await _permissionService.AuthorizeAsync(StandardPermission.Security.ACCESS_ADMIN_PANEL) &&
                    await _permissionService.AuthorizeAsync(StandardPermission.Catalog.PRODUCTS_VIEW))
                {
                    //a vendor should have access only to his products
                    if (vendor == null || vendor.Id == product.VendorId)
                        DisplayEditLink(Url.Action("Edit", "Product", new { id = product.Id, area = AreaNames.ADMIN }));
                }
            }
            else
            {
                return RedirectToRoute("HomePage");
            }

            Web.Models.Catalog.ProductDetailsModel model = new Web.Models.Catalog.ProductDetailsModel();

            if (_apolloCoreService.IsAccommodationOptions(product))
                model = await _customProductModelFactory.PrepareGroupedProductDetailsModelAsync(product, new List<Product>());
            else
                model = await _productModelFactory.PrepareProductDetailsModelAsync(product, updateCartItem);

            var productTemplate = await _productTemplateService.GetProductTemplateByIdAsync(product.ProductTemplateId);

            if (productTemplate != null)
            {
                string url = string.Empty;
                var storeTheme = await _settingService.GetSettingByKeyAsync("storeinformationsettings.defaultstoretheme", "DefaultClean", store.Id, true);

                var directory = string.Empty;
                if (storeTheme != null && storeTheme.Equals("Kingdom"))
                    directory = "Shared/Themes/Kingdom/";

                if (product.ProductType == ProductType.GroupedProduct)
                {
                    if (_apolloCoreService.IsAccommodation(product) ||
                        _apolloCoreService.IsCalendarRental(product))
                        url = string.Format("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/{0}{1}.cshtml", directory, "ProductTemplate.Accommodation");
                    else if (_apolloCoreService.IsReservationSite(product))
                        url = string.Format("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/{0}{1}.cshtml", directory, "ProductTemplate.Reservation");
                    else if (_apolloCoreService.IsAccommodationOptions(product))
                        url = string.Format("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/{0}{1}.cshtml", directory, "ProductTemplate.Grouped");
                    else if (_apolloCoreService.IsBooking(product))
                        url = string.Format("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/{0}{1}.cshtml", directory, "ProductTemplate.Booking");
                    else
                        url = string.Format("ProductTemplate.Grouped", storeTheme);
                }
                else if (product.ProductType == ProductType.SimpleProduct)
                {
                    if (_apolloCoreService.IsAccommodation(product) ||
                        _apolloCoreService.IsCalendarRental(product))
                        url = string.Format("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/{0}{1}.cshtml", directory, "ProductTemplate.Accommodation");
                    else if (_apolloCoreService.IsReservationSite(product))
                        url = string.Format("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/{0}{1}.cshtml", directory, "ProductTemplate.Reservation");
                    else if (_apolloCoreService.IsAccommodationOptions(product))
                        url = string.Format("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/{0}{1}.cshtml", directory, "ProductTemplate.Grouped");
                    else if (_apolloCoreService.IsBooking(product))
                        url = string.Format("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/{0}{1}.cshtml", directory, "ProductTemplate.Booking");
                    else
                    {
                        url = string.Format("~/Themes/{0}/Views/Product/ProductTemplate.Simple.cshtml", storeTheme);
                        if (!_fileProvider.FileExists(_fileProvider.MapPath(url)))
                            url = string.Format("~/Views/Product/ProductTemplate.Simple.cshtml");
                    }
                }

                if (specialProductHandoff != null)
                    ViewData["ComplexProductSelectionHandoffToken"] = specialProductHandoff.Token;

                return View(url, model);
            }
        }

        return RedirectToRoute("HomePage");
    }

    #endregion

    #region Calendar Accommodation and Bookings

    public async Task<IActionResult> GetCalendarLocale()
    {
        string locale = await _apolloCoreService.GetProductLanguageLocaleAsync();
        return Content(locale);
    }

    public async Task<IActionResult> GetCalendarFirstDay(int productId)
    {
        if (productId == 0)
            return Content("0"); // Default is Sunday 

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            throw new ArgumentNullException("No product found with the specified id");

        string day = await _reservationService.GetProductCalendarFirstDayAsync(productId);

        return Content(day);
    }

    public async Task<IActionResult> GetAllCustomerEvents(int productId, string? start = null, string? end = null)
    {

        DateTime startDate = DateTime.Now;
        if (start != null)
            startDate = DateTime.Parse(start);

        DateTime endDate = DateTime.Now;
        if (end != null)
            endDate = DateTime.Parse(end);

        var customer = await _workContext.GetCurrentCustomerAsync();

        var records = new List<ReservationAvailability>();
        object? rsp = null;

        if (await _customerService.IsRegisteredAsync(customer))
        {

            if (rsp == null)
            {
                records = await _reservationAvailabilityService.GetBookingDatesForCustomerAsync(customer.Id, startDate, endDate);

                var availability = await records.SelectAwait(async x =>
                {
                    string name = await _apolloCoreService.GetProductNameAsync(x.ProductId);
                    string title = "";
                    string booking = "";
                    string quantity = "";
                    string orderDetails = "";
                    string price = "";
                    string cost = "";
                    string text = _reservationAvailabilityService.ApolloAvailabilityDescription(x) +
                        (!string.IsNullOrEmpty(_reservationAvailabilityService.ApolloBookingWaitingList(x)) ? " - " +
                            _reservationAvailabilityService.ApolloBookingWaitingList(x) : "");
                    text = (!string.IsNullOrEmpty(text) ? " : " + text : "");

                    if (x.OrderItemId != null)
                    {
                        var orderItem = await _orderService.GetOrderItemByIdAsync(x.OrderItemId ?? 0);
                        if (orderItem != null)
                        {
                            var order = await _orderService.GetOrderByIdAsync((await _orderService.GetOrderItemByIdAsync(x.OrderItemId ?? 0)).OrderId);
                            if (order != null)
                            {
                                orderDetails = "Order " + order.Id.ToString() + " ";
                                if (await _apolloCoreService.IsBookingAsync(x.ProductId) || await _apolloCoreService.IsAccommodationOptionsAsync(x.ProductId))
                                    quantity = "Qty:" + (await _orderService.GetOrderItemByIdAsync(x.OrderItemId ?? 0)).Quantity.ToString();
                                price = await _priceFormatter.FormatPriceAsync(
                                    (await _orderService.GetOrderByIdAsync(
                                        (await _orderService.GetOrderItemByIdAsync(x.OrderItemId ?? 0)).OrderId)).OrderTotal, true, false) + " ";
                                booking = orderDetails + price + quantity;
                            }
                        }
                    }
                    else
                    {
                        cost = await _priceFormatter.FormatPriceAsync(await _apolloCoreService.GetProductPriceAsync(x.ProductId, x.ProductCost));
                    }
                    if (x.Available == 0)
                    {
                        title = string.Format("{0} {1}", name, text);
                    }
                    else if (x.Available == 1)
                    {
                        title = string.Format("{0} {1} {2}", name, cost + booking, text);
                    }
                    else if (x.Available > 1)
                    {
                        title = string.Format("{0} {1} {2}", name,
                            "A:" + x.Available.ToString() + " / R:" + x.Remaining.ToString(), cost);
                    }

                    bool isAllDayEvent = await _apolloCoreService.IsAccommodationAsync(x.ProductId) ||
                                         await _apolloCoreService.IsAccommodationOptionsAsync(x.ProductId) ||
                                         await _apolloCoreService.IsRentalAsync(x.ProductId) ||
                                         await _apolloCoreService.IsCalendarRentalAsync(x.ProductId) ||
                                         await _apolloCoreService.IsReservationSiteAsync(x.ProductId);

                    var acc = new
                    {
                        name = await _productService.GetProductByIdAsync(x.ProductId) != null ? (await _productService.GetProductByIdAsync(x.ProductId)).Name : "",
                        statusId = x.Status,
                        orderStatusId = _productOrderMappingService.GetProductOrderMappingStatus(x.Id, x.OrderItemId),
                        allDay = isAllDayEvent,
                        id = x.Id,
                        productId = x.ProductId,
                        start = x.RelatedDate.ToString("o"), //Check
                        end = x.EndDate.ToString("o"), //Check
                        nights = (x.EndDate.Date - x.RelatedDate.Date).Days,
                        title = name + booking + text,
                        cost = cost,
                        available = x.Available,
                        remaining = x.Remaining,
                        note = x.Note,
                        orderItemId = x.OrderItemId,
                        description = x.Description,
                        waitingList = x.WaitingList,
                        persistent = true,
                        colorId = x.Color,
                        color = await _productOrderMappingService.GetProductOrderMappingStatusColorAsync(x),
                        bookingTypeId = x.ProductTypeId,
                        selectable = ((ProductAvailabilityStatus)x.Status == ProductAvailabilityStatus.Available) ? true : false,
                        myurl = Url.Action("Details", "Order", new { orderId = (await _orderService.GetOrderItemByIdAsync(x.OrderItemId ?? 0)).OrderId })
                    };

                    return acc;

                }).ToListAsync();

                rsp = availability.ToArray();
            }

        }

        return Content(JsonConvert.SerializeObject(rsp));
    }

    public async Task<IActionResult> GetCalendarDefaultDate(int productId)
    {
        string date = DateTime.Now.ToString("o");

        if (productId != 0)
        {
            var product = await _productService.GetProductByIdAsync(productId);
            if (product == null)
                throw new ArgumentNullException("No product found with the specified id");

            var first = (await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForCalendarAsync(productId, 0, DateTime.Now, null, true)).OrderBy(x => x.RelatedDate);

            if (first != null && first.Count() != 0)
                date = first.First().RelatedDate.ToString("o");
        }

        return Content(date);
    }

    public async Task<IActionResult> GetAllAccommodationEvents(int productId, string? start = null, string? end = null)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            throw new ArgumentNullException("No product found with the specified id");

        var currentStore = await _storeContext.GetCurrentStoreAsync();

        DateTime startDate = DateTime.Now;
        if (start != null)
            startDate = DateTime.Parse(start);

        if (_apolloReservationSettings.DefaultStartLeadtime != 0)
            startDate = DateTime.Now.AddDays(_apolloReservationSettings.DefaultStartLeadtime);

        DateTime endDate = DateTime.Now;
        if (end != null)
            endDate = DateTime.Parse(end);

        var customer = await _workContext.GetCurrentCustomerAsync();

        var records = new List<ProductAvailability>();
        object? rsp = null;
        string? titleMapping = "Name,Space,Price";

        int groupedProductId = 0, associatedProductId = 0;
        if (product.ProductType == ProductType.GroupedProduct)
        {
            groupedProductId = product.Id;

            titleMapping = await _reservationService.GetProductCalendarTitleAsync(groupedProductId);
        }
        else
        {
            associatedProductId = productId;

            var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentProduct != null)
                titleMapping = await _reservationService.GetProductCalendarTitleAsync(parentProduct.Id);
        }

        bool getPrice = titleMapping.Contains("Price");

        if (rsp == null)
        {
            records = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForCalendarAsync(groupedProductId, associatedProductId, startDate, endDate);

            var availability = await records.SelectAwait(async x =>
            {
                decimal productCost = 0;

                if (getPrice)
                {
                    //tier prices
                    var tierPrice = await _productService.GetPreferredTierPriceAsync(product, customer, currentStore, 1);
                    if (tierPrice != null)
                        productCost = tierPrice.Price;
                    else
                        productCost = await _apolloCoreService.GetProductPriceAsync(x.ProductId, x.ProductCost);
                }

                var acc = new
                {
                    statusId = x.Status,
                    allDayDefault = false,
                    id = x.Id,
                    productId = x.ProductId,
                    start = x.RelatedDate.Date,
                    end = x.EndDate.Date,
                    nights = (x.EndDate.Date - x.RelatedDate.Date).Days,
                    cost = productCost,
                    title = await _reservationService.GetCalendarDisplayTitleAsync(x.ProductId, titleMapping, "", productCost, x.Remaining, x.Available),
                    available = x.Available,
                    remaining = x.Remaining,
                    note = x.Note,
                    description = await _apolloCoreService.GetProductShortDescriptionAsync(x.ProductId),
                    waitingList = x.WaitingList,
                    persistent = true,
                    colorId = x.Color,
                    color = await ProductAvailabilityExtensions.AvailabilityStatusColorUser(x, _apolloReservationSettings.BeforeEndBookings),
                    bookingTypeId = x.ProductTypeId,
                    selectable = (ProductAvailabilityStatus)x.Status == ProductAvailabilityStatus.Available
                };

                return acc;

            }).ToListAsync();

            rsp = availability.ToArray();
        }

        return Content(JsonConvert.SerializeObject(rsp));
    }

    public async Task<IActionResult> GetAllReservationEvents(int productId, string? start = null, string? end = null)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            throw new ArgumentNullException("No product found with the specified id");

        var currentStore = await _storeContext.GetCurrentStoreAsync();

        DateTime startDate = DateTime.Now;
        if (start != null)
            startDate = DateTime.Parse(start);

        if (_apolloReservationSettings.DefaultStartLeadtime != 0)
            startDate = DateTime.Now.AddDays(_apolloReservationSettings.DefaultStartLeadtime);

        DateTime endDate = DateTime.Now;
        if (end != null)
            endDate = DateTime.Parse(end);

        var customer = await _workContext.GetCurrentCustomerAsync();

        var records = new List<ProductAvailability>();
        object? rsp = null;
        string? titleMapping = "Name,Space,Price";

        int groupedProductId = 0, associatedProductId = 0;
        if (product.ProductType == ProductType.GroupedProduct)
        {
            groupedProductId = product.Id;

            titleMapping = await _reservationService.GetProductCalendarTitleAsync(groupedProductId);
        }
        else
        {
            associatedProductId = productId;

            var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentProduct != null)
                titleMapping = await _reservationService.GetProductCalendarTitleAsync(parentProduct.Id);
        }

        bool getPrice = titleMapping.Contains("Price");

        var eventRecords = await _reservationAvailabilityService.GetAllGeneralEventsAsync(startDate, endDate);

        if (rsp == null)
        {
            records = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForCalendarAsync(groupedProductId, associatedProductId, startDate, endDate);

            records.AddRange(eventRecords);

            var availability = await records.SelectAwait(async x =>
            {
                decimal productCost = 0;

                if (getPrice)
                {
                    //tier prices
                    var tierPrice = await _productService.GetPreferredTierPriceAsync(product, customer, currentStore, 1);
                    if (tierPrice != null)
                        productCost = tierPrice.Price;
                    else
                        productCost = await _apolloCoreService.GetProductPriceAsync(x.ProductId, x.ProductCost);
                }

                var acc = new
                {
                    statusId = x.Status,
                    allDayDefault = false,
                    id = x.Id,
                    productId = x.ProductId,
                    start = x.RelatedDate.Date,
                    end = x.EndDate.Date,
                    nights = (x.EndDate.Date - x.RelatedDate.Date).Days,
                    cost = productCost,
                    title = await _reservationService.GetCalendarDisplayTitleAsync(x.ProductId, titleMapping, x.Description, productCost, x.Remaining, x.Available),
                    available = x.Available,
                    remaining = x.Remaining,
                    note = x.Note,
                    description = await _apolloCoreService.GetProductShortDescriptionAsync(x.ProductId),
                    waitingList = x.WaitingList,
                    persistent = true,
                    colorId = x.Color,
                    color = await ProductAvailabilityExtensions.AvailabilityStatusColorUser(x, _apolloReservationSettings.BeforeEndBookings),
                    bookingTypeId = x.ProductTypeId,
                    selectable = (ProductAvailabilityStatus)x.Status == ProductAvailabilityStatus.Available
                };

                return acc;

            }).ToListAsync();

            rsp = availability.ToArray();
        }

        return Content(JsonConvert.SerializeObject(rsp));
    }

    public async Task<IActionResult> GetAllBookingEvents(int productId, string? start = null, string? end = null)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            throw new ArgumentNullException("No product found with the specified id");

        var currentStore = await _storeContext.GetCurrentStoreAsync();

        DateTime startDate = DateTime.Now;
        if (start != null)
            startDate = DateTime.Parse(start);

        DateTime endDate = DateTime.Now;
        if (end != null)
            endDate = DateTime.Parse(end);

        var customer = await _workContext.GetCurrentCustomerAsync();

        var records = new List<ProductAvailability>();
        object? rsp = null;
        string? titleMapping = "Name,Newline,Remaining,Newline,Price";

        int groupedProductId = 0, associatedProductId = 0;
        if (product.ProductType == ProductType.GroupedProduct)
        {
            groupedProductId = product.Id;

            titleMapping = await _reservationService.GetProductCalendarTitleAsync(groupedProductId);
        }
        else
        {
            associatedProductId = productId;

            var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentProduct != null)
                titleMapping = await _reservationService.GetProductCalendarTitleAsync(parentProduct.Id);
        }

        bool getPrice = titleMapping.Contains("Price");

        if (rsp == null)
        {
            records = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForCalendarAsync(groupedProductId, associatedProductId, startDate, endDate);

            var availability = await records.SelectAwait(async x =>
            {
                decimal productCost = 0;

                if (getPrice)
                {
                    //tier prices
                    var tierPrice = await _productService.GetPreferredTierPriceAsync(product, customer, currentStore, 1);
                    if (tierPrice != null)
                        productCost = tierPrice.Price;
                    else
                        productCost = await _apolloCoreService.GetProductPriceAsync(x.ProductId, x.ProductCost);
                }

                var acc = new
                {
                    statusId = x.Status,
                    allDayDefault = false,
                    id = x.Id,
                    productId = x.ProductId,
                    start = x.RelatedDate.ToString("o"),
                    end = x.EndDate.ToString("o"),
                    nights = (x.EndDate.Date - x.RelatedDate.Date).Days,
                    cost = productCost,
                    title = await _reservationService.GetCalendarDisplayTitleAsync(x.ProductId, titleMapping, "\n", productCost, x.Remaining, x.Available),
                    available = x.Available,
                    remaining = x.Remaining,
                    note = x.Note,
                    description = await _productService.GetProductByIdAsync(x.ProductId) != null ? (await _productService.GetProductByIdAsync(x.ProductId)).ShortDescription : "",
                    waitingList = x.WaitingList,
                    persistent = true,
                    colorId = x.Color,
                    color = await ProductAvailabilityExtensions.AvailabilityStatusColorUser(x),
                    bookingTypeId = x.ProductTypeId,
                    selectable = (ProductAvailabilityStatus)x.Status == ProductAvailabilityStatus.Available
                };

                return acc;

            }).ToListAsync();

            rsp = availability.ToArray();
        }

        return Content(JsonConvert.SerializeObject(rsp));
    }

    public async Task<IActionResult> AccommodationOrderForm(int eventId, int productId, int span = 0, int updateCartItemId = 0, bool initialise = false, string? handoff = null)
    {
        if (productId == 0)
            throw new ArgumentNullException("No product found with the specified id");

        if (eventId == 0)
            throw new ArgumentNullException("No event found");

        var cEvent = await _productAvailabilityService.GetProductAvailabilityByIdAsync(eventId);
        if (cEvent == null)
            throw new ArgumentNullException("No event found");

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            throw new ArgumentNullException("No product found with the specified id");

        var specialProductHandoff = await GetComplexProductSelectionHandoffAsync(handoff, product.Id);
        if (!string.IsNullOrWhiteSpace(handoff) && specialProductHandoff == null)
            return RedirectToRoute("HomePage");
        if (specialProductHandoff != null)
            handoff = specialProductHandoff.Token;

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        int associatedProductsCount = 0;
        var model = new AccommodationOrderFormModel();
        if (product.ProductType == ProductType.GroupedProduct)
        {
            model.GroupedProductId = product.Id;
            model.Title = product.Name + " " + await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AccommodationOrderForm.PageTitle");
            model.SeName = await _urlRecordService.GetSeNameAsync(product);
            associatedProductsCount = (await _productService.GetAssociatedProductsAsync(product.Id)).Count();
        }
        else
        {
            model.GroupedProductId = product.ParentGroupedProductId;
            var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentProduct != null)
            {
                model.Title = parentProduct.Name + " " + await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AccommodationOrderForm.PageTitle");
                model.SeName = await _urlRecordService.GetSeNameAsync(parentProduct);
                associatedProductsCount = (await _productService.GetAssociatedProductsAsync(parentProduct.Id)).Count();
            }
        }

        if (_apolloReservationSettings.OnlyBookOneProductType)
            model.MaxProductsToBook = 1;
        else
            model.MaxProductsToBook = 0;

        int nightSpan = Convert.ToInt32((cEvent.EndDate.Date - cEvent.RelatedDate.Date).TotalDays);

        int availableNights = 0;
        var records = new List<ProductAvailability>();

        IList<Product> products = new List<Product>();

        bool bookingSelected = await _apolloCoreService.GetProductBookingSelectedAsync(model.GroupedProductId);
        if (!bookingSelected)
        {
            (records, availableNights) = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForProductGroupAsync(model.GroupedProductId, span, cEvent.RelatedDate.Date, cEvent.EndDate.Date);

            products = await _productService.GetProductsByIdsAsync(records.Select(r => r.ProductId).Distinct().ToArray());

            int minSelect = int.MaxValue;
            int maxSelect = int.MinValue;
            foreach(var p in products)
            {
                if (p.OrderMinimumQuantity < minSelect)
                    minSelect = p.OrderMinimumQuantity;
                if (p.OrderMaximumQuantity > maxSelect)
                    maxSelect = p.OrderMaximumQuantity;
            }

            string message = "Available Nights: " + availableNights.ToString() + " Night Span: " + nightSpan.ToString() +
                " Record Count:" + records.Count.ToString() + " Product Count:" + products.Count.ToString();
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

            var firstProduct = products.FirstOrDefault();
            if (products != null && availableNights > 0 && nightSpan > 0)
            {
                // Check for attribute pricing
                int selected = 1;
                if (initialise && firstProduct != null)
                {
                    (_, selected) = await _apolloCoreService.GetProductNumberOfDaysPriceAsync(firstProduct);
                    if (selected != 0)
                    {
                        int selectedAvailable = _reservationAvailabilityService.GetAccommodationAvailabilitiesForProductsAvailableAsync(products, selected, cEvent.RelatedDate.Date);
                        span = selected;
                        if (selected == selectedAvailable)
                            span = selected;
                        else
                        {
                            return await AccommodationOrderForm(eventId, productId, selectedAvailable, updateCartItemId, false, handoff);
                        }
                    }
                    else
                        span = nightSpan;
                }

                int calculatedSelection = (int)(availableNights / nightSpan);
                if (calculatedSelection < maxSelect)
                    maxSelect = calculatedSelection;

                for (int i = minSelect; i <= maxSelect; i++)
                {
                    model.AvailableNumberOfNights.Add(new SelectListItem
                    {
                        Text = (i * nightSpan).ToString(),
                        Value = (i * nightSpan).ToString(),
                        Selected = (i == selected)
                    });
                }
            }
        }
        else
        {
            string message = "Booking Selected - Event Id: " + eventId.ToString();
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

            (records, availableNights) = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForProductAsync(eventId, span, cEvent.RelatedDate.Date, cEvent.EndDate.Date);

            products = await _productService.GetProductsByIdsAsync(records.Select(r => r.ProductId).Distinct().ToArray());

            int minSelect = int.MaxValue;
            int maxSelect = int.MinValue;
            foreach (var p in products)
            {
                if (p.OrderMinimumQuantity < minSelect)
                    minSelect = p.OrderMinimumQuantity;
                if (p.OrderMaximumQuantity > maxSelect)
                    maxSelect = p.OrderMaximumQuantity;
            }

            message = "Available Nights: " + availableNights.ToString() + " Night Span: " + nightSpan.ToString() +
                " Record Count:" + records.Count.ToString() + " Product Count:" + products.Count.ToString();
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

            if (products.Count() > 0 && availableNights > 0 && nightSpan > 0)
            {
                // Check for attribute pricing
                int selected = 1;
                if (initialise)
                {
                    var firstProduct = products.FirstOrDefault();
                    if (firstProduct != null)
                    {
                        (_, selected) = await _apolloCoreService.GetProductNumberOfDaysPriceAsync(firstProduct);
                        if (selected != 0)
                        {
                            int selectedAvailable = _reservationAvailabilityService.GetAccommodationAvailabilitiesForProductsAvailableAsync(products, selected, cEvent.RelatedDate.Date);
                            span = selected;
                            if (selected == selectedAvailable)
                                span = selected;
                            else
                            {
                                return await AccommodationOrderForm(eventId, productId, selectedAvailable, updateCartItemId, false, handoff);
                            }
                        }
                        else
                            span = nightSpan;
                    }
                }

                int calculatedSelection = (int)(availableNights / nightSpan);
                if (calculatedSelection < maxSelect)
                    maxSelect = calculatedSelection;

                for (int i = minSelect; i <= maxSelect; i++)
                {
                    model.AvailableNumberOfNights.Add(new SelectListItem
                    {
                        Text = (i * nightSpan).ToString(),
                        Value = (i * nightSpan).ToString(),
                        Selected = (i == selected)
                    });
                }
            }
        }

        model.NightSpan = nightSpan;
        model.EventId = eventId;
        model.HandoffToken = handoff ?? string.Empty;

        if (!string.IsNullOrEmpty(cEvent.RelatedDate.ToString()))
        {
            model.SelectedStartDate = cEvent.RelatedDate;
            model.AccommodationStartDate = cEvent.RelatedDate.ToString(await _apolloCoreService.GetLocalisedDisplayShortDateFormatAsync());
            model.AccommodationEndDate = cEvent.RelatedDate.AddDays(nightSpan).ToString(await _apolloCoreService.GetLocalisedDisplayShortDateFormatAsync());
            model.UseDateSelector = _apolloReservationSettings.UseDateSelector;
        }
        else
        {
            model.SelectedStartDate = DateTime.Now;
            model.AccommodationStartDate = string.Empty;
            model.AccommodationEndDate = string.Empty;
        }

        //update existing shopping cart or wishlist item?
        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem == null)
            {
                //not found?
                return RedirectToRoute("HomePage");
            }
            else if (products != null && products.Where(s => s.Id == updateCartItem.ProductId).ToList().Count() < 0)
            {
                //is it this product?
                return RedirectToRoute("HomePage");
            }
            else if (products != null)
            {
                products = products.Where(s => s.Id == updateCartItem.ProductId).ToList();
                model.UpdatedShoppingCartItemId = updateCartItemId;
                model.UpdateShoppingCartItemType = updateCartItem.ShoppingCartType;
            }
        }

        int count = 0;
        var requiredProductsList = new int[10];
        bool hasVisibleAttributes = false;
        var attributeId = _apolloReservationSettings.ProductAttributeIds;
        if (attributeId != null && products != null)
        {
            model.NightsSpanId = span;
            foreach (var ap in products)
            {
                var record = new OrderFormProductModel();

                var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(ap.Id, CoreSystemHelper.RecordType.Setting, CoreSystemHelper.SystemMode.System);
                if (pte != null)
                    record.CanBook = pte.Quantity;

                if (record.CanBook < 1)
                    record.CanBook = 1;

                record.ProductDetailsModel = await _productModelFactory.PrepareProductDetailsModelAsync(ap, updateCartItem, true);
                record.Id = record.ProductDetailsModel.Id;

                model.ReservationProductDetailsModels.Add(record);

                foreach (var a in record.ProductDetailsModel.ProductAttributes)
                {
                    if (attributeId != "" && !attributeId.Split(',').Select(int.Parse).ToArray().Contains(a.ProductAttributeId))
                        hasVisibleAttributes = true;
                }

                var ids = _productService.ParseRequiredProductIds(ap);
                if (ids.Length > 0)
                {
                    foreach (var id in ids)
                    {
                        if (!requiredProductsList.Contains(id))
                            requiredProductsList[count] = id;
                        count++;
                    }
                }

                var relatedProduct = (await _productService.GetRelatedProductsByProductId1Async(ap.Id)).FirstOrDefault();
                if (relatedProduct != null)
                {
                    product = await _productService.GetProductByIdAsync(relatedProduct.ProductId2);
                    if (product != null)
                    {
                        record = new OrderFormProductModel();

                        pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Setting, CoreSystemHelper.SystemMode.System);
                        if (pte != null)
                            record.CanBook = pte.Quantity;

                        if (record.CanBook < 1)
                            record.CanBook = 1;

                        record.ProductDetailsModel = await _productModelFactory.PrepareProductDetailsModelAsync(product, updateCartItem, true);
                        record.Id = record.ProductDetailsModel.Id;

                        model.ReservationProductDetailsModels.Add(record);

                        foreach (var a in record.ProductDetailsModel.ProductAttributes)
                        {
                            if (attributeId != "" && !attributeId.Split(',').Select(int.Parse).ToArray().Contains(a.ProductAttributeId))
                                hasVisibleAttributes = true;
                        }
                    }
                }
            }
        }

        foreach (var id in requiredProductsList)
        {
            product = await _productService.GetProductByIdAsync(id);
            if (product != null)
            {
                var record = await _productModelFactory.PrepareProductDetailsModelAsync(product, updateCartItem, true);
                model.RequiredProductDetailsModels.Add(record);
                foreach (var a in record.ProductAttributes)
                {
                    if (!string.IsNullOrEmpty(attributeId) && !attributeId.Split(',').Select(int.Parse).ToArray().Contains(a.ProductAttributeId))
                        hasVisibleAttributes = true;
                }
            }
        }

        model.HasVisibleAttributes = hasVisibleAttributes;

        return View("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/AccommodationOrderForm.cshtml", model);
    }

    public async Task<IActionResult> AccommodationOrderFormDateSelector(int eventId, int productId, string endDate, int updateCartItemId = 0, bool initialise = false, string? handoff = null)
    {
        int span = 0;

        if (productId == 0)
            throw new ArgumentNullException("No product found with the specified id");

        if (eventId == 0)
            throw new ArgumentNullException("No event found");

        var cEvent = await _productAvailabilityService.GetProductAvailabilityByIdAsync(eventId);
        if (cEvent == null)
            throw new ArgumentNullException("No event found");

        var endBookingDate = cEvent.EndDate;
        if (endDate != null)
        {
            string datePickerFormat = await _apolloCoreService.GetLocalisedDisplayShortDateFormatAsync();
            endBookingDate = DateTime.ParseExact(endDate, datePickerFormat, CultureInfo.InvariantCulture);
        }

        span = (int)(endBookingDate - cEvent.RelatedDate).TotalDays;

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            throw new ArgumentNullException("No product found with the specified id");

        var specialProductHandoff = await GetComplexProductSelectionHandoffAsync(handoff, product.Id);
        if (!string.IsNullOrWhiteSpace(handoff) && specialProductHandoff == null)
            return RedirectToRoute("HomePage");
        if (specialProductHandoff != null)
            handoff = specialProductHandoff.Token;

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        int associatedProductsCount = 0;
        var model = new AccommodationOrderFormModel();
        if (product.ProductType == ProductType.GroupedProduct)
        {
            model.GroupedProductId = product.Id;
            model.Title = product.Name + " " + await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AccommodationOrderForm.PageTitle");
            model.SeName = await _urlRecordService.GetSeNameAsync(product);
            associatedProductsCount = (await _productService.GetAssociatedProductsAsync(product.Id)).Count();
        }
        else
        {
            model.GroupedProductId = product.ParentGroupedProductId;
            var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentProduct != null)
            {
                model.Title = parentProduct.Name + " " + await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AccommodationOrderForm.PageTitle");
                model.SeName = await _urlRecordService.GetSeNameAsync(parentProduct);
                associatedProductsCount = (await _productService.GetAssociatedProductsAsync(parentProduct.Id)).Count();
            }
        }

        if (_apolloReservationSettings.OnlyBookOneProductType)
            model.MaxProductsToBook = 1;
        else
            model.MaxProductsToBook = 0;

        //int nightSpan = Convert.ToInt32((cEvent.EndDate.Date - cEvent.RelatedDate.Date).TotalDays);

        //int availableNights = 0;
        var records = new List<ProductAvailability>();
        IList<Product> products = new List<Product>();

        bool bookingSelected = await _apolloCoreService.GetProductBookingSelectedAsync(model.GroupedProductId);
        if (!bookingSelected)
        {
            int availableNights = 0;
            (records, availableNights) = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForProductGroupAsync(model.GroupedProductId, span, cEvent.RelatedDate.Date, cEvent.EndDate.Date);

            products = await _productService.GetProductsByIdsAsync(records.Select(r => r.ProductId).Distinct().ToArray());

            int minSelect = int.MaxValue;
            int maxSelect = int.MinValue;
            foreach (var p in products)
            {
                if (p.OrderMinimumQuantity < minSelect)
                    minSelect = p.OrderMinimumQuantity;
                if (p.OrderMaximumQuantity > maxSelect)
                    maxSelect = p.OrderMaximumQuantity;
            }

            string message = "End Date: " + endDate + " Span: " + span.ToString() +
                " Record Count:" + records.Count.ToString() + " Product Count:" + products.Count.ToString();
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
        }
        else
        {
            string message = "Booking Selected - Event Id: " + eventId.ToString();
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);

            int availableNights = 0;
            (records, availableNights) = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForProductAsync(eventId, span, cEvent.RelatedDate.Date, cEvent.EndDate.Date);

            products = await _productService.GetProductsByIdsAsync(records.Select(r => r.ProductId).Distinct().ToArray());

            int minSelect = int.MaxValue;
            int maxSelect = int.MinValue;
            foreach (var p in products)
            {
                if (p.OrderMinimumQuantity < minSelect)
                    minSelect = p.OrderMinimumQuantity;
                if (p.OrderMaximumQuantity > maxSelect)
                    maxSelect = p.OrderMaximumQuantity;
            }

             message = "End Date: " + endDate + " Span: " + span.ToString() +
                " Record Count:" + records.Count.ToString() + " Product Count:" + products.Count.ToString();
            await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, message);
        }

        //model.NightSpan = nightSpan;
        model.EventId = eventId;
        model.HandoffToken = handoff ?? string.Empty;

        if (cEvent.RelatedDate.ToString() != string.Empty)
        {
            model.SelectedStartDate = cEvent.RelatedDate;
            model.AccommodationStartDate = cEvent.RelatedDate.ToString(await _apolloCoreService.GetLocalisedDisplayShortDateFormatAsync());
            model.AccommodationEndDate = cEvent.RelatedDate.AddDays(span).ToString(await _apolloCoreService.GetLocalisedDisplayShortDateFormatAsync());
            model.UseDateSelector = _apolloReservationSettings.UseDateSelector;
        }
        else
        {
            model.SelectedStartDate = DateTime.Now;
            model.AccommodationStartDate = string.Empty;
            model.AccommodationEndDate = string.Empty;
        }

        //update existing shopping cart or wishlist item?
        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem == null)
            {
                //not found?
                return RedirectToRoute("HomePage");
            }
            else if (products.Where(s => s.Id == updateCartItem.ProductId).ToList().Count() < 0)
            {
                //is it this product?
                return RedirectToRoute("HomePage");
            }
            else
            {
                products = products.Where(s => s.Id == updateCartItem.ProductId).ToList();
                model.UpdatedShoppingCartItemId = updateCartItemId;
                model.UpdateShoppingCartItemType = updateCartItem.ShoppingCartType;
            }
        }

        int count = 0;
        var requiredProductsList = new int[10];
        bool hasVisibleAttributes = false;
        var doNotDisplayAttributeIds = _apolloReservationSettings.ProductAttributeIds.Split(',').Select(int.Parse).ToArray();

        model.NightsSpanId = span;
        foreach (var ap in products)
        {
            var record = new OrderFormProductModel();
            record.ProductDetailsModel = await _productModelFactory.PrepareProductDetailsModelAsync(ap, updateCartItem, true);
            model.ReservationProductDetailsModels.Add(record);
            foreach (var a in record.ProductDetailsModel.ProductAttributes)
            {
                if (!doNotDisplayAttributeIds.Contains(a.ProductAttributeId))
                {
                    hasVisibleAttributes = true;
                    break;
                }
            }

            var ids = _productService.ParseRequiredProductIds(ap);
            if (ids.Length > 0)
            {
                foreach (var id in ids)
                {
                    if (!requiredProductsList.Contains(id))
                        requiredProductsList[count] = id;
                    count++;
                }
            }
        }

        foreach (var id in requiredProductsList)
        {
            product = await _productService.GetProductByIdAsync(id);
            if (product != null)
            {
                var record = await _productModelFactory.PrepareProductDetailsModelAsync(product, updateCartItem, true);
                model.RequiredProductDetailsModels.Add(record);
                foreach (var a in record.ProductAttributes)
                {
                    if (!doNotDisplayAttributeIds.Contains(a.ProductAttributeId))
                    {
                        hasVisibleAttributes = true;
                        break;
                    }
                }
            }
        }

        model.HasVisibleAttributes = hasVisibleAttributes;

        return View("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/AccommodationOrderForm.cshtml", model);
    }

    public async Task<IActionResult> BookingOrderForm(int eventId, int productId, int span = 1, int updateCartItemId = 0)
    {
        if (productId == 0)
            throw new ArgumentNullException("No product found with the specified id");

        if (eventId == 0)
            throw new ArgumentNullException("No event found");

        var currentEvent = await _productAvailabilityService.GetProductAvailabilityByIdAsync(eventId);
        if (currentEvent == null)
            throw new ArgumentNullException("No event found");

        var product = await _productService.GetProductByIdAsync(productId);
        if (product == null)
            throw new ArgumentNullException("No product found with the specified id");

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        var model = new BookingOrderFormModel();
        if (product.ProductType == ProductType.GroupedProduct)
        {
            model.GroupedProductId = product.Id;
            model.Title = product.Name + " " + await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.BookingOrderForm.PageTitle");
            model.SeName = await _urlRecordService.GetSeNameAsync(product);
        }
        else
        {
            model.GroupedProductId = product.ParentGroupedProductId;
            var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentProduct != null)
                model.Title = parentProduct.Name + " " + await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.BookingOrderForm.PageTitle");
            model.SeName = await _urlRecordService.GetSeNameAsync(parentProduct);
        }

        DateTime startDate = DateTime.Now;
        DateTime endDate = DateTime.Now;

        var products = new List<Product>();

        bool multiSelect = await _reservationService.GetProductCalendarMultiselectAsync(model.GroupedProductId);
        if (multiSelect)
        {
            startDate = currentEvent.RelatedDate.Date;
            endDate = currentEvent.EndDate.Date.AddDays(1);
            products = await _reservationAvailabilityService.GetAllProductsWithBookingAsync(model.GroupedProductId, startDate, endDate);
        }
        else
        {
            startDate = currentEvent.RelatedDate;
            endDate = currentEvent.EndDate;
            products = await _reservationAvailabilityService.GetAllProductsForBookingAsync(model.GroupedProductId, startDate, endDate);
        }

        model.NightSpan = 1;
        model.NightsSpanId = 1;
        model.EventId = eventId;

        if (currentEvent.RelatedDate.ToString() != "")
        {
            model.AccommodationStartDate = currentEvent.RelatedDate.ToString(await _apolloCoreService.GetLocalisedDisplayShortDateFormatAsync());
        }
        else
        {
            model.AccommodationStartDate = "";
        }

        //update existing shopping cart or wishlist item?
        ShoppingCartItem? updateCartItem = null;
        if (_shoppingCartSettings.AllowCartItemEditing && updateCartItemId > 0)
        {
            var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);

            updateCartItem = cart.FirstOrDefault(x => x.Id == updateCartItemId);

            if (updateCartItem == null)
            {
                //not found?
                return RedirectToRoute("HomePage");
            }
            else if (products.Where(s => s.Id == updateCartItem.ProductId).ToList().Count() < 0)
            {
                //is it this product?
                return RedirectToRoute("HomePage");
            }
            else if (updateCartItem != null)
            {
                products = products.Where(s => s.Id == updateCartItem.ProductId).ToList();
                model.UpdatedShoppingCartItemId = updateCartItemId;
                model.UpdateShoppingCartItemType = updateCartItem.ShoppingCartType;
            }
        }

        int count = 0;
        var requiredProductsList = new int[10];
        bool hasVisibleAttributes = false;
        var doNotDisplayAttributeIds = _apolloReservationSettings.ProductAttributeIds.Split(',').Select(int.Parse).ToArray();
        foreach (var ap in products)
        {
            var record = new OrderFormProductModel();
            record.ProductDetailsModel = await _productModelFactory.PrepareProductDetailsModelAsync(ap, updateCartItem, true);
            var accommodationAvailability = _reservationAvailabilityService.GetAllBookingAvailabilitiesForProduct(ap.Id, startDate, endDate);
            if (accommodationAvailability != null && accommodationAvailability.Count() != 0)
            {
                foreach (var aa in accommodationAvailability)
                {
                    record.Remaining = aa.Remaining;
                    model.BookingProductDetailsModels.Add(record);
                    foreach (var a in record.ProductDetailsModel.ProductAttributes)
                    {
                        if (!doNotDisplayAttributeIds.Contains(a.ProductAttributeId))
                        {
                            hasVisibleAttributes = true;
                            break;
                        }
                    }
                }
            }

            var ids = _productService.ParseRequiredProductIds(ap);
            if (ids.Length > 0)
            {
                foreach (var id in ids)
                {
                    if (!requiredProductsList.Contains(id))
                        requiredProductsList[count] = id;
                    count++;
                }
            }
        }

        foreach (var id in requiredProductsList)
        {
            product = await _productService.GetProductByIdAsync(id);
            if (product != null)
            {
                var record = await _productModelFactory.PrepareProductDetailsModelAsync(product, updateCartItem, true);
                model.RequiredProductDetailsModels.Add(record);
                foreach (var a in record.ProductAttributes)
                {
                    if (!doNotDisplayAttributeIds.Contains(a.ProductAttributeId))
                    {
                        hasVisibleAttributes = true;
                        break;
                    }
                }
            }
        }

        model.HasVisibleAttributes = hasVisibleAttributes;

        return View("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/BookingOrderForm.cshtml", model);
    }

    #endregion

    #region Accommodation

    public IActionResult Index()
    {
        return RedirectToAction("Display");
    }

    #endregion

    #region Admin Calendars

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> GeneralEventsCalendar()
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        var model = await _accommodationModelFactory.PrepareAccommodationModelAsync(new AccommodationModel());
        var groupedProducts = _apolloCoreService.GetAllGroupProducts(
            CoreSystemHelper.SystemMode.GeneralEvent,
            CoreSystemHelper.RecordType.Configuration,
            vendorId);

        model.AvailableGroupProducts.Add(new SelectListItem
        {
            Value = "0",
            Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectGroupProduct")
        });

        foreach (var product in groupedProducts)
            model.AvailableGroupProducts.Add(new SelectListItem { Value = product.Id.ToString(), Text = product.Name });

        model.AvailableAssociatedProducts.Add(new SelectListItem
        {
            Value = "0",
            Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectAssociateProduct")
        });

        await _apolloCoreService.PrepareDefaultItemAsync(model.AvailableBookingTypes, true,
            "Plugin.Apollo.Reservation.Products.AccommodationSearch.RoomType.None");
        await _reservationAvailabilityService.PrepareAccommodationRoomTypes(model.AvailableBookingTypes);

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Calendar/GeneralEventsCalendar.cshtml", model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> AccommodationCalendar()
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        //prepare model
        var model = await _accommodationModelFactory.PrepareAccommodationModelAsync(new AccommodationModel());

        var groupedProducts = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.Calendar, CoreSystemHelper.RecordType.Configuration, vendorId);

        var groupedProductOptions = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.AccommodationOption, CoreSystemHelper.RecordType.Configuration, vendorId);
        var groupedProductsList = groupedProducts.Concat(groupedProductOptions);
        
        groupedProductOptions = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.CalendarRental, CoreSystemHelper.RecordType.Configuration, vendorId);
        groupedProductsList = groupedProductsList.Concat(groupedProductOptions);

        groupedProductOptions = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.SiteReservation, CoreSystemHelper.RecordType.Configuration, vendorId);
        groupedProductsList = groupedProductsList.Concat(groupedProductOptions);

        if (groupedProductsList != null)
        {
            model.AvailableGroupProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectGroupProduct") });

            foreach (var gp in groupedProductsList)
                model.AvailableGroupProducts.Add(new SelectListItem { Value = gp.Id.ToString(), Text = gp.Name });

            model.AvailableAssociatedProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectAssociateProduct") });

        }

        await _apolloCoreService.PrepareDefaultItemAsync(model.AvailableBookingTypes, true, "Plugin.Apollo.Reservation.Products.AccommodationSearch.RoomType.None");
        await _reservationAvailabilityService.PrepareAccommodationRoomTypes(model.AvailableBookingTypes); 

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Calendar/AccommodationCalendar.cshtml", model);

    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> BookingCalendar()
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        //prepare model
        var model = await _accommodationModelFactory.PrepareAccommodationModelAsync(new AccommodationModel());

        var groupedProducts = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.CalendarBooking, CoreSystemHelper.RecordType.Configuration, vendorId);

        if (groupedProducts != null)
        {
            model.AvailableGroupProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectGroupProduct") });

            foreach (var gp in groupedProducts)
            {
                model.AvailableGroupProducts.Add(new SelectListItem { Value = gp.Id.ToString(), Text = gp.Name });
            }

            model.AvailableAssociatedProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectAssociateProduct") });

        }

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Calendar/BookingCalendar.cshtml", model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> AppointmentCalendar()
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        //prepare model
        var model = await _accommodationModelFactory.PrepareAccommodationModelAsync(new AccommodationModel());

        var groupedProducts = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.Appointment, CoreSystemHelper.RecordType.Configuration, vendorId);

        var groupedProductOptions = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.AppointmentEvent, CoreSystemHelper.RecordType.Configuration, vendorId);
        var groupedProductsList = groupedProducts.Concat(groupedProductOptions);

        groupedProductOptions = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.OptionBooking, CoreSystemHelper.RecordType.Configuration, vendorId);
        groupedProductsList = groupedProductsList.Concat(groupedProductOptions);

        if (groupedProductsList != null)
        {
            model.AvailableGroupProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectGroupProduct") });

            foreach (var gp in groupedProductsList)
                model.AvailableGroupProducts.Add(new SelectListItem { Value = gp.Id.ToString(), Text = gp.Name });

            model.AvailableAssociatedProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectAssociateProduct") });

        }

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Calendar/AppointmentCalendar.cshtml", model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> RentalCalendar()
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        //prepare model
        var model = await _accommodationModelFactory.PrepareAccommodationModelAsync(new AccommodationModel());

        var groupedProducts = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.Rental, CoreSystemHelper.RecordType.Configuration, vendorId);

        if (groupedProducts != null)
        {
            model.AvailableGroupProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectGroupProduct") });

            foreach (var gp in groupedProducts)
                model.AvailableGroupProducts.Add(new SelectListItem { Value = gp.Id.ToString(), Text = gp.Name });

            model.AvailableAssociatedProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectAssociateProduct") });
        }

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Calendar/RentalCalendar.cshtml", model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> GetAllEvents(int groupProductId, int associatedProductId, bool isDisplayBookings = false, string? start = null, string? end = null)
    {

        if (Convert.ToInt32(groupProductId) != 0 || associatedProductId != 0)
        {
            DateTime startDate = DateTime.Now;
            if (start != null)
                startDate = DateTime.Parse(start);

            DateTime endDate = DateTime.Now;
            if (end != null)
                endDate = DateTime.Parse(end);

            bool isAllDayEvent = await _apolloCoreService.IsAccommodationAsync(groupProductId) ||
                                 await _apolloCoreService.IsAccommodationOptionsAsync(groupProductId) ||
                                 await _apolloCoreService.IsCalendarRentalAsync(groupProductId) ||
                                 await _apolloCoreService.IsRentalAsync(groupProductId) ||
                                 await _apolloCoreService.IsReservationSiteAsync(groupProductId);

            var records = new List<ReservationAvailability>();
            object? rsp = null;
            if (rsp == null)
            {
                if (isDisplayBookings == false)
                {
                    records = (await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForCalendarAsync((Convert.ToInt32(groupProductId)),
                        associatedProductId, startDate, endDate)).ToList().Select(aa => new ReservationAvailability
                        {
                            Id = aa.Id,
                            ProductId = aa.ProductId,
                            Status = aa.Status,
                            OrderItemId = _productOrderMappingService.GetProductOrderMappingByProductAvailabilityOrderItemId(aa.Id),
                            RelatedDate = aa.RelatedDate,
                            EndDate = aa.EndDate,
                            ProductCost = aa.ProductCost,
                            Description = aa.Description,
                            Note = aa.Note,
                            Available = aa.Available,
                            Remaining = aa.Remaining,
                            WaitingList = aa.WaitingList,
                            Color = aa.Color,
                            ProductTypeId = aa.ProductTypeId
                        }
                    ).ToList();
                }
                else
                {
                    records = await _reservationAvailabilityService.GetBookingDatesAsync(groupProductId, associatedProductId, startDate, endDate);
                }

                var availability = await records.SelectAwait(async x =>
                {
                    string name = await _apolloCoreService.GetProductNameAsync(x.ProductId);
                    string title = "\n";
                    string booking = "";
                    string quantity = "";
                    string customerFullName = "";
                    string orderDetails = "";
                    string price = "";
                    string cost = "";
                    string text = _reservationAvailabilityService.ApolloAvailabilityDescription(x) +
                        (!string.IsNullOrEmpty(_reservationAvailabilityService.ApolloBookingWaitingList(x)) ? " - " + 
                            _reservationAvailabilityService.ApolloBookingWaitingList(x) : "");
                    text = (!string.IsNullOrEmpty(text) ? " : " + text : "");

                    if (x.OrderItemId != null)
                    {
                        var orderItem = await _orderService.GetOrderItemByIdAsync(x.OrderItemId ?? 0);
                        if (orderItem != null)
                        {
                            var order = await _orderService.GetOrderByIdAsync((await _orderService.GetOrderItemByIdAsync(x.OrderItemId ?? 0)).OrderId);
                            if (order != null)
                            {
                                customerFullName = "Customer: " + await _apolloCoreService.GetCustomerFullNameAsync(order) + " - ";
                                orderDetails = "Order " + order.Id.ToString() + " ";
                                if (await _apolloCoreService.IsBookingAsync(x.ProductId) || await _apolloCoreService.IsAccommodationOptionsAsync(x.ProductId))
                                    quantity = "Qty:" + (await _orderService.GetOrderItemByIdAsync(x.OrderItemId ?? 0)).Quantity.ToString();
                                price = await _priceFormatter.FormatPriceAsync((await _orderService.GetOrderByIdAsync((await _orderService.GetOrderItemByIdAsync(x.OrderItemId ?? 0)).OrderId)).OrderTotal, true, false) + " ";
                                booking = customerFullName + orderDetails + price + quantity;
                            }
                        }
                    }
                    else
                    {
                        if (x.ProductCost > 0)
                            cost = await _priceFormatter.FormatPriceAsync(await _apolloCoreService.ConvertCostToCurrentStoreCurrency(x.ProductCost));
                    }

                    if (x.Available == 0)
                    {
                        title += string.Format("{0} {1}", name, text);
                    }
                    else if (x.Available == 1)
                    {
                        title += string.Format("{0} {1} {2}", name, cost + booking, text);
                    }
                    else if (x.Available > 1)
                    {
                        title += string.Format("{0} {1} {2}", name,
                            "A:" + x.Available.ToString() + " / R:" + x.Remaining.ToString(), cost);
                    }

                    var acc = new
                    {
                        name = await _productService.GetProductByIdAsync(x.ProductId) != null ? (await _productService.GetProductByIdAsync(x.ProductId)).Name : "",
                        statusId = x.Status,
                        orderStatusId = _productOrderMappingService.GetProductOrderMappingStatus(x.Id, x.OrderItemId),
                        allDayDefault = isAllDayEvent,
                        id = x.Id,
                        productId = x.ProductId,
                        start = x.RelatedDate.ToString("o"),
                        end = x.EndDate.ToString("o"),
                        nights = (x.EndDate.Date - x.RelatedDate.Date).Days,
                        title = isDisplayBookings == false ? title : "\n" + name + booking + text,
                        cost = await _apolloCoreService.ConvertCostToCurrentStoreCurrency(x.ProductCost),
                        available = x.Available,
                        remaining = x.Remaining,
                        note = x.Note,
                        orderItemId = x.OrderItemId,
                        description = x.Description,
                        waitingList = x.WaitingList,
                        persistent = true,
                        colorId = x.Color,
                        color = await _productOrderMappingService.GetProductOrderMappingStatusColorAsync(x),
                        bookingTypeId = x.ProductTypeId,
                        selectable = ((ProductAvailabilityStatus)x.Status == ProductAvailabilityStatus.Available) ? true : false
                    };

                    return acc;

                }).ToListAsync();

                rsp = availability.ToArray();
            }
            return Content(JsonConvert.SerializeObject(rsp));
        }

        return Content(JsonConvert.SerializeObject("ok"));
    }

    #endregion

    #region Admin Functions

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult>? GetAssociatedProductsByGroupId(int groupProductId)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var result = new List<SelectListModel>();

        if (groupProductId != 0)
        {
            var associatedProducts = await _apolloCoreService.GetAssociatedApolloProductsAsync(groupProductId, store.Id, 0, true);

            var query = associatedProducts.OrderByDescending(x => x.Name);

            foreach (var ap in query)
            {
                result.Insert(0, new SelectListModel
                {
                    id = ap.Id,
                    name = ap.Name
                });
            }
        }

        result.Insert(0, new SelectListModel
        {
            id = 0,
            name = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectAssociateProduct")
        });

        return Json(result.ToList());

    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult>? GetAccommodationAvailabilitiesForSales(int groupProductId, int associatedProductId, string? dateFrom = null, string? dateTo = null)
    {
        int? productId = null;
        var store = await _storeContext.GetCurrentStoreAsync();

        var result = new List<SelectListModel>();

        if (associatedProductId != 0)
        {
            productId = associatedProductId;

            var startDate = DateTime.Now;
            if (dateFrom == null)
                startDate = startDate.AddDays(_apolloReservationSettings.SalesSearchFromDays);
            else if (dateFrom != null)
                startDate = DateTime.Parse(dateFrom);

            DateTime? endDate = null;
            if (dateTo != null)
                endDate = DateTime.Parse(dateTo);

            var accommodationAvailabilities = _reservationAvailabilityService.GetAllAccommodationAvailabilitiesFromDate(productId, startDate, endDate);
            if (accommodationAvailabilities != null && accommodationAvailabilities.Count() != 0)
            {
                var query = accommodationAvailabilities.OrderByDescending(x => x.RelatedDate);

                foreach (var aa in query)
                {
                    if (aa.Remaining < aa.Available) // There is a booking
                    {
                        var start = aa.RelatedDate.ToString(await _apolloCoreService.GetLocalisedDisplayLongDateFormatAsync());
                        var end = aa.EndDate.ToString(await _apolloCoreService.GetLocalisedDisplayTimeFormatAsync());
                        var text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectDate") + " " + start + " - " + end;

                        result.Insert(0, new SelectListModel
                        {
                            id = aa.Id,
                            name = text
                        });
                    }
                }
            }
        }

        result.Insert(0, new SelectListModel
        {
            id = 0,
            name = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectEvent")
        });

        return Json(result.ToList());

    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> GoToAccommodationOrder(int id)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        if (id == 0)
            return Json(new { Success = false });

        var orderItem = await _orderService.GetOrderItemByIdAsync(id);
        if (orderItem == null)
            return Json(new { Success = false });
        //try to get an order with the specified id
        var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
        if (order == null)
            return RedirectToAction("List");

        return Json(new { Id = order.Id });
      
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> AddEvent(AccommodationModel model)
    {
        var aa = new ReservationAvailability
        {
            RelatedDate = model.EventStartDateTimeUtc,
            EndDate = model.EventEndDateTimeUtc,
            ProductCost = model.ProductCost,
            Status = model.StatusId,
            Description = model.Description,
            Note = model.Note,
            Available = model.Available,
            Remaining = model.Remaining,
            ProductId = model.ProductId,
            WaitingList = model.WaitingList,
            Color = model.ColorId,
            ProductTypeId = model.BookingTypeId,
            IsDeleted = false
        };

        var accommodationAvailability = _reservationAvailabilityService.GetAccommodationAvailabilitiesForProduct(model.ProductId, model.EventStartDateTimeUtc, model.EventEndDateTimeUtc);
        if (accommodationAvailability.Count() == 0)
            await _productAvailabilityService.InsertProductAvailabilityAsync(aa);

        return Json(new { Success = true });
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> UpdateEvent(AccommodationModel model)
    {
        if (model.ProductId != 0)
        {

            var accommodationAvailability = await _productAvailabilityService.GetProductAvailabilityByIdAsync(model.Id);
            if (accommodationAvailability != null)
            {
                if (model.IsDelete)
                {
                    accommodationAvailability.IsDeleted = true;
                    await _productAvailabilityService.UpdateProductAvailabilityAsync(accommodationAvailability);
                }
                else
                {
                    var relatedDate = model.EventStartDateTimeUtc.ToString() + " " + model.EventStartDateTimeUtc.ToLocalTime() + " ";
                    await _apolloCoreService.ApolloLogAsync(LogLevel.Debug, relatedDate);

                    accommodationAvailability.RelatedDate = model.EventStartDateTimeUtc;
                    accommodationAvailability.EndDate = model.EventEndDateTimeUtc;
                    accommodationAvailability.ProductCost = model.ProductCost;
                    accommodationAvailability.Status = model.StatusId;
                    accommodationAvailability.Description = model.Description;
                    accommodationAvailability.Note = model.Note;
                    accommodationAvailability.Available = model.Available;
                    accommodationAvailability.Remaining = model.Remaining;
                    accommodationAvailability.ProductId = model.ProductId;
                    accommodationAvailability.WaitingList = model.WaitingList;
                    accommodationAvailability.Color = model.ColorId;
                    accommodationAvailability.ProductTypeId = model.BookingTypeId;

                    await _productAvailabilityService.UpdateProductAvailabilityAsync(accommodationAvailability);

                }
            }
        }

        return Json(new { Success = true });
    }

    #endregion

    #region Bookings and Sales

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual ActionResult ApolloSalesListDelete(AccommodationSaleModel model)
    {
        _productOrderMappingService.IsDeleteProductOrderMappingAsync(model.Id);

        return new NullJsonResult();
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> ApolloSales()
    {
        if (!await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
            return AccessDeniedView();

        //prepare model
        var model = await PrepareApolloSalesSearchModel(new ApolloSalesSearchModel());

        return View("~/Plugins/SSI.Apollo.Reservation/Views/ApolloSales.cshtml", model);
    }

    private async Task<ApolloSalesSearchModel> PrepareApolloSalesSearchModel(ApolloSalesSearchModel searchModel)
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        var methodsModel = new PaymentMethodRestrictionModel();
        var paymentService = await _paymentModelFactory.PreparePaymentMethodRestrictionModelAsync(methodsModel);
        searchModel.AvailablePaymentMethods.Add(new SelectListItem()
        {
            Text = "All"
        });

        var groupedProducts = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.System, CoreSystemHelper.RecordType.Configuration, vendorId);

        if (groupedProducts != null)
        {
            searchModel.AvailableGroupProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectGroupProduct") });
            foreach (var gp in groupedProducts)
            {
                searchModel.AvailableGroupProducts.Add(new SelectListItem { Value = gp.Id.ToString(), Text = gp.Name });
            }

            searchModel.AvailableAssociatedProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectAssociateProduct") });

            foreach (var method in paymentService.AvailablePaymentMethods)
            {
                searchModel.AvailablePaymentMethods.Add(new SelectListItem()
                {
                    Text = method.FriendlyName,
                    Value = method.SystemName
                });
            }

            //prepare page parameters
            searchModel.SetGridPageSize();
            searchModel.CustomerName = string.Empty;

            var startDate = DateTime.Now.Date.AddDays(_apolloReservationSettings.SalesSearchFromDays);
            var accommodationAvailabilities = _reservationAvailabilityService.GetAllAccommodationAvailabilitiesFromDate(null, startDate, null);
            searchModel.AvailableAccommodationAvailabilities.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectEvent") });
            foreach (var aa in accommodationAvailabilities)
            {
                var product = await _productService.GetProductByIdAsync(aa.ProductId);
                if (product != null)
                {
                    if (aa.Remaining < aa.Available) // There is a booking
                    {
                        var start = aa.RelatedDate.ToString(await _apolloCoreService.GetLocalisedDisplayLongDateFormatAsync());
                        var end = aa.EndDate.ToString(await _apolloCoreService.GetLocalisedDisplayTimeFormatAsync());
                        var text = product.Name + " - " + await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectDate") + " " + start + " - " + end;
                        searchModel.AvailableAccommodationAvailabilities.Add(new SelectListItem()
                        {
                            Value = aa.Id.ToString(),
                            Text = text
                        });
                    }
                }
            }
        }

        return searchModel;
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> ApolloSalesList(ApolloSalesSearchModel searchModel)
    {
        //prepare model

        if (searchModel.FDate == null)
            searchModel.FDate = DateTime.Now.AddDays(_apolloReservationSettings.SalesSearchFromDays);

        var model = await PrepareAccommodationSaleListModel(searchModel);

        return Json(model);
    }

    public async Task<AccommodationSaleListModel> PrepareAccommodationSaleListModel(ApolloSalesSearchModel searchModel)
    {
        var orderItemIds = await _reservationService.GetAllReservationOrderItemsAsync();
        var orderItem = await _reservationService.GetApolloOrderItemsListAsync(orderItemIds, searchModel.PaymentMethod, 
                searchModel.FDate, searchModel.TDate, searchModel.NotPaid, searchModel.OrderbyName, 
                searchModel.GroupProductId, searchModel.AssociatedProductId, searchModel.AccommodationAvailabilityId,
                pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);

        var model = await new AccommodationSaleListModel().PrepareToGridAsync(searchModel, orderItem, () =>
        {
            //fill in model values from the entity

            var accommodationlist = orderItem.SelectAwait(async orderItem =>
            {
                var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
                var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
                var getParentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
                if (getParentProduct == null)
                    getParentProduct = await _reservationService.GetRelatedProductParentAsync(product.Id);

                var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(order.PaymentMethodSystemName);
                var paymentMethodFriendlyName = paymentMethod != null ? 
                    await _localizationService.GetLocalizedFriendlyNameAsync(paymentMethod, (await _workContext.GetWorkingLanguageAsync()).Id) : order.PaymentMethodSystemName;
                var startDateValue = "";
                try
                {
                    startDateValue = "Not Paid";
                    var currentTimeZone = await _dateTimeHelper.GetCurrentTimeZoneAsync();
                    if (order.PaidDateUtc != null)
                    {
                        var paidDate = await _dateTimeHelper.ConvertToUserTimeAsync(order.PaidDateUtc.Value, DateTimeKind.Utc);
                        startDateValue = paidDate.ToString(await _apolloCoreService.GetLocalisedDisplayShortDateFormatAsync());
                    }
                }
                catch (Exception ex)
                {
                    var error = ex;
                }

                return new AccommodationSaleModel()
                {
                    Id = orderItem.Id,
                    OrderItemId = orderItem.Id,
                    ProductId = orderItem.ProductId,
                    Name = product.Name,
                    ParentProduct = (getParentProduct != null ? getParentProduct.Name : "") + " (" + product.Name + " )",
                    AttributeDescription = orderItem.AttributeDescription + await _apolloCoreService.GetRentalDescriptionAsync(orderItem),
                    RentalDescription = await _apolloCoreService.GetRentalDescriptionAsync(orderItem),
                    CustomerEmail = await _apolloCoreService.GetCustomerEmailDetailsAsync(orderItem),
                    CustomerFullName = await _apolloCoreService.GetCustomerFullNameDetailsAsync(orderItem),
                    OrderId = orderItem.OrderId,
                    PaymentStatus = await _localizationService.GetLocalizedEnumAsync(order.PaymentStatus),
                    PaymentDate = startDateValue,
                    Quantity = orderItem.Quantity,
                    Price = await _priceFormatter.FormatPriceAsync(orderItem.PriceInclTax, true, false),
                    PaymentMethodSystemName = paymentMethodFriendlyName,
                    TotalPrice = await _priceFormatter.FormatPriceAsync(orderItem.PriceInclTax, true, false)
                };
            });

            if (searchModel.OrderbyName)
                accommodationlist = accommodationlist.OrderBy(x => x.CustomerFullName);

            if (!string.IsNullOrEmpty(searchModel.CustomerName))
                accommodationlist = accommodationlist.Where(x => x.CustomerFullName.ToLower().Contains(searchModel.CustomerName.ToLower())).Select(x => x);

            return accommodationlist;
        });

        return model;
    }

    #endregion

    #region Mark Order as Paid

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public async Task<IActionResult> MarkOrderAsPaid(string selectedIds)
    {

        if (selectedIds != null)
        {
            var ids = selectedIds
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => Convert.ToInt32(x))
                .ToArray();

            for (int i = 0; i < ids.Count(); i++)
            {
                if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
                    return AccessDeniedView();

                //try to get an order with the specified id
                var ordrItemId = await _orderService.GetOrderItemByIdAsync(ids[i]);
                var order = await _orderService.GetOrderByIdAsync(ordrItemId.OrderId);

                try
                {
                    if (order.PaymentStatus != Nop.Core.Domain.Payments.PaymentStatus.Paid)
                    {
                        await _orderProcessingService.MarkOrderAsPaidAsync(order);
                        await LogEditOrder(order.Id);
                    }
                }
                catch (Exception exc)
                {
                    //prepare model
                    var model = await _orderModelFactory.PrepareOrderModelAsync(null, order);
                    await _notificationService.ErrorNotificationAsync(exc, false);
                    return RedirectToAction("ApolloSales");
                }
            }

        }

        return RedirectToAction("ApolloSales");
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> AccommodationMarkOrderAsPaid(int id)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        if (id == 0)
            return Json(new { Success = false });

        var orderitem = await _orderService.GetOrderItemByIdAsync(id);
        if (orderitem == null)
            return Json(new { Success = false });
        //try to get an order with the specified id
        var order = await _orderService.GetOrderByIdAsync(orderitem.OrderId);
        if (order == null)
            return RedirectToAction("List");

        //a vendor does not have access to this functionality
        if (await _workContext.GetCurrentVendorAsync() != null)
            return RedirectToAction("Edit", "Order", new { id });

        try
        {
            if (order.PaymentStatus != Nop.Core.Domain.Payments.PaymentStatus.Paid)
            {
                await _orderProcessingService.MarkOrderAsPaidAsync(order);
                await _customerActivityService.InsertActivityAsync("EditOrder",
                 string.Format(await _localizationService.GetResourceAsync("ActivityLog.EditOrder"), order.CustomOrderNumber), order);
            }
            return Json(new { Success = true });
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc, false);
            return Json(new { Success = false });
        }

    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> AccommodationMarkOrderStatus(string status, int id)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        if (id == 0)
            return Json(new { Success = false });

        int orderStatus = 0;
        if (status == "PickedUp")
            orderStatus = (int)ProductAvailabilityStatus.PickedUp;
        else if (status == "Returned")
            orderStatus = (int)ProductAvailabilityStatus.Returned;

        var orderItem = await _orderService.GetOrderItemByIdAsync(id);
        if (orderItem == null)
            return Json(new { Success = false });
        //try to get an order with the specified id
        var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
        if (order == null)
            return RedirectToAction("List");

        //a vendor does not have access to this functionality
        if (await _workContext.GetCurrentVendorAsync() != null)
            return RedirectToAction("Edit", "Order", new { id });

        try
        {
            if (order.OrderStatus == OrderStatus.Complete || 
                order.OrderStatus == OrderStatus.Processing) 
            {
                var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
                foreach (var oi in orderItems)
                {
                    if (await _apolloCoreService.IsRentalAsync(oi.ProductId))
                    {
                        
                        // Accommodation 
                        var orderMappings = _productOrderMappingService.GetProductOrderMappingsByOrderItemId(oi.Id);
                        if (orderMappings != null)
                        {
                            foreach (var om in orderMappings)
                            {
                                var accoMapping = await _productAvailabilityService.GetProductAvailabilityByIdAsync(om.ProductAvailabilityId);
                                if (accoMapping != null)
                                {
                                    if (orderStatus == (int)ProductAvailabilityStatus.Returned)
                                    {
                                        accoMapping.Remaining += oi.Quantity;
                                        if (accoMapping.Remaining > 0)
                                        {
                                            accoMapping.Status = (int)ProductAvailabilityStatus.Available;
                                        }
                                        await _productAvailabilityService.UpdateProductAvailabilityAsync(accoMapping);
                                    }

                                    om.Status = orderStatus;
                                    await _productOrderMappingService.UpdateProductOrderMappingAsync(om);
                                }
                            }
                        }
                    }
                }

                if(orderStatus == (int)ProductAvailabilityStatus.PickedUp)
                    await _customerActivityService.InsertActivityAsync("EditOrder",
                        string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.ActivityLog.OrderPickedUp"), order.CustomOrderNumber), order);
                else if (orderStatus == (int)ProductAvailabilityStatus.Returned)
                    await _customerActivityService.InsertActivityAsync("EditOrder",
                        string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.ActivityLog.OrderReturned"), order.CustomOrderNumber), order);

            }
            return Json(new { Success = true });
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc, false);
            return Json(new { Success = false });
        }

    }

    #endregion

    #region Export

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("AccommodationCalendar")]
    [FormValueRequired("ExportAccommodationToExcel")]
    public async Task<IActionResult> ExportAccommodationToExcel(Microsoft.AspNetCore.Http.IFormCollection fc)
    {
        if (!await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
            return AccessDeniedView();

        var groupedProductId = Convert.ToInt32(fc["GroupProductId"].ToString());
        var associatedProductId = Convert.ToInt32(fc["AssociatedProductId"].ToString());

        if (groupedProductId > 0)
        {
            var accommodations = await _reservationAvailabilityService.GetAccommodationsForExportAsync(groupedProductId, associatedProductId);

            try
            {
                var bytes = await _apolloExportImportManager.ExportAvailabilityToXlsxAsync(accommodations);
                return File(bytes, MimeTypes.TextXlsx, _apolloCoreService.SaveFileDateExtension("Accommodation", MimeTypes.TextXlsx));
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc);
                return RedirectToAction("List");
            }
        }

        return RedirectToAction("AccommodationCalendar");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public async Task<IActionResult> ImportAccommodationToExcel(IFormFile importexcelfile)
    {

        if (!await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
            return AccessDeniedView();

        try
        {
            if (importexcelfile != null && importexcelfile.Length > 0)
            {
                await _apolloExportImportManager.ImportAvailabilityToXlsxAsync(importexcelfile.OpenReadStream());
            }
            else
            {
                _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.UploadFile"));
                return RedirectToAction("AccommodationCalendar");
            }

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Catalog.Products.Imported"));
            return RedirectToAction("AccommodationCalendar");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("AccommodationCalendar");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("BookingCalendar")]
    [FormValueRequired("ExportBookingsToExcel")]
    public async Task<IActionResult> ExportBookingsToExcel(Microsoft.AspNetCore.Http.IFormCollection fc)
    {
        if (!await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
            return AccessDeniedView();

        var groupedProductId = Convert.ToInt32(fc["GroupProductId"].ToString());
        var associatedProductId = Convert.ToInt32(fc["AssociatedProductId"].ToString());

        if (groupedProductId > 0)
        {
            var accommodations = await _reservationAvailabilityService.GetAccommodationsForExportAsync(groupedProductId, associatedProductId);

            try
            {
                var bytes = await _apolloExportImportManager.ExportAvailabilityToXlsxAsync(accommodations);
                return File(bytes, MimeTypes.TextXlsx, _apolloCoreService.SaveFileDateExtension("Bookings", MimeTypes.TextXlsx));
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc);
                return RedirectToAction("List");
            }
        }
        return RedirectToAction("BookingCalendar");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public async Task<IActionResult> ImportBookingsToExcel(IFormFile importexcelfile)
    {
        if (!await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
            return AccessDeniedView();

        try
        {
            if (importexcelfile != null && importexcelfile.Length > 0)
            {
                await _apolloExportImportManager.ImportAvailabilityToXlsxAsync(importexcelfile.OpenReadStream());
            }
            else
            {
                _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.UploadFile"));
                return RedirectToAction("BookingCalendar");
            }

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Catalog.Products.Imported"));
            return RedirectToAction("BookingCalendar");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("BookingCalendar");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public async Task<IActionResult> ImportAppointmentsToExcel(IFormFile importexcelfile)
    {
        if (!await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
            return AccessDeniedView();

        try
        {
            if (importexcelfile != null && importexcelfile.Length > 0)
            {
                await _apolloExportImportManager.ImportAvailabilityToXlsxAsync(importexcelfile.OpenReadStream());
            }
            else
            {

                _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.UploadFile"));
                return RedirectToAction("AppointmentCalendar");
            }

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Catalog.Products.Imported"));
            return RedirectToAction("AppointmentCalendar");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("AppointmentCalendar");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("AppointmentCalendar")]
    [FormValueRequired("ExportAppointmentsToExcel")]
    public async Task<IActionResult> ExportAppointmentsToExcel(Microsoft.AspNetCore.Http.IFormCollection fc)
    {
        if (!await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
            return AccessDeniedView();

        var groupedProductId = Convert.ToInt32(fc["GroupProductId"].ToString());
        var associatedProductId = Convert.ToInt32(fc["AssociatedProductId"].ToString());

        if (groupedProductId > 0)
        {
            var accommodations = await _reservationAvailabilityService.GetAccommodationsForExportAsync(groupedProductId, associatedProductId);

            try
            {
                var bytes = await _apolloExportImportManager.ExportAvailabilityToXlsxAsync(accommodations);
                return File(bytes, MimeTypes.TextXlsx, _apolloCoreService.SaveFileDateExtension("Appointments", MimeTypes.TextXlsx));
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc);
                return RedirectToAction("List");
            }
        }
        return RedirectToAction("AppointmentCalendar");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("RentalCalendar")]
    [FormValueRequired("ExportRentalsToExcel")]
    public async Task<IActionResult> ExportRentalsToExcel(Microsoft.AspNetCore.Http.IFormCollection fc)
    {
        if (!await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
            return AccessDeniedView();

        var groupedProductId = Convert.ToInt32(fc["GroupProductId"].ToString());
        var associatedProductId = Convert.ToInt32(fc["AssociatedProductId"].ToString());

        if (groupedProductId > 0)
        {
            var accommodations = await _reservationAvailabilityService.GetAccommodationsForExportAsync(groupedProductId, associatedProductId);

            try
            {
                var bytes = await _apolloExportImportManager.ExportAvailabilityToXlsxAsync(accommodations);
                return File(bytes, MimeTypes.TextXlsx, _apolloCoreService.SaveFileDateExtension("Rentals", MimeTypes.TextXlsx));
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc);
                return RedirectToAction("List");
            }
        }
        return RedirectToAction("RentalCalendar");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public async Task<IActionResult> ImportRentalsToExcel(IFormFile importexcelfile)
    {
        if (!await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
            return AccessDeniedView();

        try
        {
            if (importexcelfile != null && importexcelfile.Length > 0)
            {
                await _apolloExportImportManager.ImportAvailabilityToXlsxAsync(importexcelfile.OpenReadStream());
            }
            else
            {
                _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Common.UploadFile"));
                return RedirectToAction("RentalCalendar");
            }

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Catalog.Products.Imported"));
            return RedirectToAction("RentalCalendar");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("RentalCalendar");
        }
    }


    #endregion

    #region Export Xlsx

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]      
    [HttpPost, ActionName("ExportExcel")]
    [FormValueRequired("exportexcel-all")]
    public async Task<IActionResult> ExportExcelAll(ApolloSalesSearchModel model)
    {

        var orderItemIds = await _reservationService.GetAllReservationOrderItemsAsync();
        var orderItems = await _reservationService.GetApolloOrderItemsListAsync(orderItemIds, model.PaymentMethod,
            model.FromDate, model.ToDate, model.NotPaid, model.OrderbyName,
            model.GroupProductId, model.AssociatedProductId, model.AccommodationAvailabilityId);

        //ensure that we at least one order selected
        if (!orderItems.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Sales.NoOrders"));
            return RedirectToAction("ApolloSales");
        }
        try
        {
            var bytes = await _apolloExportImportManager.ExportApolloSalesToXlsxAsync(orderItems);
            return File(bytes, MimeTypes.TextXlsx, _apolloCoreService.SaveFileDateExtension("ApolloSales", MimeTypes.TextXlsx));

        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("ApolloSales");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public async Task<IActionResult> ExportExcelSelected(string selectedIds)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        var orders = new List<OrderItem>();
        if (selectedIds != null)
        {
            var ids = selectedIds
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => Convert.ToInt32(x))
                .ToArray();
            orders.AddRange(_reservationService.GetOrderItemsByOrderIds(ids));
        }
        try
        {
            var bytes = await _apolloExportImportManager.ExportApolloSalesToXlsxAsync(orders);
            return File(bytes, MimeTypes.TextXlsx, _apolloCoreService.SaveFileDateExtension("ApolloSales", MimeTypes.TextXlsx));
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("ApolloSales");
        }
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("ExportExcel")]
    [FormValueRequired("exportexcel-all-summary")]
    public async Task<IActionResult> ExportExcelSummaryAll(ApolloSalesSearchModel model)
    {

        var orderItemIds = await _reservationService.GetAllReservationOrderItemsAsync();
        var orderItems = await _reservationService.GetApolloOrderItemsListAsync(orderItemIds, model.PaymentMethod,
            model.FromDate, model.ToDate, model.NotPaid, model.OrderbyName,
            model.GroupProductId, model.AssociatedProductId, model.AccommodationAvailabilityId);

        //ensure that we at least one order selected
        if (!orderItems.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Sales.NoOrders"));
            return RedirectToAction("ApolloSales");
        }
        try
        {
            var bytes = await _apolloExportImportManager.ExportApolloSalesOrderSummaryToXlsxAsync(orderItems);
            return File(bytes, MimeTypes.TextXlsx, _apolloCoreService.SaveFileDateExtension("ApolloSalesSummary", MimeTypes.TextXlsx));
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("ApolloSales");
        }
    }

    protected async Task<bool> HasAccessToOrderItem(OrderItem orderItem)
    {
        ArgumentNullException.ThrowIfNull(orderItem);

        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor == null)
            //not a vendor; has access
            return true;

        var vendorId = vendor.Id;
        var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            
        return product.VendorId == vendorId;
    }

    #endregion

    #region Print Reports

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> AccommodationDailyReport(string date, int groupProductId, int associatedProductId)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        if (date == null)
            return Json(new { Success = false });

        var vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        var language = await _workContext.GetWorkingLanguageAsync();

        try
        {

            var reportDate = DateTime.Parse(date);
            var orderItems = await _reservationService.GetApolloItemsListForDateAsync(reportDate, groupProductId, associatedProductId);
            if (!orderItems.Any())
            {
                return Json(new { success = false });
            }
            else
            {
                byte[] bytes;
                using (var stream = new MemoryStream())
                {
                    await _accommodationPdfService.PrintDailyReportPdf(stream, orderItems, _orderSettings.GeneratePdfInvoiceInCustomerLanguage ? 0 : language.Id, vendorId, reportDate);
                    bytes = stream.ToArray();
                }

                return File(bytes, MimeTypes.ApplicationPdf, _apolloCoreService.SaveFileDateExtension("AccommodationDailyReport", MimeTypes.ApplicationPdf));
            }

        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc, false);
            return Json(new { Success = false });
        }

    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("PdfReport")]
    [FormValueRequired("pdf-report-all")]
    public async Task<IActionResult> PdfReportAll(ApolloSalesSearchModel model)
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        var orderItemIds = await _reservationService.GetAllReservationOrderItemsAsync();
        var orderItems = await _reservationService.GetApolloOrderItemsListAsync(orderItemIds, model.PaymentMethod,
            model.FromDate, model.ToDate, model.NotPaid, model.OrderbyName,
            model.GroupProductId, model.AssociatedProductId, model.AccommodationAvailabilityId);

        var vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        //ensure that we at least one order selected
        if (!orderItems.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Sales.NoOrders"));
            return RedirectToAction("ApolloSales");
        }

        try
        {
            byte[] bytes;
            using (var stream = new MemoryStream())
            {
                await _accommodationPdfService.PrintOrdersToPdf(stream, orderItems, _orderSettings.GeneratePdfInvoiceInCustomerLanguage ? 0 : language.Id, vendorId);
                bytes = stream.ToArray();
            }

            return File(bytes, MimeTypes.ApplicationPdf, _apolloCoreService.SaveFileDateExtension("BookingReportAll", MimeTypes.ApplicationPdf));
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("ApolloSales");
        }

    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public async Task<IActionResult> PdfReportSelected(string selectedIds)
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        var orderItems = new List<OrderItem>();
        if (selectedIds != null)
        {
            var ids = selectedIds
                .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => Convert.ToInt32(x))
                .ToArray();
            orderItems.AddRange(_reservationService.GetOrderItemsByOrderIds(ids));
        }

        var vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        //ensure that we at least one order selected
        if (!orderItems.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Sales.NoOrders"));
            return RedirectToAction("ApolloSales");
        }

        byte[] bytes;
        using (var stream = new MemoryStream())
        {
            await _accommodationPdfService.PrintOrdersToPdf(stream, orderItems, _orderSettings.GeneratePdfInvoiceInCustomerLanguage ? 0 : language.Id, vendorId);
            bytes = stream.ToArray();
        }

        return File(bytes, MimeTypes.ApplicationPdf, _apolloCoreService.SaveFileDateExtension("BookingReportSelected", MimeTypes.ApplicationPdf));
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("PdfReportParticipantList")]
    [FormValueRequired("pdf-report-participantlist")]
    public async Task<IActionResult> PdfReportParticipantList(ApolloSalesSearchModel model)
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        var orderItemIds = await _reservationService.GetAllReservationOrderItemsAsync();
        var orderItems = await _reservationService.GetApolloOrderItemsListAsync(orderItemIds, model.PaymentMethod,
            model.FromDate, model.ToDate, model.NotPaid, model.OrderbyName,
            model.GroupProductId, model.AssociatedProductId, model.AccommodationAvailabilityId);

        var vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        //ensure that we at least one order selected
        if (!orderItems.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Sales.NoOrders"));
            return RedirectToAction("ApolloSales");
        }

        try
        {
            byte[] bytes;
            using (var stream = new MemoryStream())
            {
                await _accommodationPdfService.PrintParticipantListToPdf(stream, orderItems, _orderSettings.GeneratePdfInvoiceInCustomerLanguage ? 0 : language.Id, vendorId);
                bytes = stream.ToArray();
            }

            return File(bytes, MimeTypes.ApplicationPdf, _apolloCoreService.SaveFileDateExtension("ParticipantList", MimeTypes.ApplicationPdf));
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("ApolloSales");
        }

    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("PdfReportAppointmentReport")]
    [FormValueRequired("pdf-report-appointmentreport")]
    public async Task<IActionResult> PdfReportAppointmentReport(ApolloSalesSearchModel model)
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        var orderItemIds = await _reservationService.GetAllReservationOrderItemsAsync();
        var orderItems = await _reservationService.GetApolloOrderItemsListAsync(orderItemIds, model.PaymentMethod,
            model.FromDate, model.ToDate, model.NotPaid, model.OrderbyName,
            model.GroupProductId, model.AssociatedProductId, model.AccommodationAvailabilityId);

        var vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        //ensure that we at least one order selected
        if (!orderItems.Any())
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Sales.NoOrders"));
            return RedirectToAction("ApolloSales");
        }

        try
        {
            byte[] bytes;
            using (var stream = new MemoryStream())
            {
                await _accommodationPdfService.PdfReportAppointmentReport(stream, orderItems, _orderSettings.GeneratePdfInvoiceInCustomerLanguage ? 0 : language.Id, vendorId);
                bytes = stream.ToArray();
            }

            return File(bytes, MimeTypes.ApplicationPdf, _apolloCoreService.SaveFileDateExtension("AppointmentReport", MimeTypes.ApplicationPdf));
        }
        catch (Exception exc)
        {
            //ErrorNotification(exc);
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("ApolloSales");
        }

    }


    #endregion

}