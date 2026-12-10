using Nop.Core.Domain.Orders;

using iTextSharp.text;

namespace Nop.Plugin.Apollo.Core.Services;

public interface IApolloPdfService
{

    Task PrintFormattedHeaderAsync(Document document);

}