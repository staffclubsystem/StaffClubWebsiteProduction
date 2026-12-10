using Nop.Services.Catalog;
using Nop.Services.Seo;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

/// <summary>
/// Claims Family Events and OrderWorkflow products and launches their standard product-selection journey.
/// </summary>
public class OrderWorkflowComplexProductSelectionProvider : IComplexProductSelectionProvider
{
    public const string PROVIDER_SYSTEMNAME = "Apollo.OrderWorkflow";

    private readonly IApolloCoreService _apolloCoreService;
    private readonly IProductService _productService;
    private readonly IUrlRecordService _urlRecordService;

    public OrderWorkflowComplexProductSelectionProvider(
        IApolloCoreService apolloCoreService,
        IProductService productService,
        IUrlRecordService urlRecordService)
    {
        _apolloCoreService = apolloCoreService;
        _productService = productService;
        _urlRecordService = urlRecordService;
    }

    /// <inheritdoc />
    public string SystemName => SystemHelper.OrderWorkflowDefaults.SystemName;

    /// <inheritdoc />
    public int Priority => 100;

    /// <inheritdoc />
    public async Task<bool> CanHandleAsync(ComplexProductSelectionRequest request)
    {
        var selectedProductId = request.ProductVariantId.GetValueOrDefault(request.ProductId);
        var product = await _productService.GetProductByIdAsync(selectedProductId);
        if (product == null || product.Deleted)
            return false;

        if (IsSupportedProduct(product))
            return true;

        if (product.ParentGroupedProductId <= 0)
            return false;

        var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
        return parentProduct != null && IsSupportedProduct(parentProduct);
    }

    /// <inheritdoc />
    public async Task<string> CreateLaunchUrlAsync(ComplexProductSelectionHandoff handoff)
    {
        var selectedProductId = handoff.ProductVariantId > 0 ? handoff.ProductVariantId : handoff.ProductId;
        var product = await _productService.GetProductByIdAsync(selectedProductId);
        if (product == null)
            return string.Empty;

        var launchProduct = product;
        if (product.ParentGroupedProductId > 0)
        {
            var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentProduct != null && IsSupportedProduct(parentProduct))
                launchProduct = parentProduct;
        }

        var seName = await _urlRecordService.GetSeNameAsync(launchProduct);
        if (string.IsNullOrWhiteSpace(seName))
            return string.Empty;

        return $"/{Uri.EscapeDataString(seName)}?handoff={Uri.EscapeDataString(handoff.Token)}";
    }

    private bool IsSupportedProduct(Nop.Core.Domain.Catalog.Product product)
    {
        return _apolloCoreService.IsFamilyEvent(product) || _apolloCoreService.IsOrderWorkflow(product);
    }
}
