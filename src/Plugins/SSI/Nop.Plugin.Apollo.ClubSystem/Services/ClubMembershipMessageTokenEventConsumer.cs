using System.Globalization;
using Nop.Core.Domain.Messages;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Events;
using Nop.Services.Messages;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class ClubMembershipMessageTokenEventConsumer : IConsumer<MessageTokensAddedEvent>
{
    private readonly ICustomerService _customerService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IClubMembershipService _clubMembershipService;

    public ClubMembershipMessageTokenEventConsumer(
        ICustomerService customerService,
        IGenericAttributeService genericAttributeService,
        IClubMembershipService clubMembershipService)
    {
        _customerService = customerService;
        _genericAttributeService = genericAttributeService;
        _clubMembershipService = clubMembershipService;
    }

    public async Task HandleEventAsync(MessageTokensAddedEvent eventMessage)
    {
        if (eventMessage?.Message?.Name is not (
            ClubMembershipDefaults.WelcomeMessageTemplateName or
            ClubMembershipDefaults.AccountRequestTemplateName))
            return;

        var email = eventMessage.Tokens
            .FirstOrDefault(t => t.Key == "Customer.Email")?.Value?.ToString();
        if (string.IsNullOrEmpty(email))
            return;

        var customer = await _customerService.GetCustomerByEmailAsync(email);
        if (customer == null)
            return;

        var password = await _genericAttributeService.GetAttributeAsync<string>(customer,
            ClubMembershipDefaults.ClearTextPasswordAttribute);
        if (!string.IsNullOrEmpty(password))
            eventMessage.Tokens.Add(new Token("Customer.Password", password));

        var msn = await _clubMembershipService.GetMemberServiceNumberAsync(customer.Id);
        if (!string.IsNullOrEmpty(msn))
            eventMessage.Tokens.Add(new Token("Customer.MemberServiceNumber", msn));

        if (customer.DateOfBirth.HasValue)
        {
            var dob = customer.DateOfBirth.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            eventMessage.Tokens.Add(new Token("Customer.DateofBirth", dob));
        }
    }
}
