using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Services.Customers;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Field-by-field backfill of empty customer profile address details from a billing address.
/// </summary>
public class CustomerProfileAddressSyncService : ICustomerProfileAddressSyncService
{
    private readonly ICustomerService _customerService;

    public CustomerProfileAddressSyncService(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    /// <inheritdoc />
    public async Task CopyBillingAddressToCustomerProfileIfEmptyAsync(Customer customer, Address billingAddress)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(billingAddress);

        var changed = false;

        if (IsEmpty(customer.FirstName) && !IsEmpty(billingAddress.FirstName))
        {
            customer.FirstName = billingAddress.FirstName;
            changed = true;
        }

        if (IsEmpty(customer.LastName) && !IsEmpty(billingAddress.LastName))
        {
            customer.LastName = billingAddress.LastName;
            changed = true;
        }

        if (IsEmpty(customer.Company) && !IsEmpty(billingAddress.Company))
        {
            customer.Company = billingAddress.Company;
            changed = true;
        }

        if (IsEmpty(customer.StreetAddress) && !IsEmpty(billingAddress.Address1))
        {
            customer.StreetAddress = billingAddress.Address1;
            changed = true;
        }

        if (IsEmpty(customer.StreetAddress2) && !IsEmpty(billingAddress.Address2))
        {
            customer.StreetAddress2 = billingAddress.Address2;
            changed = true;
        }

        if (IsEmpty(customer.City) && !IsEmpty(billingAddress.City))
        {
            customer.City = billingAddress.City;
            changed = true;
        }

        if (IsEmpty(customer.County) && !IsEmpty(billingAddress.County))
        {
            customer.County = billingAddress.County;
            changed = true;
        }

        if (IsEmpty(customer.ZipPostalCode) && !IsEmpty(billingAddress.ZipPostalCode))
        {
            customer.ZipPostalCode = billingAddress.ZipPostalCode;
            changed = true;
        }

        if ((customer.CountryId <= 0) && billingAddress.CountryId is int countryId and > 0)
        {
            customer.CountryId = countryId;
            changed = true;
        }

        if ((customer.StateProvinceId <= 0) && billingAddress.StateProvinceId is int stateId and > 0)
        {
            customer.StateProvinceId = stateId;
            changed = true;
        }

        if (IsEmpty(customer.Phone) && !IsEmpty(billingAddress.PhoneNumber))
        {
            customer.Phone = billingAddress.PhoneNumber;
            changed = true;
        }

        if (IsEmpty(customer.Fax) && !IsEmpty(billingAddress.FaxNumber))
        {
            customer.Fax = billingAddress.FaxNumber;
            changed = true;
        }

        // Never copy billing email onto Customer.Email (login identity).

        if (changed)
            await _customerService.UpdateCustomerAsync(customer);
    }

    private static bool IsEmpty(string value) => string.IsNullOrWhiteSpace(value);
}
