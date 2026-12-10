using Nop.Core;
using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

/// <summary>
/// Legacy Order Processing split: main packing list vs Order In (allow-out-of-stock).
/// </summary>
public enum MailingLabelOrderSet
{
    /// <summary>Legacy orderType 1 — stock-constrained or eVoucher lines.</summary>
    Main = 1,

    /// <summary>Legacy orderType 2 — allow-out-of-stock / indent lines.</summary>
    OrderIn = 2
}

/// <summary>
/// Selects workflow order items through one shared, SQL-composed pipeline.
/// </summary>
public interface IWorkflowOrderItemSelectionService
{
    /// <summary>
    /// Searches the specified stage and returns only the requested page.
    /// </summary>
    Task<IPagedList<WorkflowOrderItemSelection>> SearchAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria);

    /// <summary>
    /// Returns valid, current-stage selections for the supplied order-item identifiers.
    /// </summary>
    Task<IList<WorkflowOrderItemSelection>> GetSelectedAsync(OrderWorkflowStage stage,
        IEnumerable<int> orderItemIds);

    /// <summary>
    /// Returns distinct orders that meet the specified stage criteria.
    /// </summary>
    Task<IList<Order>> GetOrdersAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria);

    /// <summary>
    /// Returns order items that meet the specified stage criteria.
    /// </summary>
    Task<IList<OrderItem>> GetOrderItemsAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria);

    Task<IList<Order>> GetMailingLabelOrdersAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria,
        MailingLabelOrderSet orderSet);

    Task<IPagedList<WorkflowOrderItemSelection>> SearchMailingLabelAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria,
        MailingLabelOrderSet orderSet);
}
