using System.Collections.Generic;
using System.Threading.Tasks;
using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.OrderWorkflow.ExportImport;

/// <summary>
/// Export manager interface
/// </summary>
public partial interface IExportImportManager
{
    /// <summary>
    /// Export order sales to XLSX
    /// </summary>
    /// <param name="orders">Orders</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public Task<byte[]> ExportOrderWorkflowOrderItemToXlsxAsync(IList<Order> orders);

    /// <summary>
    /// Export Family Tickets workbook (one row per Adult:/Child: attendee).
    /// </summary>
    /// <param name="orderItems">Family Events order items</param>
    /// <returns>XLSX bytes</returns>
    public Task<byte[]> ExportFamilyTicketsToXlsxAsync(IList<OrderItem> orderItems);
}
