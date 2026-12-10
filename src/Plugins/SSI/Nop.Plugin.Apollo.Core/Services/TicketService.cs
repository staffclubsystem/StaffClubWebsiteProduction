using Nop.Core;
using Nop.Data;
using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Services;

public class TicketService : ITicketService
{
    private readonly IRepository<Ticket> _ticketRepository;

    public TicketService(IRepository<Ticket> ticketRepository)
    {
        _ticketRepository = ticketRepository;
    }

    public virtual async Task<Ticket> GetTicketByIdAsync(int ticketId)
    {
        if (ticketId == 0)
            return null;

        return await _ticketRepository.GetByIdAsync(ticketId);
    }

    public virtual async Task<Ticket> GetTicketByBarCodeAsync(string barCode)
    {
        if (string.IsNullOrWhiteSpace(barCode))
            return null;

        return await _ticketRepository.Table
            .FirstOrDefaultAsync(t => t.BarCode == barCode && !t.Deleted);
    }

    public virtual async Task<Ticket> GetTicketByLinkAsync(string link)
    {
        if (string.IsNullOrWhiteSpace(link))
            return null;

        return await _ticketRepository.Table
            .FirstOrDefaultAsync(t => t.Link == link && !t.Deleted);
    }

    public virtual async Task<IList<Ticket>> GetTicketsNeedingLinkAsync()
    {
        return await _ticketRepository.Table
            .Where(t => t.Link == null && !t.Deleted)
            .OrderBy(t => t.SupplierOrder)
            .ThenBy(t => t.Id)
            .ToListAsync();
    }

    public virtual async Task<IList<Ticket>> GetAvailableTicketsAsync(string sku = null)
    {
        var query = _ticketRepository.Table
            .Where(t => t.StatusId == (int)TicketStatus.Available
                        && t.Link != null
                        && !t.Deleted);

        if (!string.IsNullOrWhiteSpace(sku) && sku != "0")
            query = query.Where(t => t.Sku == sku);

        return await query
            .OrderBy(t => t.Sku)
            .ThenBy(t => t.Id)
            .ToListAsync();
    }

    public virtual async Task<IList<Ticket>> GetTicketsByOrderIdAsync(int orderId)
    {
        return await _ticketRepository.Table
            .Where(t => t.OrderId == orderId && !t.Deleted)
            .OrderBy(t => t.Sku)
            .ThenBy(t => t.Id)
            .ToListAsync();
    }

    public virtual async Task<IList<Ticket>> GetTicketsByOrderIdAndSkuAsync(int orderId, string sku)
    {
        return await _ticketRepository.Table
            .Where(t => t.OrderId == orderId && t.Sku == sku && !t.Deleted)
            .OrderBy(t => t.Id)
            .ToListAsync();
    }

    public virtual async Task<IPagedList<Ticket>> SearchTicketsAsync(
        string sku = null,
        string barCode = null,
        int? orderId = null,
        bool? needsLink = null,
        int? statusId = null,
        int pageIndex = 0,
        int pageSize = int.MaxValue)
    {
        var query = _ticketRepository.Table.Where(t => !t.Deleted);

        if (needsLink == true)
        {
            query = query.Where(t => t.Link == null);
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(barCode))
                query = query.Where(t => t.BarCode == barCode);

            if (orderId.HasValue && orderId.Value > 0)
                query = query.Where(t => t.OrderId == orderId.Value);

            if (!string.IsNullOrWhiteSpace(sku) && sku != "0")
                query = query.Where(t => t.Sku == sku);

            if (statusId.HasValue && statusId.Value > 0)
                query = query.Where(t => t.StatusId == statusId.Value);

            if (string.IsNullOrWhiteSpace(barCode) && !(orderId.HasValue && orderId.Value > 0))
                query = query.Where(t => t.Link != null);
        }

        query = query.OrderBy(t => t.Sku).ThenBy(t => t.Id);

        return await query.ToPagedListAsync(pageIndex, pageSize);
    }

    public virtual async Task InsertTicketAsync(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        if (ticket.Link != null && ticket.Link.Length > 1000)
            ticket.Link = ticket.Link[..1000];

        if (ticket.CreatedOnUtc == default)
            ticket.CreatedOnUtc = DateTime.UtcNow;

        await _ticketRepository.InsertAsync(ticket);
    }

    public virtual async Task UpdateTicketAsync(Ticket ticket)
    {
        ArgumentNullException.ThrowIfNull(ticket);

        if (ticket.Link != null && ticket.Link.Length > 1000)
            ticket.Link = ticket.Link[..1000];

        await _ticketRepository.UpdateAsync(ticket);
    }

    public virtual async Task UpdateTicketLinkAsync(int ticketId, string link)
    {
        var ticket = await GetTicketByIdAsync(ticketId);
        if (ticket == null)
            return;

        ticket.Link = link != null && link.Length > 1000 ? link[..1000] : link;
        await _ticketRepository.UpdateAsync(ticket);
    }

    public virtual async Task AssignTicketToOrderAsync(int ticketId, int orderId)
    {
        var ticket = await GetTicketByIdAsync(ticketId);
        if (ticket == null)
            return;

        ticket.OrderId = orderId;
        ticket.StatusId = (int)TicketStatus.Used;
        await _ticketRepository.UpdateAsync(ticket);
    }

    public virtual async Task<Ticket> AllocateTicketBySkuAsync(string sku, int orderId)
    {
        if (string.IsNullOrWhiteSpace(sku))
            return null;

        var ticket = await _ticketRepository.Table
            .Where(t => t.Sku == sku
                        && t.StatusId == (int)TicketStatus.Available
                        && !t.Deleted)
            .OrderBy(t => t.Id)
            .FirstOrDefaultAsync();

        if (ticket == null)
            return null;

        ticket.OrderId = orderId;
        ticket.StatusId = (int)TicketStatus.Used;
        await _ticketRepository.UpdateAsync(ticket);

        return ticket;
    }

    public virtual async Task<bool> IsLinkUniqueAsync(string link, int excludeTicketId = 0)
    {
        if (string.IsNullOrWhiteSpace(link))
            return true;

        return !await _ticketRepository.Table
            .AnyAsync(t => t.Link == link && t.Id != excludeTicketId && !t.Deleted);
    }

    public virtual async Task<bool> AnyTicketsNeedingLinkAsync()
    {
        return await _ticketRepository.Table.AnyAsync(t => t.Link == null && !t.Deleted);
    }
}
