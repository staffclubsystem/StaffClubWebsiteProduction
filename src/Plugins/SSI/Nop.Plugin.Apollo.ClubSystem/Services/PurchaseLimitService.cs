using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Localization;
using Nop.Services.Orders;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class PurchaseLimitService : IPurchaseLimitValidator
{
    private readonly ILocalizationService _localizationService;
    private readonly IOrderService _orderService;
    private readonly IProductTypeExtensionsService _productTypeExtensionsService;

    public PurchaseLimitService(ILocalizationService localizationService,
        IOrderService orderService,
        IProductTypeExtensionsService productTypeExtensionsService)
    {
        _localizationService = localizationService;
        _orderService = orderService;
        _productTypeExtensionsService = productTypeExtensionsService;
    }

    public async Task<IList<string>> GetWarningsAsync(Customer customer, Product product, int quantity,
        bool isAccommodation, int cartLineCountForProduct)
    {
        var warnings = new List<string>();
        var limits = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id,
            CoreSystemHelper.RecordType.Setting, CoreSystemHelper.SystemMode.System);

        if (limits == null)
            return warnings;

        if (isAccommodation)
        {
            if (limits.WeeklyPurchaseLimit > 0 && cartLineCountForProduct > limits.WeeklyPurchaseLimit)
                warnings.Add(string.Format(await _localizationService.GetResourceAsync("ShoppingCart.PurchaseWeeklyLimit"),
                    limits.WeeklyPurchaseLimit));

            return warnings;
        }

        var now = DateTime.UtcNow;

        if (limits.DailyPurchaseLimit > 0)
        {
            var startOfDay = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0, DateTimeKind.Utc);
            var warning = await CheckOrderHistoryLimitAsync(customer.Id, product.Id, quantity,
                limits.DailyPurchaseLimit, startOfDay, now, "ShoppingCart.PurchaseDailyLimit");
            if (warning != null)
            {
                warnings.Add(warning);
                return warnings;
            }
        }

        if (limits.WeeklyPurchaseLimit > 0)
        {
            var warning = await CheckOrderHistoryLimitAsync(customer.Id, product.Id, quantity,
                limits.WeeklyPurchaseLimit, now.AddDays(-7), now, "ShoppingCart.PurchaseWeeklyLimit");
            if (warning != null)
            {
                warnings.Add(warning);
                return warnings;
            }
        }

        if (limits.MonthlyPurchaseLimit > 0)
        {
            var startOfMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var warning = await CheckOrderHistoryLimitAsync(customer.Id, product.Id, quantity,
                limits.MonthlyPurchaseLimit, startOfMonth, now, "ShoppingCart.PurchaseMonthlyLimit");
            if (warning != null)
            {
                warnings.Add(warning);
                return warnings;
            }
        }

        if (limits.YearlyPurchaseLimit > 0)
        {
            var startOfYear = new DateTime(now.Year, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var warning = await CheckOrderHistoryLimitAsync(customer.Id, product.Id, quantity,
                limits.YearlyPurchaseLimit, startOfYear, now, "ShoppingCart.PurchaseYearlyLimit");
            if (warning != null)
                warnings.Add(warning);
        }

        return warnings;
    }

    private async Task<string?> CheckOrderHistoryLimitAsync(int customerId, int productId, int quantity,
        int limit, DateTime createdFromUtc, DateTime createdToUtc, string localeKey)
    {
        var orderedQuantity = await GetOrderedQuantityAsync(customerId, productId, createdFromUtc, createdToUtc);
        var remainingQuantity = limit - orderedQuantity;

        if (quantity > remainingQuantity)
            return string.Format(await _localizationService.GetResourceAsync(localeKey), limit);

        return null;
    }

    private async Task<int> GetOrderedQuantityAsync(int customerId, int productId,
        DateTime createdFromUtc, DateTime createdToUtc)
    {
        var orders = await _orderService.SearchOrdersAsync(customerId: customerId,
            productId: productId,
            createdFromUtc: createdFromUtc,
            createdToUtc: createdToUtc,
            osIds: new List<int>
            {
                (int)OrderStatus.Pending,
                (int)OrderStatus.Processing,
                (int)OrderStatus.Complete
            });

        var orderedQuantity = 0;
        foreach (var order in orders)
        {
            var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
            orderedQuantity += orderItems.Where(item => item.ProductId == productId).Sum(item => item.Quantity);
        }

        return orderedQuantity;
    }
}
