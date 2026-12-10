using Nop.Core.Domain.Orders;

using iTextSharp.text;

namespace Nop.Plugin.Apollo.Reservation.Services;

public interface IReservationPdfService
{

    public Task PrintDailyReportPdf(Stream stream, IList<OrderItem> orderItems, int languageId = 0, int vendorId = 0, DateTime? reportDate = null);

    public Task PrintOrdersToPdf(Stream stream, IList<OrderItem> orderItems, int languageId = 0, int vendorId = 0, DateTime? reportDate = null);

    public Task PrintParticipantListToPdf(Stream stream, IList<OrderItem> orderItems, int languageId = 0, int vendorId = 0);

    public Task PdfReportAppointmentReport(Stream stream, IList<OrderItem> orderItems, int languageId = 0, int vendorId = 0);

    public Task PrintDailyFormattedHeader(Document doc);

    public Task PrintOrdersFormattedHeader(Document doc);

    public Task PrintParticipantReportFormattedHeader(Document doc);

    public Task PrintAppointmentReportFormattedHeader(Document doc);

}