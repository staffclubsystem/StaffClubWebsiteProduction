using System.Globalization;
using Nop.Core.Domain.Customers;
using Nop.Services.Events;
using Nop.Services.Messages;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

/// <summary>
/// Adds legacy customer tokens used by order emails (including payment reminders).
/// Matches legacy MessageManager order token replacement for MSN and date of birth.
/// </summary>
public class ClubCustomerMessageTokenEventConsumer : IConsumer<EntityTokensAddedEvent<Customer>>
{
    private readonly IClubMembershipService _clubMembershipService;

    public ClubCustomerMessageTokenEventConsumer(IClubMembershipService clubMembershipService)
    {
        _clubMembershipService = clubMembershipService;
    }

    public async Task HandleEventAsync(EntityTokensAddedEvent<Customer> eventMessage)
    {
        var customer = eventMessage?.Entity;
        if (customer == null)
            return;

        if (!eventMessage.Tokens.Any(token => token.Key == "Customer.MemberServiceNumber"))
        {
            var msn = await _clubMembershipService.GetMemberServiceNumberAsync(customer.Id);
            if (!string.IsNullOrEmpty(msn))
                eventMessage.Tokens.Add(new Token("Customer.MemberServiceNumber", msn));
        }

        if (!eventMessage.Tokens.Any(token => token.Key == "Customer.DateofBirth")
            && customer.DateOfBirth.HasValue)
        {
            var dob = customer.DateOfBirth.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            eventMessage.Tokens.Add(new Token("Customer.DateofBirth", dob));
        }
    }
}
