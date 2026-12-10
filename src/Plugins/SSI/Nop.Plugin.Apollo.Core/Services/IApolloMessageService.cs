using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.Core.Services;

public partial interface IApolloMessageService
{

    public Task<IList<int>> SendOrderReminderCustomerNotificationAsync(Order order, int languageId,
        string? attachmentFilePath = null, string? attachmentFileName = null);

}
