namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Family Event product identity: ProductTypeExtension.SystemMode == FamilyEvents.
/// </summary>
public class FamilyEventProductService : IFamilyEventProductService
{
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;

    public FamilyEventProductService(IProductTypeExtensionsService productTypeExtensionsService)
    {
        _productTypeExtensionsService = productTypeExtensionsService;
    }

    /// <inheritdoc />
    public Task<bool> IsFamilyEventProductAsync(int productId)
    {
        if (productId <= 0)
            return Task.FromResult(false);

        var extension = _productTypeExtensionsService.GetProductTypeExtensionByProductId(
            productId,
            CoreSystemHelper.RecordType.Configuration);

        var isFamilyEvent = extension != null &&
            extension.ProductTypeId == CoreSystemHelper.SystemMode.FamilyEvents;

        return Task.FromResult(isFamilyEvent);
    }
}
