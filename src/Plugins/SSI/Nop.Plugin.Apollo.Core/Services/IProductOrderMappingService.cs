using Nop.Core.Domain.Orders;
using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Services;

public partial interface IProductOrderMappingService
{
    Task<ProductOrderMapping> InsertProductOrderMappingAsync(ProductOrderMapping productOrderMapping);

    Task UpdateProductOrderMappingAsync(ProductOrderMapping productOrderMapping);

    Task DeleteProductOrderMappingAsync(ProductOrderMapping productOrderMapping);

    Task DeleteProductOrderMappingsAsync(int shoppingCartItemId);

    IList<ProductOrderMapping> GetProductOrderMappingsByShoppingCartItemIds(int[] shoppingCartItemIds);

    IList<ProductOrderMapping> GetProductOrderMappingsByProductAvailabilityId(int productAvailabilityId);

    IList<ProductOrderMapping> GetProductOrderMappingsByShoppingCartItemId(int shoppingCartItemId);

    IList<ProductOrderMapping> GetProductOrderMappingsByOrderItemId(int orderItemId);

    IList<ProductOrderMapping> GetAllProductOrderMapping();

    int? GetProductOrderMappingByProductAvailabilityOrderItemId(int productAvailabilityId);

    IList<ProductAvailabilityOrderMapping> GetProductAvailabilityOrderMappingsByShoppingCartItemId(int shoppingCartItemId);

    int GetTotalRemainingForProductAvailabilityId(int productAvailabilityId, int totalNumberOfNightSpan = 1, int shoppingCartItemId = 0);

    //(int, int) GetTotalsForProductAvailabilityId(IList<ShoppingCartItem> cart, int productAvailabilityId);

    (int, int) GetTotalsForProductAvailabilityId(IList<ShoppingCartItem> cart, int productAvailabilityId, int shoppingCartItemId = 0);

    Task<(int, int)> GetTotalsForProductAvailabilityIdAsync(IList<ShoppingCartItem> cart, int productAvailabilityId);

    Task IsDeleteProductOrderMappingAsync(int orderItemId);

    ProductOrderMapping? GetProductOrderMapping(int productAvailabilityId, int orderItemId);

    int GetProductOrderMappingStatus(int productAvailabilityId, int? orderItemId);

    Task<string> GetProductOrderMappingStatusColorAsync(ProductAvailability aa);

}
