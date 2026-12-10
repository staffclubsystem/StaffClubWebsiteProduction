using Nop.Plugin.Apollo.Reservation.Models;

namespace Nop.Plugin.Apollo.Reservation.Factories;

public partial interface IAccommodationSearchModelFactory
{

    /// <summary>
    /// Prepare accommodation search model
    /// </summary>
    /// <param name="productId">Product identifier</param>
    /// <param name="startDate">Starting date</param>
    /// <param name="endDate">Ending Date</param>
    /// <param name="roomTypeId">Room type product attribute</param>
    /// <returns>Accommodation model</returns>
    public Task<AccommodationSearchModel> PrepareAccommodationSearchModel(int productId, DateTime? startDate, DateTime? endDate, int roomTypeId);


    /// <summary>
    /// Prepare related products search model
    /// </summary>
    /// <param name="productId">Product identifier</param>
    /// <param name="startDate">Starting date</param>
    /// <param name="endDate">Ending Date</param>
    /// <param name="roomTypeId">Room type product attribute</param>
    /// <returns>Accommodation model</returns>
    //public Task<AccommodationSearchModel> PrepareRelatedProductsModel(int productId, DateTime? startDate, DateTime? endDate, int roomTypeId);
}
