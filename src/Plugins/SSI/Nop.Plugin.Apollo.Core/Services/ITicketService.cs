using Nop.Core;
using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Services;

public interface ITicketService
{
    Task<Ticket> GetTicketByIdAsync(int ticketId);

    Task<Ticket> GetTicketByBarCodeAsync(string barCode);

    Task<Ticket> GetTicketByLinkAsync(string link);

    Task<IList<Ticket>> GetTicketsNeedingLinkAsync();

    Task<IList<Ticket>> GetAvailableTicketsAsync(string sku = null);

    Task<IList<Ticket>> GetTicketsByOrderIdAsync(int orderId);

    Task<IList<Ticket>> GetTicketsByOrderIdAndSkuAsync(int orderId, string sku);

    Task<IPagedList<Ticket>> SearchTicketsAsync(
        string sku = null,
        string barCode = null,
        int? orderId = null,
        bool? needsLink = null,
        int? statusId = null,
        int pageIndex = 0,
        int pageSize = int.MaxValue);

    Task InsertTicketAsync(Ticket ticket);

    Task UpdateTicketAsync(Ticket ticket);

    Task UpdateTicketLinkAsync(int ticketId, string link);

    Task AssignTicketToOrderAsync(int ticketId, int orderId);

    /// <summary>
    /// Allocates first Available ticket for SKU to order (sets Used). Returns null if none.
    /// </summary>
    Task<Ticket> AllocateTicketBySkuAsync(string sku, int orderId);

    Task<bool> IsLinkUniqueAsync(string link, int excludeTicketId = 0);

    Task<bool> AnyTicketsNeedingLinkAsync();
}
