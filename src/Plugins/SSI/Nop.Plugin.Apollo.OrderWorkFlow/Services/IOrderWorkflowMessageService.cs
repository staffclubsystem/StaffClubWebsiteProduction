using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

public partial interface IOrderWorkflowMessageService
{

    Task<IList<int>> SendOrderApprovedCustomerNotificationAsync(Order order, int languageId,
        string attachmentFilePath = null, string attachmentFileName = null);

    Task<IList<int>> SendOrderFinalisedCustomerNotificationAsync(Order order, int languageId,
        string attachmentFilePath = null, string attachmentFileName = null);

    /// <summary>
    /// Sends an unpaid payment reminder to the customer (legacy OrderPlaced.PaymentNotification).
    /// </summary>
    Task<IList<int>> SendPaymentNotificationAsync(Order order, int languageId,
        string attachmentFilePath = null, string attachmentFileName = null);
}
