using System.Xml;
using Microsoft.Extensions.DependencyInjection;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Forums;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Logging;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Common;
using Nop.Services.Discounts;
using Nop.Services.Forums;
using Nop.Services.Gdpr;
using Nop.Services.Orders;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Payments;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Shipping.Date;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;

using ClosedXML.Excel;

using Nop.Plugin.Misc.ImportExportManager.Services;
using Nop.Plugin.Misc.ImportExportManager.Settings;
using Nop.Plugin.Misc.ImportExportManager.Help;
using Nop.Services.Attributes;

namespace Nop.Plugin.Misc.ImportExportManager.ImportExport;

#region TypesDef

public class ImportExportOrderMetadata
{
    public int EndRow { get; set; }

    public ImportExportPropertyManager<ImportExportOrderAttributes, Language> Manager { get; set; }

    public IList<ImportExportPropertyByName<ImportExportOrderAttributes, Language>> Properties { get; set; }

    public int CountOrdersInFile => ordersInFile.Count;

    public ImportExportPropertyManager<ImportExportOrderItemAttributes, Language> OrderItemManager { get; set; }

    public int SkuCellNum { get; set; }

    public List<string> AllSku { get; set; }

    public List<int> ordersInFile { get; set; }
}

/// <summary>
/// Represents the type of the exported attribute
/// </summary>
public enum ImportExportOrderAttributeType
{
    /// <summary>
    /// Not specified
    /// </summary>
    NotSpecified = 1,

    /// <summary>
    /// OrderItem attribute
    /// </summary>
    OrderItemAttribute = 10,
}

public class ImportExportOrderAttributes
{
    /// <summary>
    ///  Gets or sets the cell offset
    /// </summary>
    public static int OrderAttributeCellOffset { get; } = 0;

    /// <summary>
    ///  Gets or sets the order item
    /// </summary>
    public Order Order;

    /// <summary>
    ///  Gets or sets the original order number 
    /// </summary>
    public int OriginalOrderNumber;

    /// <summary>
    ///  Gets or sets the list of order items
    /// </summary>
    public List<ImportExportOrderItemAttributes> OrderItems = new List<ImportExportOrderItemAttributes>();

    /// <summary>
    /// Gets or sets the billing address values
    /// </summary>
    public Address BillingAddress = new Address();

    /// <summary>
    /// Gets or sets the billing address values
    /// </summary>
    public Address ShippingAddress = new Address();

    /// <summary>
    /// Gets or sets the custom order number
    /// </summary>
    public string CustomOrderNumber;

    /// <summary>
    /// Gets or sets the product SKU in order
    /// </summary>
    public string CustomValuesXml;

    /// <summary>
    /// Gets or sets the product SKU in order
    /// </summary>
    public string ProductSKU;

    /// <summary>
    /// Gets or sets the product quantity in order
    /// </summary>
    public int ProductQuantity;

    /// <summary>
    /// Gets or sets the product price in order
    /// </summary>
    public decimal ProductPrice;

}

public class ImportExportOrderItemAttributes
{
    /// <summary>
    ///  Gets or sets the cell offset
    /// </summary>
    public static int OrderItemAttributeCellOffset { get; } = 2;

    /// <summary>
    ///  Gets or sets the order item
    /// </summary>
    public OrderItem OrderItem = new OrderItem();

    /// <summary>
    ///  Gets or sets the product for order item key
    /// </summary>
    public Product Product = new Product();

}

#endregion

/// <summary>
/// Import manager
/// </summary>
public partial class OrderImportManager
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
    protected readonly IPaymentService _paymentService;
    protected readonly IImportExportManagerService _importExportManagerService;
    protected readonly IRepository<Order> _orderRepository;
    protected readonly IRepository<OrderItem> _orderItemRepository;
    protected readonly ImportExportManagerSettings _importExportManagerSettings;
    protected readonly IServiceScopeFactory _serviceScopeFactory;
    protected readonly ILogger _logger;
    protected readonly INopFileProvider _fileProvider;
    protected readonly IStoreContext _storeContext;
    protected readonly ICustomerActivityService _customerActivityService;
    protected readonly ICustomNumberFormatter _customNumberFormatter;

    #endregion

    #region Ctor

    public OrderImportManager(AddressSettings addressSettings,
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
        IPaymentService paymentService,
        IImportExportManagerService importExportManagerService,
        IRepository<Order> orderRepository,
        IRepository<OrderItem> orderItemRepository,
        ImportExportManagerSettings importExportManagerSettings,
        IServiceScopeFactory serviceScopeFactory,
        ILogger logger,
        INopFileProvider fileProvider,
        IStoreContext storeContext,
        ICustomerActivityService customerActivityService,
        ICustomNumberFormatter customNumberFormatter)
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
        _paymentService = paymentService;
        _importExportManagerService = importExportManagerService;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _importExportManagerSettings = importExportManagerSettings;
        _serviceScopeFactory = serviceScopeFactory;
        _logger = logger;
        _fileProvider = fileProvider;
        _storeContext = storeContext;
        _storeContext = storeContext;
        _customerActivityService = customerActivityService;
        _customNumberFormatter = customNumberFormatter;
    }

    #endregion

    #region Utilities

    private static ImportExportOrderAttributeType GetTypeOfExportedAttribute(IXLWorksheet worksheet, 
        ImportExportPropertyManager<ImportExportOrderItemAttributes, Language> OrderItemAttributeManager, int iRow)
    {
        OrderItemAttributeManager.ReadDefaultFromXlsx(worksheet, iRow, ImportExportOrderItemAttributes.OrderItemAttributeCellOffset);

        if (OrderItemAttributeManager.IsCaption)
        {
            return ImportExportOrderAttributeType.OrderItemAttribute;
        }

        return ImportExportOrderAttributeType.NotSpecified;
    }

    private static void CopyDataToNewFile(ImportExportOrderMetadata metadata, IXLWorksheet worksheet, string filePath, int startRow, int endRow, int endCell)
    {
        using var stream = new FileStream(filePath, FileMode.OpenOrCreate);
        // ok, we can run the real code of the sample now
        using var workbook = new XLWorkbook(stream);
        // uncomment this line if you want the XML written out to the outputDir
        //xlPackage.DebugMode = true; 

        // get handles to the worksheets
        var outWorksheet = workbook.Worksheets.Add(typeof(Product).Name);
        metadata.Manager.WriteDefaultCaption(outWorksheet);
        var outRow = 2;
        for (var row = startRow; row <= endRow; row++)
        {
            outWorksheet.Row(outRow).OutlineLevel = worksheet.Row(row).OutlineLevel;
            for (var cell = 1; cell <= endCell; cell++)
            {
                outWorksheet.Row(outRow).Cell(cell).Value = worksheet.Row(row).Cell(cell).Value;
            }

            outRow += 1;
        }

        workbook.Save();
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
    private ImportExportOrderMetadata PrepareImportOrderDataAsync(IXLWorksheet worksheet)
    {
        //the columns
        var orderProperties = GetPropertiesByExcelCells<ImportExportOrderAttributes>(worksheet);

        var orderAttributeManager = new ImportExportPropertyManager<ImportExportOrderAttributes, Language>(orderProperties, _catalogSettings);

        var orderItemAttributeProperties = new[]
        {
            new ImportExportPropertyByName<ImportExportOrderItemAttributes, Language>("Id"),
            new ImportExportPropertyByName<ImportExportOrderItemAttributes, Language>("Name"),
            new ImportExportPropertyByName<ImportExportOrderItemAttributes, Language>("Sku"),
            new ImportExportPropertyByName<ImportExportOrderItemAttributes, Language>("PriceExclTax"),
            new ImportExportPropertyByName<ImportExportOrderItemAttributes, Language>("PriceInclTax"),
            new ImportExportPropertyByName<ImportExportOrderItemAttributes, Language>("Quantity"),
            new ImportExportPropertyByName<ImportExportOrderItemAttributes, Language>("DiscountExclTax"),
            new ImportExportPropertyByName<ImportExportOrderItemAttributes, Language>("DiscountInclTax"),
            new ImportExportPropertyByName<ImportExportOrderItemAttributes, Language>("TotalExclTax"),
            new ImportExportPropertyByName<ImportExportOrderItemAttributes, Language>("TotalInclTax")
        };

        var orderItemsAttributeManager = new ImportExportPropertyManager<ImportExportOrderItemAttributes, Language>(orderItemAttributeProperties, _catalogSettings);

        var endRow = 2;
        var allOrderItemAttributeIds = new List<int>();
        var allSku = new List<string>();

        var nameCellNum = 1 + ImportExportOrderItemAttributes.OrderItemAttributeCellOffset;

        var tempProperty = orderItemsAttributeManager.GetDefaultProperty("Sku");
        var skuCellNum = tempProperty?.PropertyOrderPosition ?? -1;

        var ordersInFile = new List<int>();

        //find end of data
        var typeOfExportedAttribute = ImportExportOrderAttributeType.NotSpecified;
        while (true)
        {
            var allColumnsAreEmpty = orderAttributeManager.GetDefaultProperties
                .Select(property => worksheet.Row(endRow).Cell(property.PropertyOrderPosition))
                .All(cell => string.IsNullOrEmpty(cell?.Value.ToString()));

            if (allColumnsAreEmpty)
                break;

            if (worksheet.Row(endRow).OutlineLevel != 0)
            {
                var newTypeOfExportedAttribute = GetTypeOfExportedAttribute(worksheet, orderItemsAttributeManager, endRow);

                //skip caption row
                if (newTypeOfExportedAttribute != ImportExportOrderAttributeType.NotSpecified && newTypeOfExportedAttribute != typeOfExportedAttribute)
                {
                    typeOfExportedAttribute = newTypeOfExportedAttribute;
                    endRow++;
                    continue;
                }

                endRow++;
                continue;
            }

            //counting the number of Orders
            ordersInFile.Add(endRow);

            endRow++;
            continue;
        }

        if (skuCellNum > 0)
        {
            var sku = worksheet.Row(endRow).Cell(skuCellNum).Value.ToString() ?? string.Empty;

            if (!string.IsNullOrEmpty(sku))
                allSku.Add(sku);
        }

        return new ImportExportOrderMetadata
        {
            EndRow = endRow,
            Manager = orderAttributeManager,
            Properties = orderProperties,
            ordersInFile = ordersInFile,
            OrderItemManager = orderItemsAttributeManager,
            SkuCellNum = skuCellNum,
            AllSku = allSku
        };
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task ImportOrdersFromSplitedXlsxAsync(IXLWorksheet worksheet, ImportExportOrderMetadata metadata)
    {
        foreach (var path in SplitOrderFile(worksheet, metadata))
        {
            using var scope = _serviceScopeFactory.CreateScope();
            // Resolve

            using var sr = new StreamReader(path);
            await ImportOrdersFromXlsxAsync(sr.BaseStream);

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

    private IList<string> SplitOrderFile(IXLWorksheet worksheet, ImportExportOrderMetadata metadata)
    {
        var fileIndex = 1;
        var fileName = Guid.NewGuid().ToString();
        var endCell = metadata.Properties.Max(o => o.PropertyOrderPosition);

        var filePaths = new List<string>();

        while (true)
        {
            var curIndex = fileIndex * _importExportManagerSettings.ExportImportOrdersCountInOneFile;

            var startRow = metadata.ordersInFile[(fileIndex - 1) * _importExportManagerSettings.ExportImportOrdersCountInOneFile];

            var endRow = metadata.CountOrdersInFile > curIndex + 1
                ? metadata.ordersInFile[curIndex - 1]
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
    protected virtual async Task ImportOrderItemAttributesAsync(ImportExportPropertyManager<ImportExportOrderItemAttributes, Language> importExportOrderItemAttributes, 
        Order lastLoadedOrder)
    {
        string message = string.Empty;

        if (!_catalogSettings.ExportImportProductAttributes || lastLoadedOrder == null || importExportOrderItemAttributes.IsCaption)
            return;

        var importOrderItem = new ImportExportOrderItemAttributes();

        foreach (var property in importExportOrderItemAttributes.GetDefaultProperties)
        {
            switch (property.PropertyName)
            {
                case "Id":
                    importOrderItem.OrderItem.Id = property.IntValue;
                    break;
                case "PriceExclTax":
                    importOrderItem.OrderItem.UnitPriceExclTax = property.DecimalValue;
                    break;
                case "PriceInclTax":
                    importOrderItem.OrderItem.UnitPriceInclTax = property.DecimalValue;
                    break;
                case "Quantity":
                    importOrderItem.OrderItem.Quantity = property.IntValue;
                    break;
                case "DiscountExclTax":
                    importOrderItem.OrderItem.DiscountAmountExclTax = property.DecimalValue;
                    break;
                case "DiscountInclTax":
                    importOrderItem.OrderItem.DiscountAmountInclTax = property.DecimalValue;
                    break;
                case "TotalExclTax":
                    importOrderItem.OrderItem.PriceExclTax = property.DecimalValue;
                    break;
                case "TotalInclTax":
                    importOrderItem.OrderItem.PriceInclTax = property.DecimalValue;
                    break;
                case "Name":
                    importOrderItem.Product.Name = property.StringValue;
                    break;
                case "Sku":
                    importOrderItem.Product.Sku = property.StringValue;
                    break;
            }

        }

        var orderItem = await _orderService.GetOrderItemByIdAsync(importOrderItem.OrderItem.Id);
        if (orderItem != null)
        {
            if (_importExportManagerSettings.TestMode)
            {
                message = "ImportEmportManager > Update Order Item for Product " + importOrderItem.Product.Sku + 
                    " Order Item Id = " + importOrderItem.OrderItem.Id.ToString();
                await _logger.InsertLogAsync(LogLevel.Debug, message);
            }

            importOrderItem.Product = await _productService.GetProductBySkuAsync(importOrderItem.Product.Sku);
            if (importOrderItem.Product != null)
            {
                importOrderItem.OrderItem.ProductId = importOrderItem.Product.Id;
                importOrderItem.OrderItem.ItemWeight = importOrderItem.Product.Weight;
                importOrderItem.OrderItem.LicenseDownloadId = 0;
                importOrderItem.OrderItem.OriginalProductCost = importOrderItem.Product.ProductCost;

                orderItem.UnitPriceExclTax = importOrderItem.OrderItem.UnitPriceExclTax;
                orderItem.UnitPriceInclTax = importOrderItem.OrderItem.UnitPriceInclTax;
                orderItem.Quantity = importOrderItem.OrderItem.Quantity;
                orderItem.DiscountAmountExclTax = importOrderItem.OrderItem.DiscountAmountExclTax;
                orderItem.DiscountAmountInclTax = importOrderItem.OrderItem.DiscountAmountInclTax;
                orderItem.PriceExclTax = importOrderItem.OrderItem.PriceExclTax;
                orderItem.PriceInclTax = importOrderItem.OrderItem.PriceInclTax;

                await _orderService.UpdateOrderItemAsync(orderItem);
            }
        }
        else
        {
            if (_importExportManagerSettings.TestMode)
            {
                message = "ImportEmportManager > Insert Order Item for Product " + importOrderItem.Product.Sku + 
                    " Order Item Id = " + importOrderItem.OrderItem.Id.ToString();
                await _logger.InsertLogAsync(LogLevel.Debug, message);
            }

            importOrderItem.OrderItem.OrderId = lastLoadedOrder.Id;
            importOrderItem.OrderItem.OrderItemGuid = Guid.NewGuid();

            importOrderItem.Product = await _productService.GetProductBySkuAsync(importOrderItem.Product.Sku);
            if (importOrderItem.Product != null)
            {
                importOrderItem.OrderItem.ProductId = importOrderItem.Product.Id;
                importOrderItem.OrderItem.ItemWeight = importOrderItem.Product.Weight;
                importOrderItem.OrderItem.LicenseDownloadId = 0;
                importOrderItem.OrderItem.OriginalProductCost = importOrderItem.Product.ProductCost;

                await _orderService.InsertOrderItemAsync(importOrderItem.OrderItem);
            }
        }
    }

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
            _logger.InsertLogAsync(LogLevel.Debug, exc.ToString());
        }

        return result;

    }

    #endregion

    #region Methods

    /// <summary>
    /// Import orders from XLSX file
    /// </summary>
    /// <param name="stream">Stream</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task ImportOrdersFromXlsxAsync(Stream stream)
    {

        using var workbook = new XLWorkbook(stream);
        // get the first worksheet in the workbook
        var worksheet = workbook.Worksheets.FirstOrDefault();
        if (worksheet == null)
            throw new NopException("No worksheet found");

        var downloadedFiles = new List<string>();

        var metadata = PrepareImportOrderDataAsync(worksheet);

        if (_importExportManagerSettings.ExportImportSplitOrdersFile &&
            metadata.CountOrdersInFile > _importExportManagerSettings.ExportImportOrdersCountInOneFile)
        {
            await ImportOrdersFromSplitedXlsxAsync(worksheet, metadata);
            return;
        }

        //performance optimization, load all products by SKU in one SQL request
        //var allProductsBySku = await _productService.GetProductsBySkuAsync(metadata.AllSku.ToArray(), (await _workContext.GetCurrentVendorAsync())?.Id ?? 0);

        int storeId = (await _storeContext.GetCurrentStoreAsync()).Id;

        //a vendor should have access only to his products
        int vendorId = 0;
        if (await _workContext.GetCurrentVendorAsync() != null)
            vendorId = (await _workContext.GetCurrentVendorAsync()).Id;

        var allRepositoryOrders = _orderRepository.Table.ToList();
        var allBillingAddress = new List<Address>();
        var allShippingAddress = new List<Address>();

        //performance optimization, load all stores in one SQL request
        var allStores = await _storeService.GetAllStoresAsync();

        Order lastLoadedOrder = new Order();
        var typeOfExportedAttribute = ImportExportOrderAttributeType.NotSpecified;

        for (var iRow = 2; iRow < metadata.EndRow; iRow++)
        {

            //imports order Items attributes
            int outlineLevel = worksheet.Row(iRow).OutlineLevel;
            if (outlineLevel != 0)
            {
                if (lastLoadedOrder == null)
                    continue;

                var newTypeOfExportedAttribute = GetTypeOfExportedAttribute(worksheet, metadata.OrderItemManager, iRow);

                //skip caption row
                if (newTypeOfExportedAttribute != ImportExportOrderAttributeType.NotSpecified &&
                    newTypeOfExportedAttribute != typeOfExportedAttribute)
                {
                    typeOfExportedAttribute = newTypeOfExportedAttribute;
                    continue;
                }

                switch (typeOfExportedAttribute)
                {
                    case ImportExportOrderAttributeType.OrderItemAttribute:
                        await ImportOrderItemAttributesAsync(metadata.OrderItemManager, lastLoadedOrder);
                        break;

                    case ImportExportOrderAttributeType.NotSpecified:
                    default:
                        continue;
                }

                continue;
            }

            bool insertShippingAddress = false;
            bool insertFlatOrdertype = true;
            string message = string.Empty;
            bool isNew = false;

            metadata.Manager.ReadDefaultFromXlsx(worksheet, iRow);

            var importOrder = new ImportExportOrderAttributes();

            //load orders
            var allOrders = await _orderService.SearchOrdersAsync(storeId: storeId, vendorId: vendorId);

            if (_importExportManagerSettings.TestMode)
            {
                message = "Total Orders Found in System = " + allOrders.Count().ToString();
                await _logger.InsertLogAsync(LogLevel.Debug, message);
            }

            int customerId = metadata.Manager.GetDefaultProperty("CustomerId").IntValue;
            if (_importExportManagerSettings.TestMode && customerId != 0)
            {
                message = "ImportEmportManager > Get Customer for Order using Customer Id: " + customerId.ToString();
                await _logger.InsertLogAsync(LogLevel.Debug, message);
            }

            var customer = await _customerService.GetCustomerByIdAsync(customerId);
            if (customer == null)
            {
                if (_importExportManagerSettings.TestMode && customerId != 0)
                {
                    message = "ImportEmportManager > Get Customer for Order using Billing Email " + importOrder.BillingAddress.Email;
                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                }

                string email = metadata.Manager.GetDefaultProperty("BillingEmail").StringValue;
                customer = await _customerService.GetCustomerByEmailAsync(email);
            }

            if (customer == null)
            {
                message = "ImportEmportManager > No Customer found for new Import Order ";
                await _logger.InsertLogAsync(LogLevel.Error, message);
            }
            else
            {
                int orderId = metadata.Manager.GetDefaultProperty("OrderId").IntValue;
                if (orderId != 0)
                {
                    importOrder.Order = allOrders.FirstOrDefault(c => c.Id == orderId);
                    if (importOrder.Order != null)
                    {
                        insertFlatOrdertype = false;
                        if (_importExportManagerSettings.TestMode)
                        {
                            message = "ImportEmportManager > Not Flat Order Type : orderId = " + orderId.ToString() + " Order Id = " + importOrder.Order.Id.ToString();
                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                        }
                    }

                    isNew = importOrder.Order == null;

                    if (isNew)
                    {
                        message = "ImportEmportManager > New Order Check for Customer Order Number " + orderId.ToString();
                        await _logger.InsertLogAsync(LogLevel.Debug, message);

                        importOrder.Order = allOrders.FirstOrDefault(c => c.CustomOrderNumber == orderId.ToString());
                        if (importOrder.Order != null)
                        {
                            importOrder.OriginalOrderNumber = importOrder.Order.Id;
                            isNew = false;

                            if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > New Order found " + importOrder.Order.Id.ToString();
                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                            }
                        }
                        else
                        {
                            isNew = true;
                            if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > New Order not found " + orderId.ToString();
                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                            }
                        }
                    }
                    else
                    {
                        importOrder.OriginalOrderNumber = importOrder.Order.Id;

                        if (_importExportManagerSettings.TestMode)
                        {
                            message = "ImportEmportManager > Update Order Found" + orderId.ToString() + " Order Id = " + importOrder.Order.Id.ToString();
                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                        }
                    }

                    importOrder.Order ??= new Order();

                    if (isNew)
                    {
                        importOrder.Order.CreatedOnUtc = DateTime.UtcNow;
                        if (_importExportManagerSettings.TestMode)
                        {
                            message = "ImportEmportManager > Process New Order";
                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                        }
                    }
                    else
                    {
                        if (_importExportManagerSettings.TestMode)
                        {
                            message = "ImportEmportManager > Process Order Id = " + importOrder.Order.Id.ToString() +
                                " Original Order Number = " + importOrder.OriginalOrderNumber.ToString();
                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                        }
                    }

                    foreach (var property in metadata.Manager.GetDefaultProperties)
                    {
                        switch (property.PropertyName)
                        {
                            case "OrderId":
                                importOrder.Order.Id = property.IntValue;
                                break;
                            case "StoreId":
                                importOrder.Order.StoreId = property.IntValue;
                                break;
                            case "OrderGuid":
                                if (string.IsNullOrEmpty(property.StringValue))
                                    importOrder.Order.OrderGuid = Guid.NewGuid();
                                else
                                    importOrder.Order.OrderGuid = property.GuidValue;
                                break;
                            case "CustomerId":
                                if (string.IsNullOrEmpty(property.StringValue))
                                    importOrder.Order.CustomerId = property.IntValue;
                                break;
                            case "OrderStatusId":
                                importOrder.Order.OrderStatusId = property.IntValue;
                                break;
                            case "PaymentStatusId":
                                importOrder.Order.PaymentStatusId = property.IntValue;
                                break;
                            case "ShippingStatusId":
                                importOrder.Order.ShippingStatusId = property.IntValue;
                                break;
                            case "OrderSubtotalInclTax":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.OrderSubtotalInclTax = property.DecimalValue;
                                break;
                            case "OrderSubtotalExclTax":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.OrderSubtotalExclTax = property.DecimalValue;
                                break;
                            case "OrderSubTotalDiscountInclTax":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.OrderSubTotalDiscountInclTax = property.DecimalValue;
                                break;
                            case "OrderSubTotalDiscountExclTax":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.OrderSubTotalDiscountExclTax = property.DecimalValue;
                                break;
                            case "OrderShippingInclTax":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.OrderShippingInclTax = property.DecimalValue;
                                break;
                            case "OrderShippingExclTax":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.OrderShippingExclTax = property.DecimalValue;
                                break;
                            case "PaymentMethodAdditionalFeeInclTax":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.PaymentMethodAdditionalFeeInclTax = property.DecimalValue;
                                break;
                            case "PaymentMethodAdditionalFeeExclTax":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.PaymentMethodAdditionalFeeExclTax = property.DecimalValue;
                                break;
                            case "TaxRates":
                                if (!string.IsNullOrEmpty(property.StringValue))
                                    importOrder.Order.TaxRates = property.StringValue;
                                break;
                            case "OrderTax":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.OrderTax = property.DecimalValue;
                                break;
                            case "OrderTotal":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.OrderTotal = property.DecimalValue;
                                break;
                            case "RefundedAmount":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.RefundedAmount = property.DecimalValue;
                                break;
                            case "OrderDiscount":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.OrderDiscount = property.DecimalValue;
                                break;
                            case "CurrencyRate":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.Order.CurrencyRate = property.DecimalValue;
                                break;
                            case "CustomerCurrencyCode":
                                importOrder.Order.CustomerCurrencyCode = property.StringValue;
                                break;
                            case "AffiliateId":
                                importOrder.Order.AffiliateId = property.IntValue;
                                break;
                            case "PaymentMethodSystemName":
                                importOrder.Order.PaymentMethodSystemName = property.StringValue;
                                break;
                            case "ShippingPickupInStore":
                                importOrder.Order.PickupInStore = property.BooleanValue;
                                break;
                            case "ShippingMethod":
                                if (!string.IsNullOrEmpty(property.StringValue))
                                    importOrder.Order.ShippingMethod = property.StringValue;
                                break;
                            case "ShippingRateComputationMethodSystemName":
                                if (!string.IsNullOrEmpty(property.StringValue))
                                    importOrder.Order.ShippingRateComputationMethodSystemName = property.StringValue;
                                break;
                            case "CustomValuesXml":
                                if (!string.IsNullOrEmpty(property.StringValue))
                                    importOrder.CustomValuesXml = property.StringValue;
                                break;
                            case "VatNumber":
                                if (!string.IsNullOrEmpty(property.StringValue))
                                    importOrder.Order.VatNumber = property.StringValue;
                                break;
                            case "CreatedOnUtc":
                                if (!string.IsNullOrEmpty(property.StringValue))
                                {
                                    try
                                    {
                                        if (property.StringValue.Contains(".") || property.StringValue.Contains(","))
                                            importOrder.Order.CreatedOnUtc = DateTime.FromOADate(property.DoubleValue);
                                        else
                                            importOrder.Order.CreatedOnUtc = DateTime.Parse(property.StringValue);
                                    }
                                    catch
                                    {
                                        importOrder.Order.CreatedOnUtc = DateTime.Now;
                                    }
                                }
                                break;
                            case "BillingFirstName":
                                importOrder.BillingAddress.FirstName = property.StringValue;
                                break;
                            case "BillingLastName":
                                importOrder.BillingAddress.LastName = property.StringValue;
                                break;
                            case "BillingEmail":
                                importOrder.BillingAddress.Email = property.StringValue;
                                break;
                            case "BillingCompany":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.BillingAddress.Company = property.StringValue;
                                else
                                    importOrder.BillingAddress.Company = "";
                                break;
                            case "BillingCountry":
                                importOrder.BillingAddress.CountryId = await GetCoutryId(property.StringValue);
                                break;
                            case "BillingStateProvince":
                                if (importOrder.BillingAddress.CountryId.HasValue)
                                {
                                    importOrder.BillingAddress.StateProvinceId =
                                        await GetStateProvinceId(property.StringValue, importOrder.BillingAddress.CountryId.Value);
                                }
                                break;
                            case "BillingCounty":
                                importOrder.BillingAddress.County = property.StringValue;
                                break;
                            case "BillingCity":
                                importOrder.BillingAddress.City = property.StringValue;
                                break;
                            case "BillingAddress1":
                                importOrder.BillingAddress.Address1 = property.StringValue;
                                break;
                            case "BillingAddress2":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.BillingAddress.Address2 = property.StringValue;
                                else
                                    importOrder.BillingAddress.Address2 = "";
                                break;
                            case "BillingZipPostalCode":
                                importOrder.BillingAddress.ZipPostalCode = property.StringValue;
                                break;
                            case "BillingPhoneNumber":
                                importOrder.BillingAddress.PhoneNumber = property.StringValue;
                                break;
                            case "BillingFaxNumber":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    importOrder.BillingAddress.FaxNumber = property.StringValue;
                                else
                                    importOrder.BillingAddress.FaxNumber = "";
                                break;
                            case "BillingCustomAttributes":
                                var attribues = await FormatAddressAttribuesXML(property.StringValue);
                                if (!string.IsNullOrEmpty(attribues))
                                    importOrder.BillingAddress.CustomAttributes = attribues;
                                break;
                            case "ShippingFirstName":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                {
                                    importOrder.ShippingAddress.FirstName = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingLastName":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                {
                                    importOrder.ShippingAddress.LastName = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingEmail":
                                if (!string.IsNullOrEmpty(property.StringValue))
                                {
                                    importOrder.ShippingAddress.Email = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingCompany":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                {
                                    importOrder.ShippingAddress.Company = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingCountry":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                {
                                    importOrder.ShippingAddress.CountryId = await GetCoutryId(property.StringValue);
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingStateProvince":
                                if (!string.IsNullOrEmpty(property.StringValue))
                                {
                                    if (importOrder.ShippingAddress.CountryId.HasValue)
                                    {
                                        importOrder.ShippingAddress.StateProvinceId =
                                            await GetStateProvinceId(property.StringValue, importOrder.ShippingAddress.CountryId.Value);
                                        insertShippingAddress = true;
                                    }
                                }
                                break;
                            case "ShippingCounty":
                                if (!string.IsNullOrEmpty(property.StringValue))
                                {
                                    importOrder.ShippingAddress.County = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingCity":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                {
                                    importOrder.ShippingAddress.City = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingAddress1":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                {
                                    importOrder.ShippingAddress.Address1 = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingAddress2":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                {
                                    importOrder.ShippingAddress.Address2 = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingZipPostalCode":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                {
                                    importOrder.ShippingAddress.ZipPostalCode = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingPhoneNumber":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                {
                                    importOrder.ShippingAddress.PhoneNumber = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                break;
                            case "ShippingFaxNumber":
                                if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                {
                                    importOrder.ShippingAddress.FaxNumber = property.StringValue;
                                    insertShippingAddress = true;
                                }
                                else
                                    importOrder.ShippingAddress.FaxNumber = "";
                                break;
                            case "ShippingCustomAttributes":
                                if (!string.IsNullOrEmpty(property.StringValue))
                                {
                                    attribues = await FormatAddressAttribuesXML(property.StringValue);
                                    if (!string.IsNullOrEmpty(attribues))
                                    {
                                        importOrder.ShippingAddress.CustomAttributes = attribues;
                                        insertShippingAddress = true;
                                    }
                                }
                                break;

                            case "ProductSKU":
                                importOrder.ProductSKU = property.StringValue;
                                break;
                            case "ProductQuantity":
                                importOrder.ProductQuantity = property.IntValue;
                                break;
                            case "ProductPrice":
                                importOrder.ProductPrice = property.DecimalValue;
                                break;
                        }
                    }

                    if (insertFlatOrdertype)
                    {
                        if (_importExportManagerSettings.TestMode)
                        {
                            message = "ImportEmportManager > Processing Flat Order File Type : Order Id = " + importOrder.Order.Id.ToString();
                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                        }

                        if (isNew)
                        {
                            await _addressService.InsertAddressAsync(importOrder.BillingAddress);
                            if (importOrder.BillingAddress is null)
                                throw new NopException("Billing address is not provided");
                            else if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > Insert Billing Address Id = " + importOrder.BillingAddress.Id.ToString();
                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                            }

                            if (insertShippingAddress)
                            {
                                await _addressService.InsertAddressAsync(importOrder.ShippingAddress);
                                if (_importExportManagerSettings.TestMode)
                                {
                                    message = "ImportEmportManager > Insert Shipping Address Id = " + importOrder.ShippingAddress.Id.ToString();
                                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                                }
                            }
                        }
                        else
                        {
                            var billingAddress = await _addressService.GetAddressByIdAsync(importOrder.Order.BillingAddressId);
                            if (billingAddress != null)
                            {
                                billingAddress = importOrder.BillingAddress;
                                billingAddress.Id = importOrder.Order.BillingAddressId;
                                await _addressService.UpdateAddressAsync(importOrder.BillingAddress);
                                if (_importExportManagerSettings.TestMode)
                                {
                                    message = "ImportEmportManager > Update Billing Address Id = " + importOrder.BillingAddress.Id.ToString();
                                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                                }
                            }
                            else
                                throw new NopException("Billing address is not provided");

                            if (insertShippingAddress)
                            {
                                if (importOrder.Order.ShippingAddressId.HasValue)
                                {
                                    var shippngAdress = await _addressService.GetAddressByIdAsync(importOrder.Order.ShippingAddressId.Value);
                                    if (shippngAdress != null)
                                    {
                                        shippngAdress = importOrder.ShippingAddress;
                                        shippngAdress.Id = importOrder.Order.ShippingAddressId.Value;
                                        await _addressService.UpdateAddressAsync(importOrder.ShippingAddress);
                                        if (_importExportManagerSettings.TestMode)
                                        {
                                            message = "ImportEmportManager > Updated Shipping Address Id = " + importOrder.ShippingAddress.Id.ToString();
                                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                                        }

                                    }
                                    else
                                        throw new NopException("Shipping address is not provided");
                                }
                                else
                                {
                                    await _addressService.InsertAddressAsync(importOrder.ShippingAddress);

                                    if (_importExportManagerSettings.TestMode)
                                    {
                                        message = "ImportEmportManager > Insert Shipping Address Id = " + importOrder.ShippingAddress.Id.ToString();
                                        await _logger.InsertLogAsync(LogLevel.Debug, message);
                                    }
                                }
                            }
                        }

                        importOrder.Order.CustomerId = customer.Id;
                        importOrder.Order.BillingAddressId = importOrder.BillingAddress.Id;
                        importOrder.Order.CustomOrderNumber = _customNumberFormatter.GenerateOrderCustomNumber(importOrder.Order);

                        importOrder.Order.ShippingAddressId =
                            importOrder.ShippingAddress == null ? null : importOrder.ShippingAddress.Id == 0 ? null : importOrder.ShippingAddress.Id;
                        if (importOrder.Order.ShippingAddressId == null)
                            importOrder.Order.ShippingStatusId = (int)ShippingStatus.ShippingNotRequired;

                        // Check if Tax Product Exisits
                        var product = await _productService.GetProductBySkuAsync("Tax Product");
                        if (product == null)
                        {
                            product = new Product();
                            product.Name = "Tax Product";
                            product.Sku = "Tax Product";
                            product.TaxCategoryId = 0;

                            await _productService.InsertProductAsync(product);
                        }

                        product = await _productService.GetProductBySkuAsync("Tax Product");
                        if (product != null)
                        {
                            (importOrder.Order.OrderSubtotalInclTax, _) = await _taxService.GetProductPriceAsync(product, importOrder.Order.OrderTotal, true, customer);
                            (importOrder.Order.OrderSubtotalExclTax, _) = await _taxService.GetProductPriceAsync(product, importOrder.Order.OrderTotal, false, customer);
                            importOrder.Order.OrderTax = importOrder.Order.OrderSubtotalInclTax - importOrder.Order.OrderSubtotalExclTax;

                            var newCustomValues = new CustomValues();
                            var importCustomValues = new CustomValues();
                            var orderCustomValues = new CustomValues();

                            product = await _productService.GetProductBySkuAsync(importOrder.ProductSKU);
                            if (product == null)
                            {
                                var customVal = new CustomValue("Unknown Product SKU", importOrder.ProductSKU, CustomValueDisplayLocation.Payment, true);
                                newCustomValues.Add(customVal);
                            }

                            orderCustomValues.FillByXml(importOrder.Order.CustomValuesXml);

                            if (importOrder.CustomValuesXml != null)
                            {
                                if (_importExportManagerSettings.TestMode)
                                {
                                    message = "ImportEmportManager > Multiline Import Customer Values = " + importOrder.CustomValuesXml;
                                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                                }

                                importCustomValues.FillByXml(importOrder.CustomValuesXml);

                                foreach (var key in orderCustomValues)
                                {
                                    if (importCustomValues.TryGetValue(key.Name, out var value))
                                        newCustomValues.Add(value);
                                }
                            }

                            foreach (var key in orderCustomValues)
                            {
                                if (!newCustomValues.TryGetValue(key.Name, out var value))
                                    newCustomValues.Add(key);
                            }

                            importOrder.Order.CustomValuesXml = newCustomValues.SerializeToXml();

                            if (isNew)
                            {
                                if (_importExportManagerSettings.TestMode)
                                {
                                    message = "ImportEmportManager > Insert Order Id = " + importOrder.Order.Id.ToString();
                                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                                }

                                await _orderService.InsertOrderAsync(importOrder.Order);
                            }
                            else
                            {
                                importOrder.Order.Id = importOrder.OriginalOrderNumber;

                                await _orderService.UpdateOrderAsync(importOrder.Order);

                                if (_importExportManagerSettings.TestMode)
                                {
                                    message = "ImportEmportManager > Update Order Id = " + importOrder.Order.Id.ToString();
                                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                                }
                            }

                            if (importOrder.Order != null && !string.IsNullOrEmpty(importOrder.ProductSKU))
                            {
                                var importOrderItem = new OrderItem();
                                bool orderItemFound = false;

                                //var orderItems = await _orderService.GetOrderItemsAsync(importOrder.Order.Id);
                                //foreach (var oi in orderItems)
                                //{
                                //    var findProduct = await _productService.GetProductByIdAsync(oi.ProductId);
                                //    if (findProduct.Sku == importOrder.ProductSKU)
                                //    {
                                //        importOrderItem = oi;
                                //        orderItemFound = true;
                                //        break;
                                //    }
                                //}

                                if (!orderItemFound)
                                {
                                    importOrderItem.OrderId = importOrder.Order.Id;
                                    importOrderItem.OrderItemGuid = Guid.NewGuid();
                                }

                                if (product != null)
                                {
                                    if (_importExportManagerSettings.ShippingProductsList.Contains(product.Sku))
                                    {
                                        (importOrder.Order.OrderShippingInclTax, _) = await _taxService.GetProductPriceAsync(product, importOrder.ProductPrice, true, customer);
                                        (importOrder.Order.OrderShippingExclTax, _) = await _taxService.GetProductPriceAsync(product, importOrder.ProductPrice, false, customer);

                                        importOrder.Order.OrderSubtotalInclTax -= importOrder.Order.OrderShippingInclTax;
                                        importOrder.Order.OrderSubtotalExclTax -= importOrder.Order.OrderShippingExclTax;

                                        importOrder.Order.ShippingRateComputationMethodSystemName = product.Name;
                                        importOrder.Order.ShippingMethod = product.Name;

                                        if (importOrder.Order.ShippingAddressId == null)
                                            importOrder.Order.ShippingAddressId = importOrder.Order.BillingAddressId;

                                        importOrder.Order.ShippingStatusId = (int)ShippingStatus.Shipped;

                                        await _orderService.UpdateOrderAsync(importOrder.Order);

                                        if (_importExportManagerSettings.TestMode)
                                        {
                                            message = "ImportEmportManager > Update Shipping Details for Product : Order Id = " + importOrder.Order.Id.ToString() +
                                                " Product: " + product.Sku;
                                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                                        }
                                    }
                                    else
                                    {
                                        var itemProduct = await _productService.GetProductBySkuAsync(importOrder.ProductSKU);
                                        if (itemProduct != null)
                                        {
                                            importOrderItem.ProductId = itemProduct.Id;
                                            importOrderItem.ItemWeight = itemProduct.Weight;
                                            importOrderItem.LicenseDownloadId = 0;
                                            importOrderItem.OriginalProductCost = product.ProductCost;

                                            (importOrderItem.UnitPriceInclTax, _) = await _taxService.GetProductPriceAsync(itemProduct, itemProduct.Price, true, customer);
                                            (importOrderItem.UnitPriceExclTax, _) = await _taxService.GetProductPriceAsync(itemProduct, itemProduct.Price, false, customer);
                                            (importOrderItem.PriceInclTax, _) = await _taxService.GetProductPriceAsync(itemProduct, importOrder.ProductPrice, true, customer);
                                            (importOrderItem.PriceExclTax, _) = await _taxService.GetProductPriceAsync(itemProduct, importOrder.ProductPrice, false, customer);

                                            importOrderItem.Quantity = importOrder.ProductQuantity;
                                            importOrderItem.DiscountAmountInclTax = 0;
                                            importOrderItem.DiscountAmountExclTax = 0;

                                            if (_importExportManagerSettings.TestMode)
                                            {
                                                message = "ImportEmportManager > Add Order Item for Product " + importOrder.ProductSKU +
                                                    " Order Id = " + importOrderItem.OrderId.ToString();
                                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                                            }

                                            var testOrder = await _orderService.GetOrderByIdAsync(importOrderItem.OrderId);
                                            if (testOrder == null)
                                                await _logger.InsertLogAsync(LogLevel.Debug, "Order Does not exist");

                                            if (orderItemFound)
                                            {
                                                await _orderService.UpdateOrderItemAsync(importOrderItem);

                                                //add a note
                                                await _orderService.InsertOrderNoteAsync(new OrderNote
                                                {
                                                    OrderId = importOrder.Order.Id,
                                                    Note = "An order been updated by Import Export Manager",
                                                    DisplayToCustomer = false,
                                                    CreatedOnUtc = DateTime.UtcNow
                                                });

                                                if (_importExportManagerSettings.TestMode)
                                                {
                                                    message = "ImportEmportManager > Insert Item Exists Order Id = " + importOrderItem.OrderId.ToString() +
                                                    " OrderItem Id = " + importOrderItem.Id.ToString();
                                                }
                                            }
                                            else
                                            {
                                                var testOrderItem = _orderService.GetOrderByOrderItemAsync(importOrderItem.Id);
                                                await _orderService.InsertOrderItemAsync(importOrderItem);

                                                //add a note
                                                await _orderService.InsertOrderNoteAsync(new OrderNote
                                                {
                                                    OrderId = importOrder.Order.Id,
                                                    Note = "An order been created by Import Export Manager",
                                                    DisplayToCustomer = false,
                                                    CreatedOnUtc = DateTime.UtcNow
                                                });

                                                if (testOrderItem != null)
                                                {
                                                    if (_importExportManagerSettings.TestMode)
                                                    {
                                                        message = "ImportEmportManager > Insert Item Exists Order Id = " + importOrderItem.OrderId.ToString() +
                                                                " OrderItem Id = " + importOrderItem.Id.ToString();
                                                        await _logger.InsertLogAsync(LogLevel.Debug, message);
                                                    }
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            message = "ImportEmportManager > Product - Tax Product Not Found ";
                            await _logger.InsertLogAsync(LogLevel.Error, message);
                        }
                    }
                    else
                    {
                        if (_importExportManagerSettings.TestMode)
                        {
                            message = "ImportEmportManager > Processing Multiline Order File Type : Order Id = " + importOrder.Order.Id.ToString();
                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                        }

                        if (isNew)
                        {
                            if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > New Order Insert Billing Address Id = " + importOrder.BillingAddress.Id.ToString();
                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                            }

                            await _addressService.InsertAddressAsync(importOrder.BillingAddress);
                            if (importOrder.BillingAddress is null)
                                throw new NopException("Billing address is not provided");

                            if (insertShippingAddress)
                            {
                                await _addressService.InsertAddressAsync(importOrder.ShippingAddress);

                                if (_importExportManagerSettings.TestMode)
                                {
                                    message = "ImportEmportManager > New Order Insert Shipping Address Id = " + importOrder.ShippingAddress.Id.ToString();
                                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                                }

                            }
                        }
                        else
                        {
                            var billingAddress = await _addressService.GetAddressByIdAsync(importOrder.Order.BillingAddressId);
                            if (billingAddress != null)
                            {
                                billingAddress = importOrder.BillingAddress;
                                billingAddress.Id = importOrder.Order.BillingAddressId;
                                await _addressService.UpdateAddressAsync(importOrder.BillingAddress);

                                if (_importExportManagerSettings.TestMode)
                                {
                                    message = "ImportEmportManager > Update Billing Address Id = " + importOrder.Order.BillingAddressId.ToString();
                                    await _logger.InsertLogAsync(LogLevel.Debug, message);
                                }
                            }
                            else
                                throw new NopException("Billing address is not provided");

                            if (insertShippingAddress)
                            {
                                if (importOrder.Order.ShippingAddressId.HasValue)
                                {
                                    var shippngAdress = await _addressService.GetAddressByIdAsync(importOrder.Order.ShippingAddressId.Value);
                                    if (shippngAdress != null)
                                    {
                                        if (_importExportManagerSettings.TestMode)
                                        {
                                            message = "ImportEmportManager > Update Shipping Address Id = " + importOrder.ShippingAddress.Id.ToString();
                                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                                        }

                                        shippngAdress = importOrder.ShippingAddress;
                                        shippngAdress.Id = importOrder.Order.ShippingAddressId.Value;
                                        await _addressService.UpdateAddressAsync(importOrder.ShippingAddress);
                                    }
                                    else
                                        throw new NopException("Shipping address is not provided");
                                }
                                else
                                {
                                    await _addressService.InsertAddressAsync(importOrder.ShippingAddress);

                                    if (_importExportManagerSettings.TestMode)
                                    {
                                        message = "ImportEmportManager > Insert Shipping Address Id = " + importOrder.ShippingAddress.Id.ToString();
                                        await _logger.InsertLogAsync(LogLevel.Debug, message);
                                    }
                                }
                            }
                        }

                        importOrder.Order.BillingAddressId = importOrder.BillingAddress.Id;
                        importOrder.Order.CustomOrderNumber = _customNumberFormatter.GenerateOrderCustomNumber(importOrder.Order);

                        importOrder.Order.ShippingAddressId =
                            importOrder.ShippingAddress == null ? null : importOrder.ShippingAddress.Id == 0 ? null : importOrder.ShippingAddress.Id;
                        if (importOrder.Order.ShippingAddressId == null)
                            importOrder.Order.ShippingStatusId = (int)ShippingStatus.ShippingNotRequired;

                        var newCustomValues = new CustomValues();
                        var importCustomValues = new CustomValues();
                        var orderCustomValues = new CustomValues();

                        orderCustomValues.FillByXml(importOrder.Order.CustomValuesXml);

                        if (importOrder.CustomValuesXml != null)
                        {
                            if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > Multiline Import Customer Values = " + importOrder.CustomValuesXml;
                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                            }

                            importCustomValues.FillByXml(importOrder.CustomValuesXml);

                            foreach (var key in orderCustomValues)
                            {
                                if (importCustomValues.TryGetValue(key.Name, out var value))
                                    newCustomValues.Add(value);
                            }
                        }

                        foreach (var key in orderCustomValues)
                        {
                            if (!newCustomValues.TryGetValue(key.Name, out var value))
                                newCustomValues.Add(key);
                        }

                        importOrder.Order.CustomValuesXml = newCustomValues.SerializeToXml();

                        if (isNew)
                        {
                            if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > Insert Order Id = " + importOrder.Order.Id.ToString();
                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                            }

                            await _orderService.InsertOrderAsync(importOrder.Order);

                            //add a note
                            await _orderService.InsertOrderNoteAsync(new OrderNote
                            {
                                OrderId = importOrder.Order.Id,
                                Note = "An order been created by Import Export Manager",
                                DisplayToCustomer = false,
                                CreatedOnUtc = DateTime.UtcNow
                            });
                        }
                        else
                        {
                            importOrder.Order.Id = importOrder.OriginalOrderNumber;

                            if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > Update Order Id = " + importOrder.Order.Id.ToString();
                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                            }

                            await _orderService.UpdateOrderAsync(importOrder.Order);

                            //add a note
                            await _orderService.InsertOrderNoteAsync(new OrderNote
                            {
                                OrderId = importOrder.Order.Id,
                                Note = "An order been updated by Import Export Manager",
                                DisplayToCustomer = false,
                                CreatedOnUtc = DateTime.UtcNow
                            });
                        }

                    }

                }
                else if (orderId == 0)
                {
                    if (_importExportManagerSettings.TestMode)
                    {
                        message = "ImportEmportManager > Processing Multiline Order File Type for Order";
                        await _logger.InsertLogAsync(LogLevel.Debug, message);
                    }

                    orderId = metadata.Manager.GetDefaultProperty("CustomOrderNumber").IntValue;
                    if (orderId != 0)
                    {
                        importOrder.Order = allOrders.FirstOrDefault(c => c.Id == orderId);
                        if (importOrder.Order != null)
                        {
                            isNew = false;
                            if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > Multiline Order Type Order Found with orderId = " + orderId.ToString() + " Order Id = " + importOrder.Order.Id.ToString();
                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                            }
                        }

                        importOrder.Order = allOrders.FirstOrDefault(c => c.CustomOrderNumber == orderId.ToString());
                        if (importOrder.Order != null)
                        {
                            isNew = false;
                            if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > Multiline Order Type Order Found with Customer Order Number = " + orderId.ToString() + " Order Id = " + importOrder.Order.Id.ToString();
                                await _logger.InsertLogAsync(LogLevel.Debug, message);

                            }
                        }
                    }

                    isNew = importOrder.Order == null;

                    if (!isNew)
                    {
                        if (_importExportManagerSettings.TestMode)
                        {
                            message = "ImportEmportManager > Order exisits file is not Multiline format - orderId: " + orderId.ToString();
                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                        }
                    }
                    else
                    {
                        importOrder.Order ??= new Order();

                        importOrder.Order.CreatedOnUtc = DateTime.UtcNow;
                        if (_importExportManagerSettings.TestMode)
                        {
                            message = "ImportEmportManager > Multiline Process New Order";
                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                        }

                        foreach (var property in metadata.Manager.GetDefaultProperties)
                        {
                            switch (property.PropertyName)
                            {
                                case "OrderId":
                                    importOrder.Order.Id = property.IntValue;
                                    break;
                                case "StoreId":
                                    importOrder.Order.StoreId = property.IntValue;
                                    break;
                                case "OrderGuid":
                                    if (string.IsNullOrEmpty(property.StringValue))
                                        importOrder.Order.OrderGuid = Guid.NewGuid();
                                    else
                                        importOrder.Order.OrderGuid = property.GuidValue;
                                    break;
                                case "CustomerId":
                                    if (string.IsNullOrEmpty(property.StringValue))
                                        importOrder.Order.CustomerId = property.IntValue;
                                    break;
                                case "OrderStatusId":
                                    importOrder.Order.OrderStatusId = property.IntValue;
                                    break;
                                case "PaymentStatusId":
                                    importOrder.Order.PaymentStatusId = property.IntValue;
                                    break;
                                case "ShippingStatusId":
                                    importOrder.Order.ShippingStatusId = property.IntValue;
                                    break;
                                case "OrderSubtotalInclTax":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.OrderSubtotalInclTax = property.DecimalValue;
                                    break;
                                case "OrderSubtotalExclTax":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.OrderSubtotalExclTax = property.DecimalValue;
                                    break;
                                case "OrderSubTotalDiscountInclTax":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.OrderSubTotalDiscountInclTax = property.DecimalValue;
                                    break;
                                case "OrderSubTotalDiscountExclTax":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.OrderSubTotalDiscountExclTax = property.DecimalValue;
                                    break;
                                case "OrderShippingInclTax":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.OrderShippingInclTax = property.DecimalValue;
                                    break;
                                case "OrderShippingExclTax":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.OrderShippingExclTax = property.DecimalValue;
                                    break;
                                case "PaymentMethodAdditionalFeeInclTax":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.PaymentMethodAdditionalFeeInclTax = property.DecimalValue;
                                    break;
                                case "PaymentMethodAdditionalFeeExclTax":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.PaymentMethodAdditionalFeeExclTax = property.DecimalValue;
                                    break;
                                case "TaxRates":
                                    if (!string.IsNullOrEmpty(property.StringValue))
                                        importOrder.Order.TaxRates = property.StringValue;
                                    break;
                                case "OrderTax":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.OrderTax = property.DecimalValue;
                                    break;
                                case "OrderTotal":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.OrderTotal = property.DecimalValue;
                                    break;
                                case "RefundedAmount":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.RefundedAmount = property.DecimalValue;
                                    break;
                                case "OrderDiscount":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.OrderDiscount = property.DecimalValue;
                                    break;
                                case "CurrencyRate":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.Order.CurrencyRate = property.DecimalValue;
                                    break;
                                case "CustomerCurrencyCode":
                                    importOrder.Order.CustomerCurrencyCode = property.StringValue;
                                    break;
                                case "AffiliateId":
                                    importOrder.Order.AffiliateId = property.IntValue;
                                    break;
                                case "PaymentMethodSystemName":
                                    importOrder.Order.PaymentMethodSystemName = property.StringValue;
                                    break;
                                case "ShippingPickupInStore":
                                    importOrder.Order.PickupInStore = property.BooleanValue;
                                    break;
                                case "ShippingMethod":
                                    if (!string.IsNullOrEmpty(property.StringValue))
                                        importOrder.Order.ShippingMethod = property.StringValue;
                                    break;
                                case "ShippingRateComputationMethodSystemName":
                                    if (!string.IsNullOrEmpty(property.StringValue))
                                        importOrder.Order.ShippingRateComputationMethodSystemName = property.StringValue;
                                    break;
                                case "CustomValuesXml":
                                    if (!string.IsNullOrEmpty(property.StringValue))
                                        importOrder.CustomValuesXml = property.StringValue;
                                    break;
                                case "VatNumber":
                                    if (!string.IsNullOrEmpty(property.StringValue))
                                        importOrder.Order.VatNumber = property.StringValue;
                                    break;
                                case "CreatedOnUtc":
                                    if (!string.IsNullOrEmpty(property.StringValue))
                                    {
                                        try
                                        {
                                            if (property.StringValue.Contains(".") || property.StringValue.Contains(","))
                                                importOrder.Order.CreatedOnUtc = DateTime.FromOADate(property.DoubleValue);
                                            else
                                                importOrder.Order.CreatedOnUtc = DateTime.Parse(property.StringValue);
                                        }
                                        catch
                                        {
                                            importOrder.Order.CreatedOnUtc = DateTime.Now;
                                        }
                                    }
                                    break;
                                case "BillingFirstName":
                                    importOrder.BillingAddress.FirstName = property.StringValue;
                                    break;
                                case "BillingLastName":
                                    importOrder.BillingAddress.LastName = property.StringValue;
                                    break;
                                case "BillingEmail":
                                    importOrder.BillingAddress.Email = property.StringValue;
                                    break;
                                case "BillingCompany":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.BillingAddress.Company = property.StringValue;
                                    else
                                        importOrder.BillingAddress.Company = "";
                                    break;
                                case "BillingCountry":
                                    importOrder.BillingAddress.CountryId = await GetCoutryId(property.StringValue);
                                    break;
                                case "BillingStateProvince":
                                    if (importOrder.BillingAddress.CountryId.HasValue)
                                    {
                                        importOrder.BillingAddress.StateProvinceId =
                                            await GetStateProvinceId(property.StringValue, importOrder.BillingAddress.CountryId.Value);
                                    }
                                    break;
                                case "BillingCounty":
                                    importOrder.BillingAddress.County = property.StringValue;
                                    break;
                                case "BillingCity":
                                    importOrder.BillingAddress.City = property.StringValue;
                                    break;
                                case "BillingAddress1":
                                    importOrder.BillingAddress.Address1 = property.StringValue;
                                    break;
                                case "BillingAddress2":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.BillingAddress.Address2 = property.StringValue;
                                    else
                                        importOrder.BillingAddress.Address2 = "";
                                    break;
                                case "BillingZipPostalCode":
                                    importOrder.BillingAddress.ZipPostalCode = property.StringValue;
                                    break;
                                case "BillingPhoneNumber":
                                    importOrder.BillingAddress.PhoneNumber = property.StringValue;
                                    break;
                                case "BillingFaxNumber":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                        importOrder.BillingAddress.FaxNumber = property.StringValue;
                                    else
                                        importOrder.BillingAddress.FaxNumber = "";
                                    break;
                                case "BillingCustomAttributes":
                                    var attribues = await FormatAddressAttribuesXML(property.StringValue);
                                    if (!string.IsNullOrEmpty(attribues))
                                        importOrder.BillingAddress.CustomAttributes = attribues;
                                    break;
                                case "ShippingFirstName":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    {
                                        importOrder.ShippingAddress.FirstName = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingLastName":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    {
                                        importOrder.ShippingAddress.LastName = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingEmail":
                                    if (!string.IsNullOrEmpty(property.StringValue))
                                    {
                                        importOrder.ShippingAddress.Email = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingCompany":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    {
                                        importOrder.ShippingAddress.Company = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingCountry":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    {
                                        importOrder.ShippingAddress.CountryId = await GetCoutryId(property.StringValue);
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingStateProvince":
                                    if (!string.IsNullOrEmpty(property.StringValue))
                                    {
                                        if (importOrder.ShippingAddress.CountryId.HasValue)
                                        {
                                            importOrder.ShippingAddress.StateProvinceId =
                                                await GetStateProvinceId(property.StringValue, importOrder.ShippingAddress.CountryId.Value);
                                            insertShippingAddress = true;
                                        }
                                    }
                                    break;
                                case "ShippingCounty":
                                    if (!string.IsNullOrEmpty(property.StringValue))
                                    {
                                        importOrder.ShippingAddress.County = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingCity":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    {
                                        importOrder.ShippingAddress.City = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingAddress1":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    {
                                        importOrder.ShippingAddress.Address1 = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingAddress2":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    {
                                        importOrder.ShippingAddress.Address2 = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingZipPostalCode":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    {
                                        importOrder.ShippingAddress.ZipPostalCode = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingPhoneNumber":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    {
                                        importOrder.ShippingAddress.PhoneNumber = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    break;
                                case "ShippingFaxNumber":
                                    if (!string.IsNullOrEmpty(property.StringValue) && property.StringValue != "0")
                                    {
                                        importOrder.ShippingAddress.FaxNumber = property.StringValue;
                                        insertShippingAddress = true;
                                    }
                                    else
                                        importOrder.ShippingAddress.FaxNumber = "";
                                    break;
                                case "ShippingCustomAttributes":
                                    if (!string.IsNullOrEmpty(property.StringValue))
                                    {
                                        attribues = await FormatAddressAttribuesXML(property.StringValue);
                                        if (!string.IsNullOrEmpty(attribues))
                                        {
                                            importOrder.ShippingAddress.CustomAttributes = attribues;
                                            insertShippingAddress = true;
                                        }
                                    }
                                    break;

                                case "CustomOrderNumber":
                                    importOrder.CustomOrderNumber = property.StringValue;
                                    break;

                                case "ProductSKU":
                                    importOrder.ProductSKU = property.StringValue;
                                    break;
                                case "ProductQuantity":
                                    importOrder.ProductQuantity = property.IntValue;
                                    break;
                                case "ProductPrice":
                                    importOrder.ProductPrice = property.DecimalValue;
                                    break;
                            }
                        }

                        await _addressService.InsertAddressAsync(importOrder.BillingAddress);
                        if (importOrder.BillingAddress is null)
                            throw new NopException("Multiline Billing address is not provided");
                        else if (_importExportManagerSettings.TestMode)
                        {
                            message = "ImportEmportManager > Multiline New Order Insert Billing Address Id = " + importOrder.BillingAddress.Id.ToString();
                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                        }

                        if (insertShippingAddress)
                        {
                            await _addressService.InsertAddressAsync(importOrder.ShippingAddress);

                            if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > Multiline New Order Insert Shipping Address Id = " + importOrder.ShippingAddress.Id.ToString();
                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                            }
                        }

                        importOrder.Order.CreatedOnUtc = DateTime.UtcNow;
                        importOrder.Order.CustomerId = customer.Id;
                        importOrder.Order.Id = 0;
                        importOrder.Order.CustomOrderNumber = _customNumberFormatter.GenerateOrderCustomNumber(importOrder.Order);

                        importOrder.Order.BillingAddressId = importOrder.BillingAddress.Id;
                        importOrder.Order.ShippingAddressId =
                            importOrder.ShippingAddress == null ? null : importOrder.ShippingAddress.Id == 0 ? null : importOrder.ShippingAddress.Id;
                        if (importOrder.Order.ShippingAddressId == null)
                            importOrder.Order.ShippingStatusId = (int)ShippingStatus.ShippingNotRequired;

                        var newCustomValues = new CustomValues();
                        var importCustomValues = new CustomValues();
                        var orderCustomValues = new CustomValues();

                        orderCustomValues.FillByXml(importOrder.Order.CustomValuesXml);

                        if (importOrder.CustomValuesXml != null)
                        {
                            if (_importExportManagerSettings.TestMode)
                            {
                                message = "ImportEmportManager > Multiline Import Customer Values = " + importOrder.CustomValuesXml;
                                await _logger.InsertLogAsync(LogLevel.Debug, message);
                            }

                            importCustomValues.FillByXml(importOrder.CustomValuesXml);

                            foreach (var key in orderCustomValues)
                            {
                                if (importCustomValues.TryGetValue(key.Name, out var value))
                                    newCustomValues.Add(value);
                            }
                        }

                        foreach (var key in orderCustomValues)
                        {
                            if (!newCustomValues.TryGetValue(key.Name, out var value))
                                newCustomValues.Add(key);
                        }

                        importOrder.Order.CustomValuesXml = newCustomValues.SerializeToXml();

                        if (_importExportManagerSettings.TestMode)
                        {
                            message = "ImportEmportManager > Multiline Insert Order Id = " + importOrder.Order.Id.ToString();
                            await _logger.InsertLogAsync(LogLevel.Debug, message);
                        }

                        await _orderService.InsertOrderAsync(importOrder.Order);

                        //add a note
                        await _orderService.InsertOrderNoteAsync(new OrderNote
                        {
                            OrderId = importOrder.Order.Id,
                            Note = "An order been created by Import Export Manager from Multiline file format",
                            DisplayToCustomer = false,
                            CreatedOnUtc = DateTime.UtcNow
                        });

                        //generate and set custom order number

                        if (orderId != 0)
                        {
                            var tempOrder = new Order();
                            tempOrder.Id = orderId;
                            importOrder.Order.CustomOrderNumber = _customNumberFormatter.GenerateOrderCustomNumber(tempOrder);
                        }
                        else
                        {
                            importOrder.Order.CustomOrderNumber = _customNumberFormatter.GenerateOrderCustomNumber(importOrder.Order);
                        }

                        await _orderService.UpdateOrderAsync(importOrder.Order);
                    }
                    
                }

                lastLoadedOrder = importOrder.Order;

            }
        }

        var activity = (await _localizationService.GetResourceAsync("Plugins.Misc.ImportExportManager.ActivityLog.OrdersImported"));
        await _customerActivityService.InsertActivityAsync("UploadOrders", string.Format(activity, metadata.CountOrdersInFile));
    }

    #endregion

}