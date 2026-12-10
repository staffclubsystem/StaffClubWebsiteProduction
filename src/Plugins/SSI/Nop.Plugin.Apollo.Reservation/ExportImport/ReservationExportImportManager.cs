using System.Globalization;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Common;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Html;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Localization;
using Nop.Services.ExportImport.Help;
using ClosedXML.Excel;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.Reservation.Domain;
using Nop.Plugin.Apollo.Reservation.Models;
using Nop.Plugin.Apollo.Reservation.Services;

namespace Nop.Plugin.Apollo.Reservation.ExportImport;

/// <summary>
/// Export manager
/// </summary>
public partial class ReservationExportImportManager : IReservationExportImportManager
{

    #region Fields

    protected readonly IProductService _productService;
    protected readonly ILogger _logger;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IPaymentService _paymentService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IWorkContext _workContext;
    protected readonly IStoreContext _storeContext;
    protected readonly IPaymentPluginManager _paymentPluginManager;
    protected readonly IOrderService _orderService;
    protected readonly IAddressService _addressService;
    protected readonly CatalogSettings _catalogSettings;
    protected readonly ICountryService _countryService;
    protected readonly ICustomerService _customerService;
    protected readonly IStateProvinceService _stateProvinceService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly IReservationAvailabilityService _reservationAvailabilityService;
    protected readonly IHtmlFormatter _htmlFormatter;
    protected readonly IProductAttributeFormatter _productAttributeFormatter;

    #endregion

    #region Ctor

    public ReservationExportImportManager(IProductService productService,       
            ILogger logger,
            IDateTimeHelper dateTimeHelper, 
            IPaymentService paymentService, 
            ILocalizationService localizationService,
            IWorkContext workContext,
            IStoreContext storeContext,
            IPaymentPluginManager paymentPluginManager, 
            IOrderService orderService,
            IAddressService addressService,
            CatalogSettings catalogSettings,
            ICountryService countryService,
            ICustomerService customerService,
            IStateProvinceService stateProvinceService,
            IApolloCoreService apolloCoreService,
            IProductAvailabilityService productAvailabilityService,
            IReservationAvailabilityService reservationAvailabilityService,
            IHtmlFormatter htmlFormatter,
            IProductAttributeFormatter productAttributeFormatter)
    {
        _productService = productService;
        _logger = logger;
        _dateTimeHelper = dateTimeHelper;
        _paymentService = paymentService;
        _localizationService = localizationService;
        _workContext = workContext;
        _storeContext = storeContext;
        _paymentPluginManager = paymentPluginManager;
        _orderService = orderService;
        _addressService = addressService;
        _catalogSettings = catalogSettings;
        _countryService = countryService;
        _customerService = customerService;
        _stateProvinceService = stateProvinceService;
        _apolloCoreService = apolloCoreService;
        _productAvailabilityService = productAvailabilityService;
        _reservationAvailabilityService = reservationAvailabilityService;
        _htmlFormatter = htmlFormatter;
        _productAttributeFormatter = productAttributeFormatter;
    }

    #endregion

    #region Export

    public async Task<byte[]> ExportAvailabilityToXlsxAsync(IEnumerable<ExportAccommodationModel> itemsToExport)
    {
        var accommodationAvailabilityProperties = new[]
        {
            new PropertyByName<ExportAccommodationModel>("Name", (eao , l) => eao.ProductName),
            new PropertyByName<ExportAccommodationModel>("RelatedDate", (eao , l) => eao.RelatedDate),
            new PropertyByName<ExportAccommodationModel>("EndDate", (eao , l) => eao.EndDate),
            new PropertyByName<ExportAccommodationModel>("Status", (eao , l) => eao.Status),
            new PropertyByName<ExportAccommodationModel>("ProductCost", (eao , l) => eao.ProductCost),
            new PropertyByName<ExportAccommodationModel>("OrderProductVariantId", (eao , l) => eao.OrderProductVarinatId),
            new PropertyByName<ExportAccommodationModel>("Available", (eao , l) => eao.Available),
            new PropertyByName<ExportAccommodationModel>("Remaining", (eao , l) => eao.Remaining),
            new PropertyByName<ExportAccommodationModel>("OrderDescription", (eao , l) => eao.OrderDescription),
            new PropertyByName<ExportAccommodationModel>("PurchaseNote", (eao , l) => eao.PurchaseNote),
            new PropertyByName<ExportAccommodationModel>("WaitingList", (eao , l) => eao.WaitingList),
            new PropertyByName<ExportAccommodationModel>("Color", (eao , l) => eao.Color),
            new PropertyByName<ExportAccommodationModel>("SKU", (eao , l) => eao.SKU),
            new PropertyByName<ExportAccommodationModel>("BookingType", (eao , l) => eao.BookingType),
            new PropertyByName<ExportAccommodationModel>("Update", (eao , l) => eao.Update)
        };

        var accommodationAvailabilityManager = new PropertyManager<ExportAccommodationModel>(accommodationAvailabilityProperties, _catalogSettings);

        await using var stream = new MemoryStream();
        // ok, we can run the real code of the sample now
        using (var workbook = new XLWorkbook())
        {
            // uncomment this line if you want the XML written out to the outputDir
            //xlPackage.DebugMode = true; 

            // get handles to the worksheets
            // Worksheet names cannot be more than 31 characters
            var worksheet = workbook.Worksheets.Add(typeof(Order).Name);
            var fpWorksheet = workbook.Worksheets.Add("DataForProductsFilters");
            fpWorksheet.Visibility = XLWorksheetVisibility.VeryHidden;

            //create Headers and format them 
            accommodationAvailabilityManager.WriteDefaultCaption(worksheet);

            var row = 2;
            foreach (var order in itemsToExport)
            {
                accommodationAvailabilityManager.CurrentObject = order;
                await accommodationAvailabilityManager.WriteDefaultToXlsxAsync(worksheet, row++);
            }

            workbook.SaveAs(stream);
        }

        return stream.ToArray();
    }

    public async Task<byte[]> ExportApolloSalesToXlsxAsync(IList<OrderItem> apolloSales)
    {

        var orderList = new List<Order>();

        foreach(var sales in apolloSales)
        {
            var order = await _orderService.GetOrderByIdAsync(sales.OrderId);
            if (!orderList.Contains(order))
                orderList.Add(order);
        }

        return await ExportApolloSalesOrderToXlsxAsync(orderList);
    }

    public async Task<byte[]> ExportApolloSalesOrderSummaryToXlsxAsync(IList<OrderItem> apolloSales)
    {
        var orderList = new List<Order>();

        foreach (var sales in apolloSales)
        {
            var order = await _orderService.GetOrderByIdAsync(sales.OrderId);
            if (!orderList.Contains(order))
                orderList.Add(order);
        }

        return await ExportApolloSalesOrderSummaryToXlsxAsync(orderList);
    }

    /// <summary>
    /// Export apollo sales to excel
    /// </summary>
    /// <param name="orders">Orders</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task<byte[]> ExportApolloSalesOrderToXlsxAsync(IList<Order> orders)
    {
        //a vendor should have access only to part of order information
        var ignore = await _workContext.GetCurrentVendorAsync() != null;

        //lambda expressions for choosing correct order address
        async Task<Address> orderBillingAddress(Order o) => await _addressService.GetAddressByIdAsync(o.BillingAddressId);

        //property array
        var properties = new[]
        {
            new PropertyByName<Order>("OrderId", (p, l) => p.Id),
            new PropertyByName<Order>("StoreId", (p, l) => p.StoreId),
            new PropertyByName<Order>("CustomerId", (p, l) => p.CustomerId, ignore),
            new PropertyByName<Order>("OrderSubtotalInclTax", (p, l) => p.OrderSubtotalInclTax, ignore),
            new PropertyByName<Order>("OrderSubtotalExclTax", (p, l) => p.OrderSubtotalExclTax, ignore),
            new PropertyByName<Order>("OrderSubTotalDiscountInclTax", (p, l) => p.OrderSubTotalDiscountInclTax, ignore),
            new PropertyByName<Order>("OrderSubTotalDiscountExclTax", (p, l) => p.OrderSubTotalDiscountExclTax, ignore),
            new PropertyByName<Order>("OrderShippingInclTax", (p, l) => p.OrderShippingInclTax, ignore),
            new PropertyByName<Order>("OrderShippingExclTax", (p, l) => p.OrderShippingExclTax, ignore),
            new PropertyByName<Order>("PaymentMethodAdditionalFeeInclTax", (p, l) => p.PaymentMethodAdditionalFeeInclTax, ignore),
            new PropertyByName<Order>("PaymentMethodAdditionalFeeExclTax", (p, l) => p.PaymentMethodAdditionalFeeExclTax, ignore),
            new PropertyByName<Order>("TaxRates", (p, l) => p.TaxRates, ignore),
            new PropertyByName<Order>("OrderTax", (p, l) => p.OrderTax, ignore),
            new PropertyByName<Order>("OrderTotal", (p, l) => p.OrderTotal, ignore),
            new PropertyByName<Order>("RefundedAmount", (p, l) => p.RefundedAmount, ignore),
            new PropertyByName<Order>("OrderDiscount", (p, l) => p.OrderDiscount, ignore),
            new PropertyByName<Order>("CurrencyRate", (p, l) => p.CurrencyRate),
            new PropertyByName<Order>("CustomerCurrencyCode", (p, l) => p.CustomerCurrencyCode),
            new PropertyByName<Order>("AffiliateId", (p, l) => p.AffiliateId, ignore),
            new PropertyByName<Order>("PaymentMethodSystemName", (p, l) => p.PaymentMethodSystemName, ignore),
            new PropertyByName<Order>("ShippingPickupInStore", (p, l) => p.PickupInStore, ignore),
            new PropertyByName<Order>("ShippingMethod", (p, l) => p.ShippingMethod),
            new PropertyByName<Order>("ShippingRateComputationMethodSystemName", (p, l) => p.ShippingRateComputationMethodSystemName, ignore),
            new PropertyByName<Order>("CustomValuesXml", (p, l) => p.CustomValuesXml, ignore),
            new PropertyByName<Order>("VatNumber", (p, l) => p.VatNumber, ignore),
            new PropertyByName<Order>("CreatedOnUtc", (p, l) => p.CreatedOnUtc),
            new PropertyByName<Order>("BillingFirstName", async (p, l) => (await orderBillingAddress(p))?.FirstName ?? string.Empty),
            new PropertyByName<Order>("BillingLastName", async (p, l) => (await orderBillingAddress(p))?.LastName ?? string.Empty),
            new PropertyByName<Order>("BillingEmail", async (p, l) => (await orderBillingAddress(p))?.Email ?? string.Empty),
            new PropertyByName<Order>("BillingCompany", async (p, l) => (await orderBillingAddress(p))?.Company ?? string.Empty),
            new PropertyByName<Order>("BillingCountry", async (p, l) => (await _countryService.GetCountryByAddressAsync(await orderBillingAddress(p)))?.Name ?? string.Empty),
            new PropertyByName<Order>("BillingStateProvince", async (p, l) => (await _stateProvinceService.GetStateProvinceByAddressAsync(await orderBillingAddress(p)))?.Name ?? string.Empty),
            new PropertyByName<Order>("BillingCounty", async (p, l) => (await orderBillingAddress(p))?.County ?? string.Empty),
            new PropertyByName<Order>("BillingCity", async (p, l) => (await orderBillingAddress(p))?.City ?? string.Empty),
            new PropertyByName<Order>("BillingAddress1", async (p, l) => (await orderBillingAddress(p))?.Address1 ?? string.Empty),
            new PropertyByName<Order>("BillingAddress2", async (p, l) => (await orderBillingAddress(p))?.Address2 ?? string.Empty),
            new PropertyByName<Order>("BillingZipPostalCode", async (p, l) => (await orderBillingAddress(p))?.ZipPostalCode ?? string.Empty),
            new PropertyByName<Order>("BillingPhoneNumber", async (p, l) => (await orderBillingAddress(p))?.PhoneNumber ?? string.Empty),
            new PropertyByName<Order>("BillingFaxNumber", async (p, l) => (await orderBillingAddress(p))?.FaxNumber ?? string.Empty),
        };

        return await ExportApolloSalesOrderItemsToXlsxAsync(properties, orders);
    }

    private async Task<byte[]> ExportApolloSalesOrderItemsToXlsxAsync(PropertyByName<Order>[] properties, IEnumerable<Order> itemsToExport)
    {
        var orderItemProperties = new[]
        {
            new PropertyByName<OrderItem>("Name", async (oi, l) => (await _productService.GetProductByIdAsync(oi.ProductId)).Name),
            new PropertyByName<OrderItem>("AttributeDescription", (oi, l) => oi.AttributeDescription),
            new PropertyByName<OrderItem>("Sku", async (oi, l) => await _productService.FormatSkuAsync(await _productService.GetProductByIdAsync(oi.ProductId), oi.AttributesXml)),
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
            // Worksheet names cannot be more than 31 characters
            var worksheet = workbook.Worksheets.Add(typeof(Order).Name);
            var fpWorksheet = workbook.Worksheets.Add("DataForProductsFilters");
            fpWorksheet.Visibility = XLWorksheetVisibility.VeryHidden;

            //create Headers and format them 
            var manager = new PropertyManager<Order>(properties, _catalogSettings);
            manager.WriteDefaultCaption(worksheet);

            var row = 2;
            foreach (var order in itemsToExport)
            {
                manager.CurrentObject = order;
                await manager.WriteDefaultToXlsxAsync(worksheet, row++);

                //a vendor should have access only to his products
                var vendor = await _workContext.GetCurrentVendorAsync();
                var orderItems = await _orderService.GetOrderItemsAsync(order.Id, vendorId: vendor?.Id ?? 0);

                if (!orderItems.Any())
                    continue;

                orderItemsManager.WriteDefaultCaption(worksheet, row, 2);
                worksheet.Row(row).OutlineLevel = 1;
                worksheet.Row(row).Collapse();

                foreach (var orderItem in orderItems)
                {
                    row++;
                    orderItemsManager.CurrentObject = orderItem;
                    await orderItemsManager.WriteDefaultToXlsxAsync(worksheet, row, 2, fpWorksheet);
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
    /// Export apollo sales summary to excel
    /// </summary>
    /// <param name="orders">Orders</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task<byte[]> ExportApolloSalesOrderSummaryToXlsxAsync(IList<Order> apolloSales)
    {
        var language = await _workContext.GetWorkingLanguageAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        List<ExportApolloOrderSummaryModel> itemsToExport = new List<ExportApolloOrderSummaryModel>();

        //a vendor should have access only to part of order information
        var ignore = await _workContext.GetCurrentVendorAsync() != null;

        foreach (var order in apolloSales)
        {
            var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
            foreach (var item in orderItems)
            {
                var orderSummaryItem = new ExportApolloOrderSummaryModel();

                var customerFullName = string.Empty;
                var customer = await _customerService.GetCustomerByIdAsync(order.CustomerId);
                if (customer != null)
                    customerFullName = await _customerService.GetCustomerFullNameAsync(customer);

                var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(order.PaymentMethodSystemName);
                    var paymentMethodFriendlyName = paymentMethod != null ? await _localizationService.GetLocalizedFriendlyNameAsync(paymentMethod, language.Id) : order.PaymentMethodSystemName;

                orderSummaryItem.CustomOrderNumber = order.CustomOrderNumber;
                orderSummaryItem.CustomerName =
                orderSummaryItem.CustomOrderNumber = order.CustomOrderNumber;
                orderSummaryItem.BillingEmail = (await _addressService.GetAddressByIdAsync(order.BillingAddressId)).Email;
                orderSummaryItem.CustomerName = customerFullName;
                orderSummaryItem.OrderTotal = order.OrderTotal;
                orderSummaryItem.PaymentStatus = order.PaymentStatus.ToString();
                if (!order.PaidDateUtc.HasValue)
                    orderSummaryItem.PaymentDate = "Not Paid";
                else 
                    orderSummaryItem.PaymentDate = order.PaidDateUtc.Value.ToShortDateString();

                orderSummaryItem.PaymentMethodSystemName = paymentMethodFriendlyName;
                orderSummaryItem.CreatedDate = order.CreatedOnUtc.ToShortDateString();

                var sku = string.Empty;
                var productName = "No Product";
                var attributeDescription = string.Empty;
                var product = await _productService.GetProductByIdAsync(item.ProductId);
                if (product != null)
                {
                    sku = product.Sku;
                    productName = product.Name;

                    attributeDescription = await _productAttributeFormatter.FormatAttributesAsync(product, item.AttributesXml, customer, store);
                    attributeDescription = _htmlFormatter.ConvertHtmlToPlainText(attributeDescription, true, true);
                }

                orderSummaryItem.ProductName = sku;
                orderSummaryItem.Sku = productName;
                orderSummaryItem.AttributeDescription = attributeDescription;
                orderSummaryItem.Price = item.UnitPriceInclTax;
                orderSummaryItem.Quantity = item.Quantity;
                orderSummaryItem.OrderItemTotal = item.PriceInclTax;

                itemsToExport.Add(orderSummaryItem);
            }
        }

        //property array
        var properties = new[]
        {
            new PropertyByName<ExportApolloOrderSummaryModel>("CustomOrderNumber", (o, l) => o.CustomOrderNumber, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("CustomerName", (o, l) => o.CustomerName, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("BillingEmail", (o, l) => o.BillingEmail, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("ProductName", (o, l) => o.ProductName, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("AttributeDescription", (o, l) => o.AttributeDescription, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("Sku", (o, l) => o.Sku, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("Price", (o, l) => o.Price, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("Quantity", (o, l) => o.Quantity, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("OrderItemTotal", (o, l) => o.OrderItemTotal, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("OrderTotal", (o, l) => o.OrderTotal, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("PaymentStatus", (o, l) => o.PaymentStatus, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("PaymentMethod", (o, l) => o.PaymentMethodSystemName, ignore),
            new PropertyByName<ExportApolloOrderSummaryModel>("CreatedDate", (o, l) => o.CreatedDate, ignore),
        };

        var orderSummaryManager = new PropertyManager<ExportApolloOrderSummaryModel>(properties, _catalogSettings);

        await using var stream = new MemoryStream();
        // ok, we can run the real code of the sample now
        using (var workbook = new XLWorkbook())
        {
            // uncomment this line if you want the XML written out to the outputDir
            //xlPackage.DebugMode = true; 

            // get handles to the worksheets
            // Worksheet names cannot be more than 31 characters
            var worksheet = workbook.Worksheets.Add(typeof(Order).Name);
            var fpWorksheet = workbook.Worksheets.Add("DataForProductsFilters");
            fpWorksheet.Visibility = XLWorksheetVisibility.VeryHidden;

            //create Headers and format them 
            var manager = new PropertyManager<ExportApolloOrderSummaryModel>(properties, _catalogSettings);
            manager.WriteDefaultCaption(worksheet);

            var row = 2;
            foreach (var order in itemsToExport)
            {
                manager.CurrentObject = order;
                await manager.WriteDefaultToXlsxAsync(worksheet, row++);
            }

            workbook.SaveAs(stream);
        }

        return stream.ToArray();
    }

    #endregion

    #region Import

    /// <summary>
    /// Get property list by excel cells
    /// </summary>
    /// <typeparam name="T">Type of object</typeparam>
    /// <param name="worksheet">Excel worksheet</param>
    /// <returns>Property list</returns>
    public static IList<PropertyByName<T>> GetPropertiesByExcelCells<T>(IXLWorksheet worksheet)
    {
        var properties = new List<PropertyByName<T>>();
        var poz = 1;
        while (true)
        {
            try
            {
                var cell = worksheet.Row(1).Cell(poz);

                if (string.IsNullOrEmpty(cell?.Value.ToString()))
                    break;

                poz += 1;
                properties.Add(new PropertyByName<T>(cell.Value.ToString()));
            }
            catch
            {
                break;
            }
        }

        return properties;
    }

    /// <summary>
    /// Import manufacturers from excel file
    /// </summary>
    /// <param name="stream">Stream</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task ImportAvailabilityToXlsxAsync(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        // get the first worksheet in the workbook
        var worksheet = workbook.Worksheets.FirstOrDefault();
        if (worksheet == null)
            throw new NopException("No worksheet found");

        //the columns
        var properties = GetPropertiesByExcelCells<ReservationAvailability>(worksheet);

        var manager = new PropertyManager<ReservationAvailability>(properties, _catalogSettings);

        var iRow = 2;

        while (true)
        {
            var allColumnsAreEmpty = manager.GetDefaultProperties
                .Select(property => worksheet.Row(iRow).Cell(property.PropertyOrderPosition))
                .All(cell => cell?.Value == null || string.IsNullOrEmpty(cell.Value.ToString()));

            if (allColumnsAreEmpty)
                break;

            try
            {

                manager.ReadDefaultFromXlsx(worksheet, iRow);

                ReservationAvailability accommodationAvailability = new ReservationAvailability();

                string sku = manager.GetDefaultProperty("SKU").StringValue;
                var product = await _productService.GetProductBySkuAsync(sku);
                if (product != null)
                {
                    bool update = false;
                    bool isNew = false;
                    accommodationAvailability.ProductId = product.Id;

                    if (isNew)
                    {
                        //default values
                        accommodationAvailability.IsDeleted = false;
                    }

                    string productName = string.Empty;
                    foreach (var property in manager.GetDefaultProperties)
                    {
                        switch (property.PropertyName)
                        {
                            case "Name":
                                productName = property.StringValue;
                                break;
                            case "RelatedDate":
                                string relatedDate = property.StringValue;
                                try
                                {
                                    DateTime relatedDateTime = DateTime.Parse(relatedDate);
                                    accommodationAvailability.RelatedDate = relatedDateTime;
                                }
                                catch (Exception ex)
                                {
                                    var error = ex;
                                    try
                                    {
                                        relatedDate = Convert.ToDateTime(DateTime.Parse(relatedDate.ToString())).ToString("MM/dd/yyyy hh:mm");
                                        accommodationAvailability.RelatedDate = DateTime.ParseExact(relatedDate, "MM/dd/yyyy hh:mm", CultureInfo.InvariantCulture);

                                    }
                                    catch (Exception ex1)
                                    {
                                        error = ex1;
                                        try
                                        {
                                            DateTime relatedD = DateTime.FromOADate(double.Parse(relatedDate));
                                            accommodationAvailability.RelatedDate = relatedD;
                                        }
                                        catch (Exception ex2)
                                        {
                                            error = ex2;
                                            await _logger.InsertLogAsync(LogLevel.Error, "Import Accommodation : RelatedDate must be in dd/MM/yyyy at Row " + iRow.ToString());
                                        }
                                    }
                                }
                                break;
                            case "EndDate":
                                string endDate = property.StringValue;
                                try
                                {
                                    DateTime relatedDateTime = DateTime.Parse(endDate);
                                    accommodationAvailability.EndDate = relatedDateTime;
                                }
                                catch (Exception ex)
                                {
                                    var error = ex;
                                    try
                                    {
                                        relatedDate = Convert.ToDateTime(DateTime.Parse(endDate.ToString())).ToString("MM/dd/yyyy hh:mm");
                                        accommodationAvailability.EndDate = DateTime.ParseExact(relatedDate, "MM/dd/yyyy hh:mm", CultureInfo.InvariantCulture);

                                    }
                                    catch (Exception ex1)
                                    {
                                        error = ex1;
                                        try
                                        {
                                            DateTime relatedD = DateTime.FromOADate(double.Parse(endDate));
                                            accommodationAvailability.EndDate = relatedD;
                                        }
                                        catch (Exception ex2)
                                        {
                                            error = ex2;
                                            await _logger.InsertLogAsync(LogLevel.Error, "Import Accommodation : EndDate must be in dd/MM/yyyy at Row " + iRow.ToString());
                                        }
                                    }
                                }
                                break;
                            case "Status":
                                string status = property.StringValue;
                                if (status.ToLower() == "closed")
                                    accommodationAvailability.Status = (int)ProductAvailabilityStatus.Closed;
                                else if (status.ToLower() == "booked")
                                    accommodationAvailability.Status = (int)ProductAvailabilityStatus.Booked;
                                else if (status.ToLower() == "available")
                                    accommodationAvailability.Status = (int)ProductAvailabilityStatus.Available;
                                else if (status.ToLower() == "notavailable")
                                    accommodationAvailability.Status = (int)ProductAvailabilityStatus.NotAvailable;
                                else if (status.ToLower() == "lowavailability")
                                    accommodationAvailability.Status = (int)ProductAvailabilityStatus.LowAvailability;
                                else if (status.ToLower() == "depositpaid")
                                    accommodationAvailability.Status = (int)ProductAvailabilityStatus.DepositPaid;
                                else if (status.ToLower() == "configuration")
                                    accommodationAvailability.Status = (int)ProductAvailabilityStatus.Configuration;
                                else
                                    accommodationAvailability.Status = 0;
                                break;
                            case "ProductCost":
                                accommodationAvailability.ProductCost = property.DecimalValue;
                                break;
                            case "OrderProductVarinatId":
                                accommodationAvailability.OrderItemId = property.IntValueNullable;
                                break;
                            case "Available":
                                accommodationAvailability.Available = property.IntValue;
                                break;
                            case "Remaining":
                                accommodationAvailability.Remaining = property.IntValue;
                                break;
                            case "OrderDescription":
                                accommodationAvailability.Description = property.StringValue;
                                break;
                            case "PurchaseNote":
                                accommodationAvailability.Note = property.StringValue;
                                break;
                            case "WaitingList":
                                accommodationAvailability.WaitingList = property.StringValue;
                                break;
                            case "Color":
                                string color = property.StringValue;
                                if (color.ToLower() == "green")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Green;
                                }
                                else if (color.ToLower() == "aqua")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Aqua;
                                }
                                else if (color.ToLower() == "aquamarine")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.AquaMarine;
                                }
                                else if (color.ToLower() == "black")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Black;
                                }
                                else if (color.ToLower() == "coral")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Coral;
                                }
                                else if (color.ToLower() == "indianred")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.IndianRed;
                                }
                                else if (color.ToLower() == "gray")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Gray;
                                }
                                else if (color.ToLower() == "lightgreen")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.LightGreen;
                                }
                                else if (color.ToLower() == "lime")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Lime;
                                }
                                else if (color.ToLower() == "maroon")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Maroon;
                                }
                                else if (color.ToLower() == "navy")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Navy;
                                }
                                else if (color.ToLower() == "olive")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Olive;
                                }
                                else if (color.ToLower() == "pink")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Pink;
                                }
                                else if (color.ToLower() == "purple")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Purple;
                                }
                                else if (color.ToLower() == "brown")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.Brown;
                                }
                                else if (color.ToLower() == "darkseagreen")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.DarkSeaGreen;
                                }
                                else if (color.ToLower() == "steelblue")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.SteelBlue;
                                }
                                else if (color.ToLower() == "orangered")
                                {
                                    accommodationAvailability.Color = (int)AccommodationAvailabilityColor.OrangeRed;
                                }
                                else
                                    accommodationAvailability.Color = 0;
                                break;
                            case "SKU":
                                string skuCheck = property.StringValue;
                                if (sku != skuCheck)
                                    await _logger.InsertLogAsync(LogLevel.Error, "Import Accommodation : SKU Does not match at Row " + iRow.ToString());
                                break;
                            case "BookingType":
                                string bookingType = property.StringValue;
                                int bookingTypeId = 0;
                                if (!string.IsNullOrWhiteSpace(bookingType))
                                    bookingTypeId = await _apolloCoreService.GetProductBookingTypeByIdAsync(bookingType);
                                accommodationAvailability.ProductTypeId = bookingTypeId;
                                break;
                            case "Update":
                                update = property.BooleanValue;
                                break;
                        }
                    }

                    bool isException = false;
                    ProductAvailability? accAvailabilityInsertOrUpdate = null;

                    if (await _apolloCoreService.IsAppointmentEventAsync(accommodationAvailability.ProductId) || 
                        await _apolloCoreService.IsAppointmentEventAsync(accommodationAvailability.ProductId))
                        accAvailabilityInsertOrUpdate = _productAvailabilityService.GetProductAvailabilityByDateTime(accommodationAvailability.ProductId, accommodationAvailability.RelatedDate, accommodationAvailability.EndDate, out isException);
                    else
                        accAvailabilityInsertOrUpdate = _productAvailabilityService.GetProductAvailabilityByDate(accommodationAvailability.ProductId, accommodationAvailability.RelatedDate, accommodationAvailability.EndDate, out isException);
                    
                    if (isException)
                        await _logger.InsertLogAsync(LogLevel.Error, "Multiple records found with same product and related date " + accommodationAvailability.RelatedDate + " and end date " + accommodationAvailability.EndDate + " at row " + iRow);

                    else if (update && accAvailabilityInsertOrUpdate != null)
                    {
                        // Update record here
                        accAvailabilityInsertOrUpdate.RelatedDate = accommodationAvailability.RelatedDate;
                        accAvailabilityInsertOrUpdate.EndDate = accommodationAvailability.EndDate;
                        accAvailabilityInsertOrUpdate.Status = accommodationAvailability.Status;
                        accAvailabilityInsertOrUpdate.ProductCost = accommodationAvailability.ProductCost;
                        accAvailabilityInsertOrUpdate.Available = accommodationAvailability.Available;
                        accAvailabilityInsertOrUpdate.Remaining = accommodationAvailability.Remaining;
                        accAvailabilityInsertOrUpdate.Description = accommodationAvailability.Description;
                        accAvailabilityInsertOrUpdate.Note = accommodationAvailability.Note;
                        accAvailabilityInsertOrUpdate.WaitingList = accommodationAvailability.WaitingList;
                        accAvailabilityInsertOrUpdate.Color = accommodationAvailability.Color;
                        accAvailabilityInsertOrUpdate.ProductTypeId = accommodationAvailability.ProductTypeId;
                        accAvailabilityInsertOrUpdate.IsDeleted = false;

                        await _productAvailabilityService.UpdateProductAvailabilityAsync(accAvailabilityInsertOrUpdate);
                    }
                    else if (!update && accAvailabilityInsertOrUpdate == null)
                    {
                        // Insert record here
                        accAvailabilityInsertOrUpdate = new ProductAvailability();
                        accAvailabilityInsertOrUpdate.ProductId = accommodationAvailability.ProductId;
                        accAvailabilityInsertOrUpdate.RelatedDate = accommodationAvailability.RelatedDate;
                        accAvailabilityInsertOrUpdate.EndDate = accommodationAvailability.EndDate;
                        accAvailabilityInsertOrUpdate.Description = accommodationAvailability.Description;
                        accAvailabilityInsertOrUpdate.Note = accommodationAvailability.Note;
                        accAvailabilityInsertOrUpdate.Status = accommodationAvailability.Status;
                        accAvailabilityInsertOrUpdate.ProductCost = accommodationAvailability.ProductCost;
                        accAvailabilityInsertOrUpdate.Available = accommodationAvailability.Available;
                        accAvailabilityInsertOrUpdate.Remaining = accommodationAvailability.Remaining;
                        accAvailabilityInsertOrUpdate.WaitingList = accommodationAvailability.WaitingList;
                        accAvailabilityInsertOrUpdate.Color = accommodationAvailability.Color;
                        accAvailabilityInsertOrUpdate.ProductTypeId = accommodationAvailability.ProductTypeId;
                        accAvailabilityInsertOrUpdate.IsDeleted = false;

                        await _productAvailabilityService.InsertProductAvailabilityAsync(accAvailabilityInsertOrUpdate);
                    }
                }
                else
                {
                    await _logger.InsertLogAsync(LogLevel.Error, "Import Accommodation : Product not found with SKU  " + sku + "at Row " + iRow.ToString());
                }
            }
            catch (Exception ex)
            {
                var error = ex;
                await _logger.InsertLogAsync(LogLevel.Error, "Import : something wrong at row  " + iRow);
            }

            iRow++;

        }
    }

    #endregion

}