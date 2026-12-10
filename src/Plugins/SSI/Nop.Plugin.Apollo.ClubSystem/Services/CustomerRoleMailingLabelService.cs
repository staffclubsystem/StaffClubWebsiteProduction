using Nop.Core;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public interface ICustomerRoleMailingLabelService
{
    /// <summary>
    /// Loads all customers in the role (sorted by last name) with MSN and address for PDF labels.
    /// </summary>
    Task<IList<MailingLabelCustomerDto>> GetMailingLabelCustomersByRoleIdAsync(int customerRoleId);
}

public class CustomerRoleMailingLabelService : ICustomerRoleMailingLabelService
{
    private readonly ICustomerService _customerService;
    private readonly IClubMembershipService _clubMembershipService;
    private readonly IAddressService _addressService;
    private readonly IStateProvinceService _stateProvinceService;

    public CustomerRoleMailingLabelService(
        ICustomerService customerService,
        IClubMembershipService clubMembershipService,
        IAddressService addressService,
        IStateProvinceService stateProvinceService)
    {
        _customerService = customerService;
        _clubMembershipService = clubMembershipService;
        _addressService = addressService;
        _stateProvinceService = stateProvinceService;
    }

    /// <inheritdoc />
    public async Task<IList<MailingLabelCustomerDto>> GetMailingLabelCustomersByRoleIdAsync(int customerRoleId)
    {
        if (customerRoleId <= 0)
            return new List<MailingLabelCustomerDto>();

        var role = await _customerService.GetCustomerRoleByIdAsync(customerRoleId);
        if (role == null)
            return new List<MailingLabelCustomerDto>();

        // All customers in role — no bad-email filter (client decision).
        var customers = await _customerService.GetAllCustomersAsync(
            customerRoleIds: new[] { customerRoleId },
            pageIndex: 0,
            pageSize: int.MaxValue);
        var ordered = customers
            .Where(c => c != null && !c.Deleted)
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .ToList();

        var result = new List<MailingLabelCustomerDto>();
        foreach (var customer in ordered)
        {
            var address = await ResolveAddressAsync(customer);
            var state = address != null
                ? await _stateProvinceService.GetStateProvinceByAddressAsync(address)
                : null;
            var msn = await _clubMembershipService.GetMemberServiceNumberAsync(customer.Id);

            result.Add(new MailingLabelCustomerDto
            {
                MemberServiceNumber = msn ?? string.Empty,
                FullName = $"{customer.FirstName} {customer.LastName}".Trim(),
                Address1 = address?.Address1 ?? string.Empty,
                Address2 = address?.Address2 ?? string.Empty,
                City = address?.City ?? string.Empty,
                StateProvinceName = state?.Name ?? string.Empty,
                ZipPostalCode = address?.ZipPostalCode ?? string.Empty
            });
        }

        return result;
    }

    private async Task<Address> ResolveAddressAsync(Customer customer)
    {
        var addresses = await _customerService.GetAddressesByCustomerIdAsync(customer.Id);
        if (addresses == null || addresses.Count == 0)
            return null;

        if (customer.ShippingAddressId.HasValue)
        {
            var shipping = addresses.FirstOrDefault(a => a.Id == customer.ShippingAddressId.Value);
            if (shipping != null)
                return shipping;
        }

        if (customer.BillingAddressId.HasValue)
        {
            var billing = addresses.FirstOrDefault(a => a.Id == customer.BillingAddressId.Value);
            if (billing != null)
                return billing;
        }

        return addresses.FirstOrDefault();
    }
}
