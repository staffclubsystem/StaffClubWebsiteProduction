using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Domain.Catalog;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;

using Nop.Plugin.Apollo.Reservation.Domain;
using Nop.Plugin.Apollo.Reservation.Models;

namespace Nop.Plugin.Apollo.Reservation.Services;

public partial interface IReservationAvailabilityService
{

    #region AccommodationAvailability

    #region Methods

    #endregion

    #region Product Functions

    /// <summary>
    /// Search products
    /// </summary>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <param name="categoryIds">Category identifiers</param>
    /// <param name="manufacturerIds">Manufacturer identifiers</param>
    /// <param name="storeId">Store identifier; 0 to load all records</param>
    /// <param name="vendorId">Vendor identifier; 0 to load all records</param>
    /// <param name="warehouseId">Warehouse identifier; 0 to load all records</param>
    /// <param name="productType">Product type; 0 to load all records</param>
    /// <param name="visibleIndividuallyOnly">A values indicating whether to load only products marked as "visible individually"; "false" to load all records; "true" to load "visible individually" only</param>
    /// <param name="excludeFeaturedProducts">A value indicating whether loaded products are marked as featured (relates only to categories and manufacturers); "false" (by default) to load all records; "true" to exclude featured products from results</param>
    /// <param name="priceMin">Minimum price; null to load all records</param>
    /// <param name="priceMax">Maximum price; null to load all records</param>
    /// <param name="productTagId">Product tag identifier; 0 to load all records</param>
    /// <param name="keywords">Keywords</param>
    /// <param name="searchDescriptions">A value indicating whether to search by a specified "keyword" in product descriptions</param>
    /// <param name="searchManufacturerPartNumber">A value indicating whether to search by a specified "keyword" in manufacturer part number</param>
    /// <param name="searchSku">A value indicating whether to search by a specified "keyword" in product SKU</param>
    /// <param name="searchProductTags">A value indicating whether to search by a specified "keyword" in product tags</param>
    /// <param name="languageId">Language identifier (search for text searching)</param>
    /// <param name="filteredSpecOptions">Specification options list to filter products; null to load all records</param>
    /// <param name="orderBy">Order by</param>
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <param name="overridePublished">
    /// null - process "Published" property according to "showHidden" parameter
    /// true - load only "Published" products
    /// false - load only "Unpublished" products
    /// </param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the products
    /// </returns>
    Task<IList<Product>> SearchApolloProductsAsync(
        CoreSystemHelper.RecordType recordTypeId = 0,
        CoreSystemHelper.SystemMode productTypeId = 0,
        int storeId = 0,
        int vendorId = 0,
        ProductType? productType = null,
        int productId = 0,
        bool visibleIndividuallyOnly = false,
        ProductSortingEnum orderBy = ProductSortingEnum.Position,
        bool showHidden = false);

    #endregion

    #region Custom Properties

    /// <summary>
    ///     Gets the truncated waiting list
    /// </summary>
    string ApolloBookingWaitingList(ReservationAvailability aa);

    /// <summary>
    ///     Gets the truncated description
    /// </summary>
    string ApolloAvailabilityDescription(ReservationAvailability aa);

    #endregion

    #region Get Methods

    string GetEndLeadTimeDate(int? productId);

    Task<List<ReservationAvailability>> GetAllFutureCalendarClosedDates(int? productId, DateTime selectedStartDate);

    List<ProductAvailability> GetAllAccommodationAvailabilitiesFromDate(int? productId, DateTime? relatedDate, DateTime? endDate);

    List<ProductAvailability> GetAccommodationAvailabilitiesForProduct(int productId, DateTime dateFrom, DateTime dateTo);

    List<ProductAvailability> GetAllBookingAvailabilitiesForProduct(int productId, DateTime dateFrom, DateTime dateTo);

    List<ProductAvailability> GetAllRentalAvailabilitiesForProduct(int productId, DateTime dateFrom, DateTime dateTo);

    List<ProductAvailability> GetAllAccommodationAvailabilitiesByProductIds(int[] productIds, DateTime dateFrom, DateTime dateTo);

    List<ProductAvailability> GetAllAccommodationAvailabilitiesForCalendarByProduct(int productId, DateTime? dateFrom, DateTime? dateTo, bool available = false);

    Task<(List<ProductAvailability> options, int availableNights)> GetAllAccommodationAvailabilitiesForProductGroupAsync(int parentGroupedProductId, int requestedNights, DateTime? dateFrom, DateTime? dateTo);

    Task<(List<ProductAvailability> options, int availableNights)> GetAllAccommodationAvailabilitiesForProductAsync(int eventId, int requestedNights, DateTime? dateFrom, DateTime? dateTo);

    int GetAccommodationAvailabilitiesForProductsAvailableAsync(IList<Product> productsList, int requestedNights, DateTime? dateFrom);

    Task<List<Product>> GetAllProductsWithBookingAsync(int groupedProductId, DateTime dateFrom, DateTime dateTo);

    List<int> GetAllProductsWithAvailability(int productId, DateTime dateFrom, DateTime dateTo);

    Task<List<Product>> GetAllProductsForBookingAsync(int groupedProductId, DateTime dateFrom, DateTime dateTo);

    List<int> GetAllProductsForAvailability(int productId, DateTime dateFrom, DateTime dateTo);

    Task<List<ProductAvailability>> GetAllAccommodationAvailabilitiesForSelectionAsync(int groupedProductId, DateTime? dateFrom = null, DateTime? dateTo = null);

    Task<List<ProductAvailability>> GetAllAccommodationAvailabilitiesForCalendarAsync(int groupedProductId, int associatedProductId = 0, DateTime? dateFrom = null, DateTime? dateTo = null, bool available = false);

    DateTime GetNextAccommodationAvailabilityDate(int productId);

    int GetTotalNumberOfNightsAccommodation(int productId, DateTime relatedDate, int maxNights);

    Task<List<ReservationAvailability>> GetBookingDatesAsync(int groupedProductId, int associatedProductId = 0, DateTime? dateFrom = null, DateTime? dateTo = null);

    Task<List<ReservationAvailability>> GetBookingDatesForCustomerAsync(int customerId = 0, DateTime? dateFrom = null, DateTime? dateTo = null);

    Task<List<ReservationAvailability>> GetAllGeneralEventsAsync(DateTime? dateFrom = null, DateTime? dateTo = null);

    Task<List<ExportAccommodationModel>> GetAccommodationsForExportAsync(int groupProductId, int associatedProductId);

    Task<(List<Product> options, int availableNights, List<int> roomTypes)> GetAllAccommodationAvailabilitiesForSearchAsync(int requestedNights, DateTime? dateFrom, DateTime? dateTo, int roomTypeId = 0, int productId = 0);

    Task<ProductAvailability?> FindAppointmentAvailabilityOptionForProductAsync(int productId, DateTime? startDate, DateTime? endDate);

    Task<ProductAvailability> AddAppointmentAvailabilityForProductAsync(int productId = 0, DateTime? dateFrom = null, DateTime? dateEnd = null);
    
    /// <summary>
    /// Gets all accommodation availabilities for product
    /// </summary>
    /// <param name="productId">The product identifier; pass 0 to load all records</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <returns>Page list of accommodation availabilities </returns>
    IPagedList<ProductAvailability> GetAllAccommodationAvailabilitiesForSettings(int productId = 0, int pageIndex = 0, int pageSize = int.MaxValue);

    Task<int> TotalShoppingCartItemQuantity(int shoppingCartItemId);

    #endregion

    #region Settings

    IList<string> GetAllAppointmentColors();

    #endregion

    #region Accommodation Search

    int GetTotalNumberOfNightsAccommodationForType(DateTime relatedDate, int maxNights, int roomType);

    ProductAvailability? GetNextAccommodationSearchAvailability(DateTime dateFrom);

    List<ProductAvailability>? GetNextAccommodationSearchAvailabilityList(DateTime dateFrom, int roomTypeId = 0);

    Task PrepareAccommodationRoomTypes(IList<SelectListItem> items, int selectedValue = 0);

    #endregion

    #endregion

}
