using Nop.Core.Domain.Common;
using Nop.Web.Models.Common;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Reads per-shipping-method address field settings (same keys as OPC checkout seeds).
/// Lives in Core so order display does not depend on NopStation OPC.
/// </summary>
public interface IShippingMethodAddressFieldReader
{
    string GetMethodKey(string shippingMethodName, bool pickupInStore);

    Task<AddressSettings> GetAddressSettingsForMethodAsync(string methodKey);

    Task<AddressSettings> GetAddressSettingsForOrderAsync(string shippingMethodName, bool pickupInStore);

    Task<bool> GetEmailEnabledForMethodAsync(string methodKey);

    Task ApplyDeliveryAddressDisplayAsync(AddressModel addressModel, string shippingMethodName, bool pickupInStore);
}
