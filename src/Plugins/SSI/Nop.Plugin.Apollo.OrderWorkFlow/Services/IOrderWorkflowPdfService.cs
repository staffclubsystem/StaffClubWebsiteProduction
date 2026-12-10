using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

/// <summary>
/// Customer service interface
/// </summary>
public partial interface IOrderWorkflowPdfService
{
    /// <summary>
    /// Print a production order to PDF
    /// </summary>
    /// <param name="Order">Order</param>
    /// <param name="languageId">Language identifier; 0 to use a language used when placing an order</param>
    /// <param name="vendorId">Vendor identifier to limit products; 0 to print all materials. If specified, then totals won't be printed</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains a path of generated file
    /// </returns>
    Task<string> PrintOrderToPdfAsync(Order productionOrder, int languageId = 0, int vendorId = 0);

    /// <summary>
    /// Print production orders to PDF
    /// </summary>
    /// <param name="stream">Stream</param>
    /// <param name="Order">Order</param>
    /// <param name="languageId">Language identifier; 0 to use a language used when placing an order</param>
    /// <param name="vendorId">Vendor identifier to limit products; 0 to print all materials. If specified, then totals won't be printed</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    Task PrintOrdersToPdfAsync(Stream stream, IList<Order> productionOrders, int languageId = 0, int vendorId = 0);

}