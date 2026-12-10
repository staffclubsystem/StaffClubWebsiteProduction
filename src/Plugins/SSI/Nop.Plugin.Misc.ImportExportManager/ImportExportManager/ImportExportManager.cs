using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Forums;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Vendors;
using Nop.Core.Infrastructure;
using Nop.Services.Attributes;
using Nop.Core.Domain.Security;
using Nop.Services;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.ExportImport.Help;
using Nop.Services.Forums;
using Nop.Services.Gdpr;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Shipping.Date;
using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;
using Nop.Services.ExportImport;
using Nop.Services.Logging;

using ClosedXML.Excel;

namespace Nop.Plugin.Misc.ImportExportManager;

/// <summary>
/// Export manager
/// </summary>
public partial class ProductExportManager : ExportManager
{

    #region Fields

    protected readonly IProductAttributeFormatter _productAttributeFormatter;
    protected readonly IStoreContext _storeContext;

    public static int ProductAttributeCellOffset = 2;

    #endregion

    #region Ctor

    public ProductExportManager(AddressSettings addressSettings,
        CatalogSettings catalogSettings,
        SecuritySettings securitySettings,
        ICustomerActivityService customerActivityService,
        CustomerSettings customerSettings,
        DateTimeSettings dateTimeSettings,
        ForumSettings forumSettings,
        IAddressService addressService,
        ICategoryService categoryService,
        ICountryService countryService,
        ICurrencyService currencyService,
        IAttributeFormatter<CustomerAttribute, CustomerAttributeValue> customerAttributeFormatter,
        ICustomerService customerService,
        IDateRangeService dateRangeService,
        IDateTimeHelper dateTimeHelper,
        IDiscountService discountService,
        IForumService forumService,
        IGdprService gdprService,
        IGenericAttributeService genericAttributeService,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ILocalizedEntityService localizedEntityService,
        IManufacturerService manufacturerService,
        IMeasureService measureService,
        INewsLetterSubscriptionService newsLetterSubscriptionService,
        IOrderService orderService,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductAttributeService productAttributeService,
        IProductService productService,
        IProductTagService productTagService,
        IProductTemplateService productTemplateService,
        IShipmentService shipmentService,
        ISpecificationAttributeService specificationAttributeService,
        IStateProvinceService stateProvinceService,
        IStoreMappingService storeMappingService,
        IStoreContext storeContext,
        IStoreService storeService,
        ITaxCategoryService taxCategoryService,
        IThumbService thumbService,
        IUrlRecordService urlRecordService,
        IVendorService vendorService,
        IWorkContext workContext,
        OrderSettings orderSettings,
        ProductEditorSettings productEditorSettings,
        IProductAttributeFormatter productAttributeFormatter) : base(addressSettings,
            catalogSettings,
            securitySettings,
            customerSettings,
            dateTimeSettings,
            forumSettings,
            addressService,
            customerAttributeFormatter,
            categoryService,
            countryService,
            currencyService,
            customerActivityService,
            customerService,
            dateRangeService,
            dateTimeHelper,
            discountService,
            forumService,
            gdprService,
            genericAttributeService,
            languageService,
            localizationService,
            localizedEntityService,
            manufacturerService,
            measureService,
            orderService,
            pictureService,
            priceFormatter,
            productAttributeService,
            productService,
            productTagService,
            productTemplateService,
            shipmentService,
            specificationAttributeService,
            stateProvinceService,
            storeMappingService,
            storeService,
            taxCategoryService,
            thumbService,
            urlRecordService,
            vendorService,
            workContext,
            orderSettings,
            productEditorSettings)
    {
        _productAttributeFormatter = productAttributeFormatter;
        _storeContext = storeContext;
    }

    #endregion

    #region Utilities

    public class ExportAttributeCombination
    {

        /// <summary>
        /// Gets or sets the product identifier
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the product identifier
        /// </summary>
        public int ProductId { get; set; }

        /// <summary>
        /// Gets or sets the attributes
        /// </summary>
        public string AttributesXml { get; set; }

        /// <summary>
        /// Gets or sets the stock quantity
        /// </summary>
        public int StockQuantity { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to allow orders when out of stock
        /// </summary>
        public bool AllowOutOfStockOrders { get; set; }

        /// <summary>
        /// Gets or sets the SKU
        /// </summary>
        public string Sku { get; set; }

        /// <summary>
        /// Gets or sets the manufacturer part number
        /// </summary>
        public string ManufacturerPartNumber { get; set; }

        /// <summary>
        /// Gets or sets the Global Trade Item Number (GTIN). These identifiers include UPC (in North America), EAN (in Europe), JAN (in Japan), and ISBN (for books).
        /// </summary>
        public string Gtin { get; set; }

        /// <summary>
        /// Gets or sets the attribute combination price. This way a store owner can override the default product price when this attribute combination is added to the cart. For example, you can give a discount this way.
        /// </summary>
        public decimal? OverriddenPrice { get; set; }

        /// <summary>
        /// Gets or sets the quantity when admin should be notified
        /// </summary>
        public int NotifyAdminForQuantityBelow { get; set; }

        /// <summary>
        /// Gets or sets the identifier of picture associated with this combination
        /// </summary>
        public int PictureId { get; set; }

    }

    /// <returns>A task that represents the asynchronous operation</returns>
    private PropertyManager<ExportAttributeCombination> GetAttributeCombinationManager()
    {
        var attributeCombinationProperties = new[]
        {
            new PropertyByName<ExportAttributeCombination>("AttributesXml", (p, _) => p.AttributesXml),
            new PropertyByName<ExportAttributeCombination>("Id", (p, _) => p.Id),
            new PropertyByName<ExportAttributeCombination>("ProductId", (p, _) => p.ProductId),
            new PropertyByName<ExportAttributeCombination>("StockQuantity", (p, _) => p.StockQuantity),
            new PropertyByName<ExportAttributeCombination>("AllowOutOfStockOrders", (p, _) => p.AllowOutOfStockOrders),
            new PropertyByName<ExportAttributeCombination>("Sku", (p, _) => p.Sku),
            new PropertyByName<ExportAttributeCombination>("ManufacturerPartNumber", (p, _) => p.ManufacturerPartNumber),
            new PropertyByName<ExportAttributeCombination>("Gtin", (p, _) => p.Gtin),
            new PropertyByName<ExportAttributeCombination>("OverriddenPrice", (p, _) => p.OverriddenPrice),
            new PropertyByName<ExportAttributeCombination>("NotifyAdminForQuantityBelow", (p, _) => p.NotifyAdminForQuantityBelow),
            new PropertyByName<ExportAttributeCombination>("PictureId", (p, _) => p.PictureId)
        };

        return new PropertyManager<ExportAttributeCombination>(attributeCombinationProperties, _catalogSettings);
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task<byte[]> ExportProductsToXlsxWithAttributesAsync(PropertyByName<Product>[] properties, PropertyByName<Product>[] localizedProperties, IEnumerable<Product> itemsToExport, IList<Language> languages)
    {
        var productAttributeManager = await GetProductAttributeManagerAsync(languages);
        var specificationAttributeManager = await GetSpecificationAttributeManagerAsync(languages);
        var tierPriceManager = await GetTierPriceManagerAsync(languages);
        var attributeCombinationManager = GetAttributeCombinationManager();

        await using var stream = new MemoryStream();
        // ok, we can run the real code of the sample now
        using (var workbook = new XLWorkbook())
        {
            // uncomment this line if you want the XML written out to the outputDir
            //xlPackage.DebugMode = true; 

            // get handles to the worksheets
            // Worksheet names cannot be more than 31 characters
            var worksheet = workbook.Worksheets.Add(nameof(Product));
            var fpWorksheet = workbook.Worksheets.Add("ProductsFilters");
            fpWorksheet.Visibility = XLWorksheetVisibility.VeryHidden;
            var fbaWorksheet = workbook.Worksheets.Add("ProductAttributesFilters");
            fbaWorksheet.Visibility = XLWorksheetVisibility.VeryHidden;
            var fsaWorksheet = workbook.Worksheets.Add("SpecificationAttributesFilters");
            fsaWorksheet.Visibility = XLWorksheetVisibility.VeryHidden;

            //create Headers and format them 
            var manager = new PropertyManager<Product>(properties, _catalogSettings, localizedProperties, languages);
            manager.WriteDefaultCaption(worksheet);

            var localizedWorksheets = new List<(Language Language, IXLWorksheet Worksheet)>();
            if (languages.Count >= 2)
            {
                foreach (var language in languages)
                {
                    var lws = workbook.Worksheets.Add(language.UniqueSeoCode);
                    localizedWorksheets.Add(new(language, lws));
                    manager.WriteLocalizedCaption(lws);
                }
            }

            var row = 2;
            foreach (var item in itemsToExport)
            {
                manager.CurrentObject = item;
                await manager.WriteDefaultToXlsxAsync(worksheet, row, fWorksheet: fpWorksheet);

                foreach (var lws in localizedWorksheets)
                {
                    manager.CurrentLanguage = lws.Language;
                    await manager.WriteLocalizedToXlsxAsync(lws.Worksheet, row, fWorksheet: fpWorksheet);
                }
                row++;

                if (_catalogSettings.ExportImportProductAttributes)
                    row = await ExportProductAttributesAsync(item, productAttributeManager, worksheet, localizedWorksheets, row, fbaWorksheet);

                if (_catalogSettings.ExportImportProductSpecificationAttributes)
                    row = await ExportSpecificationAttributesAsync(item, specificationAttributeManager, worksheet, localizedWorksheets, row, fsaWorksheet);

                if (_catalogSettings.ExportImportTierPrices)
                    row = await ExportTierPricesAsync(item, tierPriceManager, worksheet, localizedWorksheets, row, fsaWorksheet);

                if (_catalogSettings.ExportImportProductAttributes)
                    row = await ExportAttributeCombinations(item, attributeCombinationManager, worksheet, row, fsaWorksheet);
            }

            workbook.SaveAs(stream);
        }

        return stream.ToArray();
    }


    protected async Task<int> ExportAttributeCombinations(Product item, PropertyManager<ExportAttributeCombination> attributeManager, 
        IXLWorksheet worksheet, int row, IXLWorksheet faWorksheet)
    {

        var attributeCombinations = await (await _productAttributeService
            .GetAllProductAttributeCombinationsAsync(item.Id)).SelectAwait(async pac => new ExportAttributeCombination
            {
                AttributesXml = await _productAttributeFormatter.FormatAttributesAsync(item, pac.AttributesXml,
                await _workContext.GetCurrentCustomerAsync(), await _storeContext.GetCurrentStoreAsync(), " ", true, true, true, false),
                Id = pac.Id,
                ProductId = pac.ProductId,
                StockQuantity = pac.StockQuantity,
                AllowOutOfStockOrders = pac.AllowOutOfStockOrders,
                Sku = pac.Sku,
                ManufacturerPartNumber = pac.ManufacturerPartNumber,
                Gtin = pac.Gtin,
                OverriddenPrice = pac.OverriddenPrice,
                NotifyAdminForQuantityBelow = pac.NotifyAdminForQuantityBelow,                   
                PictureId = pac.PictureId.HasValue ? pac.PictureId.Value : 0
            }).ToListAsync();

        if (!attributeCombinations.Any())
            return row;

        attributeManager.WriteDefaultCaption(worksheet, row, ProductAttributeCellOffset);
        worksheet.Row(row).OutlineLevel = 1;
        worksheet.Row(row).Collapse();

        foreach (var exportProducAttribute in attributeCombinations)
        {
            row++;
            attributeManager.CurrentObject = exportProducAttribute;
            await attributeManager.WriteDefaultToXlsxAsync(worksheet, row, ProductAttributeCellOffset, faWorksheet);
            worksheet.Row(row).OutlineLevel = 1;
            worksheet.Row(row).Collapse();
        }

        return row + 1;
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task<object> GetCustomCustomerAttributesAsync(Customer customer, Language language)
    {
        return await _customerAttributeFormatter.FormatAttributesAsync(customer.CustomCustomerAttributesXML, ";");
    }

    /// <summary>
    /// Returns the list of limited to stores for a product separated by a ";"
    /// </summary>
    /// <param name="product">Product</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the list of store
    /// </returns>
    protected virtual async Task<object> GetLimitedToStoresAsync(Category category)
    {
        string limitedToStores = null;
        foreach (var storeMapping in await _storeMappingService.GetStoreMappingsAsync(category))
        {
            var store = await _storeService.GetStoreByIdAsync(storeMapping.StoreId);

            limitedToStores += _catalogSettings.ExportImportRelatedEntitiesByName ? store.Name : store.Id.ToString();

            limitedToStores += ";";
        }

        return limitedToStores;
    }

    #endregion

    #region Product Methods

    /// <summary>
    /// Export products to XLSX
    /// </summary>
    /// <param name="products">Products</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task<byte[]> ExportProductsToXlsxAsync(IEnumerable<Product> products)
    {
        var currentVendor = await _workContext.GetCurrentVendorAsync();
        var languages = await _languageService.GetAllLanguagesAsync(showHidden: true);

        var localizedProperties = new[]
        {
            new PropertyByName<Product>("ProductId", (p, _) => p.Id),
            new PropertyByName<Product>("Name", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.Name, l.Id, false)),
            new PropertyByName<Product>("ShortDescription", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.ShortDescription, l.Id, false)),
            new PropertyByName<Product>("FullDescription", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.FullDescription, l.Id, false)),
            new PropertyByName<Product>("MetaKeywords", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.MetaKeywords, l.Id, false)),
            new PropertyByName<Product>("MetaDescription", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.MetaDescription, l.Id, false)),
            new PropertyByName<Product>("MetaTitle", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.MetaTitle, l.Id, false)),
            new PropertyByName<Product>("SeName", async (p, l) => await _urlRecordService.GetSeNameAsync(p, l.Id, returnDefaultValue: false), await IgnoreExportProductPropertyAsync(p => p.Seo))
        };

        var properties = new[]
        {
            new PropertyByName<Product>("ProductId", (p, _) => p.Id),
            new PropertyByName<Product>("ProductType", (p, _) => p.ProductTypeId, await IgnoreExportProductPropertyAsync(p => p.ProductType))
            {
                DropDownElements = await ProductType.SimpleProduct.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("ParentGroupedProductId", (p, _) => p.ParentGroupedProductId, await IgnoreExportProductPropertyAsync(p => p.ProductType)),
            new PropertyByName<Product>("VisibleIndividually", (p, _) => p.VisibleIndividually, await IgnoreExportProductPropertyAsync(p => p.VisibleIndividually)),
            new PropertyByName<Product>("Name", (p, _) => p.Name),
            new PropertyByName<Product>("ShortDescription", (p, _) => p.ShortDescription),
            new PropertyByName<Product>("FullDescription", (p, _) => p.FullDescription),
            //vendor can't change this field
            new PropertyByName<Product>("Vendor", (p, _) => p.VendorId, await IgnoreExportProductPropertyAsync(p => p.Vendor) || currentVendor != null)
            {
                DropDownElements = (await _vendorService.GetAllVendorsAsync(showHidden: true)).Select(v => v as BaseEntity).ToSelectList(p => (p as Vendor)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("ProductTemplate", (p, _) => p.ProductTemplateId, await IgnoreExportProductPropertyAsync(p => p.ProductTemplate))
            {
                DropDownElements = (await _productTemplateService.GetAllProductTemplatesAsync()).Select(pt => pt as BaseEntity).ToSelectList(p => (p as ProductTemplate)?.Name ?? string.Empty)
            },
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.ProductTypeExtensionColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetBusinessTypeId(p.Id))
            {
                DropDownElements = await CoreSystemHelper.SystemMode.NoAccess.ToSelectListAsync(useLocalization: false),
                AllowBlank = true
            },
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.QuantityPurchaseLimitColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetLimitExtension(p.Id)?.Quantity ?? 0),
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.DailyPurchaseLimitColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetLimitExtension(p.Id)?.DailyPurchaseLimit ?? 0),
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.WeeklyPurchaseLimitColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetLimitExtension(p.Id)?.WeeklyPurchaseLimit ?? 0),
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.MonthlyPurchaseLimitColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetLimitExtension(p.Id)?.MonthlyPurchaseLimit ?? 0),
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.YearlyPurchaseLimitColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetLimitExtension(p.Id)?.YearlyPurchaseLimit ?? 0),
            //vendor can't change this field
            new PropertyByName<Product>("ShowOnHomepage", (p, _) => p.ShowOnHomepage, await IgnoreExportProductPropertyAsync(p => p.ShowOnHomepage) || currentVendor != null),
            //vendor can't change this field
            new PropertyByName<Product>("DisplayOrder", (p, _) => p.DisplayOrder, await IgnoreExportProductPropertyAsync(p => p.ShowOnHomepage) || currentVendor != null),
            new PropertyByName<Product>("MetaKeywords", (p, _) => p.MetaKeywords, await IgnoreExportProductPropertyAsync(p => p.Seo)),
            new PropertyByName<Product>("MetaDescription", (p, _) => p.MetaDescription, await IgnoreExportProductPropertyAsync(p => p.Seo)),
            new PropertyByName<Product>("MetaTitle", (p, _) => p.MetaTitle, await IgnoreExportProductPropertyAsync(p => p.Seo)),
            new PropertyByName<Product>("SeName", async (p, _) => await _urlRecordService.GetSeNameAsync(p, 0), await IgnoreExportProductPropertyAsync(p => p.Seo)),
            new PropertyByName<Product>("AllowCustomerReviews", (p, _) => p.AllowCustomerReviews, await IgnoreExportProductPropertyAsync(p => p.AllowCustomerReviews)),
            new PropertyByName<Product>("Published", (p, _) => p.Published, await IgnoreExportProductPropertyAsync(p => p.Published)),
            new PropertyByName<Product>("SKU", (p, _) => p.Sku),
            new PropertyByName<Product>("ManufacturerPartNumber", (p, _) => p.ManufacturerPartNumber, await IgnoreExportProductPropertyAsync(p => p.ManufacturerPartNumber)),
            new PropertyByName<Product>("Gtin", (p, _) => p.Gtin, await IgnoreExportProductPropertyAsync(p => p.GTIN)),
            new PropertyByName<Product>("IsGiftCard", (p, _) => p.IsGiftCard, await IgnoreExportProductPropertyAsync(p => p.IsGiftCard)),
            new PropertyByName<Product>("GiftCardType", (p, _) => p.GiftCardTypeId, await IgnoreExportProductPropertyAsync(p => p.IsGiftCard))
            {
                DropDownElements = await GiftCardType.Virtual.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("OverriddenGiftCardAmount", (p, _) => p.OverriddenGiftCardAmount, await IgnoreExportProductPropertyAsync(p => p.IsGiftCard)),
            new PropertyByName<Product>("RequireOtherProducts", (p, _) => p.RequireOtherProducts, await IgnoreExportProductPropertyAsync(p => p.RequireOtherProductsAddedToCart)),
            new PropertyByName<Product>("RequiredProductIds", (p, _) => p.RequiredProductIds, await IgnoreExportProductPropertyAsync(p => p.RequireOtherProductsAddedToCart)),
            new PropertyByName<Product>("AutomaticallyAddRequiredProducts", (p, _) => p.AutomaticallyAddRequiredProducts, await IgnoreExportProductPropertyAsync(p => p.RequireOtherProductsAddedToCart)),
            new PropertyByName<Product>("IsDownload", (p, _) => p.IsDownload, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("DownloadId", (p, _) => p.DownloadId, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("UnlimitedDownloads", (p, _) => p.UnlimitedDownloads, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("MaxNumberOfDownloads", (p, _) => p.MaxNumberOfDownloads, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("DownloadActivationType", (p, _) => p.DownloadActivationTypeId, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct))
            {
                DropDownElements = await DownloadActivationType.Manually.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("HasSampleDownload", (p, _) => p.HasSampleDownload, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("SampleDownloadId", (p, _) => p.SampleDownloadId, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("HasUserAgreement", (p, _) => p.HasUserAgreement, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("UserAgreementText", (p, _) => p.UserAgreementText, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("IsRecurring", (p, _) => p.IsRecurring, await IgnoreExportProductPropertyAsync(p => p.RecurringProduct)),
            new PropertyByName<Product>("RecurringCycleLength", (p, _) => p.RecurringCycleLength, await IgnoreExportProductPropertyAsync(p => p.RecurringProduct)),
            new PropertyByName<Product>("RecurringCyclePeriod", (p, _) => p.RecurringCyclePeriodId, await IgnoreExportProductPropertyAsync(p => p.RecurringProduct))
            {
                DropDownElements = await RecurringProductCyclePeriod.Days.ToSelectListAsync(useLocalization: false),
                AllowBlank = true
            },
            new PropertyByName<Product>("RecurringTotalCycles", (p, _) => p.RecurringTotalCycles, await IgnoreExportProductPropertyAsync(p => p.RecurringProduct)),
            new PropertyByName<Product>("IsRental", (p, _) => p.IsRental, await IgnoreExportProductPropertyAsync(p => p.IsRental)),
            new PropertyByName<Product>("RentalPriceLength", (p, _) => p.RentalPriceLength, await IgnoreExportProductPropertyAsync(p => p.IsRental)),
            new PropertyByName<Product>("RentalPricePeriod", (p, _) => p.RentalPricePeriodId, await IgnoreExportProductPropertyAsync(p => p.IsRental))
            {
                DropDownElements = await RentalPricePeriod.Days.ToSelectListAsync(useLocalization: false),
                AllowBlank = true
            },
            new PropertyByName<Product>("IsShipEnabled", (p, _) => p.IsShipEnabled),
            new PropertyByName<Product>("IsFreeShipping", (p, _) => p.IsFreeShipping, await IgnoreExportProductPropertyAsync(p => p.FreeShipping)),
            new PropertyByName<Product>("ShipSeparately", (p, _) => p.ShipSeparately, await IgnoreExportProductPropertyAsync(p => p.ShipSeparately)),
            new PropertyByName<Product>("AdditionalShippingCharge", (p, _) => p.AdditionalShippingCharge, await IgnoreExportProductPropertyAsync(p => p.AdditionalShippingCharge)),
            new PropertyByName<Product>("DeliveryDate", (p, _) => p.DeliveryDateId, await IgnoreExportProductPropertyAsync(p => p.DeliveryDate))
            {
                DropDownElements = (await _dateRangeService.GetAllDeliveryDatesAsync()).Select(dd => dd as BaseEntity).ToSelectList(p => (p as DeliveryDate)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("IsTaxExempt", (p, _) => p.IsTaxExempt),
            new PropertyByName<Product>("TaxCategory", (p, _) => p.TaxCategoryId)
            {
                DropDownElements = (await _taxCategoryService.GetAllTaxCategoriesAsync()).Select(tc => tc as BaseEntity).ToSelectList(p => (p as TaxCategory)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("ManageInventoryMethod", (p, _) => p.ManageInventoryMethodId)
            {
                DropDownElements = await ManageInventoryMethod.DontManageStock.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("ProductAvailabilityRange", (p, _) => p.ProductAvailabilityRangeId, await IgnoreExportProductPropertyAsync(p => p.ProductAvailabilityRange))
            {
                DropDownElements = (await _dateRangeService.GetAllProductAvailabilityRangesAsync()).Select(range => range as BaseEntity).ToSelectList(p => (p as ProductAvailabilityRange)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("UseMultipleWarehouses", (p, _) => p.UseMultipleWarehouses, await IgnoreExportProductPropertyAsync(p => p.UseMultipleWarehouses)),
            new PropertyByName<Product>("WarehouseId", (p, _) => p.WarehouseId, await IgnoreExportProductPropertyAsync(p => p.Warehouse)),
            new PropertyByName<Product>("StockQuantity", (p, _) => p.StockQuantity),
            new PropertyByName<Product>("DisplayStockAvailability", (p, _) => p.DisplayStockAvailability, await IgnoreExportProductPropertyAsync(p => p.DisplayStockAvailability)),
            new PropertyByName<Product>("DisplayStockQuantity", (p, _) => p.DisplayStockQuantity, await IgnoreExportProductPropertyAsync(p => p.DisplayStockAvailability)),
            new PropertyByName<Product>("MinStockQuantity", (p, _) => p.MinStockQuantity, await IgnoreExportProductPropertyAsync(p => p.MinimumStockQuantity)),
            new PropertyByName<Product>("LowStockActivity", (p, _) => p.LowStockActivityId, await IgnoreExportProductPropertyAsync(p => p.LowStockActivity))
            {
                DropDownElements = await LowStockActivity.Nothing.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("NotifyAdminForQuantityBelow", (p, _) => p.NotifyAdminForQuantityBelow, await IgnoreExportProductPropertyAsync(p => p.NotifyAdminForQuantityBelow)),
            new PropertyByName<Product>("BackorderMode", (p, _) => p.BackorderModeId, await IgnoreExportProductPropertyAsync(p => p.Backorders))
            {
                DropDownElements = await BackorderMode.NoBackorders.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("AllowBackInStockSubscriptions", (p, _) => p.AllowBackInStockSubscriptions, await IgnoreExportProductPropertyAsync(p => p.AllowBackInStockSubscriptions)),
            new PropertyByName<Product>("OrderMinimumQuantity", (p, _) => p.OrderMinimumQuantity, await IgnoreExportProductPropertyAsync(p => p.MinimumCartQuantity)),
            new PropertyByName<Product>("OrderMaximumQuantity", (p, _) => p.OrderMaximumQuantity, await IgnoreExportProductPropertyAsync(p => p.MaximumCartQuantity)),
            new PropertyByName<Product>("AllowedQuantities", (p, _) => p.AllowedQuantities, await IgnoreExportProductPropertyAsync(p => p.AllowedQuantities)),
            new PropertyByName<Product>("AllowAddingOnlyExistingAttributeCombinations", (p, _) => p.AllowAddingOnlyExistingAttributeCombinations, await IgnoreExportProductPropertyAsync(p => p.AllowAddingOnlyExistingAttributeCombinations)),
            new PropertyByName<Product>("NotReturnable", (p, _) => p.NotReturnable, await IgnoreExportProductPropertyAsync(p => p.NotReturnable)),
            new PropertyByName<Product>("DisableBuyButton", (p, _) => p.DisableBuyButton, await IgnoreExportProductPropertyAsync(p => p.DisableBuyButton)),
            new PropertyByName<Product>("DisableWishlistButton", (p, _) => p.DisableWishlistButton, await IgnoreExportProductPropertyAsync(p => p.DisableWishlistButton)),
            new PropertyByName<Product>("AvailableForPreOrder", (p, _) => p.AvailableForPreOrder, await IgnoreExportProductPropertyAsync(p => p.AvailableForPreOrder)),
            new PropertyByName<Product>("PreOrderAvailabilityStartDateTimeUtc", (p, _) => p.PreOrderAvailabilityStartDateTimeUtc, await IgnoreExportProductPropertyAsync(p => p.AvailableForPreOrder)),
            new PropertyByName<Product>("CallForPrice", (p, _) => p.CallForPrice, await IgnoreExportProductPropertyAsync(p => p.CallForPrice)),
            new PropertyByName<Product>("Price", (p, _) => p.Price),
            new PropertyByName<Product>("OldPrice", (p, _) => p.OldPrice, await IgnoreExportProductPropertyAsync(p => p.OldPrice)),
            new PropertyByName<Product>("ProductCost", (p, _) => p.ProductCost, await IgnoreExportProductPropertyAsync(p => p.ProductCost)),
            new PropertyByName<Product>("CustomerEntersPrice", (p, _) => p.CustomerEntersPrice, await IgnoreExportProductPropertyAsync(p => p.CustomerEntersPrice)),
            new PropertyByName<Product>("MinimumCustomerEnteredPrice", (p, _) => p.MinimumCustomerEnteredPrice, await IgnoreExportProductPropertyAsync(p => p.CustomerEntersPrice)),
            new PropertyByName<Product>("MaximumCustomerEnteredPrice", (p, _) => p.MaximumCustomerEnteredPrice, await IgnoreExportProductPropertyAsync(p => p.CustomerEntersPrice)),
            new PropertyByName<Product>("BasepriceEnabled", (p, _) => p.BasepriceEnabled, await IgnoreExportProductPropertyAsync(p => p.PAngV)),
            new PropertyByName<Product>("BasepriceAmount", (p, _) => p.BasepriceAmount, await IgnoreExportProductPropertyAsync(p => p.PAngV)),
            new PropertyByName<Product>("BasepriceUnit", (p, _) => p.BasepriceUnitId, await IgnoreExportProductPropertyAsync(p => p.PAngV))
            {
                DropDownElements = (await _measureService.GetAllMeasureWeightsAsync()).Select(mw => mw as BaseEntity).ToSelectList(p => (p as MeasureWeight)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("BasepriceBaseAmount", (p, _) => p.BasepriceBaseAmount, await IgnoreExportProductPropertyAsync(p => p.PAngV)),
            new PropertyByName<Product>("BasepriceBaseUnit", (p, _) => p.BasepriceBaseUnitId, await IgnoreExportProductPropertyAsync(p => p.PAngV))
            {
                DropDownElements = (await _measureService.GetAllMeasureWeightsAsync()).Select(mw => mw as BaseEntity).ToSelectList(p => (p as MeasureWeight)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("MarkAsNew", (p, _) => p.MarkAsNew, await IgnoreExportProductPropertyAsync(p => p.MarkAsNew)),
            new PropertyByName<Product>("MarkAsNewStartDateTimeUtc", (p, _) => p.MarkAsNewStartDateTimeUtc, await IgnoreExportProductPropertyAsync(p => p.MarkAsNew)),
            new PropertyByName<Product>("MarkAsNewEndDateTimeUtc", (p, _) => p.MarkAsNewEndDateTimeUtc, await IgnoreExportProductPropertyAsync(p => p.MarkAsNew)),
            new PropertyByName<Product>("Weight", (p, _) => p.Weight, await IgnoreExportProductPropertyAsync(p => p.Weight)),
            new PropertyByName<Product>("Length", (p, _) => p.Length, await IgnoreExportProductPropertyAsync(p => p.Dimensions)),
            new PropertyByName<Product>("Width", (p, _) => p.Width, await IgnoreExportProductPropertyAsync(p => p.Dimensions)),
            new PropertyByName<Product>("Height", (p, _) => p.Height, await IgnoreExportProductPropertyAsync(p => p.Dimensions)),
            new PropertyByName<Product>("Categories", async (p, _) =>  await GetCategoriesAsync(p)),
            new PropertyByName<Product>("Manufacturers", async (p, _) =>  await GetManufacturersAsync(p), await IgnoreExportProductPropertyAsync(p => p.Manufacturers)),
            new PropertyByName<Product>("ProductTags", async (p, _) =>  await GetProductTagsAsync(p), await IgnoreExportProductPropertyAsync(p => p.ProductTags)),
            new PropertyByName<Product>("IsLimitedToStores", (p, _) => p.LimitedToStores, await ProductIgnoreExportLimitedToStoreAsync()),
            new PropertyByName<Product>("LimitedToStores",async (p, _) =>  await GetLimitedToStoresAsync(p), await ProductIgnoreExportLimitedToStoreAsync()),
            new PropertyByName<Product>("Picture1", async (p, _) => await GetPictureAsync(p, 0)),
            new PropertyByName<Product>("Picture2", async (p, _) => await GetPictureAsync(p, 1)),
            new PropertyByName<Product>("Picture3", async (p, _) => await GetPictureAsync(p, 2))
        };

        var productList = products.ToList();

        var productAdvancedMode = true;
        try
        {
            productAdvancedMode = await _genericAttributeService.GetAttributeAsync<bool>(await _workContext.GetCurrentCustomerAsync(), "product-advanced-mode");
        }
        catch (ArgumentNullException)
        {
        }

        if (!_catalogSettings.ExportImportProductAttributes && !_catalogSettings.ExportImportProductSpecificationAttributes)
            return await new PropertyManager<Product>(properties, _catalogSettings).ExportToXlsxAsync(productList);

        //activity log
        await _customerActivityService.InsertActivityAsync("ExportProducts",
            string.Format(await _localizationService.GetResourceAsync("ActivityLog.ExportProducts"), productList.Count));

        if (productAdvancedMode || _productEditorSettings.ProductAttributes)
            return await ExportProductsToXlsxWithAttributesAsync(properties, localizedProperties, productList, languages);

        return await new PropertyManager<Product>(properties, _catalogSettings, localizedProperties, languages).ExportToXlsxAsync(productList);
    }

    /// <summary>
    /// Export products to XLSX
    /// </summary>
    /// <param name="products">Products</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task<byte[]> ExportProducts1ToXlsxAsync(IEnumerable<Product> products)
    {
        var currentVendor = await _workContext.GetCurrentVendorAsync();
        var languages = await _languageService.GetAllLanguagesAsync(showHidden: true);

        var localizedProperties = new[]
        {
            new PropertyByName<Product>("ProductId", (p, _) => p.Id),
            new PropertyByName<Product>("Name", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.Name, l.Id, false)),
            new PropertyByName<Product>("ShortDescription", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.ShortDescription, l.Id, false)),
            new PropertyByName<Product>("FullDescription", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.FullDescription, l.Id, false)),
            new PropertyByName<Product>("MetaKeywords", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.MetaKeywords, l.Id, false)),
            new PropertyByName<Product>("MetaDescription", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.MetaDescription, l.Id, false)),
            new PropertyByName<Product>("MetaTitle", async (p, l) => await _localizationService.GetLocalizedAsync(p, x => x.MetaTitle, l.Id, false)),
            new PropertyByName<Product>("SeName", async (p, l) => await _urlRecordService.GetSeNameAsync(p, l.Id, returnDefaultValue: false), await IgnoreExportProductPropertyAsync(p => p.Seo))
        };

        var properties = new[]
        {
            new PropertyByName<Product>("ProductId", (p, _) => p.Id),
            new PropertyByName<Product>("ProductType", (p, _) => p.ProductTypeId, await IgnoreExportProductPropertyAsync(p => p.ProductType))
            {
                DropDownElements = await ProductType.SimpleProduct.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("ParentGroupedProductId", (p, _) => p.ParentGroupedProductId, await IgnoreExportProductPropertyAsync(p => p.ProductType)),
            new PropertyByName<Product>("VisibleIndividually", (p, _) => p.VisibleIndividually, await IgnoreExportProductPropertyAsync(p => p.VisibleIndividually)),
            new PropertyByName<Product>("Name", (p, _) => p.Name),
            new PropertyByName<Product>("ShortDescription", (p, _) => p.ShortDescription),
            new PropertyByName<Product>("FullDescription", (p, _) => p.FullDescription),
            //vendor can't change this field
            new PropertyByName<Product>("Vendor", (p, _) => p.VendorId, await IgnoreExportProductPropertyAsync(p => p.Vendor) || currentVendor != null)
            {
                DropDownElements = (await _vendorService.GetAllVendorsAsync(showHidden: true)).Select(v => v as BaseEntity).ToSelectList(p => (p as Vendor)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("ProductTemplate", (p, _) => p.ProductTemplateId, await IgnoreExportProductPropertyAsync(p => p.ProductTemplate))
            {
                DropDownElements = (await _productTemplateService.GetAllProductTemplatesAsync()).Select(pt => pt as BaseEntity).ToSelectList(p => (p as ProductTemplate)?.Name ?? string.Empty)
            },
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.ProductTypeExtensionColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetBusinessTypeId(p.Id))
            {
                DropDownElements = await CoreSystemHelper.SystemMode.NoAccess.ToSelectListAsync(useLocalization: false),
                AllowBlank = true
            },
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.DailyPurchaseLimitColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetLimitExtension(p.Id)?.DailyPurchaseLimit ?? 0),
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.WeeklyPurchaseLimitColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetLimitExtension(p.Id)?.WeeklyPurchaseLimit ?? 0),
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.MonthlyPurchaseLimitColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetLimitExtension(p.Id)?.MonthlyPurchaseLimit ?? 0),
            new PropertyByName<Product>(ProductTypeExtensionExcelHelper.YearlyPurchaseLimitColumn,
                (p, _) => ProductTypeExtensionExcelHelper.GetLimitExtension(p.Id)?.YearlyPurchaseLimit ?? 0),
            //vendor can't change this field
            new PropertyByName<Product>("ShowOnHomepage", (p, _) => p.ShowOnHomepage, await IgnoreExportProductPropertyAsync(p => p.ShowOnHomepage) || currentVendor != null),
            //vendor can't change this field
            new PropertyByName<Product>("DisplayOrder", (p, _) => p.DisplayOrder, await IgnoreExportProductPropertyAsync(p => p.ShowOnHomepage) || currentVendor != null),
            new PropertyByName<Product>("MetaKeywords", (p, _) => p.MetaKeywords, await IgnoreExportProductPropertyAsync(p => p.Seo)),
            new PropertyByName<Product>("MetaDescription", (p, _) => p.MetaDescription, await IgnoreExportProductPropertyAsync(p => p.Seo)),
            new PropertyByName<Product>("MetaTitle", (p, _) => p.MetaTitle, await IgnoreExportProductPropertyAsync(p => p.Seo)),
            new PropertyByName<Product>("SeName", async (p, _) => await _urlRecordService.GetSeNameAsync(p, 0), await IgnoreExportProductPropertyAsync(p => p.Seo)),
            new PropertyByName<Product>("AllowCustomerReviews", (p, _) => p.AllowCustomerReviews, await IgnoreExportProductPropertyAsync(p => p.AllowCustomerReviews)),
            new PropertyByName<Product>("Published", (p, _) => p.Published, await IgnoreExportProductPropertyAsync(p => p.Published)),
            new PropertyByName<Product>("SKU", (p, _) => p.Sku),
            new PropertyByName<Product>("ManufacturerPartNumber", (p, _) => p.ManufacturerPartNumber, await IgnoreExportProductPropertyAsync(p => p.ManufacturerPartNumber)),
            new PropertyByName<Product>("Gtin", (p, _) => p.Gtin, await IgnoreExportProductPropertyAsync(p => p.GTIN)),
            new PropertyByName<Product>("IsGiftCard", (p, _) => p.IsGiftCard, await IgnoreExportProductPropertyAsync(p => p.IsGiftCard)),
            new PropertyByName<Product>("GiftCardType", (p, _) => p.GiftCardTypeId, await IgnoreExportProductPropertyAsync(p => p.IsGiftCard))
            {
                DropDownElements = await GiftCardType.Virtual.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("OverriddenGiftCardAmount", (p, _) => p.OverriddenGiftCardAmount, await IgnoreExportProductPropertyAsync(p => p.IsGiftCard)),
            new PropertyByName<Product>("RequireOtherProducts", (p, _) => p.RequireOtherProducts, await IgnoreExportProductPropertyAsync(p => p.RequireOtherProductsAddedToCart)),
            new PropertyByName<Product>("RequiredProductIds", (p, _) => p.RequiredProductIds, await IgnoreExportProductPropertyAsync(p => p.RequireOtherProductsAddedToCart)),
            new PropertyByName<Product>("AutomaticallyAddRequiredProducts", (p, _) => p.AutomaticallyAddRequiredProducts, await IgnoreExportProductPropertyAsync(p => p.RequireOtherProductsAddedToCart)),
            new PropertyByName<Product>("IsDownload", (p, _) => p.IsDownload, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("DownloadId", (p, _) => p.DownloadId, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("UnlimitedDownloads", (p, _) => p.UnlimitedDownloads, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("MaxNumberOfDownloads", (p, _) => p.MaxNumberOfDownloads, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("DownloadActivationType", (p, _) => p.DownloadActivationTypeId, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct))
            {
                DropDownElements = await DownloadActivationType.Manually.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("HasSampleDownload", (p, _) => p.HasSampleDownload, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("SampleDownloadId", (p, _) => p.SampleDownloadId, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("HasUserAgreement", (p, _) => p.HasUserAgreement, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("UserAgreementText", (p, _) => p.UserAgreementText, await IgnoreExportProductPropertyAsync(p => p.DownloadableProduct)),
            new PropertyByName<Product>("IsRecurring", (p, _) => p.IsRecurring, await IgnoreExportProductPropertyAsync(p => p.RecurringProduct)),
            new PropertyByName<Product>("RecurringCycleLength", (p, _) => p.RecurringCycleLength, await IgnoreExportProductPropertyAsync(p => p.RecurringProduct)),
            new PropertyByName<Product>("RecurringCyclePeriod", (p, _) => p.RecurringCyclePeriodId, await IgnoreExportProductPropertyAsync(p => p.RecurringProduct))
            {
                DropDownElements = await RecurringProductCyclePeriod.Days.ToSelectListAsync(useLocalization: false),
                AllowBlank = true
            },
            new PropertyByName<Product>("RecurringTotalCycles", (p, _) => p.RecurringTotalCycles, await IgnoreExportProductPropertyAsync(p => p.RecurringProduct)),
            new PropertyByName<Product>("IsRental", (p, _) => p.IsRental, await IgnoreExportProductPropertyAsync(p => p.IsRental)),
            new PropertyByName<Product>("RentalPriceLength", (p, _) => p.RentalPriceLength, await IgnoreExportProductPropertyAsync(p => p.IsRental)),
            new PropertyByName<Product>("RentalPricePeriod", (p, _) => p.RentalPricePeriodId, await IgnoreExportProductPropertyAsync(p => p.IsRental))
            {
                DropDownElements = await RentalPricePeriod.Days.ToSelectListAsync(useLocalization: false),
                AllowBlank = true
            },
            new PropertyByName<Product>("IsShipEnabled", (p, _) => p.IsShipEnabled),
            new PropertyByName<Product>("IsFreeShipping", (p, _) => p.IsFreeShipping, await IgnoreExportProductPropertyAsync(p => p.FreeShipping)),
            new PropertyByName<Product>("ShipSeparately", (p, _) => p.ShipSeparately, await IgnoreExportProductPropertyAsync(p => p.ShipSeparately)),
            new PropertyByName<Product>("AdditionalShippingCharge", (p, _) => p.AdditionalShippingCharge, await IgnoreExportProductPropertyAsync(p => p.AdditionalShippingCharge)),
            new PropertyByName<Product>("DeliveryDate", (p, _) => p.DeliveryDateId, await IgnoreExportProductPropertyAsync(p => p.DeliveryDate))
            {
                DropDownElements = (await _dateRangeService.GetAllDeliveryDatesAsync()).Select(dd => dd as BaseEntity).ToSelectList(p => (p as DeliveryDate)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("IsTaxExempt", (p, _) => p.IsTaxExempt),
            new PropertyByName<Product>("TaxCategory", (p, _) => p.TaxCategoryId)
            {
                DropDownElements = (await _taxCategoryService.GetAllTaxCategoriesAsync()).Select(tc => tc as BaseEntity).ToSelectList(p => (p as TaxCategory)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("ManageInventoryMethod", (p, _) => p.ManageInventoryMethodId)
            {
                DropDownElements = await ManageInventoryMethod.DontManageStock.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("ProductAvailabilityRange", (p, _) => p.ProductAvailabilityRangeId, await IgnoreExportProductPropertyAsync(p => p.ProductAvailabilityRange))
            {
                DropDownElements = (await _dateRangeService.GetAllProductAvailabilityRangesAsync()).Select(range => range as BaseEntity).ToSelectList(p => (p as ProductAvailabilityRange)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("UseMultipleWarehouses", (p, _) => p.UseMultipleWarehouses, await IgnoreExportProductPropertyAsync(p => p.UseMultipleWarehouses)),
            new PropertyByName<Product>("WarehouseId", (p, _) => p.WarehouseId, await IgnoreExportProductPropertyAsync(p => p.Warehouse)),
            new PropertyByName<Product>("StockQuantity", (p, _) => p.StockQuantity),
            new PropertyByName<Product>("DisplayStockAvailability", (p, _) => p.DisplayStockAvailability, await IgnoreExportProductPropertyAsync(p => p.DisplayStockAvailability)),
            new PropertyByName<Product>("DisplayStockQuantity", (p, _) => p.DisplayStockQuantity, await IgnoreExportProductPropertyAsync(p => p.DisplayStockAvailability)),
            new PropertyByName<Product>("MinStockQuantity", (p, _) => p.MinStockQuantity, await IgnoreExportProductPropertyAsync(p => p.MinimumStockQuantity)),
            new PropertyByName<Product>("LowStockActivity", (p, _) => p.LowStockActivityId, await IgnoreExportProductPropertyAsync(p => p.LowStockActivity))
            {
                DropDownElements = await LowStockActivity.Nothing.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("NotifyAdminForQuantityBelow", (p, _) => p.NotifyAdminForQuantityBelow, await IgnoreExportProductPropertyAsync(p => p.NotifyAdminForQuantityBelow)),
            new PropertyByName<Product>("BackorderMode", (p, _) => p.BackorderModeId, await IgnoreExportProductPropertyAsync(p => p.Backorders))
            {
                DropDownElements = await BackorderMode.NoBackorders.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<Product>("AllowBackInStockSubscriptions", (p, _) => p.AllowBackInStockSubscriptions, await IgnoreExportProductPropertyAsync(p => p.AllowBackInStockSubscriptions)),
            new PropertyByName<Product>("OrderMinimumQuantity", (p, _) => p.OrderMinimumQuantity, await IgnoreExportProductPropertyAsync(p => p.MinimumCartQuantity)),
            new PropertyByName<Product>("OrderMaximumQuantity", (p, _) => p.OrderMaximumQuantity, await IgnoreExportProductPropertyAsync(p => p.MaximumCartQuantity)),
            new PropertyByName<Product>("AllowedQuantities", (p, _) => p.AllowedQuantities, await IgnoreExportProductPropertyAsync(p => p.AllowedQuantities)),
            new PropertyByName<Product>("AllowAddingOnlyExistingAttributeCombinations", (p, _) => p.AllowAddingOnlyExistingAttributeCombinations, await IgnoreExportProductPropertyAsync(p => p.AllowAddingOnlyExistingAttributeCombinations)),
            new PropertyByName<Product>("NotReturnable", (p, _) => p.NotReturnable, await IgnoreExportProductPropertyAsync(p => p.NotReturnable)),
            new PropertyByName<Product>("DisableBuyButton", (p, _) => p.DisableBuyButton, await IgnoreExportProductPropertyAsync(p => p.DisableBuyButton)),
            new PropertyByName<Product>("DisableWishlistButton", (p, _) => p.DisableWishlistButton, await IgnoreExportProductPropertyAsync(p => p.DisableWishlistButton)),
            new PropertyByName<Product>("AvailableForPreOrder", (p, _) => p.AvailableForPreOrder, await IgnoreExportProductPropertyAsync(p => p.AvailableForPreOrder)),
            new PropertyByName<Product>("PreOrderAvailabilityStartDateTimeUtc", (p, _) => p.PreOrderAvailabilityStartDateTimeUtc, await IgnoreExportProductPropertyAsync(p => p.AvailableForPreOrder)),
            new PropertyByName<Product>("CallForPrice", (p, _) => p.CallForPrice, await IgnoreExportProductPropertyAsync(p => p.CallForPrice)),
            new PropertyByName<Product>("Price", (p, _) => p.Price),
            new PropertyByName<Product>("OldPrice", (p, _) => p.OldPrice, await IgnoreExportProductPropertyAsync(p => p.OldPrice)),
            new PropertyByName<Product>("ProductCost", (p, _) => p.ProductCost, await IgnoreExportProductPropertyAsync(p => p.ProductCost)),
            new PropertyByName<Product>("CustomerEntersPrice", (p, _) => p.CustomerEntersPrice, await IgnoreExportProductPropertyAsync(p => p.CustomerEntersPrice)),
            new PropertyByName<Product>("MinimumCustomerEnteredPrice", (p, _) => p.MinimumCustomerEnteredPrice, await IgnoreExportProductPropertyAsync(p => p.CustomerEntersPrice)),
            new PropertyByName<Product>("MaximumCustomerEnteredPrice", (p, _) => p.MaximumCustomerEnteredPrice, await IgnoreExportProductPropertyAsync(p => p.CustomerEntersPrice)),
            new PropertyByName<Product>("BasepriceEnabled", (p, _) => p.BasepriceEnabled, await IgnoreExportProductPropertyAsync(p => p.PAngV)),
            new PropertyByName<Product>("BasepriceAmount", (p, _) => p.BasepriceAmount, await IgnoreExportProductPropertyAsync(p => p.PAngV)),
            new PropertyByName<Product>("BasepriceUnit", (p, _) => p.BasepriceUnitId, await IgnoreExportProductPropertyAsync(p => p.PAngV))
            {
                DropDownElements = (await _measureService.GetAllMeasureWeightsAsync()).Select(mw => mw as BaseEntity).ToSelectList(p => (p as MeasureWeight)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("BasepriceBaseAmount", (p, _) => p.BasepriceBaseAmount, await IgnoreExportProductPropertyAsync(p => p.PAngV)),
            new PropertyByName<Product>("BasepriceBaseUnit", (p, _) => p.BasepriceBaseUnitId, await IgnoreExportProductPropertyAsync(p => p.PAngV))
            {
                DropDownElements = (await _measureService.GetAllMeasureWeightsAsync()).Select(mw => mw as BaseEntity).ToSelectList(p => (p as MeasureWeight)?.Name ?? string.Empty),
                AllowBlank = true
            },
            new PropertyByName<Product>("MarkAsNew", (p, _) => p.MarkAsNew, await IgnoreExportProductPropertyAsync(p => p.MarkAsNew)),
            new PropertyByName<Product>("MarkAsNewStartDateTimeUtc", (p, _) => p.MarkAsNewStartDateTimeUtc, await IgnoreExportProductPropertyAsync(p => p.MarkAsNew)),
            new PropertyByName<Product>("MarkAsNewEndDateTimeUtc", (p, _) => p.MarkAsNewEndDateTimeUtc, await IgnoreExportProductPropertyAsync(p => p.MarkAsNew)),
            new PropertyByName<Product>("Weight", (p, _) => p.Weight, await IgnoreExportProductPropertyAsync(p => p.Weight)),
            new PropertyByName<Product>("Length", (p, _) => p.Length, await IgnoreExportProductPropertyAsync(p => p.Dimensions)),
            new PropertyByName<Product>("Width", (p, _) => p.Width, await IgnoreExportProductPropertyAsync(p => p.Dimensions)),
            new PropertyByName<Product>("Height", (p, _) => p.Height, await IgnoreExportProductPropertyAsync(p => p.Dimensions)),
            new PropertyByName<Product>("Categories", async (p, _) =>  await GetCategoriesAsync(p)),
            new PropertyByName<Product>("Manufacturers", async (p, _) =>  await GetManufacturersAsync(p), await IgnoreExportProductPropertyAsync(p => p.Manufacturers)),
            new PropertyByName<Product>("ProductTags", async (p, _) =>  await GetProductTagsAsync(p), await IgnoreExportProductPropertyAsync(p => p.ProductTags)),
            new PropertyByName<Product>("IsLimitedToStores", (p, _) => p.LimitedToStores, await ProductIgnoreExportLimitedToStoreAsync()),
            new PropertyByName<Product>("LimitedToStores",async (p, _) =>  await GetLimitedToStoresAsync(p), await ProductIgnoreExportLimitedToStoreAsync()),
            new PropertyByName<Product>("Picture1", async (p, _) => await GetPictureAsync(p, 0)),
            new PropertyByName<Product>("Picture2", async (p, _) => await GetPictureAsync(p, 1)),
            new PropertyByName<Product>("Picture3", async (p, _) => await GetPictureAsync(p, 2))
        };

        var productList = products.ToList();

        var productAdvancedMode = true;
        try
        {
            productAdvancedMode = await _genericAttributeService.GetAttributeAsync<bool>(await _workContext.GetCurrentCustomerAsync(), "product-advanced-mode");
        }
        catch (ArgumentNullException)
        {
        }

        if (!_catalogSettings.ExportImportProductAttributes && !_catalogSettings.ExportImportProductSpecificationAttributes)
            return await new PropertyManager<Product>(properties, _catalogSettings).ExportToXlsxAsync(productList);

        //activity log
        await _customerActivityService.InsertActivityAsync("ExportProducts",
            string.Format(await _localizationService.GetResourceAsync("ActivityLog.ExportProducts"), productList.Count));

        if (productAdvancedMode || _productEditorSettings.ProductAttributes)
            return await ExportProductsToXlsxWithAttributesAsync(properties, localizedProperties, productList, languages);

        return await new PropertyManager<Product>(properties, _catalogSettings, localizedProperties, languages).ExportToXlsxAsync(productList);
    }

    #endregion

    #region Order Methods 

    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task<byte[]> ExportOrderItemsToXlsxWithProductsAsync(PropertyByName<Order>[] properties, IEnumerable<Order> itemsToExport)
    {
        var orderItemProperties = new[]
        {
            new PropertyByName<OrderItem>("Id", (oi, l) => oi.Id),
            new PropertyByName<OrderItem>("Name", async (oi, l) => (await _productService.GetProductByIdAsync(oi.ProductId)).Name),
            new PropertyByName<OrderItem>("Sku", async (oi, l) => (await _productService.GetProductByIdAsync(oi.ProductId)).Sku),
            new PropertyByName<OrderItem>("PriceExclTax", (oi, l) => oi.UnitPriceExclTax),
            new PropertyByName<OrderItem>("PriceInclTax", (oi, l) => oi.UnitPriceInclTax),
            new PropertyByName<OrderItem>("Quantity", (oi, l) => oi.Quantity),
            new PropertyByName<OrderItem>("DiscountExclTax", (oi, l) => oi.DiscountAmountExclTax),
            new PropertyByName<OrderItem>("DiscountInclTax", (oi, l) => oi.DiscountAmountInclTax),
            new PropertyByName<OrderItem>("TotalExclTax", (oi, l) => oi.PriceExclTax),
            new PropertyByName<OrderItem>("TotalInclTax", (oi, l) => oi.PriceInclTax)
        };

        var orderItemsManager = new PropertyManager<OrderItem>(orderItemProperties, _catalogSettings);

        await using var stream = new MemoryStream();
        // ok, we can run the real code of the sample now
        using (var workbook = new XLWorkbook())
        {
            // uncomment this line if you want the XML written out to the outputDir
            //xlPackage.DebugMode = true; 

            // get handles to the worksheets
            var worksheet = workbook.Worksheets.Add(typeof(Order).Name);
            var fWorksheet = workbook.Worksheets.Add("DataForProductsFilters");
            fWorksheet.Visibility = XLWorksheetVisibility.VeryHidden;

            //create Headers and format them 
            var manager = new PropertyManager<Order>(properties, _catalogSettings);
            manager.WriteDefaultCaption(worksheet);

            var row = 2;
            foreach (var order in itemsToExport)
            {
                manager.CurrentObject = order;
                await manager.WriteDefaultToXlsxAsync(worksheet, row++);

                //a vendor should have access only to his products
                var orderItems = await _orderService.GetOrderItemsAsync(order.Id, vendorId: (await _workContext.GetCurrentVendorAsync())?.Id ?? 0);

                if (!orderItems.Any())
                    continue;

                orderItemsManager.WriteDefaultCaption(worksheet, row, 2);
                worksheet.Row(row).OutlineLevel = 1;
                worksheet.Row(row).Collapse();

                foreach (var orderItem in orderItems)
                {
                    row++;
                    orderItemsManager.CurrentObject = orderItem;
                    await orderItemsManager.WriteDefaultToXlsxAsync(worksheet, row, 2, fWorksheet);
                    worksheet.Row(row).OutlineLevel = 1;
                    worksheet.Row(row).Collapse();
                }

                row++;
            }

            workbook.SaveAs(stream);
        }

        return stream.ToArray();
    }

    /// <summary>
    /// Export orders to XLSX
    /// </summary>
    /// <param name="orders">Orders</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task<byte[]> ExportOrdersToXlsxAsync(IList<Order> orders)
    {
        //a vendor should have access only to part of order information
        var ignore = await _workContext.GetCurrentVendorAsync() != null;

        //lambda expressions for choosing correct order address
        async Task<Address> orderAddress(Order o) => await _addressService.GetAddressByIdAsync((o.PickupInStore ? o.PickupAddressId : o.ShippingAddressId) ?? 0);
        async Task<Address> orderBillingAddress(Order o) => await _addressService.GetAddressByIdAsync(o.BillingAddressId);

        //property array
        var properties = new[]
        {
            new PropertyByName<Order>("OrderId", (o, l) => o.Id),
            new PropertyByName<Order>("StoreId", (o, l) => o.StoreId),
            new PropertyByName<Order>("OrderGuid", (o, l) => o.OrderGuid, ignore),
            new PropertyByName<Order>("CustomerId", (o, l) => o.CustomerId, ignore),
            new PropertyByName<Order>("OrderStatusId", (o, l) => o.OrderStatusId, ignore),
            new PropertyByName<Order>("PaymentStatusId", (o, l) => o.PaymentStatusId),
            new PropertyByName<Order>("ShippingStatusId", (o, l) => o.ShippingStatusId, ignore),
            new PropertyByName<Order>("OrderSubtotalInclTax", (o, l) => o.OrderSubtotalInclTax, ignore),
            new PropertyByName<Order>("OrderSubtotalExclTax", (o, l) => o.OrderSubtotalExclTax, ignore),
            new PropertyByName<Order>("OrderSubTotalDiscountInclTax", (o, l) => o.OrderSubTotalDiscountInclTax, ignore),
            new PropertyByName<Order>("OrderSubTotalDiscountExclTax", (o, l) => o.OrderSubTotalDiscountExclTax, ignore),
            new PropertyByName<Order>("OrderShippingInclTax", (o, l) => o.OrderShippingInclTax, ignore),
            new PropertyByName<Order>("OrderShippingExclTax", (o, l) => o.OrderShippingExclTax, ignore),
            new PropertyByName<Order>("PaymentMethodAdditionalFeeInclTax", (o, l) => o.PaymentMethodAdditionalFeeInclTax, ignore),
            new PropertyByName<Order>("PaymentMethodAdditionalFeeExclTax", (o, l) => o.PaymentMethodAdditionalFeeExclTax, ignore),
            new PropertyByName<Order>("TaxRates", (o, l) => o.TaxRates, ignore),
            new PropertyByName<Order>("OrderTax", (o, l) => o.OrderTax, ignore),
            new PropertyByName<Order>("OrderTotal", (o, l) => o.OrderTotal, ignore),
            new PropertyByName<Order>("RefundedAmount", (o, l) => o.RefundedAmount, ignore),
            new PropertyByName<Order>("OrderDiscount", (o, l) => o.OrderDiscount, ignore),
            new PropertyByName<Order>("CurrencyRate", (o, l) => o.CurrencyRate),
            new PropertyByName<Order>("CustomerCurrencyCode", (o, l) => o.CustomerCurrencyCode),
            new PropertyByName<Order>("AffiliateId", (o, l) => o.AffiliateId, ignore),
            new PropertyByName<Order>("PaymentMethodSystemName", (o, l) => o.PaymentMethodSystemName, ignore),
            new PropertyByName<Order>("ShippingPickupInStore", (o, l) => o.PickupInStore, ignore),
            new PropertyByName<Order>("ShippingMethod", (o, l) => o.ShippingMethod),
            new PropertyByName<Order>("ShippingRateComputationMethodSystemName", (o, l) => o.ShippingRateComputationMethodSystemName, ignore),
            new PropertyByName<Order>("CustomValuesXml", (o, l) => o.CustomValuesXml, ignore),
            new PropertyByName<Order>("VatNumber", (o, l) => o.VatNumber, ignore),
            new PropertyByName<Order>("CreatedOnUtc", (o, l) => o.CreatedOnUtc.ToOADate()),
            new PropertyByName<Order>("BillingFirstName", async (o, l) => (await orderBillingAddress(o))?.FirstName ?? string.Empty),
            new PropertyByName<Order>("BillingLastName", async (o, l) => (await orderBillingAddress(o))?.LastName ?? string.Empty),
            new PropertyByName<Order>("BillingEmail", async (o, l) => (await orderBillingAddress(o))?.Email ?? string.Empty),
            new PropertyByName<Order>("BillingCompany", async (o, l) => (await orderBillingAddress(o))?.Company ?? string.Empty),
            new PropertyByName<Order>("BillingCountry", async (o, l) => (await _countryService.GetCountryByAddressAsync(await orderBillingAddress(o)))?.Name ?? string.Empty),
            new PropertyByName<Order>("BillingStateProvince", async (o, l) => (await _stateProvinceService.GetStateProvinceByAddressAsync(await orderBillingAddress(o)))?.Name ?? string.Empty),
            new PropertyByName<Order>("BillingCounty", async (o, l) => (await orderBillingAddress(o))?.County ?? string.Empty),
            new PropertyByName<Order>("BillingCity", async (o, l) => (await orderBillingAddress(o))?.City ?? string.Empty),
            new PropertyByName<Order>("BillingAddress1", async (o, l) => (await orderBillingAddress(o))?.Address1 ?? string.Empty),
            new PropertyByName<Order>("BillingAddress2", async (o, l) => (await orderBillingAddress(o))?.Address2 ?? string.Empty),
            new PropertyByName<Order>("BillingZipPostalCode", async (o, l) => (await orderBillingAddress(o))?.ZipPostalCode ?? string.Empty),
            new PropertyByName<Order>("BillingPhoneNumber", async (o, l) => (await orderBillingAddress(o))?.PhoneNumber ?? string.Empty),
            new PropertyByName<Order>("BillingFaxNumber", async (o, l) => (await orderBillingAddress(o))?.FaxNumber ?? string.Empty),
            new PropertyByName<Order>("BillingCustomAttributes", async (o, l) => (await orderBillingAddress(o))?.CustomAttributes ?? string.Empty),
            new PropertyByName<Order>("ShippingFirstName", async (o, l) => (await orderAddress(o))?.FirstName ?? string.Empty),
            new PropertyByName<Order>("ShippingLastName", async (o, l) => (await orderAddress(o))?.LastName ?? string.Empty),
            new PropertyByName<Order>("ShippingEmail", async (o, l) => (await orderAddress(o))?.Email ?? string.Empty),
            new PropertyByName<Order>("ShippingCompany", async (o, l) => (await orderAddress(o))?.Company ?? string.Empty),
            new PropertyByName<Order>("ShippingCountry", async (o, l) => (await _countryService.GetCountryByAddressAsync(await orderAddress(o)))?.Name ?? string.Empty),
            new PropertyByName<Order>("ShippingStateProvince", async (o, l) => (await _stateProvinceService.GetStateProvinceByAddressAsync(await orderAddress(o)))?.Name ?? string.Empty),
            new PropertyByName<Order>("ShippingCounty", async (o, l) => (await orderAddress(o))?.County ?? string.Empty),
            new PropertyByName<Order>("ShippingCity", async (o, l) => (await orderAddress(o))?.City ?? string.Empty),
            new PropertyByName<Order>("ShippingAddress1", async (o, l) => (await orderAddress(o))?.Address1 ?? string.Empty),
            new PropertyByName<Order>("ShippingAddress2", async (o, l) => (await orderAddress(o))?.Address2 ?? string.Empty),
            new PropertyByName<Order>("ShippingZipPostalCode", async (o, l) => (await orderAddress(o))?.ZipPostalCode ?? string.Empty),
            new PropertyByName<Order>("ShippingPhoneNumber", async (o, l) => (await orderAddress(o))?.PhoneNumber ?? string.Empty),
            new PropertyByName<Order>("ShippingFaxNumber", async (o, l) => (await orderAddress(o))?.FaxNumber ?? string.Empty),
            new PropertyByName<Order>("ShippingCustomAttributes", async (o, l) => (await orderAddress(o))?.CustomAttributes ?? string.Empty),
        };

        return _orderSettings.ExportWithProducts
            ? await ExportOrderItemsToXlsxWithProductsAsync(properties, orders)
            : await new PropertyManager<Order>(properties, _catalogSettings).ExportToXlsxAsync(orders);
    }

    #endregion

    #region Customer Methods

    public partial class ImportExportCustomerAttribute
    {
        /// <summary>
        ///  Gets or sets the cell offset
        /// </summary>
        public static int ProducAttributeCellOffset { get; } = 2;

        public Customer Customer = new Customer();

        /// <summary>
        /// Gets or sets the billing address values
        /// </summary>
        public Address BillingAddress = new Address();

        /// <summary>
        /// Gets or sets the billing address values
        /// </summary>
        public Address ShippingAddress = new Address();

        /// <summary>
        /// Gets or sets the customer roles
        /// </summary>
        public List<string> CustomerRoles = new List<string>();

    }

    public class ImportExportCustomerMetadata
    {
        public int EndRow { get; set; }

        public PropertyManager<ImportExportCustomerAttribute> Manager { get; set; }

        public IList<PropertyByName<ImportExportCustomerAttribute>> Properties { get; set; }

        public int CountCustomersInFile => CustomersInFile.Count;

        public PropertyManager<ImportExportCustomerAttribute> CustomerAttributeManager { get; set; }

        public List<int> CustomersInFile { get; set; }
    }

    /// <summary>
    /// Represents the type of the exported attribute
    /// </summary>
    public enum ImportExportCustomerAttributeType
    {
        /// <summary>
        /// Not specified
        /// </summary>
        NotSpecified = 1,

        /// <summary>
        /// Product attribute
        /// </summary>
        CustomerAttribute = 10
    }

    public class ImportExportCustomerAttributeCombinations
    {

        /// <summary>
        /// Gets or sets the product identifier
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Gets or sets the product identifier
        /// </summary>
        public int ProductId { get; set; }

        /// <summary>
        /// Gets or sets the attributes
        /// </summary>
        public string AttributesXml { get; set; }

        /// <summary>
        /// Gets or sets the stock quantity
        /// </summary>
        public int StockQuantity { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to allow orders when out of stock
        /// </summary>
        public bool AllowOutOfStockOrders { get; set; }

        /// <summary>
        /// Gets or sets the SKU
        /// </summary>
        public string Sku { get; set; }

        /// <summary>
        /// Gets or sets the manufacturer part number
        /// </summary>
        public string ManufacturerPartNumber { get; set; }

        /// <summary>
        /// Gets or sets the Global Trade Item Number (GTIN). These identifiers include UPC (in North America), EAN (in Europe), JAN (in Japan), and ISBN (for books).
        /// </summary>
        public string Gtin { get; set; }

        /// <summary>
        /// Gets or sets the attribute combination price. This way a store owner can override the default product price when this attribute combination is added to the cart. For example, you can give a discount this way.
        /// </summary>
        public decimal? OverriddenPrice { get; set; }

        /// <summary>
        /// Gets or sets the quantity when admin should be notified
        /// </summary>
        public int NotifyAdminForQuantityBelow { get; set; }

        /// <summary>
        /// Gets or sets the identifier of picture associated with this combination
        /// </summary>
        public int PictureId { get; set; }

    }

    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task<object> GetCustomCustomerAttributesAsync(ImportExportCustomerAttribute ImportExportCustomerAttribute)
    {
        return await _customerAttributeFormatter.FormatAttributesAsync(ImportExportCustomerAttribute.Customer.CustomCustomerAttributesXML, ";");
    }
    /// <summary>
    /// Export customers to XLSX
    /// </summary>
    /// <param name="products">Products</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task<byte[]> ExportCustomersToXlsxAsync(IList<Customer> customers)
    {

        List<ImportExportCustomerAttribute> importCustomers = new List<ImportExportCustomerAttribute>();

        foreach (var customer in customers)
        {
            if (!await _customerService.IsGuestAsync(customer))
            {
                var importCustomer = new ImportExportCustomerAttribute();

                importCustomer.Customer = customer;
                if (customer.BillingAddressId.HasValue)
                    importCustomer.BillingAddress = await _addressService.GetAddressByIdAsync(customer.BillingAddressId.Value);
                if (customer.ShippingAddressId.HasValue)
                    importCustomer.ShippingAddress = await _addressService.GetAddressByIdAsync(customer.ShippingAddressId.Value);

                importCustomers.Add(importCustomer);
            }
        }

        var vendors = await _vendorService.GetVendorsByCustomerIdsAsync(customers.Select((c, _) => c.Id).ToArray());

        object getVendor(ImportExportCustomerAttribute importExportCustomerAttribute)
        {
            if (!_catalogSettings.ExportImportRelatedEntitiesByName)
                return importExportCustomerAttribute.Customer.VendorId;

            return vendors.FirstOrDefault(v => v.Id == importExportCustomerAttribute.Customer.VendorId)?.Name ?? string.Empty;
        }

        async Task<object> getCountry(int? countryId)
        {

            if (!_catalogSettings.ExportImportRelatedEntitiesByName)
            {
                if (countryId.HasValue)
                    return countryId.Value;
            }
            else if (countryId.HasValue)
            {
                var country = await _countryService.GetCountryByIdAsync(countryId.Value);
                return country?.Name ?? string.Empty;
            }

            return countryId;
        }

        async Task<object> getStateProvince(int? stateProvinceId)
        {
            if (!_catalogSettings.ExportImportRelatedEntitiesByName)
            {
                if (stateProvinceId.HasValue)
                    return stateProvinceId.Value;
            }
            else if (stateProvinceId.HasValue)
            {
                var stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(stateProvinceId.Value);
                return stateProvince?.Name ?? string.Empty;
            }

            return stateProvinceId;
        }

        //property manager 
        var manager = new PropertyManager<ImportExportCustomerAttribute>(new[]
        {
            new PropertyByName<ImportExportCustomerAttribute>("CustomerId", (c, _) => c.Customer.Id),
            new PropertyByName<ImportExportCustomerAttribute>("CustomerGuid", (c, _) => c.Customer.CustomerGuid),
            new PropertyByName<ImportExportCustomerAttribute>("Email", (c, _) => c.Customer.Email),
            new PropertyByName<ImportExportCustomerAttribute>("Username", (c, _) => c.Customer.Username),
            new PropertyByName<ImportExportCustomerAttribute>("IsTaxExempt", (c, _) => c.Customer.IsTaxExempt),
            new PropertyByName<ImportExportCustomerAttribute>("AffiliateId", (c, _) => c.Customer.AffiliateId),
            new PropertyByName<ImportExportCustomerAttribute>("Vendor", (c, _) =>  getVendor(c)),
            new PropertyByName<ImportExportCustomerAttribute>("Active", (c, _) => c.Customer.Active),
            new PropertyByName<ImportExportCustomerAttribute>("CustomerRoles", async (c, _) => string.Join(",",
                (await _customerService.GetCustomerRolesAsync(c.Customer)).Select(role => _catalogSettings.ExportImportRelatedEntitiesByName ? role.Name : role.Id.ToString()))),
            new PropertyByName<ImportExportCustomerAttribute>("IsGuest", async (c, _) => await _customerService.IsGuestAsync(c.Customer)),
            new PropertyByName<ImportExportCustomerAttribute>("IsRegistered", async (c, _) => await _customerService.IsRegisteredAsync(c.Customer)),
            new PropertyByName<ImportExportCustomerAttribute>("IsAdministrator", async (c, _) => await _customerService.IsAdminAsync(c.Customer)),
            new PropertyByName<ImportExportCustomerAttribute>("IsForumModerator", async (c, _) => await _customerService.IsForumModeratorAsync(c.Customer)),
            new PropertyByName<ImportExportCustomerAttribute>("IsVendor", async (c, _) => await _customerService.IsVendorAsync(c.Customer)),
            new PropertyByName<ImportExportCustomerAttribute>("CreatedOnUtc", (c, _) => c.Customer.CreatedOnUtc),
            new PropertyByName<ImportExportCustomerAttribute>("DateOfBirth", (c, _) => c.Customer.DateOfBirth),
            //attributes
            new PropertyByName<ImportExportCustomerAttribute>("FirstName", (c, _) => c.Customer.FirstName, !_customerSettings.FirstNameEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("LastName", (c, _) => c.Customer.LastName, !_customerSettings.LastNameEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("Gender", (c, _) => c.Customer.Gender, !_customerSettings.GenderEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("Company", (c, _) => c.Customer.Company, !_customerSettings.CompanyEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("StreetAddress", (c, _) => c.Customer.StreetAddress, !_customerSettings.StreetAddressEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("StreetAddress2", (c, _) => c.Customer.StreetAddress2, !_customerSettings.StreetAddress2Enabled),
            new PropertyByName<ImportExportCustomerAttribute>("ZipPostalCode", (c, _) => c.Customer.ZipPostalCode, !_customerSettings.ZipPostalCodeEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("City", (c, _) => c.Customer.City, !_customerSettings.CityEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("County", (c, _) => c.Customer.County, !_customerSettings.CountyEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("Country",  async (c, _) => await getCountry(c.Customer.CountryId), !_customerSettings.CountryEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("StateProvince",  async (c, _) => await getStateProvince(c.Customer.StateProvinceId), !_customerSettings.StateProvinceEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("Phone", (c, _) => c.Customer.Phone, !_customerSettings.PhoneEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("Fax", (c, _) => c.Customer.Fax, !_customerSettings.FaxEnabled),
            new PropertyByName<ImportExportCustomerAttribute>("VatNumber", (c, _) => c.Customer.VatNumber),
            new PropertyByName<ImportExportCustomerAttribute>("VatNumberStatusId", (c, _) => c.Customer.VatNumberStatusId),
            new PropertyByName<ImportExportCustomerAttribute>("VatNumberStatus", (c, _) => c.Customer.VatNumberStatusId)
            {
                DropDownElements = await VatNumberStatus.Unknown.ToSelectListAsync(useLocalization: false)
            },
            new PropertyByName<ImportExportCustomerAttribute>("TimeZone", (c, _) => c.Customer.TimeZoneId, !_dateTimeSettings.AllowCustomersToSetTimeZone),
            new PropertyByName<ImportExportCustomerAttribute>("AvatarPictureId", async (c, _) => await _genericAttributeService.GetAttributeAsync<int>(c.Customer, NopCustomerDefaults.AvatarPictureIdAttribute), !_customerSettings.AllowCustomersToUploadAvatars),
            new PropertyByName<ImportExportCustomerAttribute>("ForumPostCount", async (c, _) => await _genericAttributeService.GetAttributeAsync<int>(c.Customer, NopCustomerDefaults.ForumPostCountAttribute)),
            new PropertyByName<ImportExportCustomerAttribute>("Signature", async (c, _) => await _genericAttributeService.GetAttributeAsync<string>(c.Customer, NopCustomerDefaults.SignatureAttribute)),
            new PropertyByName<ImportExportCustomerAttribute>("CustomCustomerAttributes", async (c, _) => await GetCustomCustomerAttributesAsync(c)),
            new PropertyByName<ImportExportCustomerAttribute>("CustomCustomerAttributesXML", (c, _) => c.Customer.CustomCustomerAttributesXML),
            new PropertyByName<ImportExportCustomerAttribute>("Password", async (c, _) =>
            {
                if (!_securitySettings.AllowStoreOwnerExportImportCustomersWithHashedPassword)
                    return string.Empty;

                var password = await _customerService.GetCurrentPasswordAsync(c.Customer.Id);

                if(password == null)
                    return string.Empty;

                if (password.PasswordFormat == PasswordFormat.Hashed)
                    return password.Password;

                return string.Empty;
            },  !_securitySettings.AllowStoreOwnerExportImportCustomersWithHashedPassword),
            new PropertyByName<ImportExportCustomerAttribute>("PasswordSalt", async (c, _) =>
            {
                if (!_securitySettings.AllowStoreOwnerExportImportCustomersWithHashedPassword)
                    return string.Empty;

                var password = await _customerService.GetCurrentPasswordAsync(c.Customer.Id);

                if(password == null)
                    return string.Empty;

                if (password.PasswordFormat == PasswordFormat.Hashed)
                    return password.PasswordSalt;

                return string.Empty;

            }, !_securitySettings.AllowStoreOwnerExportImportCustomersWithHashedPassword),

            new PropertyByName<ImportExportCustomerAttribute>("BillingFirstName",  (c, _) => c.BillingAddress.FirstName),
            new PropertyByName<ImportExportCustomerAttribute>("BillingLastName",  (c, _) => c.BillingAddress.LastName),
            new PropertyByName<ImportExportCustomerAttribute>("BillingEmail",  (c, _) => c.BillingAddress.Email),
            new PropertyByName<ImportExportCustomerAttribute>("BillingCompany",  (c, _) => c.BillingAddress.Company),
            new PropertyByName<ImportExportCustomerAttribute>("BillingCountry",  async (c, _) => await getCountry(c.BillingAddress.CountryId)),
            new PropertyByName<ImportExportCustomerAttribute>("BillingState",  async (c, _) => await getStateProvince(c.BillingAddress.StateProvinceId)),
            new PropertyByName<ImportExportCustomerAttribute>("BillingCounty",  (c, _) => c.BillingAddress.County),
            new PropertyByName<ImportExportCustomerAttribute>("BillingCity",  (c, _) => c.BillingAddress.City),
            new PropertyByName<ImportExportCustomerAttribute>("BillingAddress1",  (c, _) => c.BillingAddress.Address1),
            new PropertyByName<ImportExportCustomerAttribute>("BillingAddress2",  (c, _) => c.BillingAddress.Address2),
            new PropertyByName<ImportExportCustomerAttribute>("BillingZipPostalCode",  (c, _) => c.BillingAddress.ZipPostalCode),
            new PropertyByName<ImportExportCustomerAttribute>("BillingPhoneNumber",  (c, _) => c.BillingAddress.PhoneNumber),
            new PropertyByName<ImportExportCustomerAttribute>("BillingFaxNumber",  (c, _) => c.BillingAddress.FaxNumber),
            new PropertyByName<ImportExportCustomerAttribute>("BillingCustomAttributes",  (c, _) => c.BillingAddress.CustomAttributes),

            new PropertyByName<ImportExportCustomerAttribute>("ShippingFirstName",  (c, _) => c.ShippingAddress.FirstName),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingLastName",  (c, _) => c.ShippingAddress.LastName),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingEmail",  (c, _) => c.ShippingAddress.Email),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingCompany",  (c, _) => c.ShippingAddress.Company),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingCountry",  async (c, _) => await getCountry(c.ShippingAddress.CountryId)),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingState", async (c, _) => await getStateProvince(c.ShippingAddress.StateProvinceId)),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingCounty",  (c, _) => c.ShippingAddress.County),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingCity",  (c, _) => c.ShippingAddress.City),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingAddress1",  (c, _) => c.ShippingAddress.Address1),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingAddress2",  (c, _) => c.ShippingAddress.Address2),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingZipPostalCode",  (c, _) => c.ShippingAddress.ZipPostalCode),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingPhoneNumber",  (c, _) => c.ShippingAddress.PhoneNumber),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingFaxNumber",  (c, _) => c.ShippingAddress.FaxNumber),
            new PropertyByName<ImportExportCustomerAttribute>("ShippingCustomAttributes",  (c, _) => c.ShippingAddress.CustomAttributes),
            new PropertyByName<ImportExportCustomerAttribute>("AdminComment", (c, _) => c.Customer.AdminComment)

        }, _catalogSettings);

        return await manager.ExportToXlsxAsync(importCustomers);
    }

    #endregion

    #region Category Methods

    /// <summary>
    /// Export categories to XLSX
    /// </summary>
    /// <param name="categories">Categories</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task<byte[]> ExportCategoriesToXlsxAsync(IList<Category> categories)
    {
        var parentCategories = new List<Category>();
        if (_catalogSettings.ExportImportCategoriesUsingCategoryName)
            //performance optimization, load all parent categories in one SQL request
            parentCategories.AddRange(await _categoryService.GetCategoriesByIdsAsync(categories.Select(c => c.ParentCategoryId).Where(id => id != 0).ToArray()));

        var languages = await _languageService.GetAllLanguagesAsync(showHidden: true);

        var localizedProperties = new[]
        {
            new PropertyByName<Category>("Id", (c, _) => c.Id),
            new PropertyByName<Category>("Name", async (c, l) => await _localizationService.GetLocalizedAsync(c, x => x.Name, l.Id, false)),
            new PropertyByName<Category>("MetaKeywords", async (c, l) => await _localizationService.GetLocalizedAsync(c, x => x.MetaKeywords, l.Id, false)),
            new PropertyByName<Category>("MetaDescription", async (c, l) => await _localizationService.GetLocalizedAsync(c, x => x.MetaDescription, l.Id, false)),
            new PropertyByName<Category>("MetaTitle", async (c, l) => await _localizationService.GetLocalizedAsync(c, x => x.MetaTitle, l.Id, false)),
            new PropertyByName<Category>("SeName", async (c, l) => await _urlRecordService.GetSeNameAsync(c, l.Id, returnDefaultValue: false), await IgnoreExportCategoryPropertyAsync())
        };

        //property manager 
        var manager = new PropertyManager<Category>(new[]
        {
            new PropertyByName<Category>("Id", (c, _) => c.Id),
            new PropertyByName<Category>("Name", (c, _) => c.Name),
            new PropertyByName<Category>("Description", (c, _) => c.Description),
            new PropertyByName<Category>("CategoryTemplateId", (c, _) => c.CategoryTemplateId),
            new PropertyByName<Category>("MetaKeywords", (c, _) => c.MetaKeywords, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("MetaDescription", (c, _) => c.MetaDescription, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("MetaTitle", (c, _) => c.MetaTitle, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("SeName", async (c, _) => await _urlRecordService.GetSeNameAsync(c, 0), await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("ParentCategoryId", (c, _) => c.ParentCategoryId),
            new PropertyByName<Category>("ParentCategoryName", async (c, _) =>
            {
                var category = parentCategories.FirstOrDefault(c => c.Id == c.ParentCategoryId);
                return category != null ? await _categoryService.GetFormattedBreadCrumbAsync(category) : null;

            }, !_catalogSettings.ExportImportCategoriesUsingCategoryName),
            new PropertyByName<Category>("Picture", async (c, _) => await GetPicturesAsync(c.PictureId)),
            new PropertyByName<Category>("PageSize", (c, _) => c.PageSize, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("PriceRangeFiltering", (c, _) => c.PriceRangeFiltering, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("PriceFrom", (c, _) => c.PriceFrom, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("PriceTo", (c, _) => c.PriceTo, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("ManuallyPriceRange", (c, _) => c.ManuallyPriceRange, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("AllowCustomersToSelectPageSize", (c, _) => c.AllowCustomersToSelectPageSize, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("PageSizeOptions", (c, _) => c.PageSizeOptions, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("ShowOnHomepage", (c, _) => c.ShowOnHomepage, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("Published", (c, _) => c.Published, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("DisplayOrder", (c, _) => c.DisplayOrder),
            new PropertyByName<Category>("IsLimitedToStores", (c, _) => c.LimitedToStores, await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("LimitedToStores", (c, _) => GetLimitedToStoresAsync(c), await IgnoreExportCategoryPropertyAsync()),
            new PropertyByName<Category>("Deleted", (c, _) => c.Deleted),

        }, _catalogSettings, localizedProperties, languages);

        //activity log
        await _customerActivityService.InsertActivityAsync("ExportCategories",
            string.Format(await _localizationService.GetResourceAsync("ActivityLog.ExportCategories"), categories.Count));

        return await manager.ExportToXlsxAsync(categories);
    }

    #endregion

}

/// <summary>
/// Reads and writes Apollo ProductTypeExtension values for product Excel export/import.
/// </summary>
internal static class ProductTypeExtensionExcelHelper
{
    public const string ProductTypeExtensionColumn = "ProductTypeExtension";
    public const string QuantityPurchaseLimitColumn = "QuantityPurchaseLimit";
    public const string DailyPurchaseLimitColumn = "DailyPurchaseLimit";
    public const string WeeklyPurchaseLimitColumn = "WeeklyPurchaseLimit";
    public const string MonthlyPurchaseLimitColumn = "MonthlyPurchaseLimit";
    public const string YearlyPurchaseLimitColumn = "YearlyPurchaseLimit";

    public static ProductTypeExtension GetLimitExtension(int productId)
    {
        var service = TryResolveExtensionsService();
        if (service == null || productId <= 0)
            return null;

        return service.GetProductTypeExtensionByProductId(productId,
            CoreSystemHelper.RecordType.Setting, CoreSystemHelper.SystemMode.System);
    }

    public static int GetBusinessTypeId(int productId)
    {
        var service = TryResolveExtensionsService();
        if (service == null || productId <= 0)
            return (int)CoreSystemHelper.SystemMode.NoAccess;

        var rows = service.GetProductTypeExtensionListByProductId(productId, CoreSystemHelper.RecordType.Configuration)
            .Where(row => row != null)
            .ToList();
        if (rows.Count == 0)
            return (int)CoreSystemHelper.SystemMode.NoAccess;

        var business = rows.FirstOrDefault(row => row.ProductTypeId != CoreSystemHelper.SystemMode.System);
        return (int)(business?.ProductTypeId ?? rows[0].ProductTypeId);
    }

    public static async Task ApplyFromImportAsync(Product product, PropertyManager<Product> manager)
    {
        ArgumentNullException.ThrowIfNull(product);
        ArgumentNullException.ThrowIfNull(manager);

        var extensionsService = TryResolveExtensionsService();
        var limitPersistence = TryResolveLimitPersistence();
        if (extensionsService == null || limitPersistence == null)
            return;

        var typeProperty = manager.GetDefaultProperty(ProductTypeExtensionColumn);
        var quantityProperty = manager.GetDefaultProperty(QuantityPurchaseLimitColumn);
        var dailyProperty = manager.GetDefaultProperty(DailyPurchaseLimitColumn);
        var weeklyProperty = manager.GetDefaultProperty(WeeklyPurchaseLimitColumn);
        var monthlyProperty = manager.GetDefaultProperty(MonthlyPurchaseLimitColumn);
        var yearlyProperty = manager.GetDefaultProperty(YearlyPurchaseLimitColumn);

        var hasLimitColumn = quantityProperty != null || 
                dailyProperty != null || weeklyProperty != null || 
                monthlyProperty != null || yearlyProperty != null;

        if (hasLimitColumn)
        {
            var existing = extensionsService.GetProductTypeExtensionByProductId(product.Id,
                CoreSystemHelper.RecordType.Setting, CoreSystemHelper.SystemMode.System);

            await limitPersistence.SaveLimitsAsync(product,
                quantityProperty?.IntValue ?? existing?.Quantity ?? 0,
                dailyProperty?.IntValue ?? existing?.DailyPurchaseLimit ?? 0,
                weeklyProperty?.IntValue ?? existing?.WeeklyPurchaseLimit ?? 0,
                monthlyProperty?.IntValue ?? existing?.MonthlyPurchaseLimit ?? 0,
                yearlyProperty?.IntValue ?? existing?.YearlyPurchaseLimit ?? 0);
        }

        if (typeProperty == null)
            return;

        var typeId = typeProperty.IntValue;
        if (typeId <= 0)
            return;

        var systemMode = (CoreSystemHelper.SystemMode)typeId;
        if (systemMode == CoreSystemHelper.SystemMode.System)
        {
            if (!hasLimitColumn)
            {
                var existing = extensionsService.GetProductTypeExtensionByProductId(product.Id,
                    CoreSystemHelper.RecordType.Setting, CoreSystemHelper.SystemMode.System);
                await limitPersistence.SaveLimitsAsync(product,
                    existing?.Quantity ?? 0,
                    existing?.DailyPurchaseLimit ?? 0,
                    existing?.WeeklyPurchaseLimit ?? 0,
                    existing?.MonthlyPurchaseLimit ?? 0,
                    existing?.YearlyPurchaseLimit ?? 0);
            }

            return;
        }

        var extension = extensionsService.GetProductTypeExtensionByProductId(product.Id,
            CoreSystemHelper.RecordType.Configuration, systemMode);
        if (extension == null)
        {
            await extensionsService.InsertProductTypeExtension(new ProductTypeExtension
            {
                ProductId = product.Id,
                ProductTypeId = systemMode,
                RecordTypeId = CoreSystemHelper.RecordType.Configuration,
                RecordStatusId = CoreSystemHelper.RecordStatus.Initialised,
                AvailabilityStartDate = DateTime.UtcNow,
                AvailabilityEndDate = DateTime.UtcNow
            });
            return;
        }

        if (extension.ProductTypeId != systemMode)
        {
            extension.ProductTypeId = systemMode;
            await extensionsService.UpdateProductTypeExtension(extension);
        }
    }

    private static IProductTypeExtensionsService TryResolveExtensionsService()
    {
        try
        {
            return EngineContext.Current.Resolve<IProductTypeExtensionsService>();
        }
        catch
        {
            return null;
        }
    }

    private static IPurchaseLimitPersistence TryResolveLimitPersistence()
    {
        try
        {
            return EngineContext.Current.Resolve<IPurchaseLimitPersistence>();
        }
        catch
        {
            return null;
        }
    }
}
