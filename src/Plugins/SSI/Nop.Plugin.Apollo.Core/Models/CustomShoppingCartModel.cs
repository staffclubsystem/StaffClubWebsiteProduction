using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.Core.Models;

public class CustomShoppingCart
{
    public CustomShoppingCart()
    {
        Product = new Product();
        Attributes = string.Empty;
        UpdateCartItem = new ShoppingCartItem();
    }

    public Product Product { get; set; }

    public ShoppingCartItem? UpdateCartItem { get; set; }

    public decimal CustomerEnteredPriceConverted { get; set; }

    public int Quantity { get; set; }

    public int NumberofNightsSpan { get; set; }

    public int ProductAvailabilityId { get; set; }

    public string Attributes { get; set; }

    public DateTime? RentalStartDate { get; set; }

    public DateTime? RentalEndDate { get; set; }

    public ShoppingCartType CartType { get; set; }
}
