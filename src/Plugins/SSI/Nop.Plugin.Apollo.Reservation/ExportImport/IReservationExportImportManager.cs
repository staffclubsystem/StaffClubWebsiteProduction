using Nop.Core.Domain.Orders;

using Nop.Plugin.Apollo.Reservation.Models;

namespace Nop.Plugin.Apollo.Reservation.ExportImport;

/// <summary>
/// Export manager interface
/// </summary>
public partial interface IReservationExportImportManager
{
    Task<byte[]> ExportAvailabilityToXlsxAsync(IEnumerable<ExportAccommodationModel> itemsToExport);

    Task <byte[]> ExportApolloSalesToXlsxAsync(IList<OrderItem> apolloSales);

    Task<byte[]> ExportApolloSalesOrderSummaryToXlsxAsync(IList<OrderItem> apolloSales);

    Task ImportAvailabilityToXlsxAsync(Stream stream);
}
