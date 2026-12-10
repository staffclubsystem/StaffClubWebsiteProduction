using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Copies billing address fields onto the customer profile when those profile fields are empty.
/// </summary>
public interface ICustomerProfileAddressSyncService
{
    /// <summary>
    /// For each customer profile address field that is empty, copy from <paramref name="billingAddress"/>.
    /// Does not change <see cref="Customer.Email"/>. No-op when nothing to update.
    /// </summary>
    Task CopyBillingAddressToCustomerProfileIfEmptyAsync(Customer customer, Address billingAddress);
}
