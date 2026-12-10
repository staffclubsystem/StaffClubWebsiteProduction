using System.Globalization;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Data;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Shipping;
using Nop.Services.Localization;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Security;
using Nop.Services.Shipping.Date;
using Nop.Services.Stores;
using Nop.Services.Vendors;

using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Product service
/// </summary>
public partial class CustomProductService : ProductService
{

    #region Fields

    #endregion

    #region Ctor
    public CustomProductService(CatalogSettings catalogSettings,
        CommonSettings commonSettings,
        IAclService aclService,
        IDateRangeService dateRangeService,
        ILanguageService languageService,
        ILocalizationService localizationService,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IRepository<Category> categoryRepository,
        IRepository<CrossSellProduct> crossSellProductRepository,
        IRepository<DiscountProductMapping> discountProductMappingRepository,
        IRepository<LocalizedProperty> localizedPropertyRepository,
        IRepository<Manufacturer> manufacturerRepository,
        IRepository<Product> productRepository,
        IRepository<ProductAttributeCombination> productAttributeCombinationRepository,
        IRepository<ProductAttributeMapping> productAttributeMappingRepository,
        IRepository<ProductCategory> productCategoryRepository,
        IRepository<ProductManufacturer> productManufacturerRepository,
        IRepository<ProductPicture> productPictureRepository,
        IRepository<ProductProductTagMapping> productTagMappingRepository,
        IRepository<ProductReview> productReviewRepository,
        IRepository<ProductReviewHelpfulness> productReviewHelpfulnessRepository,
        IRepository<ProductSpecificationAttribute> productSpecificationAttributeRepository,
        IRepository<ProductTag> productTagRepository,
        IRepository<ProductVideo> productVideoRepository,
        IRepository<ProductWarehouseInventory> productWarehouseInventoryRepository,
        IRepository<RelatedProduct> relatedProductRepository,
        IRepository<Shipment> shipmentRepository,
        IRepository<StockQuantityHistory> stockQuantityHistoryRepository,
        IRepository<TierPrice> tierPriceRepository,
        ISearchPluginManager searchPluginManager,
        IRepository<Warehouse> warehouseRepository,
        IStaticCacheManager staticCacheManager,
        IVendorService vendorService,
        IStoreService storeService,
        IStoreMappingService storeMappingService,
        IWorkContext workContext,
        LocalizationSettings localizationSettings,
        ICustomerService customerService) : base(catalogSettings,
            aclService,
            customerService,
            dateRangeService,
            languageService,
            localizationService,
            productAttributeParser,
            productAttributeService,
            categoryRepository,
            crossSellProductRepository,
            discountProductMappingRepository,
            localizedPropertyRepository,
            manufacturerRepository,
            productRepository,
            productAttributeCombinationRepository,
            productAttributeMappingRepository,
            productCategoryRepository,
            productManufacturerRepository,
            productPictureRepository,
            productTagMappingRepository,
            productSpecificationAttributeRepository,
            productTagRepository,
            productVideoRepository,
            productWarehouseInventoryRepository,
            relatedProductRepository,
            shipmentRepository,
            stockQuantityHistoryRepository,
            tierPriceRepository,
            searchPluginManager,
            staticCacheManager,
            vendorService,
            storeMappingService,
            workContext,
            localizationSettings)
    {
    }

    #endregion

    #region Products

    /// <summary>
    /// Get number of rental periods (price ratio)
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>Number of rental periods</returns>
    public override int GetRentalPeriods(Product product, DateTime startDate, DateTime endDate)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (!product.IsRental)
            return 1;

        if (startDate.CompareTo(endDate) >= 0)
            return 1;

        int totalPeriods;
        if (product.RentalPriceLength != 9999)
        {
            switch (product.RentalPricePeriod)
            {
                case RentalPricePeriod.Days:
                    {
                        var totalDaysToRent = Math.Max((endDate - startDate).TotalDays, 1); // don't count the first day as +1
                        var configuredPeriodDays = product.RentalPriceLength;
                        totalPeriods = Convert.ToInt32(Math.Ceiling(totalDaysToRent / configuredPeriodDays));
                    }
                    break;
                case RentalPricePeriod.Weeks:
                    {
                        var totalDaysToRent = Math.Max((endDate - startDate).TotalDays, 1);
                        var configuredPeriodDays = 7 * product.RentalPriceLength;
                        totalPeriods = Convert.ToInt32(Math.Ceiling(totalDaysToRent / configuredPeriodDays));
                    }
                    break;
                case RentalPricePeriod.Months:
                    {
                        //Source: http://stackoverflow.com/questions/4638993/difference-in-months-between-two-dates
                        var totalMonthsToRent = (endDate.Year - startDate.Year) * 12 + endDate.Month - startDate.Month;
                        if (startDate.AddMonths(totalMonthsToRent) < endDate)
                            //several days added (not full month)
                            totalMonthsToRent++;

                        var configuredPeriodMonths = product.RentalPriceLength;
                        totalPeriods = Convert.ToInt32(Math.Ceiling((double)totalMonthsToRent / configuredPeriodMonths));
                    }
                    break;
                case RentalPricePeriod.Years:
                    {
                        var totalDaysToRent = Math.Max((endDate - startDate).TotalDays, 1);
                        var configuredPeriodDays = 365 * product.RentalPriceLength;
                        totalPeriods = Convert.ToInt32(Math.Ceiling(totalDaysToRent / configuredPeriodDays));
                    }
                    break;
                default:
                    throw new Exception("Not supported rental period");
            }
        }
        else
        {
            var totalDaysToRent = Math.Max((endDate - startDate).TotalDays, 1); // don't count the first day as +1
            totalPeriods = Convert.ToInt32(Math.Ceiling(totalDaysToRent));
        }

        return totalPeriods;
    }

    /// <summary>
    /// Formats start/end date for rental product
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="date">Date</param>
    /// <returns>Formatted date</returns>
    public override string? FormatRentalDate(Product product, DateTime date)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (!product.IsRental)
            return null;

        return date.ToString(GetLocalisedDisplayShortDateFormat().GetAwaiter().GetResult(), CultureInfo.InvariantCulture);
    }

    #endregion

    #region Methods

    protected async Task<string> GetLocalisedDisplayShortDateFormat()  //Copied from ApolloCoreService
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        string shortDatePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortDatePattern;

        string toShortFormat = "dd/MM/yyyy"; // Default pattern
        if (shortDatePattern.Contains("."))
            toShortFormat = "dd.MM.yyyy"; // Default pattern

        if (shortDatePattern.Contains("M/d/") || shortDatePattern.Contains("MM/dd/"))
            toShortFormat = "MM/dd/yyyy";
        else if (shortDatePattern.Contains("M.d.") || shortDatePattern.Contains("MM.dd."))
            toShortFormat = "MM.dd.yyyy";

        return (toShortFormat);
    }

    #endregion

}