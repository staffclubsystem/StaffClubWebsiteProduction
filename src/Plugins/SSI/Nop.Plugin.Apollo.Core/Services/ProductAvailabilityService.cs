using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Vendors;
using Nop.Data;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Vendors;

namespace Nop.Plugin.Apollo.Core.Services;

public partial class ProductAvailabilityService : IProductAvailabilityService
{

    #region Fields

    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IDownloadService _downloadService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IProductService _productService;
    protected readonly IProductAttributeParser _productAttributeParser;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly ISettingService _settingService;   
    protected readonly IStoreContext _storeContext;
    protected readonly IVendorService _vendorService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly IRepository<ProductAvailability> _productAvailabilityRepository;
    protected readonly IRepository<ProductOrderMapping> _productOrderMappingRepository;

    #endregion

    #region Ctor

    public ProductAvailabilityService(IDateTimeHelper dateTimeHelper,
        IGenericAttributeService genericAttributeService,
        IDownloadService downloadService,
        ILocalizationService localizationService,
        IProductService productService,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        ISettingService settingService,
        IStoreContext storeContext,
        IVendorService vendorService,
        IApolloCoreService apolloCoreService,
        IProductTypeExtensionsService productTypeExtensionsService,
        IRepository<ProductAvailability> productAvailabilityRepository,
        IRepository<ProductOrderMapping> productOrderMappingRepository)
    {
        _dateTimeHelper = dateTimeHelper;
        _genericAttributeService = genericAttributeService;
        _productService = productService;
        _downloadService = downloadService;
        _localizationService = localizationService;
        _productAttributeParser = productAttributeParser;
        _productAttributeService = productAttributeService;
        _settingService = settingService;
        _storeContext = storeContext;
        _vendorService = vendorService;
        _apolloCoreService = apolloCoreService;
        _productTypeExtensionsService = productTypeExtensionsService;
        _productAvailabilityRepository = productAvailabilityRepository;
        _productOrderMappingRepository = productOrderMappingRepository;
    }

    #endregion

    #region Utilities

    protected List<ProductAvailability> GetAllAccommodationAvailabilities(int id)
    {
        var accommodationAvailabilities = from aa in _productAvailabilityRepository.Table
                                          where aa.ProductId == id &&
                                                !aa.IsDeleted
                                          select aa;

        return accommodationAvailabilities.ToList();
    }

    public virtual ProductAvailability? GetNextProductAvailability(int productId, DateTime? dateFrom)
    {
        if (dateFrom.HasValue)
        {
            dateFrom = dateFrom.Value.Date;
            var accommodationAvailabilities = from aa in _productAvailabilityRepository.Table
                                              where aa.RelatedDate >= dateFrom &&
                                                    aa.Status == 3 && // Available      
                                                    aa.ProductId == productId &&
                                                    !aa.IsDeleted
                                              orderby aa.RelatedDate
                                              select aa;

            if (accommodationAvailabilities != null && accommodationAvailabilities.Count() > 0)
                return accommodationAvailabilities.First();
        }

        return null;
    }

    public DateTime? GetNextAppointmentAvailabilityDate(int productId, DateTime? dateFrom)
    {

        DateTime? findDate = null;

        // Get all weekly configurations and if there are any do not search for daily configurations
        var configurationDateStart = _apolloCoreService.GetAppointmentSettingDate(0);
        var configurationDateEnd = _apolloCoreService.GetAppointmentSettingDate(7);
        var configurationsWeekly = GetAllAppointmentAvailabilitiesForProduct(productId, configurationDateStart, configurationDateEnd);

        if (configurationsWeekly != null && configurationsWeekly.Count > 0 && dateFrom.HasValue)
        {

            int dayOfWeek = 0;
            if (dateFrom.HasValue)
                dayOfWeek = (int)dateFrom.Value.DayOfWeek;

            bool firstLoop = true;
            int addDays = 0;
            // Fill Closed Days if no setting
            for (var count = dayOfWeek; count < 7; count++)
            {
                var checkDate = _apolloCoreService.GetAppointmentSettingDate(count);
                var item = configurationsWeekly.Where(x => x.RelatedDate.Date == checkDate.Date);
                if (item.Count() != 0)
                {
                    findDate = dateFrom.Value.AddDays(addDays);
                    break;
                }
                else if (count == 6 && firstLoop)
                {
                    count = -1;
                    firstLoop = false;
                }
                addDays++;
            }

        }

        if (findDate.HasValue)
            return findDate.Value;
        else
            return findDate;
    }

    public virtual int GetTotalNumberOfDaysRental(int productId, DateTime relatedDate, int maxDays, out decimal totalPrice)
    {
        int numberOfDays = 0;
        totalPrice = 0;
        DateTime rentalMaxDays = relatedDate.Date.AddDays(maxDays);

        var accommodationAvailabilities = (from aa in _productAvailabilityRepository.Table
                                           where aa.ProductId == productId &&
                                                 aa.RelatedDate.Date >= relatedDate.Date &&
                                                 aa.EndDate.Date <= rentalMaxDays &&
                                                 (aa.Status == 3 || aa.Status == 5) && aa.Remaining > 0 // Status = Available or Low Availability
                                           orderby aa.RelatedDate
                                           select aa);

        if (accommodationAvailabilities != null)
        {
            while (true)
            {
                var selectDate = relatedDate.Date;
                foreach (var record in accommodationAvailabilities)
                {
                    int span = Convert.ToInt32((record.EndDate.Date - record.RelatedDate.Date).TotalDays) + 1;
                    var nextDate = record.EndDate.AddDays(span);
                    if (selectDate != record.RelatedDate.Date || numberOfDays >= maxDays)
                        break;

                    totalPrice += record.ProductCost;
                    numberOfDays += span;
                    selectDate = nextDate;
                }

                return numberOfDays;
            }
        }

        return numberOfDays;
    }

    public List<ProductAvailability> GetAllAppointmentAvailabilitiesForProduct(int productId, DateTime dateFrom, DateTime dateTo)
    {
        var query = from aa in _productAvailabilityRepository.Table
                    where (aa.ProductId == productId) &&
                    (aa.RelatedDate >= dateFrom) &&
                    (aa.EndDate <= dateTo) &&
                    !aa.IsDeleted
                    orderby aa.RelatedDate ascending
                    select aa;

        return query.ToList();
    }

    public List<ProductAvailability> GetAllAccommodationAvailabilitiesByProduct(int productId, DateTime? dateFrom, DateTime? dateTo)
    {
        if (dateFrom != null)
            dateFrom = dateFrom.Value.Date;

        int configStatus = (int)ProductAvailabilityStatus.Configuration;

        var query = from aa in _productAvailabilityRepository.Table
                    where ((dateTo == null && dateFrom == aa.RelatedDate.Date) ||
                            (dateFrom == null || aa.RelatedDate >= dateFrom) && (dateTo == null || aa.EndDate <= dateTo)) &&
                          aa.ProductId == productId &&
                          aa.Status != configStatus &&
                          !aa.IsDeleted
                    orderby aa.ProductId
                    select aa;

        return query.ToList();
    }

    public List<ProductAvailability> GetAllAccommodationAvailabilitiesForConfigurationByProduct(int productId, DateTime? date)
    {
        int configStatus = (int)ProductAvailabilityStatus.Configuration;

        var findDate = DateTime.Now;
        if (date.HasValue)
            findDate = date.Value.Date;

        var query = from aa in _productAvailabilityRepository.Table
                    where (date == null || aa.RelatedDate.Date == findDate) &&
                          aa.ProductId == productId &&
                          aa.Status == configStatus &&
                          !aa.IsDeleted
                    orderby aa.RelatedDate ascending
                    select aa;

        return query.ToList();
    }

    /// <summary>
    /// Gets an accommodation availability from shopping cart order mapping
    /// </summary>
    /// <param name="Id">The order identifier</param>
    /// <returns>Id</returns>
    public virtual int GetProductAvailabilityIdFromOrderMappingByShoppingCartId(int shoppingCartItemId)
    {
        if (shoppingCartItemId == 0)
            return 0;

        var query = (from om in _productOrderMappingRepository.Table
                     join aa in _productAvailabilityRepository.Table
                     on om.ProductAvailabilityId equals aa.Id
                     where om.ShoppingCartItemId == shoppingCartItemId
                     orderby aa.RelatedDate ascending
                     select om).FirstOrDefault();

        if (query != null)
            return query.ProductAvailabilityId;
        else
            return 0;
    }

    public List<ProductAvailability> GetAllAppointmentEventAvailabilities(int? productId, DateTime? relatedDate, ProductAvailabilityStatus? status)
    {
        if (relatedDate.HasValue)
            relatedDate = relatedDate.Value.Date;

        var accommodationAvailabilities = from aa in _productAvailabilityRepository.Table
                                          where (!productId.HasValue || aa.ProductId == productId.Value) &&
                                                (!relatedDate.HasValue || aa.RelatedDate.Date == relatedDate) &&
                                                (!status.HasValue || aa.Status == (int)status.Value) &&
                                                !aa.IsDeleted
                                          orderby aa.ProductId, aa.RelatedDate
                                          select aa;

        return accommodationAvailabilities.ToList();
    }

    public async Task<(List<ProductAvailability>, DateTime? startDate, DateTime? endDate, int step, string color)> GetAllAppointmentAvailabilityOptionsForProductAsync(int productId, DateTime date)
    {
        DateTime? startDate = null;
        DateTime? endDate = null;
        var step = 0;
        var color = "Green";

        int hours = 0, minutes = 0;
        bool useWeeklyConfigurations = false;

        DateTime? closedStart = null;
        DateTime? closedEnd = null;

        var localDateTime = await _dateTimeHelper.ConvertToUserTimeAsync(DateTime.Now);

        var configurations = new List<ProductAvailability>();
        var configurationsWeekly = new List<ProductAvailability>();
        var result = new List<ProductAvailability>();
        var records = new List<ProductAvailability>();

        // define search variables and setup defaults

        if (productId != 0)
        {
            var product = await _productService.GetProductByIdAsync(productId);
            if (product != null)
            {
                Vendor? vendor = null;
                if (product.VendorId != 0)
                    vendor = await _vendorService.GetVendorByIdAsync(product.VendorId);

                if (_apolloCoreService.IsAppointment(product) ||
                    _apolloCoreService.IsOptionBooking(product))
                {
                    var productDefaultSettings = _apolloCoreService.GetProductDefaultSettings(CoreSystemHelper.SystemMode.Appointment);

                    var settingStartDate = productDefaultSettings.AvailabilityStartDate;
                    var settingEndDate = productDefaultSettings.AvailabilityEndDate;
                    int settingStep = productDefaultSettings.AvailabilityDuration;
                    int settingQuantity = productDefaultSettings.Quantity;

                    decimal settingProductCost = await _apolloCoreService.GetProductPrimaryStoreCurrencyPriceAsync(product);

                    // Get all weekly configurations and if there are any do not search for daily configurations
                    var configurationDateStart = _apolloCoreService.GetAppointmentSettingDate(0);
                    var configurationDateEnd = _apolloCoreService.GetAppointmentSettingDate(7);
                    configurationsWeekly = GetAllAppointmentAvailabilitiesForProduct(productId, configurationDateStart, configurationDateEnd);

                    if (configurationsWeekly != null && configurationsWeekly.Count > 0)
                    {
                        useWeeklyConfigurations = true;

                        // Fill Closed Days if no setting
                        for (var count = 0; count < 7; count++)
                        {
                            var checkDate = _apolloCoreService.GetAppointmentSettingDate(count);
                            var item = configurationsWeekly.Where(x => x.RelatedDate.Date == checkDate.Date);
                            if (item.Count() == 0)
                            {
                                var aa = new ProductAvailability();
                                aa.RelatedDate = checkDate;
                                aa.EndDate = checkDate;
                                aa.Available = 0;
                                aa.Remaining = 0;
                                aa.ProductCost = 0;
                                aa.Status = (int)ProductAvailabilityStatus.Closed;
                                configurationsWeekly.Add(aa);
                            }
                        }
                    }

                    if (useWeeklyConfigurations)
                    {
                        DayOfWeek selected = date.DayOfWeek;
                        var configurationDate = _apolloCoreService.GetAppointmentSettingDate((int)selected);

                        configurations = GetAllAccommodationAvailabilitiesForConfigurationByProduct(productId, configurationDate);
                    }
                    else
                    {
                        if (configurations.Count == 0)
                        {
                            configurations = GetAllAccommodationAvailabilitiesForConfigurationByProduct(productId, date);
                            useWeeklyConfigurations = false;
                        }

                        if (configurations.Count == 0)
                        {

                            // Check for product default settings and create an availability to override default 

                            var productTypeExtensions = _productTypeExtensionsService.GetProductTypeExtensionListByProductId(productId, CoreSystemHelper.RecordType.Setting);
                            if (productTypeExtensions.Count != 0)
                            {
                                foreach (var productTypeExtension in productTypeExtensions)
                                {
                                    var aa = new ProductAvailability();

                                    if (productTypeExtension != null)
                                    {
                                        aa.RelatedDate = productTypeExtension.AvailabilityStartDate;
                                        aa.EndDate = productTypeExtension.AvailabilityEndDate;
                                        aa.Available = productTypeExtension.Quantity;
                                        aa.Remaining = productTypeExtension.Quantity;
                                        aa.ProductCost = settingProductCost;
                                        aa.OrderItemId = productTypeExtension.AvailabilityDuration;
                                        aa.Color = (int)ProductAvailabilityColor.OrangeRed;
                                        configurations.Add(aa);
                                    }
                                }
                            }
                            else
                            {
                                var aa = new ProductAvailability();

                                aa.RelatedDate = settingStartDate;
                                aa.EndDate = settingEndDate;
                                aa.Available = settingQuantity;
                                aa.Remaining = settingQuantity;
                                aa.ProductCost = settingProductCost;
                                aa.OrderItemId = settingStep;
                                aa.Color = (int)ProductAvailabilityColor.OrangeRed;

                                configurations.Add(aa);
                            }

                        }
                    }

                    foreach (var aac in configurations)
                    {
                        if (aac.Status != (int)ProductAvailabilityStatus.Closed)
                        {
                            settingStartDate = aac.RelatedDate;
                            settingEndDate = aac.EndDate;
                            if (aac.OrderItemId == null || aac.OrderItemId == 0)
                                aac.OrderItemId = settingStep;

                            hours = settingStartDate.Hour;
                            minutes = settingStartDate.Minute;
                            settingStartDate = date.AddHours(hours).AddMinutes(minutes);
                            hours = settingEndDate.Hour;
                            minutes = settingEndDate.Minute;
                            settingEndDate = date.AddHours(hours).AddMinutes(minutes);
                            settingStep = 15;

                            if (aac.OrderItemId.HasValue)
                                settingStep = aac.OrderItemId.Value; // OrderItemId used for slot duration or use the system default

                            records = GetAllAccommodationAvailabilitiesByProduct(productId, settingStartDate, settingEndDate);

                            // Check for daily closures
                            foreach (var aa in records)
                            {
                                if ((ProductAvailabilityStatus)aa.Status == ProductAvailabilityStatus.LowAvailability)
                                {
                                    closedStart = aa.RelatedDate;
                                    closedEnd = aa.EndDate;
                                }
                            }

                            DateTime searchDate = settingStartDate;
                            while (searchDate < settingEndDate)
                            {
                                if (searchDate > localDateTime)
                                {

                                    var item = records.Where(x => x.RelatedDate == searchDate);
                                    if (item.Count() == 0)
                                    {
                                        // Generate Item
                                        var newItem = new ProductAvailability();
                                        newItem.Status = (int)ProductAvailabilityStatus.Available;
                                        newItem.ProductId = productId;
                                        newItem.RelatedDate = searchDate;
                                        newItem.EndDate = searchDate.AddMinutes(settingStep);
                                        newItem.ProductCost = await _apolloCoreService.GetProductPrimaryStoreCurrencyPriceAsync(productId, aac.ProductCost);
                                        newItem.Available = aac.Available;
                                        newItem.Remaining = aac.Available; // When creating Remaining is not set from template
                                        newItem.OrderItemId = null;
                                        newItem.Note = aac.Note;
                                        newItem.Description = aac.Description;
                                        newItem.WaitingList = aac.WaitingList;
                                        newItem.Color = aac.Color;
                                        newItem.ProductTypeId = aac.ProductTypeId;

                                        result.Add(newItem);
                                    }
                                    else
                                    {
                                        var newItem = item.FirstOrDefault();
                                        if (newItem != null && newItem.Status == (int)ProductAvailabilityStatus.Available)
                                            result.Add(newItem);
                                    }
                                }

                                if (closedStart.HasValue)
                                {
                                    searchDate = searchDate.AddMinutes(settingStep);
                                    while (searchDate >= closedStart && searchDate < closedEnd)
                                        searchDate = searchDate.AddMinutes(settingStep);
                                }
                                else
                                    searchDate = searchDate.AddMinutes(settingStep);

                            }
                        }
                    }
                }
                if (_apolloCoreService.IsGeneralEvent(product))
                {
                    var productDefaultSettings = _apolloCoreService.GetProductDefaultSettings(CoreSystemHelper.SystemMode.GeneralEvent);

                    var settingStartDate = productDefaultSettings.AvailabilityStartDate;
                    var settingEndDate = productDefaultSettings.AvailabilityEndDate;
                    int settingStep = productDefaultSettings.AvailabilityDuration;
                    int settingQuantity = productDefaultSettings.Quantity;

                    decimal settingProductCost = await _apolloCoreService.GetProductPrimaryStoreCurrencyPriceAsync(product);

                    // Get all weekly configurations and if there are any do not search for daily configurations
                    var configurationDateStart = _apolloCoreService.GetAppointmentSettingDate(0);
                    var configurationDateEnd = _apolloCoreService.GetAppointmentSettingDate(7);

                    if (configurations.Count == 0)
                    {
                        configurations = GetAllAccommodationAvailabilitiesForConfigurationByProduct(productId, date);
                        useWeeklyConfigurations = false;
                    }

                    if (configurations.Count == 0)
                    {

                        // Check for product default settings and create an availability to override default 

                        var productTypeExtensions = _productTypeExtensionsService.GetProductTypeExtensionListByProductId(productId, CoreSystemHelper.RecordType.Setting);
                        if (productTypeExtensions.Count != 0)
                        {
                            foreach (var productTypeExtension in productTypeExtensions)
                            {
                                var aa = new ProductAvailability();

                                if (productTypeExtension != null)
                                {
                                    aa.RelatedDate = productTypeExtension.AvailabilityStartDate;
                                    aa.EndDate = productTypeExtension.AvailabilityEndDate;
                                    aa.Available = productTypeExtension.Quantity;
                                    aa.Remaining = productTypeExtension.Quantity;
                                    aa.ProductCost = settingProductCost;
                                    aa.OrderItemId = productTypeExtension.AvailabilityDuration;
                                    aa.Color = (int)ProductAvailabilityColor.OrangeRed;
                                    configurations.Add(aa);
                                }
                            }
                        }
                        else
                        {
                            var aa = new ProductAvailability();

                            aa.RelatedDate = settingStartDate;
                            aa.EndDate = settingEndDate;
                            aa.Available = settingQuantity;
                            aa.Remaining = settingQuantity;
                            aa.ProductCost = settingProductCost;
                            aa.OrderItemId = settingStep;
                            aa.Color = (int)ProductAvailabilityColor.OrangeRed;

                            configurations.Add(aa);
                        }

                    }

                    foreach (var aac in configurations)
                    {
                        if (aac.Status != (int)ProductAvailabilityStatus.Closed)
                        {
                            settingStartDate = aac.RelatedDate;
                            settingEndDate = aac.EndDate;
                            if (aac.OrderItemId == null || aac.OrderItemId == 0)
                                aac.OrderItemId = settingStep;

                            hours = settingStartDate.Hour;
                            minutes = settingStartDate.Minute;
                            settingStartDate = date.AddHours(hours).AddMinutes(minutes);
                            hours = settingEndDate.Hour;
                            minutes = settingEndDate.Minute;
                            settingEndDate = date.AddHours(hours).AddMinutes(minutes);
                            settingStep = 15;

                            if (aac.OrderItemId.HasValue)
                                settingStep = aac.OrderItemId.Value; // OrderItemId used for slot duration or use the system default

                            records = GetAllAccommodationAvailabilitiesByProduct(productId, settingStartDate, settingEndDate);

                            // Check for daily closures
                            foreach (var aa in records)
                            {
                                if ((ProductAvailabilityStatus)aa.Status == ProductAvailabilityStatus.LowAvailability)
                                {
                                    closedStart = aa.RelatedDate;
                                    closedEnd = aa.EndDate;
                                }
                            }

                            DateTime searchDate = settingStartDate;
                            while (searchDate < settingEndDate)
                            {
                                if (searchDate > localDateTime)
                                {

                                    var item = records.Where(x => x.RelatedDate == searchDate);
                                    if (item.Count() == 0)
                                    {
                                        // Generate Item
                                        var newItem = new ProductAvailability();
                                        newItem.Status = (int)ProductAvailabilityStatus.Available;
                                        newItem.ProductId = productId;
                                        newItem.RelatedDate = searchDate;
                                        newItem.EndDate = searchDate.AddMinutes(settingStep);
                                        newItem.ProductCost = await _apolloCoreService.GetProductPrimaryStoreCurrencyPriceAsync(productId, aac.ProductCost);
                                        newItem.Available = aac.Available;
                                        newItem.Remaining = aac.Available; // When creating Remaining is not set from template
                                        newItem.OrderItemId = null;
                                        newItem.Note = aac.Note;
                                        newItem.Description = aac.Description;
                                        newItem.WaitingList = aac.WaitingList;
                                        newItem.Color = aac.Color;
                                        newItem.ProductTypeId = aac.ProductTypeId;

                                        result.Add(newItem);
                                    }
                                    else
                                    {
                                        var newItem = item.FirstOrDefault();
                                        if (newItem != null && newItem.Status == (int)ProductAvailabilityStatus.Available)
                                            result.Add(newItem);
                                    }
                                }

                                if (closedStart.HasValue)
                                {
                                    searchDate = searchDate.AddMinutes(settingStep);
                                    while (searchDate >= closedStart && searchDate < closedEnd)
                                        searchDate = searchDate.AddMinutes(settingStep);
                                }
                                else
                                    searchDate = searchDate.AddMinutes(settingStep);

                            }
                        }
                    }
                }
                else if (_apolloCoreService.IsAppointmentEvent(product))
                {
                    result = GetAllAppointmentEventAvailabilities(product.Id, date, ProductAvailabilityStatus.Available);
                }
            }
        }

        if (result.Count != 0)
        {
            startDate = result.First().RelatedDate;
            endDate = result.Last().EndDate;
            color = ProductAvailabilityExtensions.AvailabilityStatusColorNameUser(result.First());
            var value = result.First().OrderItemId;
            if (value.HasValue)
                step = value.Value;

            return (result.ToList(), startDate.Value, endDate.Value, step, color);
        }

        return (result.ToList(), null, null, 0, color);
    }

    public ProductAvailability? GetProductAvailabilityByDate(int productId, DateTime relatedDate, DateTime endDate, out bool isException)
    {
        try
        {
            var query = from aa in _productAvailabilityRepository.Table
                        where aa.ProductId == productId &&
                              aa.RelatedDate.Date == relatedDate.Date &&
                              aa.EndDate.Date == endDate.Date
                        select aa;

            isException = false;

            if (query.Count() == 0)
                return null;
            else if (query.Count() == 01)
            {
                return query.FirstOrDefault();
            }
            else
            {
                isException = true;
                return null;
            }
        }
        catch (Exception exc)
        {
            var error = exc;
            isException = true;
            return null;
        }
    }

    public ProductAvailability? GetProductAvailabilityByDateTime(int productId, DateTime relatedDate, DateTime endDate, out bool isException)
    {
        try
        {
            var query = from aa in _productAvailabilityRepository.Table
                        where aa.ProductId == productId &&
                              aa.RelatedDate == relatedDate &&
                              aa.EndDate == endDate
                        select aa;

            isException = false;

            if (query.Count() == 0)
                return null;
            else if (query.Count() == 01)
            {
                return query.FirstOrDefault();
            }
            else
            {
                isException = true;
                return null;
            }
        }
        catch (Exception exc)
        {
            var error = exc;
            isException = true;
            return null;
        }
    }

    public List<ProductAvailability> GetAllFutureAppointmentClosedDates(int? productId)
    {
        var closedList = new List<ProductAvailability>();
        DateTime lastDate = DateTime.Now;

        var query = from aa in _productAvailabilityRepository.Table
                    where (!productId.HasValue || aa.ProductId == productId.Value) &&
                          (aa.RelatedDate >= DateTime.Now) &&
                          !aa.IsDeleted
                    orderby aa.ProductId, aa.RelatedDate
                    select aa;

        var accommodationAvailabilities = query.ToList();

        var today = DateTime.Now.Date;
        if (accommodationAvailabilities != null && accommodationAvailabilities.Count() > 0)
            lastDate = accommodationAvailabilities.Last().RelatedDate.Date;

        var forwardDate = today.AddDays(60);
        if (forwardDate < lastDate)
            forwardDate = lastDate;

        for (var day = today; day <= forwardDate; day = day.AddDays(1))
        {
            ProductAvailability? findDay = null;
            if (accommodationAvailabilities != null)
                findDay = accommodationAvailabilities.Where(x => x.RelatedDate.Date == day.Date).FirstOrDefault();

            if (findDay == null || findDay.Status == (int)ProductAvailabilityStatus.Closed)
            {
                var aa = new ProductAvailability();
                aa.RelatedDate = day;
                aa.EndDate = day.AddHours(1);
                aa.Status = (int)ProductAvailabilityStatus.Closed;
                closedList.Add(aa);
            }
        }

        return closedList;

    }

    public virtual async Task<bool> UseProductRentalConfigurationAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            if (product.RentalPriceLength != 9999)
                return true;
        }

        return false;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets an Accommodation Availability
    /// </summary>
    /// <param name="Id">The order identifier</param>
    /// <returns>Order</returns>
    public async Task<ProductAvailability> GetProductAvailabilityByIdAsync(int id)
    {
        return await _productAvailabilityRepository.GetByIdAsync(id);
    }

    /// <summary>
    /// Gets all Accommodation Availabilities for productId, relatedDate and status 
    /// </summary>
    /// <param name="productId">The product identifier</param>
    /// <param name="relatedDate">The related date</param>
    /// <param name="status">The status</param>
    /// <returns>List of Accommodation Availabilities</returns>
    public List<ProductAvailability> GetAllAccommodationAvailabilities(int? productId, DateTime? relatedDate,
        ProductAvailabilityStatus? status)
    {
        if (relatedDate.HasValue)
            relatedDate = relatedDate.Value.Date;

        var accommodationAvailabilities = from aa in _productAvailabilityRepository.Table
                                          where (!productId.HasValue || aa.ProductId == productId.Value) &&
                                                (!relatedDate.HasValue || aa.RelatedDate == relatedDate.Value) &&
                                                (!status.HasValue || aa.Status == (int)status.Value) &&
                                                !aa.IsDeleted
                                          orderby aa.ProductId, aa.RelatedDate
                                          select aa;

        return accommodationAvailabilities.ToList();
    }

    /// <summary>
    /// Gets all Accommodation Availabilities for productId and relatedDate range
    /// </summary>
    /// <param name="productId">The product identifier</param>
    /// <param name="dateFrom">The start date</param>
    /// <param name="dateTo">The end date</param>
    /// <returns>List of Accommodation Availabilities</returns>
    public virtual List<ProductAvailability> GetAllAccommodationAvailabilitiesForProduct(int productId, DateTime dateFrom, DateTime dateTo)
    {
        var query = from aa in _productAvailabilityRepository.Table
                    where (aa.ProductId == productId) &&
                    (aa.RelatedDate >= dateFrom) &&
                    (aa.EndDate <= dateTo) && !aa.IsDeleted
                    orderby aa.RelatedDate ascending
                    select aa;

        return query.ToList();
    }


    /// <summary>
    /// Inserts the productAvailability
    /// </summary>
    /// <param name="productAvailability">productAvailability</param>
    public async Task<ProductAvailability> InsertProductAvailabilityAsync(ProductAvailability productAvailability)
    {
        ArgumentNullException.ThrowIfNull(productAvailability);

        await _productAvailabilityRepository.InsertAsync(productAvailability);

        return productAvailability;
    }

    /// <summary>
    /// Inserts the productAvailability
    /// </summary>
    /// <param name="productId">The productId</param>
    public async Task<ProductAvailability> InsertProductAvailabilityAsync(int productId,
        DateTime relatedDate, DateTime endDate, ProductAvailabilityStatus status,
        decimal productCost, string note, int available, int remaining, ProductAvailabilityColor color,
        string description = "", string waitingList = "", int bookingType = 0)
    {
        var productAvailability = new ProductAvailability();

        productAvailability.ProductId = productId;
        productAvailability.RelatedDate = relatedDate;
        productAvailability.EndDate = endDate;
        productAvailability.ProductCost = productCost;
        productAvailability.Status = (int)status;
        productAvailability.Note = note;
        productAvailability.Available = available;
        productAvailability.Remaining = remaining;
        productAvailability.Description = description;
        productAvailability.WaitingList = waitingList;
        productAvailability.Color = (int)color;
        productAvailability.OrderItemId = null;
        productAvailability.ProductTypeId = bookingType;

        await _productAvailabilityRepository.InsertAsync(productAvailability);

        return productAvailability;
    }

    /// <summary>
    /// Updates the productAvailability
    /// </summary>
    /// <param name="productAvailability">The productAvailability</param>
    public async Task UpdateProductAvailabilityAsync(ProductAvailability productAvailability)
    {
        ArgumentNullException.ThrowIfNull(productAvailability);

        await _productAvailabilityRepository.UpdateAsync(productAvailability);
    }

    /// <summary>
    /// Deletes an productAvailability
    /// </summary>
    /// <param name="productAvailability">The productAvailability</param>
    public async Task DeleteProductAvailabilityAsync(ProductAvailability productAvailability)
    {
        ArgumentNullException.ThrowIfNull(productAvailability);

        await _productAvailabilityRepository.DeleteAsync(productAvailability);
    }

    public async Task DeleteProductAvailabilityAsync(int id)
    {
        var productAvailability = await _productAvailabilityRepository.GetByIdAsync(id);

        ArgumentNullException.ThrowIfNull(productAvailability);

        await _productAvailabilityRepository.DeleteAsync(productAvailability);
    }

    public async Task DeleteAllProductAvailabilityByProductIdAsync(int productId)
    {
        foreach (var record in GetAllAccommodationAvailabilities(productId))
            await DeleteProductAvailabilityAsync(record.Id);
    }

    #endregion

    #region Price Routines

    public int GetAppointmentProductOptionsPrice(int productId, DateTime relatedDate, DateTime endDate, out decimal totalPrice)
    {
        int numberOfNights = 0;
        totalPrice = 0;

        var accommodationAvailabilities = (from aa in _productAvailabilityRepository.Table
                                           where aa.ProductId == productId &&
                                                 aa.RelatedDate.Date >= relatedDate.Date &&
                                                 aa.EndDate.Date <= endDate &&
                                                 (aa.Status == 3 || aa.Status == 5) && aa.Remaining > 0 // Status = Available or Low Availability
                                           orderby aa.RelatedDate
                                           select aa);

        if (accommodationAvailabilities != null)
        {
            foreach (var record in accommodationAvailabilities)
            {
                totalPrice += record.ProductCost;
                numberOfNights++;
            }
        }

        return numberOfNights;
    }

    #endregion

    #region Product Attributes

    /// <summary>
    /// Gets product attributes accommodation dates from XML format 
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="form">Form</param>
    /// <param name="errors">Errors</param>
    /// <returns>Attributes in XML format</returns>
    public async virtual Task<(DateTime? startDate, DateTime? endDate)> GetProductAttributeAccommodationDatesAsync(Product product, IFormCollection form, List<string> errors)
    {
        DateTime? selectedStartDate = null;
        DateTime? selectedEndDate = null;

        var attributesXml = string.Empty;
        var productAttributes = await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id);
        foreach (var attribute in productAttributes)
        {
            var productAttribute = await _productAttributeService.GetProductAttributeByIdAsync(attribute.ProductAttributeId);
            if (productAttribute != null && productAttribute.Name == "Booking Start Date")
            {
                var controlId = $"{NopCatalogDefaults.ProductAttributePrefix}{attribute.Id}";
                switch (attribute.AttributeControlType)
                {
                    case AttributeControlType.Datepicker:
                        {
                            var day = form[controlId + "_day"];
                            var month = form[controlId + "_month"];
                            var year = form[controlId + "_year"];

                            try
                            {
                                if (int.TryParse(year, out var parsedYear) &&
                                    int.TryParse(month, out var parsedMonth) &&
                                    int.TryParse(day, out var parsedDay))
                                {
                                    selectedStartDate = new DateTime(parsedYear, parsedMonth, parsedDay);
                                }
                            }
                            catch
                            {
                            }
                        }
                        break;
                    default:
                        break;
                }
            }

            if (productAttribute != null && productAttribute.Name == "Booking End Date")
            {
                var controlId = $"{NopCatalogDefaults.ProductAttributePrefix}{attribute.Id}";
                switch (attribute.AttributeControlType)
                {
                    case AttributeControlType.Datepicker:
                        {
                            var day = form[controlId + "_day"];
                            var month = form[controlId + "_month"];
                            var year = form[controlId + "_year"];

                            try
                            {
                                if (int.TryParse(year, out var parsedYear) &&
                                    int.TryParse(month, out var parsedMonth) &&
                                    int.TryParse(day, out var parsedDay))
                                {
                                    selectedEndDate = new DateTime(parsedYear, parsedMonth, parsedDay);
                                }
                            }
                            catch
                            {
                            }
                        }
                        break;
                    default:
                        break;
                }
            }
        }

        return (selectedStartDate, selectedEndDate);
    }

    /// <summary>
    /// Gets appointment details
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="form">Form</param>      
    /// <returns>Start date, time index and price</returns>
    public async Task<(DateTime? startDate, int timeIndex, decimal price)> ParseAppointmentDetails1(Product product, IFormCollection form)
    {
        int timeIndex = -1;
        var date = DateTime.Now;
        decimal price = 0;

        var startDate1ControlId = $"appointment_date1_{product.Id}";
        var time1ControlId = $"appointment_time1_{product.Id}";
        var price1ControlId = $"appointment_price1_{product.Id}";
        var ctrlStartDate = form[startDate1ControlId];
        var ctrlTime = form[time1ControlId];
        var ctrlPrice = form[price1ControlId];

        if (!string.IsNullOrEmpty(ctrlStartDate) && !ctrlStartDate.Contains("day/month/year") && !ctrlStartDate.Contains("month/day/year"))
        {
            try
            {
                string datePickerFormat = await _apolloCoreService.GetLocalisedDisplayShortDateFormatAsync();
                if (!DateTime.TryParseExact(ctrlStartDate, datePickerFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                {
                    return (null, timeIndex, price);
                }
            }
            catch
            {
                return (null, timeIndex, price);
            }

            try
            {
                if (!int.TryParse(ctrlTime, out timeIndex))
                    timeIndex = -1;
                if (!decimal.TryParse(ctrlPrice, out price))
                    price = 0;
            }
            catch
            {
            }

            return (date, timeIndex, price);
        }

        return (null, -1, 0);
    }

    /// <summary>
    /// Gets appointment details
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="optionProduct">Option Product</param>
    /// <param name="form">Form</param>
    /// <returns>Start date, time index and price</returns>
    public async Task<(DateTime? startDate, int timeIndex, decimal price, DateTime? optionDate, int optionTimeIndex, decimal optionPrice)> ParseAppointmentDetails2(Product product,
        Product optionProduct, IFormCollection form)
    {
        DateTime? appointmentStartDate = null;
        DateTime? appointmentEndDate = null;
        DateTime? appointmentSearchDate = null;
        int timeIndex = -1;
        int optionTimeIndex = -1;
        var date = DateTime.Now;
        decimal price = 0;
        decimal optionPrice = 0;

        var startDate2ControlId = $"appointment_date2_{optionProduct.Id}";
        var time2ControlId = $"appointment_time2_{optionProduct.Id}";
        var price2ControlId = $"appointment_price2_{optionProduct.Id}";
        var ctrlStartDate2 = form[startDate2ControlId];
        var ctrlTime2 = form[time2ControlId];
        var ctrlPrice2 = form[price2ControlId];

        var availabilities = new List<ProductAvailability>();
        (appointmentStartDate, timeIndex, price) = await ParseAppointmentDetails1(product, form);

        if (appointmentStartDate.HasValue)
        {
            appointmentSearchDate = appointmentStartDate.Value.Date;
            (availabilities, appointmentStartDate, appointmentEndDate, _, _) =
                await GetAllAppointmentAvailabilityOptionsForProductAsync(product.Id, appointmentSearchDate.Value);
        }

        if (availabilities.Any())
        {
            if (!string.IsNullOrEmpty(ctrlStartDate2) && !ctrlStartDate2.Contains("day/month/year") && !ctrlStartDate2.Contains("month/day/year"))
            {
                try
                {
                    string datePickerFormat = await _apolloCoreService.GetLocalisedDisplayShortDateFormatAsync();
                    if (!DateTime.TryParseExact(ctrlStartDate2, datePickerFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
                    {
                        return (appointmentStartDate, timeIndex, price, null, optionTimeIndex, optionPrice);
                    }
                }
                catch
                {
                    return (appointmentStartDate, timeIndex, price, null, optionTimeIndex, optionPrice);
                }

                if (appointmentStartDate.HasValue && date < appointmentStartDate.Value.Date)
                {
                    return (appointmentStartDate, timeIndex, price, null, -1, 0);
                }
                else
                {
                    try
                    {
                        if (!int.TryParse(ctrlTime2, out optionTimeIndex))
                            optionTimeIndex = -1;
                        if (!decimal.TryParse(ctrlPrice2, out optionPrice))
                            optionPrice = 0;
                    }
                    catch
                    {
                    }

                    return (appointmentStartDate, timeIndex, price, date, optionTimeIndex, optionPrice);
                }
            }
        }

        return (appointmentStartDate, timeIndex, price, null, -1, 0);
    }

    /// <summary>
    /// Gets the override quantity from weight
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="form">Form</param>
    /// <param name="attributeXml">attributes</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the attributes in XML format
    /// </returns>
    public virtual async Task<int> GetAttributeQuantityOverrideAsync(Product product, IFormCollection form, string attributeXml)
    {

        // calculating weight adjustment
        var attributeValues = await _productAttributeParser.ParseProductAttributeValuesAsync(attributeXml);
        var totalWeight = product.BasepriceAmount;

        foreach (var attributeValue in attributeValues)
        {
            switch (attributeValue.AttributeValueType)
            {
                case AttributeValueType.Simple:
                    //simple attribute
                    totalWeight += attributeValue.WeightAdjustment;
                    break;
                case AttributeValueType.AssociatedToProduct:
                    //bundled product
                    var associatedProduct = await _productService.GetProductByIdAsync(attributeValue.AssociatedProductId);
                    if (associatedProduct != null)
                        totalWeight += associatedProduct.BasepriceAmount * attributeValue.Quantity;
                    break;
            }
        }

        return (int)totalWeight;

    }

    /// <summary>
    /// Gets product attributes in XML format
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="form">Form</param>
    /// <param name="errors">Errors</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the attributes in XML format
    /// </returns>
    public virtual async Task<string> GetProductAttributesXmlAsync(Product product, Product optionProduct, IFormCollection form, DateTime startDate, List<string> errors)
    {
        var attributesXml = string.Empty;

        ProductAttributeMapping? productAttribute = null;

        var productAttributes = await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id);

        foreach (var attribute in productAttributes)
        {
            productAttribute = attribute;

            if (optionProduct != null)
                productAttribute = (await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(optionProduct.Id)).Where(x => x.ProductAttributeId == attribute.ProductAttributeId).FirstOrDefault();

            if (productAttribute != null)
            {
                var controlId = $"{NopCatalogDefaults.ProductAttributePrefix}{attribute.Id}";
                switch (attribute.AttributeControlType)
                {
                    case AttributeControlType.DropdownList:
                    case AttributeControlType.RadioList:
                    case AttributeControlType.ColorSquares:
                    case AttributeControlType.ImageSquares:
                        {
                            var ctrlAttributes = form[controlId];
                            if (!StringValues.IsNullOrEmpty(ctrlAttributes))
                            {
                                if (!int.TryParse(ctrlAttributes, out var selectedAttributeId))
                                    continue;

                                if (selectedAttributeId > 0)
                                {
                                    //get quantity entered by customer
                                    var quantity = 1;
                                    var quantityStr = form[$"{NopCatalogDefaults.ProductAttributePrefix}{attribute.Id}_{selectedAttributeId}_qty"];
                                    if (!StringValues.IsNullOrEmpty(quantityStr) &&
                                        (!int.TryParse(quantityStr, out quantity) || quantity < 1))
                                        errors.Add(await _localizationService.GetResourceAsync("Products.QuantityShouldBePositive"));

                                    var productAttributeValue = await _productAttributeService.GetProductAttributeValueByIdAsync(selectedAttributeId);
                                    if (optionProduct != null)
                                        productAttributeValue = (await _productAttributeService.GetProductAttributeValuesAsync(productAttribute.Id)).Where(x => x.Name == productAttributeValue.Name).FirstOrDefault();

                                    if (productAttributeValue != null)
                                    {
                                        attributesXml = _productAttributeParser.AddProductAttribute(attributesXml,
                                                productAttribute, productAttributeValue.Id.ToString(), quantity > 1 ? (int?)quantity : null);
                                    }

                                }
                            }
                        }
                        break;
                    case AttributeControlType.Checkboxes:
                        {
                            var ctrlAttributes = form[controlId];
                            if (!StringValues.IsNullOrEmpty(ctrlAttributes))
                            {
                                foreach (var item in ctrlAttributes.ToString()
                                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                                {
                                    var selectedAttributeId = int.Parse(item);
                                    if (selectedAttributeId > 0)
                                    {
                                        //get quantity entered by customer
                                        var quantity = 1;
                                        var quantityStr = form[$"{NopCatalogDefaults.ProductAttributePrefix}{attribute.Id}_{item}_qty"];
                                        if (!StringValues.IsNullOrEmpty(quantityStr) &&
                                            (!int.TryParse(quantityStr, out quantity) || quantity < 1))
                                            errors.Add(await _localizationService.GetResourceAsync("Products.QuantityShouldBePositive"));

                                        attributesXml = _productAttributeParser.AddProductAttribute(attributesXml,
                                            productAttribute, selectedAttributeId.ToString(), quantity > 1 ? (int?)quantity : null);
                                    }
                                }
                            }
                        }
                        break;
                    case AttributeControlType.ReadonlyCheckboxes:
                        {
                            //load read-only (already server-side selected) values
                            var attributeValues = await _productAttributeService.GetProductAttributeValuesAsync(attribute.Id);
                            foreach (var selectedAttributeId in attributeValues
                                .Where(v => v.IsPreSelected)
                                .Select(v => v.Id)
                                .ToList())
                            {
                                //get quantity entered by customer
                                var quantity = 1;
                                var quantityStr = form[$"{NopCatalogDefaults.ProductAttributePrefix}{attribute.Id}_{selectedAttributeId}_qty"];
                                if (!StringValues.IsNullOrEmpty(quantityStr) &&
                                    (!int.TryParse(quantityStr, out quantity) || quantity < 1))
                                    errors.Add(await _localizationService.GetResourceAsync("Products.QuantityShouldBePositive"));

                                attributesXml = _productAttributeParser.AddProductAttribute(attributesXml,
                                    productAttribute, selectedAttributeId.ToString(), quantity > 1 ? (int?)quantity : null);
                            }
                        }
                        break;
                    case AttributeControlType.MultilineTextbox:
                        {
                            var ctrlAttributes = form[controlId];
                            if (!StringValues.IsNullOrEmpty(ctrlAttributes))
                            {
                                var enteredText = ctrlAttributes.ToString().Trim();
                                attributesXml = _productAttributeParser.AddProductAttribute(attributesXml, productAttribute, enteredText);
                            }
                        }
                        break;
                    case AttributeControlType.TextBox:
                        {
                            var productAttributeTypeTime = (await _productAttributeService.GetProductAttributeByIdAsync(productAttribute.ProductAttributeId)).Name.Contains("Time");
                            if (productAttributeTypeTime)
                            {
                                var enteredText = startDate.ToLongTimeString();
                                attributesXml = _productAttributeParser.AddProductAttribute(attributesXml, productAttribute, enteredText);
                            }
                            else
                            {
                                var ctrlAttributes = form[controlId];
                                if (!StringValues.IsNullOrEmpty(ctrlAttributes))
                                {
                                    var enteredText = ctrlAttributes.ToString().Trim();
                                    attributesXml = _productAttributeParser.AddProductAttribute(attributesXml, productAttribute, enteredText);
                                }
                            }
                        }
                        break;
                    case AttributeControlType.Datepicker:
                        {
                            var day = startDate.Day;
                            var month = startDate.Month;
                            var year = startDate.Year;
                            DateTime? selectedDate = null;
                            try
                            {
                                selectedDate = new DateTime(year, month, day);
                            }
                            catch
                            {
                                // ignored
                            }

                            if (selectedDate.HasValue)
                                attributesXml = _productAttributeParser.AddProductAttribute(attributesXml, productAttribute, selectedDate.Value.ToString("D"));
                        }
                        break;
                    case AttributeControlType.FileUpload:
                        {
                            Guid.TryParse(form[controlId], out var downloadGuid);
                            var download = await _downloadService.GetDownloadByGuidAsync(downloadGuid);
                            if (download != null)
                                attributesXml = _productAttributeParser.AddProductAttribute(attributesXml, productAttribute, download.DownloadGuid.ToString());
                        }
                        break;
                    default:
                        break;
                }
            }
            else
            {
                await _apolloCoreService.ApolloLogAsync(LogLevel.Error, "Opting Booking Attribute match Not Found for Option Product");
            }
        }

        //validate conditional attributes (if specified)
        foreach (var attribute in productAttributes)
        {
            productAttribute = attribute;

            if (optionProduct != null)
                productAttribute = (await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(optionProduct.Id)).Where(x => x.ProductAttributeId == attribute.ProductAttributeId).FirstOrDefault();

            if (productAttribute != null)
            {
                var conditionMet = await IsConditionMetAsync(productAttribute, attributesXml);
                if (conditionMet.HasValue && !conditionMet.Value)
                {
                    attributesXml = _productAttributeParser.RemoveProductAttribute(attributesXml, productAttribute);
                }
            }
        }

        return attributesXml;
    }

    /// <summary>
    /// Check whether condition of some attribute is met (if specified). Return "null" if not condition is specified
    /// </summary>
    /// <param name="pam">Product attribute</param>
    /// <param name="selectedAttributesXml">Selected attributes (XML format)</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the result
    /// </returns>
    public virtual async Task<bool?> IsConditionMetAsync(ProductAttributeMapping pam, string selectedAttributesXml)
    {

        ArgumentNullException.ThrowIfNull(pam);

        var conditionAttributeXml = pam.ConditionAttributeXml;
        if (string.IsNullOrEmpty(conditionAttributeXml))
            //no condition
            return null;

        //load an attribute this one depends on
        var dependOnAttribute = (await _productAttributeParser.ParseProductAttributeMappingsAsync(conditionAttributeXml)).FirstOrDefault();
        if (dependOnAttribute == null)
            return true;

        var valuesThatShouldBeSelected = _productAttributeParser.ParseValues(conditionAttributeXml, dependOnAttribute.Id)
            //a workaround here:
            //ConditionAttributeXml can contain "empty" values (nothing is selected)
            //but in other cases (like below) we do not store empty values
            //that's why we remove empty values here
            .Where(x => !string.IsNullOrEmpty(x))
            .ToList();
        var selectedValues = _productAttributeParser.ParseValues(selectedAttributesXml, dependOnAttribute.Id);
        if (valuesThatShouldBeSelected.Count != selectedValues.Count)
            return false;

        //compare values
        var allFound = true;
        foreach (var t1 in valuesThatShouldBeSelected)
        {
            var found = false;
            foreach (var t2 in selectedValues)
                if (t1 == t2)
                    found = true;
            if (!found)
                allFound = false;
        }

        return allFound;
    }

    #endregion

}
