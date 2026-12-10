using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

/// <summary>
/// Represents the operational stage used to select and validate workflow order items.
/// </summary>
public enum OrderWorkflowStage
{
    Sales = 1,
    Processing = 2,
    Delivery = 3,
    FamilyEventsSales = 4,
    ReservationSales = 5
}

/// <summary>
/// Defines filter and paging values shared by all workflow-stage searches.
/// </summary>
public sealed class WorkflowOrderItemSearchCriteria
{
    public string PaymentMethod { get; set; } = string.Empty;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool OnlyUnpaid { get; set; }
    public bool OrderByCustomerName { get; set; }
    public int GroupProductId { get; set; }
    public int AssociatedProductId { get; set; }
    public string SearchProductName { get; set; } = string.Empty;
    public int PageIndex { get; set; }
    public int PageSize { get; set; } = int.MaxValue;
}

/// <summary>
/// Represents the entities required to render or validate a workflow order-item selection.
/// </summary>
public sealed class WorkflowOrderItemSelection
{
    public OrderItem OrderItem { get; init; }
    public Order Order { get; init; }
    public Product Product { get; init; }
    public Product ParentProduct { get; init; }
    public Address BillingAddress { get; init; }
    public bool HasConfiguredProductExtensionType { get; init; }
}
