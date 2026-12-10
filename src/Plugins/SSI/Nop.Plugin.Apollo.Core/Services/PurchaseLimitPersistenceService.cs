using Nop.Core.Domain.Catalog;
using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Services;

public class PurchaseLimitPersistenceService : IPurchaseLimitPersistence
{
    private readonly IProductTypeExtensionsService _productTypeExtensionsService;

    public PurchaseLimitPersistenceService(IProductTypeExtensionsService productTypeExtensionsService)
    {
        _productTypeExtensionsService = productTypeExtensionsService;
    }

    public async Task SaveLimitsAsync(Product product, int quantityPurchaseLimit, 
        int dailyPurchaseLimit, int weeklyPurchaseLimit,
        int monthlyPurchaseLimit, int yearlyPurchaseLimit)
    {
        ArgumentNullException.ThrowIfNull(product);

        var extension = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id,
            CoreSystemHelper.RecordType.Setting, CoreSystemHelper.SystemMode.System);

        if (extension == null)
        {
            extension = new ProductTypeExtension
            {
                ProductId = product.Id,
                ProductTypeId = CoreSystemHelper.SystemMode.System,
                RecordTypeId = CoreSystemHelper.RecordType.Setting,
                RecordStatusId = CoreSystemHelper.RecordStatus.Initialised,
                AvailabilityStartDate = DateTime.UtcNow,
                AvailabilityEndDate = DateTime.UtcNow,
                Quantity = quantityPurchaseLimit,
                DailyPurchaseLimit = dailyPurchaseLimit,
                WeeklyPurchaseLimit = weeklyPurchaseLimit,
                MonthlyPurchaseLimit = monthlyPurchaseLimit,
                YearlyPurchaseLimit = yearlyPurchaseLimit
            };

            await _productTypeExtensionsService.InsertProductTypeExtension(extension);
            return;
        }

        extension.Quantity = quantityPurchaseLimit;
        extension.DailyPurchaseLimit = dailyPurchaseLimit;
        extension.WeeklyPurchaseLimit = weeklyPurchaseLimit;
        extension.MonthlyPurchaseLimit = monthlyPurchaseLimit;
        extension.YearlyPurchaseLimit = yearlyPurchaseLimit;

        await _productTypeExtensionsService.UpdateProductTypeExtension(extension);
    }
}
