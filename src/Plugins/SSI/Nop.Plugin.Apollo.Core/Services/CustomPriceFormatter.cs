using Nop.Core;
using Nop.Core.Infrastructure;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Tax;
using Nop.Services.Catalog;
using Nop.Services.Directory;
using Nop.Services.Localization;

using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Price formatter
/// </summary>
public partial class CustomPriceFormatter : PriceFormatter
{

    #region Fields

    #endregion

    #region Ctor

    public CustomPriceFormatter(CurrencySettings currencySettings,
        ICurrencyService currencyService,
        ILocalizationService localizationService,
        IMeasureService measureService,
        IPriceCalculationService priceCalculationService,
        IWorkContext workContext,
        TaxSettings taxSettings) : base(currencySettings,
            currencyService,
            localizationService,
            measureService,
            priceCalculationService,
            workContext,
            taxSettings
        )
    {
    }

    #endregion

    #region Methods

    /// <summary>
    /// Formats the price of rental product (with rental period)
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="price">Price</param>
    /// <returns>Rental product price with period</returns>
    public async override Task<string> FormatRentalProductPeriodAsync(Product product, string price)
    {
        string result = string.Empty;

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        ArgumentNullException.ThrowIfNull(product);

        if (!product.IsRental)
            return price;

        if (string.IsNullOrWhiteSpace(price))
            return price;

        if (apolloCoreService.IsCalendarRental(product))
        {
            var priceFormatter = EngineContext.Current.Resolve<IPriceFormatter>();
            price = await priceFormatter.FormatPriceAsync(product.Price);
        }
        else if (apolloCoreService.IsRental(product) && product.RentalPriceLength == 9999)
        {
            result = string.Format(await _localizationService.GetResourceAsync("Products.Price.Rental.Days"), price, 1);
            return result;
        }

        if (product.Price == 0)
        {
            // use Availability cost
        }
        else
        {
            result = product.RentalPricePeriod switch
            {
                RentalPricePeriod.Days => string.Format(await _localizationService.GetResourceAsync("Products.Price.Rental.Days"), price, product.RentalPriceLength),
                RentalPricePeriod.Weeks => string.Format(await _localizationService.GetResourceAsync("Products.Price.Rental.Weeks"), price, product.RentalPriceLength),
                RentalPricePeriod.Months => string.Format(await _localizationService.GetResourceAsync("Products.Price.Rental.Months"), price, product.RentalPriceLength),
                RentalPricePeriod.Years => string.Format(await _localizationService.GetResourceAsync("Products.Price.Rental.Years"), price, product.RentalPriceLength),
                _ => throw new NopException("Not supported rental period"),
            };
        }

        return result;
    }

    #endregion

}