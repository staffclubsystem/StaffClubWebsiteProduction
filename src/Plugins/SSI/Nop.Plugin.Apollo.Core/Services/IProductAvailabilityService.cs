using Microsoft.AspNetCore.Http;

using Nop.Core.Domain.Catalog;

using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Services;

public partial interface IProductAvailabilityService
{

    #region Utilities

    ProductAvailability? GetNextProductAvailability(int productId, DateTime? dateFrom);

    DateTime? GetNextAppointmentAvailabilityDate(int productId, DateTime? dateFrom);

    int GetTotalNumberOfDaysRental(int productId, DateTime relatedDate, int maxDays, out decimal totalPrice);

    Task<(List<ProductAvailability>, DateTime? startDate, DateTime? endDate, int step, string color)> GetAllAppointmentAvailabilityOptionsForProductAsync(int productId, DateTime date);

    ProductAvailability? GetProductAvailabilityByDate(int productId, DateTime relatedDate, DateTime endDate, out bool isException);

    ProductAvailability? GetProductAvailabilityByDateTime(int productId, DateTime relatedDate, DateTime endDate, out bool isException);

    List<ProductAvailability> GetAllFutureAppointmentClosedDates(int? productId);

    Task<bool> UseProductRentalConfigurationAsync(int productId);

    List<ProductAvailability> GetAllAppointmentAvailabilitiesForProduct(int productId, DateTime dateFrom, DateTime dateTo);

    List<ProductAvailability> GetAllAccommodationAvailabilitiesByProduct(int productId, DateTime? dateFrom, DateTime? dateTo);

    List<ProductAvailability> GetAllAppointmentEventAvailabilities(int? productId, DateTime? relatedDate, ProductAvailabilityStatus? status);

    List<ProductAvailability> GetAllAccommodationAvailabilitiesForConfigurationByProduct(int productId, DateTime? date);

    /// <summary>
    /// Gets an accommodation availability from shopping cart order mapping
    /// </summary>
    /// <param name="Id">The order identifier</param>
    /// <returns>Id</returns>
    int GetProductAvailabilityIdFromOrderMappingByShoppingCartId(int shoppingCartItemId);

    #endregion

    #region Methods

    /// <summary>
    /// Gets an Accommodation Availability
    /// </summary>
    /// <param name="Id">The order identifier</param>
    /// <returns>Order</returns>
    Task<ProductAvailability> GetProductAvailabilityByIdAsync(int id);

    /// <summary>
    /// Gets all Accommodation Availabilities for productId, relatedDate and status 
    /// </summary>
    /// <param name="productId">The product identifier</param>
    /// <param name="relatedDate">The related date</param>
    /// <param name="status">The status</param>
    /// <returns>List of Accommodation Availabilities</return`s>
    List<ProductAvailability> GetAllAccommodationAvailabilities(int? productId, DateTime? relatedDate,
        ProductAvailabilityStatus? status);

    /// <summary>
    /// Gets all Accommodation Availabilities for productId and relatedDate range
    /// </summary>
    /// <param name="productId">The product identifier</param>
    /// <param name="dateFrom">The start date</param>
    /// <param name="dateTo">The end date</param>
    /// <returns>List of Accommodation Availabilities</returns>
    List<ProductAvailability> GetAllAccommodationAvailabilitiesForProduct(int productId, DateTime dateFrom, DateTime dateTo);

    /// <summary>
    /// Inserts the productAvailability
    /// </summary>
    /// <param name="productAvailability">productAvailability</param>
    Task<ProductAvailability> InsertProductAvailabilityAsync(ProductAvailability productAvailability);

    /// <summary>
    /// Inserts the productAvailability
    /// </summary>
    /// <param name="productId">The productId</param>
    Task<ProductAvailability> InsertProductAvailabilityAsync(int productId,
        DateTime relatedDate, DateTime endDate, ProductAvailabilityStatus status,
        decimal productCost, string note, int available, int remaining, ProductAvailabilityColor color,
        string description = "", string waitingList = "", int bookingType = 0);

    /// <summary>
    /// Updates the productAvailability
    /// </summary>
    /// <param name="productAvailability">The productAvailability</param>
    Task UpdateProductAvailabilityAsync(ProductAvailability productAvailability);

    /// <summary>
    /// Deletes an productAvailability
    /// </summary>
    /// <param name="productAvailability">The productAvailability</param>
    Task DeleteProductAvailabilityAsync(ProductAvailability productAvailability);

    Task DeleteProductAvailabilityAsync(int id);

    Task DeleteAllProductAvailabilityByProductIdAsync(int productId);

    #endregion

    #region Price Routines

    int GetAppointmentProductOptionsPrice(int productId, DateTime relatedDate, DateTime endDate, out decimal totalPrice);

    #endregion

    #region Product Attributes

    Task<(DateTime? startDate, DateTime? endDate)> GetProductAttributeAccommodationDatesAsync(Product product, IFormCollection form, List<string> errors);

    Task<(DateTime? startDate, int timeIndex, decimal price)> ParseAppointmentDetails1(Product product, IFormCollection form);

    Task<(DateTime? startDate, int timeIndex, decimal price, DateTime? optionDate, int optionTimeIndex, decimal optionPrice)> ParseAppointmentDetails2(Product product,
        Product optionProduct, IFormCollection form);

    Task<int> GetAttributeQuantityOverrideAsync(Product product, IFormCollection form, string attributeXml);

    Task<string> GetProductAttributesXmlAsync(Product product, Product optionProduct, IFormCollection form, DateTime startDate, List<string> errors);

    #endregion
}
