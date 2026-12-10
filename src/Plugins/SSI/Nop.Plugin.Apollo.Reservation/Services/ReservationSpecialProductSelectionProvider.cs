using Nop.Core;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Seo;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Services;

/// <summary>
/// Claims Reservation-owned products and launches the Reservation selection journey for a Core handoff.
/// </summary>
public class ReservationComplexProductSelectionProvider : IComplexProductSelectionProvider
{
    public const string PROVIDER_SYSTEMNAME = "Apollo.Reservation";

    private readonly IApolloCoreService _apolloCoreService;
    private readonly IProductService _productService;
    private readonly ISettingService _settingService;
    private readonly IStoreContext _storeContext;
    private readonly IUrlRecordService _urlRecordService;

    public ReservationComplexProductSelectionProvider(
        IApolloCoreService apolloCoreService,
        IProductService productService,
        ISettingService settingService,
        IStoreContext storeContext,
        IUrlRecordService urlRecordService)
    {
        _apolloCoreService = apolloCoreService;
        _productService = productService;
        _settingService = settingService;
        _storeContext = storeContext;
        _urlRecordService = urlRecordService;
    }

    /// <inheritdoc />
    public string SystemName => ApolloDefaults.SystemName;

    /// <inheritdoc />
    public int Priority => 100;

    /// <inheritdoc />
    public async Task<bool> CanHandleAsync(ComplexProductSelectionRequest request)
    {
        var selectedProductId = request.ProductVariantId.GetValueOrDefault(request.ProductId);
        var product = await _productService.GetProductByIdAsync(selectedProductId);
        if (product == null || product.Deleted)
            return false;

        if (_apolloCoreService.IsAccommodation(product) || 
            _apolloCoreService.IsCalendarRental(product) || 
            _apolloCoreService.IsReservationSite(product))
            return true;

        if (product.ParentGroupedProductId <= 0)
            return false;

        var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);

        return parentProduct != null &&
               (_apolloCoreService.IsAccommodation(parentProduct) || 
                _apolloCoreService.IsCalendarRental(parentProduct) || 
                _apolloCoreService.IsReservationSite(parentProduct));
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
            if (parentProduct != null &&
                (_apolloCoreService.IsAccommodation(parentProduct) || 
                 _apolloCoreService.IsCalendarRental(parentProduct) || 
                 _apolloCoreService.IsReservationSite(parentProduct)))
            {
                launchProduct = parentProduct;
            }
        }

        var seName = await _urlRecordService.GetSeNameAsync(launchProduct);
        if (string.IsNullOrWhiteSpace(seName))
            return string.Empty;

        var store = await _storeContext.GetCurrentStoreAsync();
        var settings = await _settingService.LoadSettingAsync<ApolloReservationSettings>(store.Id);
        var routePrefix = string.IsNullOrWhiteSpace(settings.AccommodationURLPattern)
            ? "accommodation"
            : settings.AccommodationURLPattern.Trim('/');

        return $"/{routePrefix}/{Uri.EscapeDataString(seName)}?handoff={Uri.EscapeDataString(handoff.Token)}";
    }
}
