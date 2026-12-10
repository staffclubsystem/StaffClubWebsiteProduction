namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Identifies Family Event products via Apollo Product Type Extension.
/// </summary>
public interface IFamilyEventProductService
{
    /// <summary>
    /// Returns true when the product has SystemMode.FamilyEvents configuration.
    /// </summary>
    Task<bool> IsFamilyEventProductAsync(int productId);
}
