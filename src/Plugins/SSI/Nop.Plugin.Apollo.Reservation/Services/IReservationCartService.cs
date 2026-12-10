using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.Reservation.Services;

public partial interface IReservationCartService
{
    Task<IList<string>> CustomAddItemToCart(int eventId, int numberOfNightsSpan, Customer customer, Product product,
             ShoppingCartType shoppingCartType, int storeId, string? attributesXml = null,
             decimal customerEnteredPrice = decimal.Zero,
             DateTime? rentalStartDate = null, DateTime? rentalEndDate = null,
             int quantity = 1, bool addRequiredProducts = true);

    Task<IList<string>> CustomAddItemsToCart(int eventId, int numberOfNightsSpan, Customer customer, Product product,
             ShoppingCartType shoppingCartType, int storeId, string? attributesXml = null,
             decimal customerEnteredPrice = decimal.Zero,
             DateTime? rentalStartDate = null, DateTime? rentalEndDate = null,
             int quantity = 1, bool addRequiredProducts = true);

    Task<IList<string>> CustomUpdateShoppingCartItem(int eventId, int numberOfNightsSpan, Customer customer,
             int shoppingCartItemId, string attributesXml,
             decimal customerEnteredPrice,
             DateTime? rentalStartDate = null, DateTime? rentalEndDate = null,
             int quantity = 1, bool resetCheckoutData = true);
}
