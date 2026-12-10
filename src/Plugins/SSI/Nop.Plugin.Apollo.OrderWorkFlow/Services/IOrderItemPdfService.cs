using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

public interface IOrderItemPdfService
{
    Task PrintOrdersToPdfAsync(Stream stream, IList<OrderItem> orderItems, int languageId = 0, int vendorId = 0);
}
