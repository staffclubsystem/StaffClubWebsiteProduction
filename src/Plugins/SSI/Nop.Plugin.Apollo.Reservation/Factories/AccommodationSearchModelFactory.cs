using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Plugin.Apollo.Core.Models;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Discounts;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Seo;
using Nop.Web.Framework.Factories;
using Nop.Web.Areas.Admin.Factories;


using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.Reservation.Models;
using Nop.Plugin.Apollo.Reservation.Services;
using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Factories;

public partial class AccommodationSearchModelFactory : IAccommodationSearchModelFactory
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
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IReservationAvailabilityService _reservationAvailabilityService;

    #endregion

    #region Ctor

    public AccommodationSearchModelFactory(IWorkContext workContext,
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
        IApolloCoreService apolloCoreService,
        IProductAvailabilityService productAvailabilityService,
        IReservationAvailabilityService reservationAvailabilityService)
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
        _apolloCoreService = apolloCoreService;
        _productAvailabilityService = productAvailabilityService;
        _reservationAvailabilityService = reservationAvailabilityService;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    public async Task<AccommodationSearchModel> PrepareAccommodationSearchModel(int productId, DateTime? startDate, DateTime? endDate, int roomTypeId)
    {
        //common settings
        var searchModel = new AccommodationSearchModel();
        List<Product> searchProductList = new List<Product>();
        IList<Product> associatedProductsList = new List<Product>();
        List<int> roomTypeList = new List<int>();
        
        var settings = await _settingService.LoadSettingAsync<ApolloReservationSettings>();

        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        searchModel.ProductId = productId;

        searchModel.AvailableAssociatedProducts.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.Calendar.SelectAssociateProduct") });

        var groupedProducts = _apolloCoreService.GetAllGroupProducts(CoreSystemHelper.SystemMode.AccommodationOption, CoreSystemHelper.RecordType.Configuration, vendorId);
        if (groupedProducts != null)
        {
            foreach (var gp in groupedProducts)
            {
                searchModel.AvailableGroupProducts.Add(new SelectListItem { Value = gp.Id.ToString(), Text = gp.Name, Selected = gp.Id == productId });

                associatedProductsList = await _apolloCoreService.GetAssociatedApolloProductsAsync(gp.Id, (await _storeContext.GetCurrentStoreAsync()).Id, vendorId);
                foreach (var ap in associatedProductsList)
                    searchModel.AvailableAssociatedProducts.Add(new SelectListItem { Value = ap.Id.ToString(), Text = ap.Name });
            }

            //prepare page parameters
            searchModel.SetGridPageSize();
        }

        if (startDate.HasValue)
            searchModel.StartDate = startDate;
        else
        {
            if (associatedProductsList != null)
            {                
                foreach (var ap in associatedProductsList)
                {
                    var pa = _productAvailabilityService.GetNextProductAvailability(ap.Id, DateTime.Now.Date);
                    if (pa != null)
                    {
                        if (!searchModel.StartDate.HasValue)
                            searchModel.StartDate = pa.RelatedDate;
                        else if (pa.RelatedDate < searchModel.StartDate.Value)
                            searchModel.StartDate = pa.RelatedDate;
                    }
                }
            }

            if (!searchModel.StartDate.HasValue)
                searchModel.StartDate = DateTime.Now.Date;
        }

        if (endDate.HasValue)
            searchModel.EndDate = endDate;
        else if (productId == 0)
            searchModel.EndDate = searchModel.StartDate.Value.AddDays(1);

        if (searchModel.EndDate.HasValue)
        {
            int availableNights = 0;
            int daySpan = Convert.ToInt32((searchModel.StartDate.Value - searchModel.EndDate.Value).TotalDays);
            (searchProductList, availableNights, roomTypeList) = await _reservationAvailabilityService.GetAllAccommodationAvailabilitiesForSearchAsync(daySpan, searchModel.StartDate.Value, searchModel.EndDate.Value, roomTypeId, productId);
        }

        searchModel.RoomTypeId = roomTypeId;

        await _apolloCoreService.PrepareDefaultItemAsync(searchModel.AvailableRoomOptions, true, "Plugin.Apollo.Reservation.Products.AccommodationSearch.RoomType.All");
        await _reservationAvailabilityService.PrepareAccommodationRoomTypes(searchModel.AvailableRoomOptions, roomTypeId);

        return searchModel;
    }

    #endregion

}
