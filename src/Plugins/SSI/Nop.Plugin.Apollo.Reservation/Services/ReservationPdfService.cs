using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Vendors;
using Nop.Core.Infrastructure;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Html;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Topics;
using Nop.Services.Vendors;

using iTextSharp.text;
using iTextSharp.text.pdf;

using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Services;

public class ReservationPdfService : ApolloPdfService, IReservationPdfService
{

    #region Fields

    protected readonly ApolloReservationSettings _apolloReservationSettings;

    #endregion

    #region Ctor

    public ReservationPdfService(AddressSettings addressSettings,
        CatalogSettings catalogSettings,
        CurrencySettings currencySettings,
        IAddressService addressService,
        IAttributeFormatter<AddressAttribute, AddressAttributeValue> addressAttributeFormatter,
        ICountryService countryService,
        ICurrencyService currencyService,
        IDateTimeHelper dateTimeHelper,
        IGiftCardService giftCardService,
        IHtmlFormatter htmlFormatter,
        ILanguageService languageService,
        ILocalizationService localizationService,
        IMeasureService measureService,
        INopFileProvider fileProvider,
        IOrderService orderService,
        IPaymentPluginManager paymentPluginManager,
        IPaymentService paymentService,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductService productService,
        IRewardPointService rewardPointService,
        ISettingService settingService,
        IShipmentService shipmentService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        IStoreService storeService,
        IThumbService thumbService,
        IVendorService vendorService,
        IWorkContext workContext,
        PdfSettings pdfSettings,
        MeasureSettings measureSettings,
        TaxSettings taxSettings,
        VendorSettings vendorSettings,
        IWebHelper webHelper,
        ITopicService topicService,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IProductAttributeFormatter productAttributeFormatter, 
        IApolloCoreService apolloCoreService,
        ApolloCoreSettings apolloCoreSettings,
        ApolloReservationSettings apolloReservationSettings) : base(pdfSettings,
            addressSettings,
            catalogSettings,
            currencySettings,
            addressService,
            addressAttributeFormatter,
            countryService,
            currencyService,
            dateTimeHelper,
            giftCardService,
            htmlFormatter,
            languageService,
            localizationService,
            measureService,
            fileProvider,
            orderService,
            paymentPluginManager,
            paymentService,
            pictureService,
            priceFormatter,
            productService,
            rewardPointService,
            settingService,
            shipmentService,
            stateProvinceService,
            storeContext,
            storeService,
            thumbService,
            vendorService,
            workContext,
            measureSettings,
            taxSettings,
            vendorSettings,
            webHelper,
            topicService,
            productAttributeParser,
            productAttributeService,
            productAttributeFormatter,
            apolloCoreService,
            apolloCoreSettings)
    {
        _apolloReservationSettings = apolloReservationSettings;
    }

    #endregion

    #region Utilities

    public partial class ReservationPageHeaderFooter : PageHeaderFooter
    {
        public ReservationPageHeaderFooter()
        {
        }

        public override void OnStartPage(PdfWriter writer, Document document)
        {
            var reservationPdfService = EngineContext.Current.Resolve<IReservationPdfService>();

            if (ReportTypeName.Contains("DailyReport"))
                reservationPdfService.PrintDailyFormattedHeader(document).Wait();
            else if (ReportTypeName.Contains("ParticipantReport"))
                reservationPdfService.PrintParticipantReportFormattedHeader(document).Wait();
            else if (ReportTypeName.Contains("AppointmentReport"))
                reservationPdfService.PrintAppointmentReportFormattedHeader(document).Wait();
            else if (ReportTypeName.Contains("OrdersReport"))
                reservationPdfService.PrintOrdersFormattedHeader(document).Wait();
        }
    }

    protected async Task PrintProducts(int vendorId, Language lang, Font titleFont, Document doc, Font font, Font attributesFont)
     {
        var productsHeader = new PdfPTable(1)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };

        var count = 3;

        var headerTable = new PdfPTable(count)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };

        var widths = new Dictionary<int, int[]>
        {
            { 3, new[] { 50, 45, 30 } }
           
        };

        headerTable.SetWidths(lang.Rtl ? widths[count].Reverse().ToArray() : widths[count]);

        // Report Name

        var cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport", lang, titleFont);
        //cellProductItem.BackgroundColor = BaseColor.LightGray;
        //cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        cellProductItem.Border = Rectangle.NO_BORDER;
        headerTable.AddCell(cellProductItem);

        //SKU       
        
        cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Category", lang, titleFont);
        //cellProductItem.BackgroundColor = BaseColor.LightGray;
        //cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        cellProductItem.Border = Rectangle.NO_BORDER;
        headerTable.AddCell(cellProductItem);


        //Vendor name
        var datestring = "Date: "+ DateTime.UtcNow;
        cellProductItem = GetPdfCell(datestring, titleFont);
        cellProductItem.Border = Rectangle.NO_BORDER;
        headerTable.AddCell(cellProductItem);


        doc.Add(headerTable);
        doc.Add(new Paragraph(" "));
 
    }

    #endregion

    #region Methods

    #region Daily Report

    public async Task PrintDailyReportPdf(Stream stream, IList<OrderItem> orderItems, int languageId = 0, int vendorId = 0, DateTime? reportDate = null)
    {
        ArgumentNullException.ThrowIfNull(stream);

        ArgumentNullException.ThrowIfNull(orderItems);

        var store = await _storeContext.GetCurrentStoreAsync();

        ReportTypeName = "DailyReport";

        //fonts
        Font = GetFont(_apolloReservationSettings.FontFileName);
        TitleFont = GetFont(_apolloReservationSettings.FontFileName);
        LargeTitleFont = GetFont(_apolloReservationSettings.FontFileName);
        AttributesFont = GetFont(_apolloReservationSettings.FontFileName);

        TitleFont.SetStyle(Font.BOLD);
        TitleFont.Color = BaseColor.Black;
        LargeTitleFont.SetStyle(Font.BOLD);
        LargeTitleFont.Color = BaseColor.Black;
        AttributesFont.SetStyle(Font.ITALIC);

        var lang = await _languageService.GetLanguageByIdAsync(languageId == 0 ? 1 : languageId);

        if (lang == null || !lang.Published)
            lang = await _workContext.GetWorkingLanguageAsync();

        FooterDetails = "Address";
        if (store != null)
            FooterDetails = store.Name + " - ";

        var pageSize = PageSize.A4;
        if (_pdfSettings.LetterPageSizeEnabled)
            pageSize = PageSize.Letter;

        FooterDetails += await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.PdfReport.Address", lang.Id);

        Document = new Document(pageSize);
        var pdfWriter = PdfWriter.GetInstance(Document, stream);

        Document.SetMargins(25, 25, 20, 40);

        Document.Open();

        pdfWriter.PageEvent = new PageHeaderFooter();

        var localReportDate = DateTime.UtcNow;
        if (reportDate.HasValue)
            localReportDate = reportDate.Value;

        await PrintDailyReportHeaderAsync(HeadingItem, "Plugin.Apollo.Reservation.Admin.PdfReport.DailyReport",
            "Plugin.Apollo.Reservation.Admin.PdfReport.Course", _pdfSettings, lang, localReportDate);
        await PrintDailyFormattedHeader(Document);

        var productsHeader = new PdfPTable(1)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };

        var count = 5;

        var productsTable = new PdfPTable(count)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };

        var widths = new Dictionary<int, int[]>
            {
                { 4, new[] { 50, 20, 10, 20 } },
                { 5, new[] { 15, 40, 10, 20, 15 } },
                { 6, new[] { 40, 13, 13, 12, 10, 12 } },
                { 7, new[] { 40, 13, 13, 12, 10, 12 } }
            };

        productsTable.SetWidths(lang.Rtl ? widths[count].Reverse().ToArray() : widths[count]);

        //Customer

        var cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Customer", lang, Font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        //Order Details

        cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.OrderDetails", lang, Font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        //Payment 

        cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Payment", lang, Font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        // Paid Date

        cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.PaidDate", lang, Font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        // Payment Method

        cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Method", lang, Font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        foreach (var orderItem in orderItems)
        {
            var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
            var pdfSettingsByStore = await _settingService.LoadSettingAsync<PdfSettings>(order.StoreId);

            var p = await _productService.GetProductByIdAsync(orderItem.ProductId);

            // a vendor should have access only to his products
            if (vendorId > 0 && p.VendorId != vendorId)
                continue;

            // Customer
            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
            var customerId = billingAddress.FirstName + billingAddress.LastName;
            cellProductItem = GetPdfCell(customerId, Font);

            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            productsTable.AddCell(cellProductItem);

            var pAttribTable = new PdfPTable(1) { RunDirection = GetDirection(lang) };
            pAttribTable.DefaultCell.Border = Rectangle.NO_BORDER;

            // Order Details
            var getParentProduct = await _productService.GetProductByIdAsync(p.ParentGroupedProductId);
            if (getParentProduct != null)
            {
                pAttribTable.AddCell(new Paragraph(getParentProduct.Name, Font));
                cellProductItem.AddElement(new Paragraph(getParentProduct.Name, Font));
            }

            var name = await _localizationService.GetLocalizedAsync(p, x => x.Name, lang.Id);
            pAttribTable.AddCell(new Paragraph(name, Font));
            cellProductItem.AddElement(new Paragraph(name, Font));
            // Product Attributes
            if (!string.IsNullOrEmpty(orderItem.AttributeDescription))
            {
                var attributesParagraph =
                    new Paragraph(_htmlFormatter.ConvertHtmlToPlainText(orderItem.AttributeDescription, true, true), AttributesFont);
                pAttribTable.AddCell(attributesParagraph);
            }
            productsTable.AddCell(pAttribTable);

            // Payment Status                
            var paymentStatus = await _localizationService.GetLocalizedEnumAsync(order.PaymentStatus);
            cellProductItem = GetPdfCell(paymentStatus, Font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

            //Paid Date
            string paidDateUtc = "Not Paid";
            if (order.PaidDateUtc.HasValue)
            {
                //Payment Status
                paidDateUtc = order.PaidDateUtc.Value.ToString();
            }

            cellProductItem = GetPdfCell(paidDateUtc, Font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

            //Payment Method
            var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(order.PaymentMethodSystemName);
            var paymentMethodFriendlyName = paymentMethod != null ?
                await _localizationService.GetLocalizedFriendlyNameAsync(paymentMethod, lang.Id) :
                (order.PaymentMethodSystemName == null ? string.Empty : order.PaymentMethodSystemName);

            cellProductItem = GetPdfCell(paymentMethodFriendlyName, Font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

        }

        Document.Add(productsTable);

        Document.Close();
    }

    /// <summary>
    /// Print header
    /// </summary>
    /// <param name="pdfSettingsByStore">PDF settings</param>
    /// <param name="lang">Language</param>
    /// <param name="order">Order</param>
    /// <param name="font">Text font</param>
    /// <param name="titleFont">Title font</param>
    /// <param name="doc">Document</param>
    public async Task PrintDailyReportHeaderAsync(OrderItem headingItem, string reportName, string reportDetails, PdfSettings pdfSettingsByStore, Language lang, DateTime reporDate)
    {
        TitleFont.Size = 16;
        LargeTitleFont.Size = 24;

        Language = lang;

        //logo
        LogoPicture = await _pictureService.GetPictureByIdAsync(pdfSettingsByStore.LogoPictureId);
        LogoExists = LogoPicture != null;

        //header
        var headerTable = new PdfPTable(LogoExists ? 2 : 1)
        {
            RunDirection = GetDirection(lang)
        };
        headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
        headerTable.WidthPercentage = 100f;

        if (LogoExists)
            headerTable.SetWidths(new[] { 65, 35 });

        var store = await _storeContext.GetCurrentStoreAsync();
        //store info
        var anchor = new Anchor(store.Url.Trim('/'), Font)
        {
            Reference = store.Url
        };

        ReportName = await _localizationService.GetResourceAsync(reportName, lang.Id, defaultValue: "Report Name");

        ReportDate = await _apolloCoreService.GetLocalisedDateTimeAsync(reporDate, lang);
    }

    public async Task PrintDailyFormattedHeader(Document document)
    {

        //header
        var headerTable = new PdfPTable(LogoExists ? 2 : 1)
        {
            RunDirection = GetDirection(Language)
        };

        headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
        headerTable.WidthPercentage = 100f;

        if (LogoExists)
            headerTable.SetWidths(new[] { 65, 35 });

        var store = await _storeContext.GetCurrentStoreAsync();
        //store info
        var anchor = new Anchor(store.Url.Trim('/'), Font)
        {
            Reference = store.Url
        };

        var cellHeader = GetPdfCell(ReportName, TitleFont);
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.Phrase.Add(new Phrase(anchor));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));

        cellHeader.Phrase.Add(await GetParagraphAsync("Plugin.Apollo.Reservation.Admin.PdfReport.ReportDate", Language, Font, ReportDate));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.HorizontalAlignment = Element.ALIGN_LEFT;
        cellHeader.Border = Rectangle.NO_BORDER;

        headerTable.AddCell(cellHeader);

        var cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER };

        //logo           
        if (LogoExists)
        {
            var logoFilePath = await GetThumbLocalPathAsync(LogoPicture, 0, false);
            var logo = Image.GetInstance(logoFilePath);
            float size = 100;
            if (_apolloReservationSettings.LogoSize != 0)
                size = _apolloReservationSettings.LogoSize;
            logo.ScaleToFit(size, size);
            logo.Border = 0;

            cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER };
            cellLogo.VerticalAlignment = Cell.ALIGN_TOP;
            cellLogo.HorizontalAlignment = Cell.ALIGN_RIGHT;
            cellLogo.AddElement(logo);
            headerTable.AddCell(cellLogo);

            var cellPromoLeftHeader = GetPdfCell(" ", TitleFont);
            cellPromoLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellPromoLeftHeader.Border = Rectangle.NO_BORDER;
            headerTable.AddCell(cellPromoLeftHeader);

            var cellPromoRightHeader = GetPdfCell("   " + ReportPromo, TitleFont);
            cellPromoRightHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellPromoRightHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellPromoRightHeader.Border = Rectangle.NO_BORDER;
            headerTable.AddCell(cellPromoRightHeader);
        }

        var cellEventLeftHeader = GetPdfCell(ReportDetails, TitleFont);
        cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellEventLeftHeader.VerticalAlignment = Element.ALIGN_BOTTOM;
        cellEventLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
        cellEventLeftHeader.Border = Rectangle.NO_BORDER;

        if (!string.IsNullOrEmpty(ProductAttributes))
        {
            var attributesParagraph = new Paragraph(ProductAttributes, AttributesFont);
            cellEventLeftHeader.Phrase.Add(attributesParagraph);
            cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
        }

        headerTable.AddCell(cellEventLeftHeader);

        var cellEventRightHeader = GetPdfCell(" ", TitleFont);
        cellEventRightHeader.HorizontalAlignment = Element.ALIGN_LEFT;
        cellEventRightHeader.Border = Rectangle.NO_BORDER;
        headerTable.AddCell(cellEventRightHeader);

        document.Add(headerTable);
    }

    #endregion

    #region Orders Report

    public async Task PrintOrdersToPdf(Stream stream, IList<OrderItem> orderItems, int languageId = 0, int vendorId = 0, DateTime? reportDate = null)
    {
        ArgumentNullException.ThrowIfNull(stream);

        ArgumentNullException.ThrowIfNull(orderItems);

        var store = await _storeContext.GetCurrentStoreAsync();

        ReportTypeName = "OrdersReport";

        //fonts
        Font = GetFont(_apolloReservationSettings.FontFileName);
        TitleFont = GetFont(_apolloReservationSettings.FontFileName);
        LargeTitleFont = GetFont(_apolloReservationSettings.FontFileName);
        AttributesFont = GetFont(_apolloReservationSettings.FontFileName);

        TitleFont.SetStyle(Font.BOLD);
        TitleFont.Color = BaseColor.Black;
        LargeTitleFont.SetStyle(Font.BOLD);
        LargeTitleFont.Color = BaseColor.Black;
        AttributesFont.SetStyle(Font.ITALIC);

        var lang = await _languageService.GetLanguageByIdAsync(languageId == 0 ? 1 : languageId);

        if (lang == null || !lang.Published)
            lang = await _workContext.GetWorkingLanguageAsync();

        FooterDetails = "Address";
        if (store != null)
            FooterDetails = store.Name + " - ";

        var pageSize = PageSize.A4;
        if (_pdfSettings.LetterPageSizeEnabled)
            pageSize = PageSize.Letter;

        if (_apolloReservationSettings.ReportType == "1")
        {
            pageSize = pageSize.Rotate();
            var formatText = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.PdfReport.ReportDate", lang.Id);
            FooterDetails = string.Format(formatText, await _apolloCoreService.GetLocalisedDateTimeAsync(DateTime.UtcNow, lang));
        }
        else if (_apolloReservationSettings.ReportType == "2")
        {
            FooterDetails += await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.PdfReport.Address", lang.Id);
        }
        else
        {
            throw new ArgumentNullException("Invalid Report Type - Check Setting ApolloReservationSettings.ReportType");
        }

        Document = new Document(pageSize);
        var pdfWriter = PdfWriter.GetInstance(Document, stream);

        Document.SetMargins(25, 25, 20, 40);

        Document.Open();

        pdfWriter.PageEvent = new PageHeaderFooter();

        var localReportDate = DateTime.UtcNow;
        if (reportDate.HasValue)
            localReportDate = reportDate.Value;

        await FormatOrdersReportHeaderAsync(HeadingItem, "Plugin.Apollo.Reservation.Admin.PdfReport.OrderList",
            "Plugin.Apollo.Reservation.Admin.PdfReport.Course", _pdfSettings, lang, localReportDate);
        await PrintOrdersFormattedHeader(Document);

        var productsHeader = new PdfPTable(1)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };

        var count = 5;

        var productsTable = new PdfPTable(count)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };

        var widths = new Dictionary<int, int[]>
            {
                { 4, new[] { 50, 20, 10, 20 } },
                { 5, new[] { 15, 40, 10, 20, 15 } },
                { 6, new[] { 40, 13, 13, 12, 10, 12 } },
                { 7, new[] { 40, 13, 13, 12, 10, 12 } }
            };

        productsTable.SetWidths(lang.Rtl ? widths[count].Reverse().ToArray() : widths[count]);

        //Customer

        var cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Customer", lang, Font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        //Order Details

        cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.OrderDetails", lang, Font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        //Payment 

        cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Payment", lang, Font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        // Paid Date

        cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.PaidDate", lang, Font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        // Payment Method

        cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Method", lang, Font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        foreach (var orderItem in orderItems)
        {
            var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
            var pdfSettingsByStore = await _settingService.LoadSettingAsync<PdfSettings>(order.StoreId);

            var p = await _productService.GetProductByIdAsync(orderItem.ProductId);

            // a vendor should have access only to his products
            if (vendorId > 0 && p.VendorId != vendorId)
                continue;

            // Customer
            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
            var customerId = billingAddress.FirstName + billingAddress.LastName;
            cellProductItem = GetPdfCell(customerId, Font);

            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            productsTable.AddCell(cellProductItem);

            var pAttribTable = new PdfPTable(1) { RunDirection = GetDirection(lang) };
            pAttribTable.DefaultCell.Border = Rectangle.NO_BORDER;

            // Order Details
            var getParentProduct = await _productService.GetProductByIdAsync(p.ParentGroupedProductId);
            if (getParentProduct != null)
            {
                pAttribTable.AddCell(new Paragraph(getParentProduct.Name, Font));
                cellProductItem.AddElement(new Paragraph(getParentProduct.Name, Font));
            }

            var name = await _localizationService.GetLocalizedAsync(p, x => x.Name, lang.Id);
            pAttribTable.AddCell(new Paragraph(name, Font));
            cellProductItem.AddElement(new Paragraph(name, Font));
            // Product Attributes
            if (!string.IsNullOrEmpty(orderItem.AttributeDescription))
            {
                var attributesParagraph =
                    new Paragraph(_htmlFormatter.ConvertHtmlToPlainText(orderItem.AttributeDescription, true, true), AttributesFont);
                pAttribTable.AddCell(attributesParagraph);
            }
            productsTable.AddCell(pAttribTable);

            // Payment Status                
            var paymentStatus = await _localizationService.GetLocalizedEnumAsync(order.PaymentStatus);
            cellProductItem = GetPdfCell(paymentStatus, Font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

            //Paid Date
            string paidDateUtc = "Not Paid";
            if (order.PaidDateUtc.HasValue)
            {
                //Payment Status
                paidDateUtc = order.PaidDateUtc.Value.ToString();
            }

            cellProductItem = GetPdfCell(paidDateUtc, Font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

            //Payment Method
            var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(order.PaymentMethodSystemName);
            var paymentMethodFriendlyName = paymentMethod != null ?
                await _localizationService.GetLocalizedFriendlyNameAsync(paymentMethod, lang.Id) :
                (order.PaymentMethodSystemName == null ? string.Empty : order.PaymentMethodSystemName);

            cellProductItem = GetPdfCell(paymentMethodFriendlyName, Font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

        }

        Document.Add(productsTable);

        Document.Close();
    }

    /// <summary>
    /// Format header
    /// </summary>
    /// <param name="headingItem">Order item</param>
    /// <param name="reportName">Report name</param>
    /// <param name="reportDetails">Report details</param>
    /// <param name="pdfSettingsByStore">Pdf dettings</param>
    /// <param name="lang">Language</param>
    /// <param name="reporDate">Repor date</param>
    public async Task FormatOrdersReportHeaderAsync(OrderItem headingItem, string reportName, string reportDetails, PdfSettings pdfSettingsByStore, Language lang, DateTime reporDate)
    {
        TitleFont.Size = 16;
        LargeTitleFont.Size = 24;

        Language = lang;

        //logo
        LogoPicture = await _pictureService.GetPictureByIdAsync(pdfSettingsByStore.LogoPictureId);
        LogoExists = LogoPicture != null;

        //header
        var headerTable = new PdfPTable(LogoExists ? 2 : 1)
        {
            RunDirection = GetDirection(lang)
        };
        headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
        headerTable.WidthPercentage = 100f;

        if (_apolloReservationSettings.ReportType == "1")
        {
            if (LogoExists)
                headerTable.SetWidths(new[] { 70, 30 });

            var store = await _storeContext.GetCurrentStoreAsync();
            //store info
            var anchor = new Anchor(store.Url.Trim('/'), Font)
            {
                Reference = store.Url
            };

            ReportName = await _localizationService.GetResourceAsync(reportName, lang.Id, defaultValue: "Report Name");

            ReportDate = await _apolloCoreService.GetLocalisedDateTimeAsync(reporDate, lang);

        }
        else if (_apolloReservationSettings.ReportType == "2")
        {
            if (LogoExists)
                headerTable.SetWidths(new[] { 65, 35 });

            var store = await _storeContext.GetCurrentStoreAsync();
            //store info
            var anchor = new Anchor(store.Url.Trim('/'), Font)
            {
                Reference = store.Url
            };

            ReportName = await _localizationService.GetResourceAsync(reportName, lang.Id, defaultValue: "Report Name");

            ReportDate = await _apolloCoreService.GetLocalisedDateTimeAsync(reporDate, lang);

        }
    }

    /// <summary>
    /// Print header
    /// </summary>
    /// <param name="document">Document</param>
    public async Task PrintOrdersFormattedHeader(Document document)
    {

        //header
        var headerTable = new PdfPTable(LogoExists ? 2 : 1)
        {
            RunDirection = GetDirection(Language)
        };

        headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
        headerTable.WidthPercentage = 100f;

        if (_apolloReservationSettings.ReportType == "1")
        {
            if (LogoExists)
                headerTable.SetWidths(new[] { 70, 30 });
        }
        else if (_apolloReservationSettings.ReportType == "2")
        {
            if (LogoExists)
                headerTable.SetWidths(new[] { 65, 35 });
        }

        var store = await _storeContext.GetCurrentStoreAsync();
        //store info
        var anchor = new Anchor(store.Url.Trim('/'), Font)
        {
            Reference = store.Url
        };

        var cellHeader = GetPdfCell(ReportName, TitleFont);
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.Phrase.Add(new Phrase(anchor));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));

        cellHeader.Phrase.Add(await GetParagraphAsync("Plugin.Apollo.Reservation.Admin.PdfReport.ReportDate", Language, Font, ReportDate));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.HorizontalAlignment = Element.ALIGN_LEFT;
        cellHeader.Border = Rectangle.NO_BORDER;

        headerTable.AddCell(cellHeader);

        var cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER };

        //logo           
        if (LogoExists)
        {
            var logoFilePath = await GetThumbLocalPathAsync(LogoPicture, 0, false);
            var logo = Image.GetInstance(logoFilePath);
            float size = 100;
            if (_apolloReservationSettings.LogoSize != 0)
                size = _apolloReservationSettings.LogoSize;
            logo.ScaleToFit(size, size);
            logo.Border = 0;

            cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER };
            cellLogo.VerticalAlignment = Cell.ALIGN_TOP;
            cellLogo.HorizontalAlignment = Cell.ALIGN_RIGHT;
            cellLogo.AddElement(logo);
            headerTable.AddCell(cellLogo);

            var cellPromoLeftHeader = GetPdfCell(" ", TitleFont);
            cellPromoLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellPromoLeftHeader.Border = Rectangle.NO_BORDER;
            headerTable.AddCell(cellPromoLeftHeader);

            var cellPromoRightHeader = GetPdfCell("   " + ReportPromo, TitleFont);
            cellPromoRightHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellPromoRightHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellPromoRightHeader.Border = Rectangle.NO_BORDER;
            headerTable.AddCell(cellPromoRightHeader);
        }

        var cellEventLeftHeader = GetPdfCell(ReportDetails, TitleFont);
        cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellEventLeftHeader.VerticalAlignment = Element.ALIGN_BOTTOM;
        cellEventLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
        cellEventLeftHeader.Border = Rectangle.NO_BORDER;

        headerTable.AddCell(cellEventLeftHeader);

        var cellEventRightHeader = GetPdfCell(" ", TitleFont);
        cellEventRightHeader.HorizontalAlignment = Element.ALIGN_LEFT;
        cellEventRightHeader.Border = Rectangle.NO_BORDER;
        headerTable.AddCell(cellEventRightHeader);

        document.Add(headerTable);

    }

    #endregion

    #region Participant Report

    public async Task PrintParticipantListToPdf(Stream stream, IList<OrderItem> orderItems, int languageId = 0, int vendorId = 0)
    {
        ArgumentNullException.ThrowIfNull(stream);

        ArgumentNullException.ThrowIfNull(orderItems);

        var store = await _storeContext.GetCurrentStoreAsync();

        ReportTypeName = "ParticipantReport";

        //fonts
        Font = GetFont(_apolloReservationSettings.FontFileName);
        TitleFont = GetFont(_apolloReservationSettings.FontFileName);
        LargeTitleFont = GetFont(_apolloReservationSettings.FontFileName);
        AttributesFont = GetFont(_apolloReservationSettings.FontFileName);

        TitleFont.SetStyle(Font.BOLD);
        TitleFont.Color = BaseColor.Black;
        LargeTitleFont.SetStyle(Font.BOLD);
        LargeTitleFont.Color = BaseColor.Black;
        AttributesFont.SetStyle(Font.ITALIC);

        var boldFont = Font;
        boldFont.SetStyle(Font.BOLD);
        boldFont.Color = BaseColor.Black;

        var lang = await _languageService.GetLanguageByIdAsync(languageId == 0 ? 1 : languageId);

        if (lang == null || !lang.Published)
            lang = await _workContext.GetWorkingLanguageAsync();

        FooterDetails = "Address";
        if (store != null)
            FooterDetails = store.Name + " - ";

        var pageSize = PageSize.A4;
        if (_pdfSettings.LetterPageSizeEnabled)
            pageSize = PageSize.Letter;

        if (_apolloReservationSettings.ReportType == "1")
        {
            pageSize = pageSize.Rotate();
            var formatText = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.PdfReport.ReportDate", lang.Id);
            FooterDetails = string.Format(formatText, await _apolloCoreService.GetLocalisedDateTimeAsync(DateTime.UtcNow, lang));
        }
        else if (_apolloReservationSettings.ReportType == "2")
        {
            FooterDetails += await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.PdfReport.Address", lang.Id);
        }
        else
        {
            throw new ArgumentNullException("Invalid Report Type - Check Setting ApolloReservationSettings.ReportType");
        }

        Document = new Document(pageSize);
        var pdfWriter = PdfWriter.GetInstance(Document, stream);

        Document.SetMargins(25, 25, 20, 40);

        Document.Open();

        pdfWriter.PageEvent = new PageHeaderFooter();

        var orderItemsFullList = new List<OrderItem>();

        // Add multiple items for Order Quantity
        foreach (var orderItem in orderItems)
        {
            if (orderItem.Quantity == 1)
                orderItemsFullList.Add(orderItem);
            else
            {
                for (int i = 0; i < orderItem.Quantity; i++)
                    orderItemsFullList.Add(orderItem);
            }
        }

        //var productGroups = new List<dynamic>();
        var orderItemsList = await orderItemsFullList.SelectAwait(async x => new
        {
            OrderItem = x,
            ProductId = x.ProductId,
            ProductName = _productService.GetProductByIdAsync(x.ProductId).Result.Name,
            CustomerLastName = await GetCustomerLastNameAsync(x),
            CustomerFirstName = await GetCustomerFirstNameAsync(x),
            AttributeDescription = x.AttributeDescription,
            AttributesXml = x.AttributesXml,
            OrderId = x.OrderId,
        }).ToListAsync();


        var productGroups = orderItemsList.GroupBy(x => x.AttributeDescription);

        bool first = true;
        foreach (var group in productGroups)
        {

            var headerItem = group.First();

            HeadingItem = headerItem.OrderItem;
            await FormatParticipantReportHeaderAsync(HeadingItem, "Plugin.Apollo.Reservation.Admin.PdfReport.ParticipantList",
                    "Plugin.Apollo.Reservation.Admin.PdfReport.Course", _pdfSettings, lang, DateTime.UtcNow);

            if (first)
            {
                await PrintParticipantReportFormattedHeader(Document);
                first = false;
            }
            else
            {
                Document.NewPage();
            }

            var count = 6;

            var productsTable = new PdfPTable(count)
            {
                RunDirection = GetDirection(lang),
                WidthPercentage = 100f,
                HeaderRows = 1
            };

            var widths = new Dictionary<int, int[]>
            {
                { 6, new[] { 10, 10, 20, 7, 10, 20 } },
            };

            productsTable.SetWidths(lang.Rtl ? widths[count].Reverse().ToArray() : widths[count]);

            //Customer

            var cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.LastName", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.FirstName", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Street", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Postcode", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Suburb", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Signature", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            var orderedGroup = group.OrderBy(x => x.CustomerLastName).ThenBy(x => x.CustomerFirstName);

            foreach (var orderItem in orderedGroup)
            {
                var customerAttributeName = string.Empty;
                var attributesXml = string.Empty;

                var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
                var pdfSettingsByStore = await _settingService.LoadSettingAsync<PdfSettings>(order.StoreId);

                var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
                if (product != null)
                {

                    // a vendor should have access only to his products
                    if (vendorId > 0 && product.VendorId != vendorId)
                        continue;

                    // Customer
                    var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
                    if (billingAddress != null)
                    {
                        var street = string.Empty;
                        if (!string.IsNullOrEmpty(billingAddress.Address1))
                            street = billingAddress.Address1;

                        if (!string.IsNullOrEmpty(billingAddress.Address2))
                            street += " " + billingAddress.Address1;

                        var postcode = string.Empty;
                        if (!string.IsNullOrEmpty(billingAddress.ZipPostalCode))
                            postcode = billingAddress.ZipPostalCode;

                        var city = string.Empty;
                        if (!string.IsNullOrEmpty(billingAddress.City))
                            city = billingAddress.City;

                        cellProductItem = GetPdfCell(orderItem.CustomerLastName, Font);
                        cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                        cellProductItem.FixedHeight = 20f;
                        productsTable.AddCell(cellProductItem);

                        cellProductItem = GetPdfCell(orderItem.CustomerFirstName, Font);
                        cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                        cellProductItem.FixedHeight = 20f;
                        productsTable.AddCell(cellProductItem);

                        cellProductItem = GetPdfCell(street, Font);
                        cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                        cellProductItem.FixedHeight = 20f;
                        productsTable.AddCell(cellProductItem);

                        cellProductItem = GetPdfCell(postcode, Font);
                        cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                        cellProductItem.FixedHeight = 20f;
                        productsTable.AddCell(cellProductItem);

                        cellProductItem = GetPdfCell(city, Font);
                        cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                        cellProductItem.FixedHeight = 20f;
                        productsTable.AddCell(cellProductItem);

                        cellProductItem = GetPdfCell(string.Empty, Font);
                        cellProductItem.FixedHeight = 20f;
                        productsTable.AddCell(cellProductItem);
                    }
                }
            }

            Document.Add(productsTable);

        }

        Document.Close();
    }

    /// <summary>
    /// Format header
    /// </summary>
    /// <param name="headingItem">Order item</param>
    /// <param name="reportName">Report name</param>
    /// <param name="reportDetails">Report details</param>
    /// <param name="pdfSettingsByStore">Pdf dettings</param>
    /// <param name="lang">Language</param>
    /// <param name="reporDate">Repor date</param>
    public async Task FormatParticipantReportHeaderAsync(OrderItem headingItem, string reportName, string reportDetails, PdfSettings pdfSettingsByStore, Language lang, DateTime reporDate)
    {
        TitleFont.Size = 16;
        LargeTitleFont.Size = 24;

        Language = lang;

        //logo
        LogoPicture = await _pictureService.GetPictureByIdAsync(pdfSettingsByStore.LogoPictureId);
        LogoExists = LogoPicture != null;

        //header
        var headerTable = new PdfPTable(LogoExists ? 2 : 1)
        {
            RunDirection = GetDirection(lang)
        };
        headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
        headerTable.WidthPercentage = 100f;

        if (_apolloReservationSettings.ReportType == "1")
        {
            if (LogoExists)
                headerTable.SetWidths(new[] { 70, 30 });

            //store info         
            var store = await _storeContext.GetCurrentStoreAsync();
            var customer = await _workContext.GetCurrentCustomerAsync();

            ReportName = await _localizationService.GetResourceAsync(reportName, lang.Id, defaultValue: "Report Name");

            if (headingItem != null)
            {
                string name = store.Name;
                var product = await _productService.GetProductByIdAsync(headingItem.ProductId);
                if (product != null)
                {
                    string? attributesXml = headingItem.AttributesXml;

                    (_, attributesXml, ProductAttributes) = await GetCustomerNameAttribute(ApolloDefaults.CustomerFirstName, attributesXml, product, true);
                    (_, attributesXml, ProductAttributes) = await GetCustomerNameAttribute(ApolloDefaults.CustomerLastName, attributesXml, product, true);

                    name = product.Name;

                    if (_apolloReservationSettings.DisplayGroupProductName)
                    {
                        if (product.ParentGroupedProductId != 0)
                        {
                            product = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
                            if (product != null)
                                name = product.Name + " - " + name;
                        }
                    }

                    ProductName = string.Format(await _localizationService.GetResourceAsync(reportDetails, lang.Id), name);
                }
            }
            else
            {
                ReportDetails = string.Format(await _localizationService.GetResourceAsync(reportDetails, lang.Id), reportDetails);
            }

        }
        else if (_apolloReservationSettings.ReportType == "2")
        {
            if (LogoExists)
                headerTable.SetWidths(new[] { 65, 35 });

            var store = await _storeContext.GetCurrentStoreAsync();
            //store info
            var anchor = new Anchor(store.Url.Trim('/'), Font)
            {
                Reference = store.Url
            };

            ReportName = await _localizationService.GetResourceAsync(reportName, lang.Id, defaultValue: "Report Name");

            ReportDate = await _apolloCoreService.GetLocalisedDateTimeAsync(reporDate, lang);

            if (headingItem != null)
            {
                string name = store.Name;
                var product = await _productService.GetProductByIdAsync(headingItem.ProductId);
                if (product != null)
                {
                    if (_apolloReservationSettings.DisplayGroupProductName)
                    {
                        name = product.Name;
                        if (product.ParentGroupedProductId != 0)
                        {
                            product = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
                            if (product != null)
                                name = product.Name + " - " + name;
                        }
                    }
                }

                ReportDetails = string.Format(await _localizationService.GetResourceAsync(reportDetails, lang.Id), name);

                // Product Attributes
                if (!string.IsNullOrEmpty(headingItem.AttributeDescription))
                    ProductAttributes = _htmlFormatter.ConvertHtmlToPlainText(headingItem.AttributeDescription, true, true);
            }
            else
            {
                ReportDetails = string.Format(await _localizationService.GetResourceAsync(reportDetails, lang.Id), reportDetails);
            }

        }
    }

    /// <summary>
    /// Print header
    /// </summary>
    /// <param name="document">Document</param>
    public async Task PrintParticipantReportFormattedHeader(Document document)
    {

        //header
        var headerTable = new PdfPTable(LogoExists ? 2 : 1)
        {
            RunDirection = GetDirection(Language)
        };

        headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
        headerTable.WidthPercentage = 100f;

        if (_apolloReservationSettings.ReportType == "1")
        {
            if (LogoExists)
                headerTable.SetWidths(new[] { 70, 30 });

            var store = await _storeContext.GetCurrentStoreAsync();
            //store info         

            var cellEventLeftHeader = GetPdfCell(ReportName, LargeTitleFont);
            cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellEventLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellEventLeftHeader.Border = Rectangle.NO_BORDER;

            headerTable.AddCell(cellEventLeftHeader);

            var cellEventRightHeader = GetPdfCell(" ", TitleFont);
            cellEventRightHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellEventRightHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellEventRightHeader.Border = Rectangle.NO_BORDER;

            headerTable.AddCell(cellEventRightHeader);

            cellEventLeftHeader = GetPdfCell(ProductName, TitleFont);
            cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellEventLeftHeader.VerticalAlignment = Element.ALIGN_TOP;
            cellEventLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellEventLeftHeader.Border = Rectangle.NO_BORDER;

            if (!string.IsNullOrEmpty(ProductAttributes))
            {
                var attributesParagraph = new Paragraph(ProductAttributes, AttributesFont);
                cellEventLeftHeader.Phrase.Add(attributesParagraph);
                cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
                cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
            }

            headerTable.AddCell(cellEventLeftHeader);

            if (LogoExists)
            {
                var logoFilePath = await GetThumbLocalPathAsync(LogoPicture, 0, false);
                var logo = Image.GetInstance(logoFilePath);
                float size = 100;
                if (_apolloReservationSettings.LogoSize != 0)
                    size = _apolloReservationSettings.LogoSize;
                logo.ScaleToFit(size, size);
                logo.Border = 0;

                var cellLogoRightHeader = new PdfPCell { Border = Rectangle.NO_BORDER };
                cellLogoRightHeader.VerticalAlignment = Cell.ALIGN_TOP;
                cellLogoRightHeader.HorizontalAlignment = Cell.ALIGN_RIGHT;
                cellLogoRightHeader.AddElement(logo);

                headerTable.AddCell(cellLogoRightHeader);
            }

            cellEventLeftHeader = GetPdfCell(" ", TitleFont);
            cellEventLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellEventLeftHeader.Border = Rectangle.NO_BORDER;
            headerTable.AddCell(cellEventLeftHeader);

            cellEventLeftHeader = GetPdfCell(" ", TitleFont);
            cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellEventLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellEventLeftHeader.Border = Rectangle.NO_BORDER;
            headerTable.AddCell(cellEventLeftHeader);

            document.Add(headerTable);
        }
        else if (_apolloReservationSettings.ReportType == "2")
        {
            if (LogoExists)
                headerTable.SetWidths(new[] { 65, 35 });

            var store = await _storeContext.GetCurrentStoreAsync();
            //store info
            var anchor = new Anchor(store.Url.Trim('/'), Font)
            {
                Reference = store.Url
            };

            var cellHeader = GetPdfCell(ReportName, TitleFont);
            cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellHeader.Phrase.Add(new Phrase(anchor));
            cellHeader.Phrase.Add(new Phrase(Environment.NewLine));

            cellHeader.Phrase.Add(await GetParagraphAsync("Plugin.Apollo.Reservation.Admin.PdfReport.ReportDate", Language, Font, ReportDate));
            cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellHeader.Border = Rectangle.NO_BORDER;

            headerTable.AddCell(cellHeader);

            var cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER };

            //logo           
            if (LogoExists)
            {
                var logoFilePath = await GetThumbLocalPathAsync(LogoPicture, 0, false);
                var logo = Image.GetInstance(logoFilePath);
                float size = 100;
                if (_apolloReservationSettings.LogoSize != 0)
                    size = _apolloReservationSettings.LogoSize;
                logo.ScaleToFit(size, size);
                logo.Border = 0;

                cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER };
                cellLogo.VerticalAlignment = Cell.ALIGN_TOP;
                cellLogo.HorizontalAlignment = Cell.ALIGN_RIGHT;
                cellLogo.AddElement(logo);
                headerTable.AddCell(cellLogo);

                var cellPromoLeftHeader = GetPdfCell(" ", TitleFont);
                cellPromoLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
                cellPromoLeftHeader.Border = Rectangle.NO_BORDER;
                headerTable.AddCell(cellPromoLeftHeader);

                var cellPromoRightHeader = GetPdfCell("   " + ReportPromo, TitleFont);
                cellPromoRightHeader.Phrase.Add(new Phrase(Environment.NewLine));
                cellPromoRightHeader.HorizontalAlignment = Element.ALIGN_LEFT;
                cellPromoRightHeader.Border = Rectangle.NO_BORDER;
                headerTable.AddCell(cellPromoRightHeader);
            }

            var cellEventLeftHeader = GetPdfCell(ReportDetails, TitleFont);
            cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellEventLeftHeader.VerticalAlignment = Element.ALIGN_BOTTOM;
            cellEventLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellEventLeftHeader.Border = Rectangle.NO_BORDER;

            if (!string.IsNullOrEmpty(ProductAttributes))
            {
                var attributesParagraph = new Paragraph(ProductAttributes, AttributesFont);
                cellEventLeftHeader.Phrase.Add(attributesParagraph);
                cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
                cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
            }

            headerTable.AddCell(cellEventLeftHeader);

            var cellEventRightHeader = GetPdfCell(" ", TitleFont);
            cellEventRightHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellEventRightHeader.Border = Rectangle.NO_BORDER;
            headerTable.AddCell(cellEventRightHeader);

            document.Add(headerTable);
        }
    }

    #endregion

    #region Appointment Report

    public async Task PdfReportAppointmentReport(Stream stream, IList<OrderItem> orderItems, int languageId = 0, int vendorId = 0)
    {
        ArgumentNullException.ThrowIfNull(stream);

        ArgumentNullException.ThrowIfNull(orderItems);

        int storeId = 0;
        var store = await _storeContext.GetCurrentStoreAsync();
        if (store != null)
            storeId = store.Id;

        ReportTypeName = "AppointmentReport";

        //fonts
        Font = GetFont(_apolloReservationSettings.FontFileName);
        TitleFont = GetFont(_apolloReservationSettings.FontFileName);
        LargeTitleFont = GetFont(_apolloReservationSettings.FontFileName);
        AttributesFont = GetFont(_apolloReservationSettings.FontFileName);

        TitleFont.SetStyle(Font.BOLD);
        TitleFont.Color = BaseColor.Black;
        LargeTitleFont.SetStyle(Font.BOLD);
        LargeTitleFont.Color = BaseColor.Black;
        AttributesFont.SetStyle(Font.ITALIC);

        var boldFont = Font;
        boldFont.SetStyle(Font.BOLD);
        boldFont.Color = BaseColor.Black;

        var lang = await _languageService.GetLanguageByIdAsync(languageId == 0 ? 1 : languageId);

        if (lang == null || !lang.Published)
            lang = await _workContext.GetWorkingLanguageAsync();

        FooterDetails = "Address";
        if (store != null)
            FooterDetails = store.Name + " - ";

        var pageSize = PageSize.A4;
        if (_pdfSettings.LetterPageSizeEnabled)
            pageSize = PageSize.Letter;

        if (_apolloReservationSettings.ReportType == "1")
        {
            pageSize = pageSize.Rotate();
            var formatText = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Admin.PdfReport.ReportDate", lang.Id);
            FooterDetails = string.Format(formatText, await _apolloCoreService.GetLocalisedDateTimeAsync(DateTime.UtcNow, lang));
        }
        else if (_apolloReservationSettings.ReportType == "2")
        {
            FooterDetails += await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.PdfReport.Address", lang.Id);
        }
        else
        {
            throw new ArgumentNullException("Invalid Report Type - Check Setting ApolloReservationSettings.ReportType");
        }

        Document = new Document(pageSize);
        var pdfWriter = PdfWriter.GetInstance(Document, stream);

        Document.SetMargins(25, 25, 20, 40);

        Document.Open();

        pdfWriter.PageEvent = new PageHeaderFooter();

        var orderItemsFullList = new List<OrderItem>();

        // Add multiple items for Order Quantity
        foreach (var orderItem in orderItems)
        {
            if (orderItem.Quantity == 1)
                orderItemsFullList.Add(orderItem);
            else
            {
                for (int i = 0; i < orderItem.Quantity; i++)
                    orderItemsFullList.Add(orderItem);
            }
        }

        //var productGroups = new List<dynamic>();
        var orderItemsList = await orderItemsFullList.SelectAwait(async x => new
        {
            OrderItem = x,
            ProductId = x.ProductId,
            ProductName = _productService.GetProductByIdAsync(x.ProductId).Result.Name,
            CustomerLastName = await GetCustomerLastNameAsync(x),
            CustomerFirstName = await GetCustomerFirstNameAsync(x),
            AttributeDescription = x.AttributeDescription,
            AttributesXml = x.AttributesXml,
            OrderId = x.OrderId,
            StartDate = x.RentalStartDateUtc,
            EndDate = x.RentalEndDateUtc,
        }).ToListAsync();


        var productGroups = orderItemsList.GroupBy(x => x.ProductId);

        bool first = true;
        foreach (var group in productGroups)
        {
            var headerItem = group.First();

            HeadingItem = headerItem.OrderItem;
            await FormatAppointmentReportHeaderAsync(HeadingItem, "Plugin.Apollo.Reservation.Admin.PdfReport.AppointmentReport",
                    "Plugin.Apollo.Reservation.Admin.PdfReport.Event", _pdfSettings, lang, DateTime.UtcNow);

            if (first)
            {
                await PrintAppointmentReportFormattedHeader(Document);
                first = false;
            }
            else
            {
                Document.NewPage();
            }

            var count = 8;

            var productsTable = new PdfPTable(count)
            {
                RunDirection = GetDirection(lang),
                WidthPercentage = 100f,
                HeaderRows = 1
            };

            var widths = new Dictionary<int, int[]>
            {
                { 8, new[] { 6, 6, 6, 6, 6, 20, 6, 20 } },
            };

            productsTable.SetWidths(lang.Rtl ? widths[count].Reverse().ToArray() : widths[count]);

            var cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Date", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Time", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.OrderNumber", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.LastName", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.FirstName", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Email", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.Suburb", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            cellProductItem = await GetPdfCell("Plugin.Apollo.Reservation.Admin.PdfReport.OrderDetails", lang, boldFont);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
            cellProductItem.FixedHeight = 20f;
            productsTable.AddCell(cellProductItem);

            var orderedGroup = group.OrderBy(x => x.StartDate).ThenBy(x => x.CustomerFirstName);

            string lastOrderDate = string.Empty;
            foreach (var orderItem in orderedGroup)
            {
                var customerAttributeName = string.Empty;
                var attributesXml = string.Empty;

                var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
                if (order != null)
                    storeId = order.StoreId;

                var pdfSettingsByStore = await _settingService.LoadSettingAsync<PdfSettings>(storeId);

                var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
                if (product != null)
                {

                    // a vendor should have access only to his products
                    if (vendorId > 0 && product.VendorId != vendorId)
                        continue;

                    string orderDate = "No Time";
                    string currentOrderDate = "No Time";
                    string orderTime = "No Date";
                    var customOrderId = "No Order";
                    var street = string.Empty;
                    var postcode = string.Empty;
                    var city = string.Empty;
                    var email = string.Empty;
                    string paLine = string.Empty;
                    if (order != null)
                    {
                        customOrderId = order.CustomOrderNumber;

                        // Customer
                        var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
                        if (billingAddress != null)
                        {
                            if (!string.IsNullOrEmpty(billingAddress.Address1))
                                street = billingAddress.Address1;
                            if (!string.IsNullOrEmpty(billingAddress.Address2))
                                street += " " + billingAddress.Address1;
                            if (!string.IsNullOrEmpty(billingAddress.ZipPostalCode))
                                postcode = billingAddress.ZipPostalCode;
                            if (!string.IsNullOrEmpty(billingAddress.City))
                                city = billingAddress.City;
                            if (!string.IsNullOrEmpty(billingAddress.Email))
                                email = billingAddress.Email;
                        }
                    }


                    if (orderItem.StartDate.HasValue)
                        orderTime = await _apolloCoreService.GetTimeAsync(orderItem.StartDate.Value, lang);

                    if (orderItem.StartDate.HasValue)
                        currentOrderDate = await _apolloCoreService.GetLocalisedDateAsync(orderItem.StartDate.Value, lang);

                    if (!currentOrderDate.Equals(lastOrderDate))
                    {
                        orderDate = currentOrderDate;
                        lastOrderDate = orderDate;
                    }
                    else
                        orderDate = string.Empty;

                    cellProductItem = GetPdfCell(orderDate, Font);
                    cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                    cellProductItem.FixedHeight = 20f;
                    productsTable.AddCell(cellProductItem);

                    cellProductItem = GetPdfCell(orderTime, Font);
                    cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                    cellProductItem.FixedHeight = 20f;
                    productsTable.AddCell(cellProductItem);

                    cellProductItem = GetPdfCell(customOrderId, Font);
                    cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                    cellProductItem.FixedHeight = 20f;
                    productsTable.AddCell(cellProductItem);

                    cellProductItem = GetPdfCell(orderItem.CustomerLastName, Font);
                    cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                    cellProductItem.FixedHeight = 20f;
                    productsTable.AddCell(cellProductItem);

                    cellProductItem = GetPdfCell(orderItem.CustomerFirstName, Font);
                    cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                    cellProductItem.FixedHeight = 20f;
                    productsTable.AddCell(cellProductItem);

                    cellProductItem = GetPdfCell(email, Font);
                    cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                    cellProductItem.FixedHeight = 20f;
                    productsTable.AddCell(cellProductItem);

                    cellProductItem = GetPdfCell(city, Font);
                    cellProductItem.VerticalAlignment = Element.ALIGN_CENTER;
                    cellProductItem.FixedHeight = 20f;
                    productsTable.AddCell(cellProductItem);

                    // Product Attributes
                    if (!string.IsNullOrEmpty(orderItem.AttributeDescription))
                    {

                        var attributesParagraph = _htmlFormatter.ConvertHtmlToPlainText(orderItem.AttributeDescription, true, true);
                        var splitParagraph = attributesParagraph.Split("\n");
                        for (int i = 2; i < splitParagraph.Count(); i++)
                        {
                            paLine += splitParagraph[i];
                            if (i < splitParagraph.Count())
                                paLine += "\n";
                        }
                    }

                    cellProductItem = GetPdfCell(paLine, Font);
                    productsTable.AddCell(cellProductItem);
                }
            }

            Document.Add(productsTable);

        }

        Document.Close();
    }

    /// <summary>
    /// Format header
    /// </summary>
    /// <param name="headingItem">Order item</param>
    /// <param name="reportName">Report name</param>
    /// <param name="reportDetails">Report details</param>
    /// <param name="pdfSettingsByStore">Pdf dettings</param>
    /// <param name="lang">Language</param>
    /// <param name="reporDate">Repor date</param>
    public async Task FormatAppointmentReportHeaderAsync(OrderItem headingItem, string reportName, string reportDetails, PdfSettings pdfSettingsByStore, Language lang, DateTime reporDate)
    {
        TitleFont.Size = 16;
        LargeTitleFont.Size = 24;

        Language = lang;

        //logo
        LogoPicture = await _pictureService.GetPictureByIdAsync(pdfSettingsByStore.LogoPictureId);
        LogoExists = LogoPicture != null;

        //header
        var headerTable = new PdfPTable(LogoExists ? 2 : 1)
        {
            RunDirection = GetDirection(lang)
        };
        headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
        headerTable.WidthPercentage = 100f;

        if (LogoExists)
            headerTable.SetWidths(new[] { 65, 35 });

        var store = await _storeContext.GetCurrentStoreAsync();
        //store info
        var anchor = new Anchor(store.Url.Trim('/'), Font)
        {
            Reference = store.Url
        };

        ReportName = await _localizationService.GetResourceAsync(reportName, lang.Id, defaultValue: "Report Name");

        ReportDate = await _apolloCoreService.GetLocalisedDateTimeAsync(reporDate, lang);

        if (headingItem != null)
        {
            string name = store.Name;
            var product = await _productService.GetProductByIdAsync(headingItem.ProductId);
            if (product != null)
            {
                if (_apolloReservationSettings.DisplayGroupProductName)
                {
                    name = product.Name;
                    if (product.ParentGroupedProductId != 0)
                    {
                        product = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
                        if (product != null)
                            name = product.Name + " - " + name;
                    }
                }
            }

            ReportDetails = string.Format(await _localizationService.GetResourceAsync(reportDetails, lang.Id), name);

            // Product Attributes
            if (!string.IsNullOrEmpty(headingItem.AttributeDescription))
                ProductAttributes = _htmlFormatter.ConvertHtmlToPlainText(headingItem.AttributeDescription, true, true);
        }
        else
        {
            ReportDetails = string.Format(await _localizationService.GetResourceAsync(reportDetails, lang.Id), reportDetails);
        }
    }

    /// <summary>
    /// Print header
    /// </summary>
    /// <param name="document">Document</param>
    public async Task PrintAppointmentReportFormattedHeader(Document document)
    {

        //header
        var headerTable = new PdfPTable(LogoExists ? 2 : 1)
        {
            RunDirection = GetDirection(Language)
        };

        headerTable.DefaultCell.Border = Rectangle.NO_BORDER;
        headerTable.WidthPercentage = 100f;

        if (LogoExists)
            headerTable.SetWidths(new[] { 65, 35 });

        var store = await _storeContext.GetCurrentStoreAsync();
        //store info
        var anchor = new Anchor(store.Url.Trim('/'), Font)
        {
            Reference = store.Url
        };

        var cellHeader = GetPdfCell(ReportName, TitleFont);
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.Phrase.Add(new Phrase(anchor));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));

        cellHeader.Phrase.Add(await GetParagraphAsync("Plugin.Apollo.Reservation.Admin.PdfReport.ReportDate", Language, Font, ReportDate));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.HorizontalAlignment = Element.ALIGN_LEFT;
        cellHeader.Border = Rectangle.NO_BORDER;

        headerTable.AddCell(cellHeader);

        var cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER };

        //logo           
        if (LogoExists)
        {
            var logoFilePath = await GetThumbLocalPathAsync(LogoPicture, 0, false);
            var logo = Image.GetInstance(logoFilePath);
            float size = 100;
            if (_apolloReservationSettings.LogoSize != 0)
                size = _apolloReservationSettings.LogoSize;
            logo.ScaleToFit(size, size);
            logo.Border = 0;

            cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER };
            cellLogo.VerticalAlignment = Cell.ALIGN_TOP;
            cellLogo.HorizontalAlignment = Cell.ALIGN_RIGHT;
            cellLogo.AddElement(logo);
            headerTable.AddCell(cellLogo);

            var cellPromoLeftHeader = GetPdfCell(" ", TitleFont);
            cellPromoLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellPromoLeftHeader.Border = Rectangle.NO_BORDER;
            headerTable.AddCell(cellPromoLeftHeader);

            var cellPromoRightHeader = GetPdfCell("   " + ReportPromo, TitleFont);
            cellPromoRightHeader.Phrase.Add(new Phrase(Environment.NewLine));
            cellPromoRightHeader.HorizontalAlignment = Element.ALIGN_LEFT;
            cellPromoRightHeader.Border = Rectangle.NO_BORDER;
            headerTable.AddCell(cellPromoRightHeader);
        }

        var cellEventLeftHeader = GetPdfCell(ReportDetails, TitleFont);
        cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellEventLeftHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellEventLeftHeader.VerticalAlignment = Element.ALIGN_TOP;
        cellEventLeftHeader.HorizontalAlignment = Element.ALIGN_LEFT;
        cellEventLeftHeader.Border = Rectangle.NO_BORDER;

        headerTable.AddCell(cellEventLeftHeader);

        var cellEventRightHeader = GetPdfCell(" ", TitleFont);
        cellEventRightHeader.HorizontalAlignment = Element.ALIGN_LEFT;
        cellEventRightHeader.Border = Rectangle.NO_BORDER;
        headerTable.AddCell(cellEventRightHeader);

        document.Add(headerTable);

    }

    #endregion

    #endregion

}