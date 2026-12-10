using Nop.Plugin.Apollo.Core.Areas.Admin.Models;
using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Core.Areas.Admin.Factories;

public partial class PurchaseLimitAdminModelFactory : IPurchaseLimitAdminModelFactory
{
    private readonly IProductTypeExtensionsService _productTypeExtensionsService;

    public PurchaseLimitAdminModelFactory(IProductTypeExtensionsService productTypeExtensionsService)
    {
        _productTypeExtensionsService = productTypeExtensionsService;
    }

    public Task<PurchaseLimitAdminModel> PreparePurchaseLimitAdminModelAsync(int productId)
    {
        var extension = _productTypeExtensionsService.GetProductTypeExtensionByProductId(productId,
            CoreSystemHelper.RecordType.Setting, CoreSystemHelper.SystemMode.System);

        var model = new PurchaseLimitAdminModel
        {
            ProductId = productId,
            QuantityPurchaseLimit = NormalizePurchaseLimit(extension?.Quantity),
            DailyPurchaseLimit = NormalizePurchaseLimit(extension?.DailyPurchaseLimit),
            WeeklyPurchaseLimit = NormalizePurchaseLimit(extension?.WeeklyPurchaseLimit),
            MonthlyPurchaseLimit = NormalizePurchaseLimit(extension?.MonthlyPurchaseLimit),
            YearlyPurchaseLimit = NormalizePurchaseLimit(extension?.YearlyPurchaseLimit)
        };

        return Task.FromResult(model);
    }

    private static int NormalizePurchaseLimit(int? limit)
    {
        return limit is > 0 ? limit.Value : 0;
    }
}
