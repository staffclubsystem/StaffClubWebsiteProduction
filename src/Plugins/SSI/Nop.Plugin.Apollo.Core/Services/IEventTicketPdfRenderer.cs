using Nop.Core.Domain.Common;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using iTextSharp.text;

namespace Nop.Plugin.Apollo.Core.Services;

public interface IEventTicketPdfRenderer
{
    Task PrintTicketAsync(PdfSettings settings, Document document, Language language, OrderItem orderItem, string transactionId);

    Task PrintTicketConditionsAsync(Document document, Language language, Font titleFont, Font bodyFont);

}
