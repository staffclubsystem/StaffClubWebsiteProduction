using Nop.Web.Framework.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace Nop.Plugin.Apollo.OrderWorkflow.Models;

public record OrderWorkflowDeliveryModel : BaseNopEntityModel
{
    public OrderWorkflowDeliveryModel()
    {
        AvailableGroupProducts = new List<SelectListItem>();
        AvailableAssociatedProducts = new List<SelectListItem>();
        AvailablePaymentMethods = new List<SelectListItem>();
        PaymentDate = string.Empty;
        PaymentMethod = string.Empty;
        Name = string.Empty;
        ParentProduct = string.Empty;
        AttributeDescription = string.Empty;
        RentalDescription = string.Empty;
        customer = string.Empty;
        PaymentStatus = string.Empty;
        Price = string.Empty;
        TotalPrice = string.Empty;
        PaymentMethodSystemName = string.Empty;
        ShippingMethodSystemName = string.Empty;
        CustomerEmail = string.Empty;
        CustomerFullName = string.Empty;
    }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.FromDate")]
    public DateTime? FromDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.ToDate")]
    public DateTime? ToDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.PaymentDate")]
    public string PaymentDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.IsPaid")]
    public bool IsPaid { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.OrderbyName")]
    public bool OrderbyName { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.PaymentMethod")]
    public string PaymentMethod { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Fields.GroupProductId")]
    public int GroupProductId { get; set; }
    public IList<SelectListItem> AvailableGroupProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Fields.AssociatedProductId")]
    public int AssociatedProductId { get; set; }

    public IList<SelectListItem> AvailableAssociatedProducts { get; set; }

    public List<SelectListItem> AvailablePaymentMethods { get; set; }

    public int OrderItemId { get; set; }

    public int ProductId { get; set; }

    public string Name { get; set; }

    public string ParentProduct { get; set; }

    public string AttributeDescription { get; set; }

    public string RentalDescription { get; set; }

    public string customer { get; set; }

    public int Quantity { get; set; }

    public int OrderId { get; set; }

    public string PaymentStatus { get; set; }

    public string Price { get; set; }

    public string TotalPrice { get; set; }

    public string PaymentMethodSystemName { get; set; }

    public string ShippingMethodSystemName { get; set; }
    public string ShipmentUrl { get; set; }

    public string DisplayUrl { get; set; }

    public string CustomerEmail { get; set; }

    public string CustomerFullName { get; set; }

}

public partial record OrderWorkflowDeliveryListModel: BasePagedListModel<OrderWorkflowDeliveryModel>
{
}

public partial record OrderWorkflowDeliverySearchModel : BaseSearchModel
{
    public OrderWorkflowDeliverySearchModel()
    {
        AvailableGroupProducts = new List<SelectListItem>();
        AvailableAssociatedProducts = new List<SelectListItem>();
        AvailablePaymentMethods = new List<SelectListItem>();
        PaymentMethod = string.Empty;
    }

    [DataType(DataType.Date)]
    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.FromDate")]
    public DateTime? FromDate { get; set; }

    public DateTime? FDate { get; set; }

    [DataType(DataType.Date)]
    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.ToDate")]
    public DateTime? ToDate { get; set; }

    public DateTime? TDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.IsPaid")]
    public bool IsPaid { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.OrderbyName")]
    public bool OrderbyName { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Fields.GroupProductId")]
    public int GroupProductId { get; set; }

    public IList<SelectListItem> AvailableGroupProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Fields.AssociatedProductId")]
    public int AssociatedProductId { get; set; }

    public IList<SelectListItem> AvailableAssociatedProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.PaymentMethod")]
    public string PaymentMethod { get; set; }

    public List<SelectListItem> AvailablePaymentMethods { get; set; }
}
