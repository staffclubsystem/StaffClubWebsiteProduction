using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Defines an extension point for plugin-specific purchase-limit validation.
/// </summary>
public interface IPurchaseLimitValidator
{
    /// <summary>
    /// Gets purchase-limit warnings for the requested cart quantity.
    /// </summary>
    Task<IList<string>> GetWarningsAsync(Customer customer, Product product, int quantity,
        bool isAccommodation, int cartLineCountForProduct);
}
