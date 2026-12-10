using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core.Domain.Customers;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;
using Nop.Web.Models.ShoppingCart;

namespace Nop.Plugin.Apollo.POS.Models;

/// <summary>
/// Represents a member shopping cart model
/// </summary>
public partial record POSShoppingCartModel : BaseNopModel
{
    #region Ctor

    public POSShoppingCartModel()
    {
        BtnId = string.Empty;
        PaymentMethodId = string.Empty;
        Customer = new Customer();
        ShoppingCartModel = new ShoppingCartModel();
        AvailableSystemMode = new List<SelectListItem>();
        AvailableProducts = new List<SelectListItem>();
        AvailableProductVariants = new List<SelectListItem>();
        AvailableCategories = new List<SelectListItem>();
        AvailablePaymentMethods = new List<SelectListItem>();
        AvailableShippingMethods = new List<SelectListItem>();
        AvailableShippingMethodOptions = new List<SelectListItem>();
    }

    #endregion

    #region Properties

    public string BtnId { get; set; }

    public Customer Customer { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.Select.SystemMode")]
    public int SystemModeId { get; set; }
    public IList<SelectListItem> AvailableSystemMode { get; set; }

    public ShoppingCartModel ShoppingCartModel { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.Select.Category")]
    public int CategoryId { get; set; }
    public IList<SelectListItem> AvailableCategories { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.Select.Product")]
    public int ProductId { get; set; }
    public IList<SelectListItem> AvailableProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.Select.ProductVariant")]
    public int ProductVariantId { get; set; }
    public IList<SelectListItem> AvailableProductVariants { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.Select.Quantity")]
    public int Quantity { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.Select.Price")]
    public decimal Price { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.Select.PaymentMethod")]
    public string PaymentMethodId { get; set; }
    public IList<SelectListItem> AvailablePaymentMethods { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.Select.ShippingMethod")]
    public string? ShippingMethod { get; set; }
    public IList<SelectListItem> AvailableShippingMethods { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.POS.Fields.Select.ShippingMethodOptions")]
    public string? ShippingMethodOption { get; set; }
    public IList<SelectListItem> AvailableShippingMethodOptions { get; set; }

    #endregion
}