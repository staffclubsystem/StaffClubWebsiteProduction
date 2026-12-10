using Nop.Core.Domain.Orders;
using Nop.Web.Models.ShoppingCart;

using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Factories;

/// <summary>
/// Represents the custom interface of the custom Shopping cart model factory
/// </summary>
public partial interface ICustomShoppingCartModelFactory
{

    /// <summary>
    /// Prepare the shopping cart item model
    /// </summary>
    /// <param name="cart">List of the shopping cart item</param>
    /// <param name="sci">Shopping cart item</param>
    /// <returns>Shopping cart item model</returns>
    ShoppingCartModel.ShoppingCartItemModel CustomPrepareShoppingCartItemModel(IList<ShoppingCartItem> cart,
        ShoppingCartItem sci, ProductAvailabilityOrderMapping aaom);

    /// <summary>
    /// Prepare the shopping cart model
    /// </summary>
    /// <param name="model">Shopping cart model</param>
    /// <param name="cart">List of the shopping cart item</param>
    /// <param name="isEditable">Whether model is editable</param>
    /// <param name="validateCheckoutAttributes">Whether to validate checkout attributes</param>
    /// <param name="prepareAndDisplayOrderReviewData">Whether to prepare and display order review data</param>
    /// <returns>Shopping cart model</returns>
    public ShoppingCartModel PrepareShoppingCartModel(ShoppingCartModel model,
        IList<ShoppingCartItem> cart, bool isEditable = true,
        bool validateCheckoutAttributes = false,
        bool prepareAndDisplayOrderReviewData = false);

}
