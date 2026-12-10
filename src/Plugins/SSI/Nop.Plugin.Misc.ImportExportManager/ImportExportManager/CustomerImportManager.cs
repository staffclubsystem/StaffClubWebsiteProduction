using System.Xml;
using Microsoft.Extensions.DependencyInjection;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Forums;
using Nop.Core.Domain.Localization; 
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Vendors;
using Nop.Core.Http;
using Nop.Core.Infrastructure;
using Nop.Services;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Discounts;
using Nop.Services.Forums;
using Nop.Services.Gdpr;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Shipping.Date;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;

using ClosedXML.Excel;

using Nop.Plugin.Misc.ImportExportManager.Settings;
using Nop.Plugin.Misc.ImportExportManager.Help;
using Nop.Services.Attributes;

namespace Nop.Plugin.Misc.ImportExportManager.ImportExport;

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

    /// <summary>
    /// Gets or sets the forum post count attribute
    /// </summary>
    public string ForumPostCountAttribute;

    /// <summary>
    /// Gets or sets the signature attribute
    /// </summary>
    public string SignatureAttribute;

    /// <summary>
    /// Gets or sets the custom customer attribute
    /// </summary>
    public string CustomCustomerAttributes;

    /// <summary>
    /// Gets or sets the time zone Id attribute
    /// </summary>
    public string TimeZoneIdAttribute;

    /// <summary>
    /// Gets or sets the avatar pictureId attribute
    /// </summary>
    public int AvatarPictureIdAttribute;

    /// <summary>
    /// Gets or sets the vendor name
    /// </summary>
    public string VendorName;

}

public class ImportExportCustomerMetadata
{
    public int EndRow { get; set; }

    public ImportExportPropertyManager<ImportExportCustomerAttribute, Language> Manager { get; set; }

    public IList<ImportExportPropertyByName<ImportExportCustomerAttribute, Language>> Properties { get; set; }

    public int CountCustomersInFile => CustomersInFile.Count;

    public ImportExportPropertyManager<ImportExportCustomerAttribute, Language> CustomerAttributeManager { get; set; }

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

/// <summary>
/// Import manager
/// </summary>
public partial class CustomerImportManager
{

    #region Constants

    //it's quite fast hash (to cheaply distinguish between objects)
    private const string IMAGE_HASH_ALGORITHM = "SHA512";

    private const string UPLOADS_TEMP_PATH = "~/App_Data/TempUploads";

    #endregion

    #region Fields

    protected readonly AddressSettings _addressSettings;
    protected readonly CatalogSettings _catalogSettings;
    protected readonly CustomerSettings _customerSettings;
    protected readonly DateTimeSettings _dateTimeSettings;
    protected readonly ForumSettings _forumSettings;
    protected readonly IAddressService _addressService;
    protected readonly ICategoryService _categoryService;
    protected readonly ICountryService _countryService;
    protected readonly ICurrencyService _currencyService;
    protected readonly IAttributeFormatter<CustomerAttribute, CustomerAttributeValue> _customerAttributeFormatter;
    protected readonly ICustomerService _customerService;
    protected readonly IDateRangeService _dateRangeService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IDiscountService _discountService;
    protected readonly IForumService _forumService;
    protected readonly IGdprService _gdprService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IManufacturerService _manufacturerService;
    protected readonly IMeasureService _measureService;
    protected readonly INewsLetterSubscriptionService _newsLetterSubscriptionService;
    protected readonly IOrderService _orderService;
    protected readonly IPictureService _pictureService;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IProductService _productService;
    protected readonly IProductTagService _productTagService;
    protected readonly IProductTemplateService _productTemplateService;
    protected readonly IShipmentService _shipmentService;
    protected readonly ISpecificationAttributeService _specificationAttributeService;
    protected readonly IStateProvinceService _stateProvinceService;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IStoreService _storeService;
    protected readonly ITaxCategoryService _taxCategoryService;
    protected readonly IUrlRecordService _urlRecordService;
    protected readonly IVendorService _vendorService;
    protected readonly IWorkContext _workContext;
    protected readonly OrderSettings _orderSettings;
    protected readonly ProductEditorSettings _productEditorSettings;
    protected readonly IProductAttributeFormatter _productAttributeFormatter;
    protected readonly IAttributeService<AddressAttribute, AddressAttributeValue> _addressAttributeService;
    protected readonly ITaxService _taxService;
    protected readonly ImportExportManagerSettings _importExportManagerSettings;
    protected readonly IServiceScopeFactory _serviceScopeFactory;
    protected readonly ILogger _logger;
    protected readonly INopFileProvider _fileProvider;
    protected readonly IStoreContext _storeContext;
    protected readonly ICustomerActivityService _customerActivityService;
    protected readonly IHttpClientFactory _httpClientFactory;
    protected readonly IAttributeService<CustomerAttribute, CustomerAttributeValue> _customerAttributeService;
    protected readonly INewsLetterSubscriptionTypeService _newsLetterSubscriptionTypeService;

    #endregion

    #region Ctor

    public CustomerImportManager(AddressSettings addressSettings,
        CatalogSettings catalogSettings,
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
        ILocalizationService localizationService,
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
        IStoreService storeService,
        ITaxCategoryService taxCategoryService,
        IUrlRecordService urlRecordService,
        IVendorService vendorService,
        IWorkContext workContext,
        OrderSettings orderSettings,
        ProductEditorSettings productEditorSettings,
        IProductAttributeFormatter productAttributeFormatter,
        IAttributeService<AddressAttribute, AddressAttributeValue> addressAttributeService,
        ITaxService taxService,
        ImportExportManagerSettings importExportManagerSettings,
        IServiceScopeFactory serviceScopeFactory,
        ILogger logger,
        INopFileProvider fileProvider,
        IStoreContext storeContext,
        ICustomerActivityService customerActivityService,
        IHttpClientFactory httpClientFactory,
        IAttributeService<CustomerAttribute, CustomerAttributeValue> customerAttributeService,
        INewsLetterSubscriptionTypeService newsLetterSubscriptionTypeService)
    {
        _addressSettings = addressSettings;
        _catalogSettings = catalogSettings;
        _customerSettings = customerSettings;
        _dateTimeSettings = dateTimeSettings;
        _addressService = addressService;
        _forumSettings = forumSettings;
        _categoryService = categoryService;
        _countryService = countryService;
        _currencyService = currencyService;
        _customerAttributeFormatter = customerAttributeFormatter;
        _customerService = customerService;
        _dateRangeService = dateRangeService;
        _dateTimeHelper = dateTimeHelper;
        _discountService = discountService;
        _forumService = forumService;
        _gdprService = gdprService;
        _genericAttributeService = genericAttributeService;
        _localizationService = localizationService;
        _manufacturerService = manufacturerService;
        _measureService = measureService;
        _newsLetterSubscriptionService = newsLetterSubscriptionService;
        _orderService = orderService;
        _pictureService = pictureService;
        _priceFormatter = priceFormatter;
        _productAttributeService = productAttributeService;
        _productService = productService;
        _productTagService = productTagService;
        _productTemplateService = productTemplateService;
        _shipmentService = shipmentService;
        _specificationAttributeService = specificationAttributeService;
        _stateProvinceService = stateProvinceService;
        _storeMappingService = storeMappingService;
        _storeService = storeService;
        _taxCategoryService = taxCategoryService;
        _urlRecordService = urlRecordService;
        _vendorService = vendorService;
        _workContext = workContext;
        _orderSettings = orderSettings;
        _productEditorSettings = productEditorSettings;
        _productAttributeFormatter = productAttributeFormatter;
        _addressAttributeService = addressAttributeService;
        _taxService = taxService;
        _importExportManagerSettings = importExportManagerSettings;
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        _fileProvider = fileProvider;
        _storeContext = storeContext;
        _storeContext = storeContext;
        _customerActivityService = customerActivityService;
        _httpClientFactory = httpClientFactory;
        _customerAttributeService = customerAttributeService;
        _newsLetterSubscriptionTypeService = newsLetterSubscriptionTypeService;
    }

    #endregion

    #region Utilities

    private static ImportExportCustomerAttributeType GetTypeOfExportedAttribute(IXLWorksheet worksheet,
        ImportExportPropertyManager<ImportExportCustomerAttribute, Language> customerAttributeManager, int iRow)
    {
        customerAttributeManager.ReadDefaultFromXlsx(worksheet, iRow, ImportExportCustomerAttribute.ProducAttributeCellOffset);

        if (customerAttributeManager.IsCaption)
        {
            return ImportExportCustomerAttributeType.CustomerAttribute;
        }

        return ImportExportCustomerAttributeType.NotSpecified;
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task SetOutLineForSpecificationAttributeRowAsync(object cellValue, IXLWorksheet worksheet, int endRow)
    {
        var attributeType = (cellValue ?? string.Empty).ToString();

        if (attributeType.Equals("AttributeType", StringComparison.InvariantCultureIgnoreCase))
        {
            worksheet.Row(endRow).OutlineLevel = 1;
        }
        else
        {
            if ((await SpecificationAttributeType.Option.ToSelectListAsync(useLocalization: false))
                .Any(p => p.Text.Equals(attributeType, StringComparison.InvariantCultureIgnoreCase)))
                worksheet.Row(endRow).OutlineLevel = 1;
            else if (int.TryParse(attributeType, out var attributeTypeId) && Enum.IsDefined(typeof(SpecificationAttributeType), attributeTypeId))
                worksheet.Row(endRow).OutlineLevel = 1;
        }
    }

    protected virtual void CopyDataToNewFile(ImportExportCustomerMetadata metadata, IXLWorksheet worksheet, string filePath, int startRow, int endRow, int endCell)
    {
        using var workbook = new XLWorkbook();

        // get handles to the worksheets
        var outWorksheet = workbook.Worksheets.Add(nameof(Product));
        metadata.Manager.WriteDefaultCaption(outWorksheet);
        var outRow = 2;
        for (var row = startRow; row <= endRow; row++)
        {
            outWorksheet.Row(outRow).OutlineLevel = worksheet.Row(row).OutlineLevel;

            for (var cell = 1; cell <= endCell; cell++)
                outWorksheet.Row(outRow).Cell(cell).Value = worksheet.Row(row).Cell(cell).Value;

            outRow += 1;
        }

        workbook.SaveAs(filePath);
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task<string> DownloadFileAsync(string urlString, IList<string> downloadedFiles)
    {
        if (string.IsNullOrEmpty(urlString))
            return string.Empty;

        if (!Uri.IsWellFormedUriString(urlString, UriKind.Absolute))
            return urlString;

        if (!_catalogSettings.ExportImportAllowDownloadImages)
            return string.Empty;

        //ensure that temp directory is created
        var tempDirectory = _fileProvider.MapPath(UPLOADS_TEMP_PATH);
        _fileProvider.CreateDirectory(tempDirectory);

        var fileName = _fileProvider.GetFileName(urlString);
        if (string.IsNullOrEmpty(fileName))
            return string.Empty;

        var filePath = _fileProvider.Combine(tempDirectory, fileName);
        try
        {
            var client = _httpClientFactory.CreateClient(NopHttpDefaults.DefaultHttpClient);
            var fileData = await client.GetByteArrayAsync(urlString);
            await using (var fs = new FileStream(filePath, FileMode.OpenOrCreate))
                fs.Write(fileData, 0, fileData.Length);

            downloadedFiles?.Add(filePath);
            return filePath;
        }
        catch (Exception ex)
        {
            await _logger.ErrorAsync("Download image failed", ex);
        }

        return string.Empty;
    }

    /// <summary>
    /// Get property list by excel cells
    /// </summary>
    /// <typeparam name="T">Type of object</typeparam>
    /// <param name="worksheet">Excel worksheet</param>
    /// <returns>Property list</returns>
    public static IList<ImportExportPropertyByName<T, Language>> GetPropertiesByExcelCells<T>(IXLWorksheet worksheet)
    {
        var properties = new List<ImportExportPropertyByName<T, Language>>();
        var poz = 1;
        while (true)
        {
            try
            {
                var cell = worksheet.Row(1).Cell(poz);

                if (string.IsNullOrEmpty(cell?.Value.ToString()))
                    break;

                poz += 1;
                properties.Add(new ImportExportPropertyByName<T, Language>(cell.Value.ToString()));
            }
            catch
            {
                break;
            }
        }

        return properties;
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task<ImportExportCustomerMetadata> PrepareImportExportCustomerAttributeDataAsync(IXLWorksheet worksheet)
    {
        //the columns
        var properties = GetPropertiesByExcelCells<ImportExportCustomerAttribute>(worksheet);

        var manager = new ImportExportPropertyManager<ImportExportCustomerAttribute, Language>(properties, _catalogSettings);

        var customerAttributeProperties = new[]
        {
            new ImportExportPropertyByName<ImportExportCustomerAttribute, Language>("AttributeId"),
        };

        var customerAttributeManager = new ImportExportPropertyManager<ImportExportCustomerAttribute, Language>(customerAttributeProperties, _catalogSettings);

        var endRow = 2;
        var allCategories = new List<string>();
        var allSku = new List<string>();

        var tempProperty = manager.GetDefaultProperty("Categories");
        var categoryCellNum = tempProperty?.PropertyOrderPosition ?? -1;

        tempProperty = manager.GetDefaultProperty("SKU");
        var skuCellNum = tempProperty?.PropertyOrderPosition ?? -1;

        var allManufacturers = new List<string>();
        tempProperty = manager.GetDefaultProperty("Manufacturers");
        var manufacturerCellNum = tempProperty?.PropertyOrderPosition ?? -1;

        var allStores = new List<string>();
        tempProperty = manager.GetDefaultProperty("LimitedToStores");
        var limitedToStoresCellNum = tempProperty?.PropertyOrderPosition ?? -1;

        if (_catalogSettings.ExportImportUseDropdownlistsForAssociatedEntities)
        {
            customerAttributeManager.SetSelectList("AttributeControlType", await AttributeControlType.TextBox.ToSelectListAsync(useLocalization: false));
            customerAttributeManager.SetSelectList("AttributeValueType", await AttributeValueType.Simple.ToSelectListAsync(useLocalization: false));

            //specificationAttributeManager.SetSelectList("AttributeType", await SpecificationAttributeType.Option.ToSelectListAsync(useLocalization: false));
            //specificationAttributeManager.SetSelectList("SpecificationAttribute", (await _specificationAttributeService
            //    .GetSpecificationAttributesAsync())
            //    .Select(sa => sa as BaseEntity)
            //    .ToSelectList(p => (p as SpecificationAttribute)?.Name ?? string.Empty));

            manager.SetSelectList("ProductType", await ProductType.SimpleProduct.ToSelectListAsync(useLocalization: false));
            manager.SetSelectList("GiftCardType", await GiftCardType.Virtual.ToSelectListAsync(useLocalization: false));
            manager.SetSelectList("DownloadActivationType",
                await DownloadActivationType.Manually.ToSelectListAsync(useLocalization: false));
            manager.SetSelectList("ManageInventoryMethod",
                await ManageInventoryMethod.DontManageStock.ToSelectListAsync(useLocalization: false));
            manager.SetSelectList("LowStockActivity",
                await LowStockActivity.Nothing.ToSelectListAsync(useLocalization: false));
            manager.SetSelectList("BackorderMode", await BackorderMode.NoBackorders.ToSelectListAsync(useLocalization: false));
            manager.SetSelectList("RecurringCyclePeriod",
                await RecurringProductCyclePeriod.Days.ToSelectListAsync(useLocalization: false));
            manager.SetSelectList("RentalPricePeriod", await RentalPricePeriod.Days.ToSelectListAsync(useLocalization: false));

            manager.SetSelectList("Vendor",
                (await _vendorService.GetAllVendorsAsync(showHidden: true)).Select(v => v as BaseEntity)
                    .ToSelectList(p => (p as Vendor)?.Name ?? string.Empty));
            manager.SetSelectList("ProductTemplate",
                (await _productTemplateService.GetAllProductTemplatesAsync()).Select(pt => pt as BaseEntity)
                    .ToSelectList(p => (p as ProductTemplate)?.Name ?? string.Empty));
            manager.SetSelectList("DeliveryDate",
                (await _dateRangeService.GetAllDeliveryDatesAsync()).Select(dd => dd as BaseEntity)
                    .ToSelectList(p => (p as DeliveryDate)?.Name ?? string.Empty));
            manager.SetSelectList("ProductAvailabilityRange",
                (await _dateRangeService.GetAllProductAvailabilityRangesAsync()).Select(range => range as BaseEntity)
                    .ToSelectList(p => (p as ProductAvailabilityRange)?.Name ?? string.Empty));
            manager.SetSelectList("TaxCategory",
                (await _taxCategoryService.GetAllTaxCategoriesAsync()).Select(tc => tc as BaseEntity)
                    .ToSelectList(p => (p as TaxCategory)?.Name ?? string.Empty));
            manager.SetSelectList("BasepriceUnit",
                (await _measureService.GetAllMeasureWeightsAsync()).Select(mw => mw as BaseEntity)
                    .ToSelectList(p => (p as MeasureWeight)?.Name ?? string.Empty));
            manager.SetSelectList("BasepriceBaseUnit",
                (await _measureService.GetAllMeasureWeightsAsync()).Select(mw => mw as BaseEntity)
                    .ToSelectList(p => (p as MeasureWeight)?.Name ?? string.Empty));
        }

        var allAttributeIds = new List<int>();

        var attributeIdCellNum = 1 + ImportExportCustomerAttribute.ProducAttributeCellOffset;

        var customersInFile = new List<int>();

        //find end of data
        var typeOfExportedAttribute = ImportExportCustomerAttributeType.NotSpecified;
        while (true)
        {
            var allColumnsAreEmpty = manager.GetDefaultProperties
                .Select(property => worksheet.Row(endRow).Cell(property.PropertyOrderPosition))
                .All(cell => string.IsNullOrEmpty(cell?.Value.ToString()));

            if (allColumnsAreEmpty)
                break;

            if (new[] { 1, 2 }.Select(cellNum => worksheet.Row(endRow).Cell(cellNum))
                    .All(cell => string.IsNullOrEmpty(cell?.Value.ToString())) &&
                worksheet.Row(endRow).OutlineLevel == 0)
            {
                var cellValue = worksheet.Row(endRow).Cell(attributeIdCellNum).Value;
                //await SetOutLineForProductAttributeRowAsync(cellValue, worksheet, endRow);
                await SetOutLineForSpecificationAttributeRowAsync(cellValue, worksheet, endRow);
            }

            if (worksheet.Row(endRow).OutlineLevel != 0)
            {
                var newTypeOfExportedAttribute = GetTypeOfExportedAttribute(worksheet, customerAttributeManager, endRow);

                //skip caption row
                if (newTypeOfExportedAttribute != ImportExportCustomerAttributeType.NotSpecified && newTypeOfExportedAttribute != typeOfExportedAttribute)
                {
                    typeOfExportedAttribute = newTypeOfExportedAttribute;
                    endRow++;
                    continue;
                }

                switch (typeOfExportedAttribute)
                {
                    case ImportExportCustomerAttributeType.CustomerAttribute:
                        customerAttributeManager.ReadDefaultFromXlsx(worksheet, endRow,
                            ImportExportCustomerAttribute.ProducAttributeCellOffset);
                        if (int.TryParse(worksheet.Row(endRow).Cell(attributeIdCellNum).Value.ToString(), out var aid))
                        {
                            allAttributeIds.Add(aid);
                        }

                        break;
                }

                endRow++;
                continue;
            }

            if (categoryCellNum > 0)
            {
                var categoryIds = worksheet.Row(endRow).Cell(categoryCellNum).Value.ToString() ?? string.Empty;

                if (!string.IsNullOrEmpty(categoryIds))
                    allCategories.AddRange(categoryIds
                        .Split(new[] { ";", ">>" }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim())
                        .Distinct());
            }

            if (skuCellNum > 0)
            {
                var sku = worksheet.Row(endRow).Cell(skuCellNum).Value.ToString() ?? string.Empty;

                if (!string.IsNullOrEmpty(sku))
                    allSku.Add(sku);
            }

            if (manufacturerCellNum > 0)
            {
                var manufacturerIds = worksheet.Row(endRow).Cell(manufacturerCellNum).Value.ToString() ?? string.Empty;
                if (!string.IsNullOrEmpty(manufacturerIds))
                    allManufacturers.AddRange(manufacturerIds
                        .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()));
            }

            if (limitedToStoresCellNum > 0)
            {
                var storeIds = worksheet.Row(endRow).Cell(limitedToStoresCellNum).Value.ToString() ??
                                      string.Empty;
                if (!string.IsNullOrEmpty(storeIds))
                    allStores.AddRange(storeIds
                        .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()));
            }

            //counting the number of customers
            customersInFile.Add(endRow);

            endRow++;
        }

        //performance optimization, the check for the existence of the categories in one SQL request
        var notExistingCategories = await _categoryService.GetNotExistingCategoriesAsync(allCategories.ToArray());
        if (notExistingCategories.Any())
        {
            throw new ArgumentException(string.Format(await _localizationService.GetResourceAsync("Admin.Catalog.Products.Import.CategoriesDontExist"), string.Join(", ", notExistingCategories)));
        }

        //performance optimization, the check for the existence of the manufacturers in one SQL request
        var notExistingManufacturers = await _manufacturerService.GetNotExistingManufacturersAsync(allManufacturers.ToArray());
        if (notExistingManufacturers.Any())
        {
            throw new ArgumentException(string.Format(await _localizationService.GetResourceAsync("Admin.Catalog.Products.Import.ManufacturersDontExist"), string.Join(", ", notExistingManufacturers)));
        }

        //performance optimization, the check for the existence of the stores in one SQL request
        var notExistingStores = await _storeService.GetNotExistingStoresAsync(allStores.ToArray());
        if (notExistingStores.Any())
        {
            throw new ArgumentException(string.Format(await _localizationService.GetResourceAsync("Admin.Catalog.Products.Import.StoresDontExist"), string.Join(", ", notExistingStores)));
        }

        return new ImportExportCustomerMetadata
        {
            EndRow = endRow,
            Manager = manager,
            Properties = properties,
            CustomersInFile = customersInFile,
            CustomerAttributeManager = customerAttributeManager,
        };
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task ImportExportCustomerAttributesFromSplitedXlsxAsync(IXLWorksheet worksheet, ImportExportCustomerMetadata metadata)
    {
        foreach (var path in SplitCustomerFile(worksheet, metadata))
        {
            using var scope = _serviceScopeFactory.CreateScope();
            // Resolve

            using var sr = new StreamReader(path);
            await ImportCustomersFromXlsxAsync(sr.BaseStream);

            try
            {
                _fileProvider.DeleteFile(path);
            }
            catch
            {
                // ignored
            }
        }
    }

    private IList<string> SplitCustomerFile(IXLWorksheet worksheet, ImportExportCustomerMetadata metadata)
    {
        var fileIndex = 1;
        var fileName = Guid.NewGuid().ToString();
        var endCell = metadata.Properties.Max(p => p.PropertyOrderPosition);

        var filePaths = new List<string>();

        while (true)
        {
            var curIndex = fileIndex * _importExportManagerSettings.ExportImportCustomersCountInOneFile;

            var startRow = metadata.CustomersInFile[(fileIndex - 1) * _importExportManagerSettings.ExportImportCustomersCountInOneFile];

            var endRow = metadata.CountCustomersInFile > curIndex + 1
                ? metadata.CustomersInFile[curIndex - 1]
                : metadata.EndRow;

            var filePath = $"{_fileProvider.MapPath(UPLOADS_TEMP_PATH)}/{fileName}_part_{fileIndex}.xlsx";

            CopyDataToNewFile(metadata, worksheet, filePath, startRow, endRow, endCell);

            filePaths.Add(filePath);
            fileIndex += 1;

            if (endRow == metadata.EndRow)
                break;
        }

        return filePaths;
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task<object> GetCustomCustomerAttributesAsync(ImportExportCustomerAttribute importExportCustomerAttribute)
    {
        return await _customerAttributeFormatter.FormatAttributesAsync(importExportCustomerAttribute.Customer.CustomCustomerAttributesXML, ";");
    }

    /// <summary>
    /// Get custom customer attributes from the passed value
    /// </summary>
    /// <param name="attributes">String values</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the attributes in XML format
    /// </returns>
    private async Task<string> FormatCustomerAttribuesXML(string attributes)
    {
        // <Attributes><CustomerAttribute ID="1"><CustomerAttributeValue><Value>132465</Value></CustomerAttributeValue></CustomerAttribute><CustomerAttribute ID="2"><CustomerAttributeValue><Value>0416000000</Value></CustomerAttributeValue></CustomerAttribute></Attributes>
        string attributesXml = null;
        var attributeItems = attributes.Split(";");
        foreach (var item in attributeItems)
        {
            var names = item.Split(":");
            if (names.Count() == 2)
            {
                foreach (var attribute in await _customerAttributeService.GetAllAttributesAsync())
                {
                    if (attribute.Name == names[0])
                    {
                        switch (attribute.Name)
                        {
                            case "Mobile Number":
                                if (names[1].Length > 1 && names[1][0] != '0')
                                    names[1] = "0" + names[1];

                                var customerAttribute = new CustomerAttribute()
                                {
                                    Id = attribute.Id,
                                    Name = attribute.Name,
                                    IsRequired = attribute.IsRequired,
                                    AttributeControlType = AttributeControlType.TextBox,
                                    AttributeControlTypeId = attribute.AttributeControlTypeId
                                };
                                attributesXml = AddCustomerAttribute(attributesXml, customerAttribute, names[1]);
                                break;

                            case "Customer Number":
                                customerAttribute = new CustomerAttribute()
                                {
                                    Id = attribute.Id,
                                    Name = attribute.Name,
                                    IsRequired = attribute.IsRequired,
                                    AttributeControlType = AttributeControlType.TextBox,
                                    AttributeControlTypeId = attribute.AttributeControlTypeId
                                };
                                attributesXml = AddCustomerAttribute(attributesXml, customerAttribute, names[1]);
                                break;

                            default:
                                continue;
                        }
                    }
                }
            }
        }

        return attributesXml;

    }

    /// <summary>
    /// Adds a customer attribute
    /// </summary>
    /// <param name="attributesXml">Attributes in XML format</param>
    /// <param name="ca">Customer attribute</param>
    /// <param name="value">Value</param>
    /// <returns>Attributes</returns>
    public virtual string AddCustomerAttribute(string attributesXml, CustomerAttribute ca, string value)
    {
        var result = string.Empty;
        try
        {
            var xmlDoc = new XmlDocument();
            if (string.IsNullOrEmpty(attributesXml))
            {
                var element1 = xmlDoc.CreateElement("Attributes");
                xmlDoc.AppendChild(element1);
            }
            else
                xmlDoc.LoadXml(attributesXml);

            var rootElement = (XmlElement)xmlDoc.SelectSingleNode(@"//Attributes");

            XmlElement attributeElement = null;
            //find existing
            var nodeList1 = xmlDoc.SelectNodes(@"//Attributes/CustomerAttribute");
            foreach (XmlNode node1 in nodeList1)
            {
                if (node1.Attributes?["ID"] == null)
                    continue;

                var str1 = node1.Attributes["ID"].InnerText.Trim();

                if (!int.TryParse(str1, out var id))
                    continue;

                if (id != ca.Id)
                    continue;

                attributeElement = (XmlElement)node1;
                break;
            }

            //create new one if not found
            if (attributeElement == null)
            {
                attributeElement = xmlDoc.CreateElement("CustomerAttribute");
                attributeElement.SetAttribute("ID", ca.Id.ToString());
                rootElement.AppendChild(attributeElement);
            }

            var attributeValueElement = xmlDoc.CreateElement("CustomerAttributeValue");
            attributeElement.AppendChild(attributeValueElement);

            var attributeValueValueElement = xmlDoc.CreateElement("Value");
            attributeValueValueElement.InnerText = value;
            attributeValueElement.AppendChild(attributeValueValueElement);

            result = xmlDoc.OuterXml;
        }
        catch (Exception exc)
        {
            _logger.InsertLogAsync(Core.Domain.Logging.LogLevel.Debug, exc.ToString());
        }

        return result;
    }

    /// <summary>
    /// Get custom address attributes from the passed value
    /// </summary>
    /// <param name="attributes">String values</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the attributes in XML format
    /// </returns>
    private async Task<string> FormatAddressAttribuesXML(string attributes)
    {
        // <Attributes><AddressAttribute ID="1"><AddressAttributeValue><Value>0416410855</Value></AddressAttributeValue></AddressAttribute></Attributes>

        string attributesXml = null;
        var attributeItems = attributes.Split(";");
        foreach (var item in attributeItems)
        {
            var names = item.Split(":");
            if (names.Count() == 2 && names[1] != "")
            {
                //var customerAttributes = (await _customerAttributeService.GetAllCustomerAttributesAsync()).Where(ca => ca.Name == names[0]).FirstOrDefault();
                //if (customerAttributes != null)
                //{ 

                foreach (var attribute in await _addressAttributeService.GetAllAttributesAsync())
                {
                    if (attribute.Name == names[0])
                    {
                        switch (attribute.Name)
                        {
                            case "Mobile Number":
                                if (names[1].Length > 1 && names[1][0] != '0')
                                    names[1] = "0" + names[1];
                                var addressAttribute = new AddressAttribute()
                                {
                                    Id = attribute.Id,
                                    Name = attribute.Name,
                                    IsRequired = attribute.IsRequired,
                                    AttributeControlType = AttributeControlType.TextBox,
                                    AttributeControlTypeId = attribute.AttributeControlTypeId
                                };
                                attributesXml = AddAddressAttribute(attributesXml, addressAttribute, names[1]);
                                break;

                            default:
                                continue;

                        }
                    }
                }
            }
        }

        return attributesXml;
    }

    /// <summary>
    /// Adds an address attribute
    /// </summary>
    /// <param name="attributesXml">Attributes in XML format</param>
    /// <param name="attribute">Address attribute</param>
    /// <param name="value">Value</param>
    /// <returns>Attributes</returns>
    public virtual string AddAddressAttribute(string attributesXml, AddressAttribute attribute, string value)
    {
        var result = string.Empty;
        try
        {
            var xmlDoc = new XmlDocument();
            if (string.IsNullOrEmpty(attributesXml))
            {
                var element1 = xmlDoc.CreateElement("Attributes");
                xmlDoc.AppendChild(element1);
            }
            else
            {
                xmlDoc.LoadXml(attributesXml);
            }

            var rootElement = (XmlElement)xmlDoc.SelectSingleNode(@"//Attributes");

            XmlElement attributeElement = null;
            //find existing
            var nodeList1 = xmlDoc.SelectNodes(@"//Attributes/AddressAttribute");
            foreach (XmlNode node1 in nodeList1)
            {
                if (node1.Attributes?["ID"] == null)
                    continue;

                var str1 = node1.Attributes["ID"].InnerText.Trim();
                if (!int.TryParse(str1, out var id))
                    continue;

                if (id != attribute.Id)
                    continue;

                attributeElement = (XmlElement)node1;
                break;
            }

            //create new one if not found
            if (attributeElement == null)
            {
                attributeElement = xmlDoc.CreateElement("AddressAttribute");
                attributeElement.SetAttribute("ID", attribute.Id.ToString());
                rootElement.AppendChild(attributeElement);
            }

            var attributeValueElement = xmlDoc.CreateElement("AddressAttributeValue");
            attributeElement.AppendChild(attributeValueElement);

            var attributeValueValueElement = xmlDoc.CreateElement("Value");
            attributeValueValueElement.InnerText = value;
            attributeValueElement.AppendChild(attributeValueValueElement);

            result = xmlDoc.OuterXml;
        }
        catch (Exception exc)
        {
            _logger.InsertLogAsync(Core.Domain.Logging.LogLevel.Debug, exc.ToString());
        }

        return result;

    }

    #endregion

    #region Methods

    public async Task<int?> GetCoutryId(string stringValue)
    {
        bool success = int.TryParse(stringValue, out int value);
        if (success)
        {
            var country = await _countryService.GetCountryByIdAsync(value);
            if (country == null)
            {
                country = (await _countryService.GetAllCountriesAsync()).Where(c => c.Name == stringValue).FirstOrDefault();
                if (country != null)
                    return country.Id;
            }
        }
        else
        {
            var country = (await _countryService.GetAllCountriesAsync()).Where(c => c.TwoLetterIsoCode == stringValue).FirstOrDefault();
            if (country != null)
                return country.Id;

            country = (await _countryService.GetAllCountriesAsync()).Where(c => c.ThreeLetterIsoCode == stringValue).FirstOrDefault();
            if (country != null)
                return country.Id;

            country = (await _countryService.GetAllCountriesAsync()).Where(c => c.Name == stringValue).FirstOrDefault();
            if (country != null)
                return country.Id;
        }

        return null;
    }

    public async Task<int?> GetStateProvinceId(string stringValue, int countryId)
    {
        bool success = int.TryParse(stringValue, out int value);
        if (success)
        {
            var stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(value);
            if (stateProvince == null)
            {
                stateProvince = (await _stateProvinceService.GetStateProvincesByCountryIdAsync(countryId)).Where(s => s.Name == stringValue).FirstOrDefault();
                if (stateProvince != null)
                    return stateProvince.Id;
            }
        }
        else
        {
            var stateProvince = (await _stateProvinceService.GetStateProvincesByCountryIdAsync(countryId)).Where(s => s.Abbreviation == stringValue).FirstOrDefault();
            if (stateProvince != null)
                return stateProvince.Id;
            else
            {
                stateProvince = (await _stateProvinceService.GetStateProvincesByCountryIdAsync(countryId)).Where(s => s.Name == stringValue).FirstOrDefault();
                if (stateProvince != null)
                    return stateProvince.Id;
            }
        }

        return null;
    }

    /// <summary>
    /// Import products from XLSX file
    /// </summary>
    /// <param name="stream">Stream</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task ImportCustomersFromXlsxAsync(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        // get the first worksheet in the workbook
        var worksheet = workbook.Worksheets.FirstOrDefault();
        if (worksheet == null)
            throw new NopException("No worksheet found");

        var downloadedFiles = new List<string>();

        var metadata = await PrepareImportExportCustomerAttributeDataAsync(worksheet);

        if (_importExportManagerSettings.ExportImportSplitCustomersFile &&
            metadata.CountCustomersInFile > _importExportManagerSettings.ExportImportCustomersCountInOneFile)
        {
            await ImportExportCustomerAttributesFromSplitedXlsxAsync(worksheet, metadata);
            return;
        }

        //performance optimization, load all products by SKU in one SQL request
        var allCustomers = await _customerService.GetAllCustomersAsync(null, null);

        //performance optimization, load all stores in one SQL request
        var allStores = await _storeService.GetAllStoresAsync();

        Customer lastLoadedCustomer = null;
        var typeOfExportedAttribute = ImportExportCustomerAttributeType.NotSpecified;

        for (var iRow = 2; iRow < metadata.EndRow; iRow++)
        {
            //imports product attributes
            if (worksheet.Row(iRow).OutlineLevel != 0)
            {
                if (lastLoadedCustomer == null)
                    continue;

                var newTypeOfExportedAttribute = GetTypeOfExportedAttribute(worksheet, metadata.CustomerAttributeManager, iRow);

                //skip caption row
                if (newTypeOfExportedAttribute != ImportExportCustomerAttributeType.NotSpecified &&
                    newTypeOfExportedAttribute != typeOfExportedAttribute)
                {
                    typeOfExportedAttribute = newTypeOfExportedAttribute;
                    continue;
                }

                switch (typeOfExportedAttribute)
                {
                    case ImportExportCustomerAttributeType.NotSpecified:
                    default:
                        continue;
                }
            }

            bool insertShippingAddress = false;
            string message = string.Empty;

            metadata.Manager.ReadDefaultFromXlsx(worksheet, iRow);

            var importExportCustomerAttribute = new ImportExportCustomerAttribute();

            var email = metadata.Manager.GetDefaultProperty("Email").StringValue;
            if (string.IsNullOrEmpty(email))
                continue;

            if (_importExportManagerSettings.TestMode)
            {
                message = "ImportEmportManager > Import Customer for Email: " + metadata.Manager.GetDefaultProperty("Email").StringValue;                        
                await _logger.InsertLogAsync(LogLevel.Debug, message);
            }

            var customer = allCustomers.FirstOrDefault(c => c.Email == metadata.Manager.GetDefaultProperty("Email").StringValue);

            var isNew = customer == null;

            if (!isNew)
            {
                importExportCustomerAttribute.Customer = customer;

                if (_importExportManagerSettings.TestMode)
                {
                    message = "ImportEmportManager > Found Customer Id = " + customer.Id;
                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                }
            }

            foreach (var property in metadata.Manager.GetDefaultProperties)
            {
                switch (property.PropertyName)
                {
                    case "Username":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                            importExportCustomerAttribute.Customer.Username = property.StringValue;
                        else
                            importExportCustomerAttribute.Customer.Username = "";
                        break;
                    case "Email":
                        importExportCustomerAttribute.Customer.Email = property.StringValue.ToLower();
                        break;
                    case "EmailToRevalidate":
                        importExportCustomerAttribute.Customer.EmailToRevalidate = property.StringValue;
                        break;
                    case "SystemName":
                        importExportCustomerAttribute.Customer.SystemName = property.StringValue;
                        break;
                    case "BillingAddressId":
                        importExportCustomerAttribute.Customer.BillingAddressId = property.IntValue == 0 ? null : property.IntValue;
                        break;
                    case "ShippingAddressId":
                        importExportCustomerAttribute.Customer.ShippingAddressId = property.IntValue == 0 ? null : property.IntValue;
                        break;
                    case "CustomerGuid":
                        importExportCustomerAttribute.Customer.CustomerGuid = property.GuidValue;
                        break;
                    case "AdminComment":
                        importExportCustomerAttribute.Customer.AdminComment = property.StringValue;
                        break;
                    case "IsTaxExempt":
                        importExportCustomerAttribute.Customer.IsTaxExempt = property.BooleanValue;
                        break;
                    case "AffiliateId":
                        importExportCustomerAttribute.Customer.AffiliateId = property.IntValue;
                        break;
                    case "VendorId":
                        importExportCustomerAttribute.Customer.VendorId = property.IntValue;
                        break;
                    case "Vendor":
                        importExportCustomerAttribute.Customer.VendorId = property.IntValue;
                        break;
                    case "HasShoppingCartItems":
                        importExportCustomerAttribute.Customer.HasShoppingCartItems = property.BooleanValue;
                        break;
                    case "RequireReLogin":
                        importExportCustomerAttribute.Customer.RequireReLogin = property.BooleanValue;
                        break;
                    case "CannotLoginUntilDateUtc":
                        importExportCustomerAttribute.Customer.CannotLoginUntilDateUtc = property.DateTimeNullable;
                        break;
                    case "Active":
                        importExportCustomerAttribute.Customer.Active = property.BooleanValue;
                        break;
                    case "CustomerRoles":
                        string importRoles = property.StringValue;
                        if (!string.IsNullOrEmpty(importRoles))
                        {
                            var roles = importRoles.Split(',');
                            foreach (var role in roles)
                            {
                                if (role == "Unregistered")
                                    importExportCustomerAttribute.CustomerRoles.Add("Guests");
                                else
                                    importExportCustomerAttribute.CustomerRoles.Add(role);
                            }
                        }
                        break;
                    case "Deleted":
                        importExportCustomerAttribute.Customer.Deleted = property.BooleanValue;
                        break;
                    case "IsSystemAccount":
                        importExportCustomerAttribute.Customer.IsSystemAccount = property.BooleanValue;
                        break;
                    case "LastIpAddress":
                        importExportCustomerAttribute.Customer.LastIpAddress = property.StringValue;
                        break;
                    case "CreatedOnUtc":
                        if (!string.IsNullOrEmpty(property.StringValue))
                        {
                            if (property.StringValue.Contains("."))
                                importExportCustomerAttribute.Customer.CreatedOnUtc = DateTime.FromOADate(property.DoubleValue);
                            else
                                importExportCustomerAttribute.Customer.CreatedOnUtc = DateTime.Parse(property.StringValue);
                        }
                        break;
                    case "DateOfBirth":
                        if (!string.IsNullOrEmpty(property.StringValue))
                        {
                            if (property.StringValue.Contains("."))
                                importExportCustomerAttribute.Customer.DateOfBirth = DateTime.FromOADate(property.DoubleValue);
                            else
                                importExportCustomerAttribute.Customer.DateOfBirth = DateTime.Parse(property.StringValue);
                        }
                        break;
                    case "RegisteredInStoreId":
                        importExportCustomerAttribute.Customer.RegisteredInStoreId = property.IntValue;
                        break;
                    case "Company":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                            importExportCustomerAttribute.Customer.Company = property.StringValue;
                        break;
                    case "FirstName":
                        importExportCustomerAttribute.Customer.FirstName = property.StringValue;
                        break;
                    case "LastName":
                        importExportCustomerAttribute.Customer.LastName = property.StringValue;
                        break;
                    case "Gender":
                        importExportCustomerAttribute.Customer.Gender = property.StringValue;
                        break;
                    case "StreetAddress":
                        importExportCustomerAttribute.Customer.StreetAddress = property.StringValue;
                        break;
                    case "StreetAddress2":
                        importExportCustomerAttribute.Customer.StreetAddress2 = property.StringValue;
                        break;
                    case "City":
                        importExportCustomerAttribute.Customer.City = property.StringValue;
                        break;
                    case "County":
                        importExportCustomerAttribute.Customer.County = property.StringValue;
                        break;
                    case "ZipPostalCode":
                        importExportCustomerAttribute.Customer.ZipPostalCode = property.StringValue;
                        break;
                    case "Phone":
                        importExportCustomerAttribute.Customer.Phone = property.StringValue;
                        break;
                    case "CountryId":
                        importExportCustomerAttribute.Customer.CountryId = property.IntValue;
                        break;
                    case "StateProvinceId":
                        importExportCustomerAttribute.Customer.StateProvinceId = property.IntValue;
                        break;
                    case "Country":
                        importExportCustomerAttribute.BillingAddress.CountryId = await GetCoutryId(property.StringValue);
                        break;
                    case "State":
                        if (importExportCustomerAttribute.BillingAddress.CountryId.HasValue)
                        {
                            importExportCustomerAttribute.BillingAddress.StateProvinceId =
                                await GetStateProvinceId(property.StringValue, importExportCustomerAttribute.BillingAddress.CountryId.Value);
                        }
                        break;
                    case "Fax":
                        importExportCustomerAttribute.Customer.Fax = property.StringValue;
                        break;
                    case "CurrencyId":
                        importExportCustomerAttribute.Customer.CurrencyId = property.IntValue == 0 ? null : property.IntValue;
                        break;
                    case "LanguageId":
                        importExportCustomerAttribute.Customer.LanguageId = property.IntValue == 0 ? null : property.IntValue;
                        break;
                    case "TaxDisplayTypeId":
                        importExportCustomerAttribute.Customer.TaxDisplayTypeId = property.IntValue == 0 ? null : property.IntValue;
                        break;
                    case "VatNumber":
                        importExportCustomerAttribute.Customer.VatNumber = property.StringValue;
                        break;
                    case "ForumPostCount":
                        importExportCustomerAttribute.ForumPostCountAttribute = property.StringValue;
                        break;
                    case "Signature":
                        importExportCustomerAttribute.SignatureAttribute = property.StringValue;
                        break;
                    case "CustomCustomerAttributes":
                        importExportCustomerAttribute.CustomCustomerAttributes = property.StringValue;
                        break;
                    case "TimeZone":
                        importExportCustomerAttribute.TimeZoneIdAttribute = property.StringValue;
                        break;
                    case "AvatarPictureId":
                        importExportCustomerAttribute.AvatarPictureIdAttribute = property.IntValue;
                        break;
                    case "BillingFirstName":
                        importExportCustomerAttribute.BillingAddress.FirstName = property.StringValue;
                        break;
                    case "BillingLastName":
                        importExportCustomerAttribute.BillingAddress.LastName = property.StringValue;
                        break;
                    case "BillingEmail":
                        importExportCustomerAttribute.BillingAddress.Email = property.StringValue;
                        break;
                    case "BillingCompany":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                            importExportCustomerAttribute.BillingAddress.Company = property.StringValue;
                        else
                            importExportCustomerAttribute.BillingAddress.Company = "";
                        break;
                    case "BillingCountry":
                        importExportCustomerAttribute.BillingAddress.CountryId = await GetCoutryId(property.StringValue);
                        break;
                    case "BillingState":
                        if (importExportCustomerAttribute.BillingAddress.CountryId.HasValue)
                        {
                            importExportCustomerAttribute.BillingAddress.StateProvinceId =
                                await GetStateProvinceId(property.StringValue, importExportCustomerAttribute.BillingAddress.CountryId.Value);
                        }
                        break;
                    case "BillingCounty":
                        importExportCustomerAttribute.BillingAddress.County = property.StringValue;
                        break;
                    case "BillingCity":
                        importExportCustomerAttribute.BillingAddress.City = property.StringValue;
                        break;
                    case "BillingAddress1":
                        importExportCustomerAttribute.BillingAddress.Address1 = property.StringValue;
                        break;
                    case "BillingAddress2":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                            importExportCustomerAttribute.BillingAddress.Address2 = property.StringValue;
                        else
                            importExportCustomerAttribute.BillingAddress.Address2 = "";
                        break;
                    case "BillingZipPostalCode":
                        importExportCustomerAttribute.BillingAddress.ZipPostalCode = property.StringValue;
                        break;
                    case "BillingPhoneNumber":
                        importExportCustomerAttribute.BillingAddress.PhoneNumber = property.StringValue;
                        break;
                    case "BillingFaxNumber":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                            importExportCustomerAttribute.BillingAddress.FaxNumber = property.StringValue;
                        else
                            importExportCustomerAttribute.BillingAddress.FaxNumber = "";
                        break;
                    case "BillingCustomAttributes":
                        importExportCustomerAttribute.BillingAddress.CustomAttributes = property.StringValue;
                        break;
                    case "ShippingFirstName":
                        if (!string.IsNullOrEmpty(property.StringValue))
                        {
                            importExportCustomerAttribute.ShippingAddress.FirstName = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingLastName":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != " ")
                        {
                            importExportCustomerAttribute.ShippingAddress.LastName = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingEmail":
                        if (!string.IsNullOrEmpty(property.StringValue))
                        {
                            importExportCustomerAttribute.ShippingAddress.Email = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingCompany":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                        {
                            importExportCustomerAttribute.ShippingAddress.Company = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingCountry":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                        {
                            importExportCustomerAttribute.ShippingAddress.CountryId = await GetCoutryId(property.StringValue);
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingState":
                        if (!string.IsNullOrEmpty(property.StringValue))
                        {
                            if (importExportCustomerAttribute.ShippingAddress.CountryId.HasValue)
                            {
                                importExportCustomerAttribute.ShippingAddress.StateProvinceId =
                                    await GetStateProvinceId(property.StringValue, importExportCustomerAttribute.ShippingAddress.CountryId.Value);
                                insertShippingAddress = true;
                            }
                        }
                        break;
                    case "ShippingCounty":
                        if (!string.IsNullOrEmpty(property.StringValue))
                        {
                            importExportCustomerAttribute.ShippingAddress.County = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingCity":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                        {
                            importExportCustomerAttribute.ShippingAddress.City = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingAddress1":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                        {
                            importExportCustomerAttribute.ShippingAddress.Address1 = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingAddress2":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                        {
                            importExportCustomerAttribute.ShippingAddress.Address2 = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingZipPostalCode":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                        {
                            importExportCustomerAttribute.ShippingAddress.ZipPostalCode = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingPhoneNumber":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                        {
                            importExportCustomerAttribute.ShippingAddress.PhoneNumber = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                    case "ShippingFaxNumber":
                        if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                        {
                            importExportCustomerAttribute.ShippingAddress.FaxNumber = property.StringValue;
                            insertShippingAddress = true;
                        }
                        else
                            importExportCustomerAttribute.ShippingAddress.FaxNumber = "";
                        break;
                    case "ShippingCustomAttributes":
                        if (!string.IsNullOrEmpty(property.StringValue))
                        {
                            importExportCustomerAttribute.ShippingAddress.CustomAttributes = property.StringValue;
                            insertShippingAddress = true;
                        }
                        break;
                }
            }

            //set some default values if not specified
            if (isNew && metadata.Properties.All(p => p.PropertyName != "CustomerRoles"))
                importExportCustomerAttribute.CustomerRoles.Add("Registered");

            if (isNew && metadata.Properties.All(p => p.PropertyName != "Active"))
                importExportCustomerAttribute.Customer.Active = true;
            if (isNew && metadata.Properties.All(p => p.PropertyName != "Deleted"))
                importExportCustomerAttribute.Customer.Deleted = false;

            if (isNew)
            {
                await _addressService.InsertAddressAsync(importExportCustomerAttribute.BillingAddress);
                importExportCustomerAttribute.Customer.BillingAddressId = importExportCustomerAttribute.BillingAddress.Id;
            }
            else if (importExportCustomerAttribute.Customer.BillingAddressId.HasValue)
            {
                var address = await _addressService.GetAddressByIdAsync(importExportCustomerAttribute.Customer.BillingAddressId.Value);
                if (address != null)
                {
                    address = importExportCustomerAttribute.BillingAddress;
                    address.Id = importExportCustomerAttribute.Customer.BillingAddressId.Value;
                    await _addressService.UpdateAddressAsync(address);

                }
            }

            if (isNew && insertShippingAddress)
            {
                await _addressService.InsertAddressAsync(importExportCustomerAttribute.ShippingAddress);
                importExportCustomerAttribute.Customer.ShippingAddressId = importExportCustomerAttribute.ShippingAddress.Id;
            }
            else if (importExportCustomerAttribute.Customer.ShippingAddressId.HasValue && insertShippingAddress)
            {
                var address = await _addressService.GetAddressByIdAsync(importExportCustomerAttribute.Customer.ShippingAddressId.Value);
                if (address != null)
                {
                    address = importExportCustomerAttribute.ShippingAddress;
                    address.Id = importExportCustomerAttribute.Customer.ShippingAddressId.Value;
                    await _addressService.UpdateAddressAsync(address);
                }
            }

            if (isNew)
            {
                importExportCustomerAttribute.Customer.CreatedOnUtc = DateTime.UtcNow;
                await _customerService.InsertCustomerAsync(importExportCustomerAttribute.Customer);

                if (_importExportManagerSettings.TestMode)
                {
                    message = "ImportEmportManager > Customer Added Id = " + importExportCustomerAttribute.Customer.Id;
                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                }
            }
            else
            {
                await _customerService.UpdateCustomerAsync(importExportCustomerAttribute.Customer);

                if (_importExportManagerSettings.TestMode)
                {
                    message = "ImportEmportManager > Customer First Update Id = " + importExportCustomerAttribute.Customer.Id;
                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                }
            }

            if (importExportCustomerAttribute.Customer.BillingAddressId.HasValue)
            {
                var address = await _addressService.GetAddressByIdAsync(importExportCustomerAttribute.Customer.BillingAddressId.Value);
                await _customerService.InsertCustomerAddressAsync(importExportCustomerAttribute.Customer, address);
            }

            if (importExportCustomerAttribute.Customer.ShippingAddressId.HasValue)
            {
                var address = await _addressService.GetAddressByIdAsync(importExportCustomerAttribute.Customer.ShippingAddressId.Value);
                await _customerService.InsertCustomerAddressAsync(importExportCustomerAttribute.Customer, address);
            }

            if (importExportCustomerAttribute.CustomerRoles.Count != 0)
            {
                foreach (var role in importExportCustomerAttribute.CustomerRoles)
                {
                    var customerRoles = await _customerService.GetCustomerRolesAsync(importExportCustomerAttribute.Customer);
                    if (customerRoles.Any(cr => cr.Name == role))
                    {
                        // Role already exisits
                    }
                    else
                    {
                        // Add customer in role
                        var customerRole = (await _customerService.GetAllCustomerRolesAsync()).Where(cr => cr.Name == role).FirstOrDefault();
                        if (customerRole != null)
                        {
                            var customerRoleMapping = new CustomerCustomerRoleMapping
                            {
                                CustomerId = importExportCustomerAttribute.Customer.Id,
                                CustomerRoleId = customerRole.Id
                            };
                            await _customerService.AddCustomerRoleMappingAsync(customerRoleMapping);
                        }
                    }
                }
            }
            else
            {
                var registeredRole = await _customerService.GetCustomerRoleBySystemNameAsync(NopCustomerDefaults.RegisteredRoleName);
                if (registeredRole == null)
                    throw new NopException("'Registered' role could not be loaded");

                var customerRoles = await _customerService.GetCustomerRolesAsync(importExportCustomerAttribute.Customer);
                if (customerRoles.Any(cr => cr.Name == registeredRole.Name))
                {
                    // Customer allready in role 
                }
                else
                {
                    // Add customer in role

                    var customerRoleMapping = new CustomerCustomerRoleMapping
                    {
                        CustomerId = importExportCustomerAttribute.Customer.Id,
                        CustomerRoleId = registeredRole.Id
                    };
                    await _customerService.AddCustomerRoleMappingAsync(customerRoleMapping);

                    //remove from 'Guests' role            
                    if (await _customerService.IsGuestAsync(importExportCustomerAttribute.Customer))
                    {
                        var guestRole = await _customerService.GetCustomerRoleBySystemNameAsync(NopCustomerDefaults.GuestsRoleName);
                        await _customerService.RemoveCustomerRoleMappingAsync(importExportCustomerAttribute.Customer, guestRole);
                    }
                }
            }

            await _genericAttributeService.SaveAttributeAsync<string>(importExportCustomerAttribute.Customer,
                NopCustomerDefaults.ForumPostCountAttribute, importExportCustomerAttribute.ForumPostCountAttribute);
            await _genericAttributeService.SaveAttributeAsync<string>(importExportCustomerAttribute.Customer,
                NopCustomerDefaults.SignatureAttribute, importExportCustomerAttribute.SignatureAttribute);
            await _genericAttributeService.SaveAttributeAsync<int>(importExportCustomerAttribute.Customer,
                NopCustomerDefaults.AvatarPictureIdAttribute, importExportCustomerAttribute.AvatarPictureIdAttribute);

            importExportCustomerAttribute.Customer.CustomCustomerAttributesXML = importExportCustomerAttribute.CustomCustomerAttributes;
            importExportCustomerAttribute.Customer.TimeZoneId = importExportCustomerAttribute.TimeZoneIdAttribute;

            var subscription = (await _newsLetterSubscriptionService.GetAllNewsLetterSubscriptionsAsync()).Where(ns => ns.Email == importExportCustomerAttribute.Customer.Email).FirstOrDefault();
            if (subscription == null)
            {
                var currentStoreId = (await _storeContext.GetCurrentStoreAsync()).Id;

                //a valid subscription type is required (FK_NewsLetterSubscription_TypeId_NewsLetterSubscriptionType_Id)
                var subscriptionType = (await _newsLetterSubscriptionTypeService.GetAllNewsLetterSubscriptionTypesAsync(currentStoreId)).FirstOrDefault()
                    ?? (await _newsLetterSubscriptionTypeService.GetAllNewsLetterSubscriptionTypesAsync()).FirstOrDefault();

                var newsletterSubscription = new NewsLetterSubscription();
                newsletterSubscription.TypeId = subscriptionType?.Id ?? 0;
                newsletterSubscription.Email = importExportCustomerAttribute.Customer.Email;
                newsletterSubscription.Active = true;
                newsletterSubscription.CreatedOnUtc = DateTime.UtcNow;
                newsletterSubscription.NewsLetterSubscriptionGuid = Guid.NewGuid();
                newsletterSubscription.StoreId = (await _storeContext.GetCurrentStoreAsync()).Id;

                await _newsLetterSubscriptionService.InsertNewsLetterSubscriptionAsync(newsletterSubscription, false);
            }

            await _customerService.UpdateCustomerAsync(importExportCustomerAttribute.Customer);

            if (_importExportManagerSettings.TestMode)
            {
                message = "ImportEmportManager > Customer Second Update Id = " + importExportCustomerAttribute.Customer.Id;
                await _logger.InsertLogAsync(LogLevel.Debug, message);
            }

            lastLoadedCustomer = importExportCustomerAttribute.Customer;
        }

        //activity log
        var activity = (await _localizationService.GetResourceAsync("Plugins.Misc.ImportExportManager.ActivityLog.CustomersImported"));
        await _customerActivityService.InsertActivityAsync("UploadCustomers", string.Format(activity, metadata.CountCustomersInFile));
    }

    #endregion

}