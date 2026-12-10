using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.Core.Services;

public interface IEVoucherWorkflowMessageService
{
    Task<IList<int>> SendEVoucherOrderCompletedCustomerNotificationAsync(Order order, int languageId);
}
