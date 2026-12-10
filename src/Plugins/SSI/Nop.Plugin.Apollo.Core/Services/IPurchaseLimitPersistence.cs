using Nop.Core.Domain.Catalog;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Extension point for persisting per-product purchase limits from admin.
/// </summary>
public interface IPurchaseLimitPersistence
{
    Task SaveLimitsAsync(Product product, int quantityPurchaseLimit, 
        int dailyPurchaseLimit, int weeklyPurchaseLimit,
        int monthlyPurchaseLimit, int yearlyPurchaseLimit);
}
