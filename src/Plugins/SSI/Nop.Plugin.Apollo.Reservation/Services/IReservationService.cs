using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Services;

public partial interface IReservationService
{

    #region Utility

    /// <summary>
    /// Place log in system log
    /// </summary>
    Task ApolloLogAsync(LogLevel logLevel, string shortMessage, string fullMessage = "", Customer? customer = null);

    /// <summary>
    /// Gets related parent product identifier
    /// </summary>
    /// <param name="productId">The first product identifier</param>
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the related products
    /// </returns>
    Task<Product> GetRelatedProductParentAsync(int productId, bool showHidden = false);

    #endregion

    #region System Access

    Task<bool> AuthorizeAsync(CoreSystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "");

    Task<ApolloAccessSettings> LoadSystemAccessAsync();

    Task<bool> CheckSystemAccessAsync(CoreSystemHelper.SystemMode requestedAccess);

    #endregion

    #region Product Attributes

    Task<string> GetProductCalendarFirstDayAsync(int productId);

    Task<string> GetCalendarDisplayTitleAsync(int productId, string mapping, string title, decimal productCost, int remaining = 0, int? available = null);

    Task<bool> GetProductCalendarMultiselectAsync(int productId);

    Task<string> GetProductCalendarTitleAsync(int groupedProductId);

    #endregion

    #region Orders

    Task<List<Order>> GetAllReservationOrdersForReminder(int numberOfDays = 0);

    Task<int[]> GetAllReservationOrderItemsAsync();

    IList<OrderItem> GetOrderItemsByOrderIds(int[] orderItemIds);

    Task<IPagedList<OrderItem>> GetApolloOrderItemsListAsync(int[] orderItemIds, string paymentMethod, DateTime? fromDate, DateTime? toDate,
        bool notPaid, bool orderbyName, int groupProductId, int associatedProductId, int accommodationAvailabilityId,
        int pageIndex = 0, int pageSize = int.MaxValue);

    Task<List<OrderItem>> GetApolloOrderItemsListForDateRangeAsync(DateTime? fromDate, DateTime? toDate,
        int groupProductId, int associatedProductId);

    Task<List<OrderItem>> GetApolloItemsListForDateAsync(DateTime? fromDate, int groupProductId, int associatedProductId);

    #endregion

}