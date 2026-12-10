using Nop.Core.Domain.Customers;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public interface IClubMembershipService
{
    Task<Customer> GetCustomerByMemberServiceNumberAsync(string msn);

    Task SetMemberServiceNumberAsync(int customerId, string msn);

    Task<string> GetMemberServiceNumberAsync(int customerId);

    Task<IList<Customer>> SearchMembershipRequestsAsync(string firstName, string lastName, string msn, string email);

    Task<IList<Customer>> SearchInactiveMembersAsync(string firstName, string lastName, string msn, string email);

    Task<IList<Customer>> SearchActiveMembersAsync(string firstName, string lastName, string msn, string email);

    Task ActivateAsync(Customer customer, bool sendWelcome, int languageId);

    Task MakeAssociateAsync(Customer customer, bool sendWelcome, int languageId);

    Task ResolveAndActivateAsync(int? requestCustomerId, int targetCustomerId, string emailOverride, int languageId);

    Task ResolveAndMakeAssociateAsync(int? requestCustomerId, int targetCustomerId, string emailOverride, int languageId);

    Task EnsureMembershipRoleAsync(Customer customer, string roleSystemName);

    Task<bool> IsAssociateMemberAsync(Customer customer);
}
