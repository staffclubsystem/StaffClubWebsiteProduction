using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Orders;
using Nop.Web.Models.Catalog;

namespace Nop.Plugin.Apollo.POS.Factories;

/// <summary>
/// Represents the custom interface of the customer model factory
/// </summary>
public partial interface ICustomProductModelFactory
{

    /// <summary>
    /// Prepare the group product details model
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="updateCartItem">Updated shopping cart item</param>
    /// <param name="isAssociatedProduct">Whether the product is associated</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the product details model
    /// </returns>
    public Task<ProductDetailsModel> PrepareGroupedProductDetailsModelAsync(Product product, List<Product> availableProducts, ShoppingCartItem? shoppingCartItem = null,
        bool includeAssociatedProducts = false, bool includeAvailableProducts = false, bool isAssociatedProduct = false);

}
