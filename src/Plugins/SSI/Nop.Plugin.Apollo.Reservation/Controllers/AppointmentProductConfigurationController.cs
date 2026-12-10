using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.Reservation.Models;
using Nop.Plugin.Apollo.Reservation.Factories;
using Nop.Plugin.Apollo.Reservation.Services;

namespace Nop.Plugin.Apollo.Reservation.Controllers;

public class AppointmentProductConfigurationController : BasePluginController
{

    #region Fields

    protected readonly ICustomerService _customerService;
    protected readonly ILanguageService _languageService;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILocalizedEntityService _localizedEntityService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreService _storeService;
    protected readonly IStoreContext _storeContext;
    protected readonly IPermissionService _permissionService;
    protected readonly INotificationService _notificationService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IStaticCacheManager _cacheManager;
    protected readonly IRepository<Product> _productRepository;
    protected readonly IProductService _productService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IReservationAvailabilityService _reservationAvailabilityService;
    protected readonly IAccommodationModelFactory _accommodationModelFactory;
    protected readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public AppointmentProductConfigurationController(ICustomerService customerService,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        ISettingService settingService,
        IStoreService storeService,
        IStoreContext storeContext,
        IPermissionService permissionService,
        INotificationService notificationService,
        IDateTimeHelper dateTimeHelper,
        IStaticCacheManager cacheManager,
        IRepository<Product> productRepository,
        IProductService productService,
        IApolloCoreService apolloCoreService,
        IProductAvailabilityService productAvailabilityService,
        IReservationAvailabilityService reservationAvailabilityService,
        IAccommodationModelFactory accommodationModelFactory,
        IWorkContext workContext)
    {
        _customerService = customerService;
        _languageService = languageService;
        _localizationService = localizationService;
        _localizedEntityService = localizedEntityService;
        _settingService = settingService;
        _storeService = storeService;
        _storeContext = storeContext;
        _permissionService = permissionService;
        _notificationService = notificationService;
        _dateTimeHelper = dateTimeHelper;
        _cacheManager = cacheManager;
        _productRepository = productRepository;
        _productService = productService;
        _apolloCoreService = apolloCoreService;
        _productAvailabilityService = productAvailabilityService;
        _reservationAvailabilityService = reservationAvailabilityService;
        _accommodationModelFactory = accommodationModelFactory;
        _workContext = workContext;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    #region Appointment Product Configuration

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> AppointmentProductConfigurationList(AppointmentProductConfigurationSearchModel searchModel)
    {
        //prepare model
        var model = await AppointmentProductConfigurationListModel(searchModel);

        return Json(model);
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<AppointmentProductConfigurationListModel> AppointmentProductConfigurationListModel(AppointmentProductConfigurationSearchModel searchModel)
    {

        var allAccommodationAvailabilities = _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForSettings(searchModel.AssociatedProductId, 
            pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);

        var model = await new AppointmentProductConfigurationListModel().PrepareToGridAsync(searchModel, allAccommodationAvailabilities, () =>
        {
            //fill in model values from the entity

            return allAccommodationAvailabilities.SelectAwait(async accommodationAvailability =>
            {
                //prepare common settings
                return new AppointmentProductConfigurationModel()
                {
                    Id = accommodationAvailability.Id,
                    ProductId = accommodationAvailability.ProductId,
                    ProductName = accommodationAvailability.ProductId != 0 ? (await _productService.GetProductByIdAsync(accommodationAvailability.ProductId)).Name : "",
                    AppointmentAvailabilityStartDate = accommodationAvailability.RelatedDate.ToShortTimeString(),
                    AppointmentAvailabilityEndDate = accommodationAvailability.EndDate.ToShortTimeString(),
                    DayName = await _apolloCoreService.GetAppointmentDayNameAsync(accommodationAvailability.RelatedDate),
                    StatusId = accommodationAvailability.Status,
                    Note = accommodationAvailability.Note,
                    Available = accommodationAvailability.Available,
                    ProductCost = accommodationAvailability.ProductCost,
                    Remaining = accommodationAvailability.Remaining,
                    Description = accommodationAvailability.Description,
                    WaitingList = accommodationAvailability.WaitingList,
                    ColorId = accommodationAvailability.Color,
                    ColorName = ProductAvailabilityExtensions.AvailabilityStatusColorNameUser(accommodationAvailability),
                    BookingTypeId = accommodationAvailability.ProductTypeId,
                    AppointmentDuration = accommodationAvailability.OrderItemId.HasValue ? accommodationAvailability.OrderItemId.Value : 0
                };

            });

        });

        return model;
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> AppointmentProductConfigurationCreateOrUpdate(int id, string function)
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        var model = new AppointmentProductConfigurationModel();
        ProductAvailability? accommodationAvailability = null;

        if (function.Equals("New"))
        {
        }
        else if (function.Equals("Update"))
        {
            accommodationAvailability = await _productAvailabilityService.GetProductAvailabilityByIdAsync(id);
        }

        if (accommodationAvailability != null)
        {
            model.Id = accommodationAvailability.Id;
            model.AppointmentAvailabilityStartDate = accommodationAvailability.RelatedDate.ToShortTimeString();
            model.AppointmentAvailabilityEndDate = accommodationAvailability.EndDate.ToShortTimeString();
            model.DayId = _apolloCoreService.GetAppointmentDay(accommodationAvailability.RelatedDate);
            model.Available = accommodationAvailability.Available;
            model.ProductId = accommodationAvailability.ProductId;
            model.ProductCost = accommodationAvailability.ProductCost;
            model.ColorId = accommodationAvailability.Color;
            model.BookingTypeId = accommodationAvailability.ProductTypeId;
            model.AppointmentDuration = accommodationAvailability.OrderItemId.HasValue ? accommodationAvailability.OrderItemId.Value : 0;
        }
        else
        {
            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var productDefaultSettings = _apolloCoreService.GetProductDefaultSettings(CoreSystemHelper.SystemMode.Appointment);
            model.Id = 0;
            model.AppointmentAvailabilityStartDate = productDefaultSettings.AvailabilityStartDate.ToShortTimeString();
            model.AppointmentAvailabilityEndDate = productDefaultSettings.AvailabilityEndDate.ToShortTimeString();
            model.Available = productDefaultSettings.Quantity;
            model.AppointmentDuration = productDefaultSettings.AvailabilityDuration;
            model.ProductId = id;
            model.ProductCost = 0;
            model.ColorId = 17;
            model.DayId = 1;
            model.BookingTypeId = 0;
        }

        model.AvailableProducts.Add(new SelectListItem
        {
            Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentProductConfiguration.SelectProduct"),
            Value = "0"
        });

        foreach (var product in _apolloCoreService.GetAllAssociatedProducts(CoreSystemHelper.SystemMode.Appointment, CoreSystemHelper.RecordType.Configuration, vendorId))
            model.AvailableProducts.Add(new SelectListItem { Text = product.Name, Value = product.Id.ToString() });

        model.AvailableColors.Add(new SelectListItem
        {
            Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentProductConfiguration.SelectColor"),
            Value = "0"
        });
        int colorCount = 0;
        foreach (var color in _reservationAvailabilityService.GetAllAppointmentColors())
        {
            model.AvailableColors.Add(new SelectListItem { Text = color, Value = colorCount.ToString() });
            colorCount++;
        }

        model.AvailableDays.Add(new SelectListItem
        {
            Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentProductConfiguration.SelectDay"),
            Value = "0"
        }); 

        int dayCount = 0;
        foreach (var day in await _apolloCoreService.GetAllAppointmentDaysAsync())
        {
            model.AvailableDays.Add(new SelectListItem { Text = day, Value = dayCount.ToString() });
            dayCount++;
        }

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Manage/CreateOrUpdateProductAppointmentConfiguration.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> AppointmentProductConfigurationCreateOrUpdate(string function, string btnId, AppointmentProductConfigurationModel model)
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        DateTime startDate = DateTime.Parse(model.AppointmentAvailabilityStartDate);
        DateTime endDate = DateTime.Parse(model.AppointmentAvailabilityEndDate);

        if (model.ProductId == 0 || endDate < startDate)
        {
            if (endDate < startDate)
            {
                var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
                var productDefaultSettings = _apolloCoreService.GetProductDefaultSettings(CoreSystemHelper.SystemMode.Appointment);
                model.AppointmentAvailabilityStartDate = productDefaultSettings.AvailabilityStartDate.ToShortTimeString();
                model.AppointmentAvailabilityEndDate = productDefaultSettings.AvailabilityEndDate.ToShortTimeString();
            }

            model.AvailableProducts.Add(new SelectListItem
            {
                Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentProductSettings.SelectProduct"),
                Value = "0"
            });

            foreach (var product in _apolloCoreService.GetAllAssociatedProducts(CoreSystemHelper.SystemMode.Appointment, CoreSystemHelper.RecordType.Configuration, vendorId))
                model.AvailableProducts.Add(new SelectListItem { Text = product.Name, Value = product.Id.ToString() });

            model.AvailableColors.Add(new SelectListItem
            {
                Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentProductConfiguration.SelectColor"),
                Value = "0"
            });
            int colorCount = 0;
            foreach (var color in _reservationAvailabilityService.GetAllAppointmentColors())
            {
                model.AvailableColors.Add(new SelectListItem { Text = color, Value = colorCount.ToString() });
                colorCount++;
            }

            model.AvailableDays.Add(new SelectListItem
            {
                Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.AppointmentProductConfiguration.SelectDay"),
                Value = "0"
            });

            int dayCount = 0;
            foreach (var day in await _apolloCoreService.GetAllAppointmentDaysAsync())
            {
                model.AvailableDays.Add(new SelectListItem { Text = day, Value = dayCount.ToString() });
                dayCount++;
            }

            return View("~/Plugins/SSI.Apollo.Reservation/Views/Manage/CreateOrUpdateProductAppointmentConfiguration.cshtml", model);
        }

        DateTime settingStartDate = _apolloCoreService.GetAppointmentSettingDate(model.DayId);
        DateTime settingEndDate = settingStartDate;
        int hours = startDate.Hour;
        int minutes = startDate.Minute;
        settingStartDate = settingStartDate.AddHours(hours).AddMinutes(minutes);
        hours = endDate.Hour;
        minutes = endDate.Minute;
        settingEndDate = settingEndDate.AddHours(hours).AddMinutes(minutes);

        var accommodationAvailability = await _productAvailabilityService.GetProductAvailabilityByIdAsync(model.Id);
        if (accommodationAvailability != null)
        {
            accommodationAvailability.ProductId = model.ProductId;
            accommodationAvailability.RelatedDate = settingStartDate;
            accommodationAvailability.EndDate = settingEndDate;
            accommodationAvailability.Available = model.Available;
            accommodationAvailability.Remaining = model.Remaining;
            accommodationAvailability.ProductCost = model.ProductCost;
            accommodationAvailability.Status = (int)ProductAvailabilityStatus.Configuration;
            accommodationAvailability.Note = "";
            accommodationAvailability.Description = "";
            accommodationAvailability.WaitingList = "";
            accommodationAvailability.Color = (int)model.ColorId;
            accommodationAvailability.OrderItemId = model.AppointmentDuration;
            accommodationAvailability.ProductTypeId = model.BookingTypeId;

            await _productAvailabilityService.UpdateProductAvailabilityAsync(accommodationAvailability);
        }
        else
        {
            accommodationAvailability = new ProductAvailability();
            accommodationAvailability.ProductId = model.ProductId;
            accommodationAvailability.RelatedDate = settingStartDate;
            accommodationAvailability.EndDate = settingEndDate;
            accommodationAvailability.Available = model.Available;
            accommodationAvailability.Remaining = model.Remaining;
            accommodationAvailability.ProductCost = model.ProductCost;
            accommodationAvailability.Status = (int)ProductAvailabilityStatus.Configuration;
            accommodationAvailability.Note = "";
            accommodationAvailability.Description = "";
            accommodationAvailability.WaitingList = "";
            accommodationAvailability.Color = (int)model.ColorId;
            accommodationAvailability.OrderItemId = model.AppointmentDuration;
            accommodationAvailability.ProductTypeId = model.BookingTypeId;

            await _productAvailabilityService.InsertProductAvailabilityAsync(accommodationAvailability);
        }

        ViewBag.RefreshPage = true;
        ViewBag.btnId = btnId;

        return View("~/Plugins/SSI.Apollo.Reservation/Views/Manage/CreateOrUpdateProductAppointmentConfiguration.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> AppointmentProductConfigurationDelete(int id)
    {
        var accommodationAvailability = await _productAvailabilityService.GetProductAvailabilityByIdAsync(id);
        if (accommodationAvailability != null)
            await _productAvailabilityService.DeleteProductAvailabilityAsync(accommodationAvailability.Id);

        return new NullJsonResult();
    }

    #endregion

    #endregion

}