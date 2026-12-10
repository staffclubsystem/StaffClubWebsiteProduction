using System.Globalization;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Stores;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Vendors;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Common.Pdf;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Html;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Topics;
using Nop.Services.Vendors;
using PdfRpt.Core.Contracts;

using iTextSharp.text;
using iTextSharp.text.pdf;
using QRCoder;

namespace Nop.Plugin.Apollo.Core.Services;

public class ApolloPdfService : PdfService
{

    #region Fields

    protected readonly PdfSettings _pdfSettings;
    protected readonly IWebHelper _webHelper;
    protected readonly ITopicService _topicService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly ApolloCoreSettings _apolloCoreSettings;
    protected readonly IProductAttributeParser _productAttributeParser;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IProductAttributeFormatter _productAttributeFormatter;

    public static string ReportType = "1";
    public static string ReportTypeName = "Orders";
    public static string FooterDetails = string.Empty;
    public static string ReportName = string.Empty;
    public static string ReportDetails = string.Empty;
    public static string ReportDate = string.Empty;
    public static string ReportPromo = string.Empty;
    public static string ProductName = string.Empty;
    public static string? ProductAttributes = string.Empty;
    public static bool LogoExists = false;
    public static Picture LogoPicture = new Picture();

    public static OrderItem HeadingItem = new OrderItem();
    public static Font Font = new Font();
    public static Font TitleFont = new Font();
    public static Font LargeTitleFont = new Font();
    public static Font AttributesFont = new Font();
    public static Language Language = new Language();
    public static Document Document = new Document();

    #endregion

    #region Ctor

    public ApolloPdfService(PdfSettings pdfSettings,
        AddressSettings addressSettings,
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
        MeasureSettings measureSettings,
        TaxSettings taxSettings,
        VendorSettings vendorSettings,
        IWebHelper webHelper,
        ITopicService topicService,
        IProductAttributeParser productAttributeParser,
        IProductAttributeService productAttributeService,
        IProductAttributeFormatter productAttributeFormatter,
        IApolloCoreService apolloCoreService,
        ApolloCoreSettings apolloCoreSettings) : base(addressSettings,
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
                vendorSettings)
    {
        _pdfSettings = pdfSettings;
        _webHelper = webHelper;
        _topicService = topicService;
        _productAttributeParser = productAttributeParser;
        _productAttributeService = productAttributeService;
        _productAttributeFormatter = productAttributeFormatter;
        _apolloCoreService = apolloCoreService;
        _apolloCoreSettings = apolloCoreSettings;
    }

    #endregion

    #region Utilities

    public partial class PageHeaderFooter : PdfPageEventHelper
    {
        public PageHeaderFooter()
        {
        }

        protected readonly Font _pageNumberFont = new Font(Font.HELVETICA, 8f, Font.NORMAL);

        public override void OnStartPage(PdfWriter writer, Document document)
        {

        }

        public override void OnEndPage(PdfWriter writer, Document document)
        {
            AddPageNumber(writer, document, FooterDetails);
        }

        private void AddPageNumber(PdfWriter writer, Document document, string otherDetails)
        {

            var text = writer.PageNumber.ToString();

            var numberTable = new PdfPTable(2) { WidthPercentage = 100f };
            numberTable.SetTotalWidth(new float[] { document.PageSize.Width - 200, 120 });

            var textCell = new PdfPCell(new Phrase(otherDetails, _pageNumberFont))
            { HorizontalAlignment = Element.ALIGN_LEFT, Border = Rectangle.TOP_BORDER, BorderWidthTop = 0.5f };

            var numberCell = new PdfPCell(new Phrase(text, _pageNumberFont))
            { HorizontalAlignment = Element.ALIGN_RIGHT, Border = Rectangle.TOP_BORDER, BorderWidthTop = 0.5f };

            numberTable.AddCell(textCell);

            numberTable.AddCell(numberCell);

            numberTable.WriteSelectedRows(0, -1, document.LeftMargin, document.Bottom - 10, writer.DirectContent);
        }

    }

    /// <summary>
    /// Get a picture local path
    /// </summary>
    /// <param name="picture">Picture instance</param>
    /// <param name="targetSize">The target picture size (longest side)</param>
    /// <param name="showDefaultPicture">A value indicating whether the default picture is shown</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the 
    /// </returns>
    public virtual async Task<string> GetThumbLocalPathAsync(Picture picture, int targetSize = 0, bool showDefaultPicture = true)
    {
        var (url, _) = await _pictureService.GetPictureUrlAsync(picture, targetSize, showDefaultPicture);
        if (string.IsNullOrEmpty(url))
            return string.Empty;

        return url;
    }

    public async Task PrintFormattedHeaderAsync(Document document)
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
            if (_apolloCoreSettings.LogoSize != 0)
                size = _apolloCoreSettings.LogoSize;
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

    /// <summary>
    /// Get font
    /// </summary>
    /// <returns>Font</returns>
    protected virtual Font GetFont()
    {
        //nopCommerce supports Unicode characters
        //nopCommerce uses Free Serif font by default (~/App_Data/Pdf/FreeSerif.ttf file)
        //It was downloaded from http://savannah.gnu.org/projects/freefont

        if (string.IsNullOrEmpty(_apolloCoreSettings.FontFileName))
            return GetFont("FreeSerif.ttf");

        return GetFont(_apolloCoreSettings.FontFileName);
    }

    /// <summary>
    /// Get font
    /// </summary>
    /// <param name="fontFileName">Font file name</param>
    /// <returns>Font</returns>
    protected virtual Font GetFont(string fontFileName)
    {
        ArgumentNullException.ThrowIfNull(fontFileName);

        try
        {
            var fontPath = _fileProvider.Combine(_fileProvider.MapPath("~/Plugins/SSI.Apollo.Core/Content/Fonts/"), fontFileName);
            var baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
            var font = new Font(baseFont, 10, Font.NORMAL);
            return font;
        }
        catch
        {
            try
            {
                var fontPath = _fileProvider.Combine(_fileProvider.MapPath("~/App_Data/Pdf/"), fontFileName);
                var baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
                var font = new Font(baseFont, 10, Font.NORMAL);
                return font;
            }
            catch
            {
                var fontPath = _fileProvider.Combine(_fileProvider.MapPath("~/App_Data/Pdf/"), "FreeSerif.ttf");
                var baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
                var font = new Font(baseFont, 10, Font.NORMAL);
                return font;
            }
        }
    }

    /// <summary>
    /// Get font direction
    /// </summary>
    /// <param name="lang">Language</param>
    /// <returns>Font direction</returns>
    protected virtual int GetDirection(Language lang)
    {
        return lang.Rtl ? PdfWriter.RUN_DIRECTION_RTL : PdfWriter.RUN_DIRECTION_LTR;
    }

    /// <summary>
    /// Get element alignment
    /// </summary>
    /// <param name="lang">Language</param>
    /// <param name="isOpposite">Is opposite?</param>
    /// <returns>Element alignment</returns>
    protected virtual int GetAlignment(Language lang, bool isOpposite = false)
    {
        //if we need the element to be opposite, like logo etc`.
        if (!isOpposite)
            return lang.Rtl ? Element.ALIGN_RIGHT : Element.ALIGN_LEFT;

        return lang.Rtl ? Element.ALIGN_LEFT : Element.ALIGN_RIGHT;
    }

    /// <summary>
    /// Get PDF cell
    /// </summary>
    /// <param name="resourceKey">Locale</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    /// <returns>PDF cell</returns>
    protected async Task<PdfPCell> GetPdfCell(string resourceKey, Language lang, Font font)
    {
        return new PdfPCell(new Phrase(await _localizationService.GetResourceAsync(resourceKey, lang.Id), font));
    }

    /// <summary>
    /// Get PDF cell
    /// </summary>
    /// <param name="text">Text</param>
    /// <param name="font">Font</param>
    /// <returns>PDF cell</returns>
    protected virtual PdfPCell GetPdfCell(object text, Font font)
    {
        return new PdfPCell(new Phrase(text.ToString(), font));
    }

    /// <summary>
    /// Get paragraph
    /// </summary>
    /// <param name="resourceKey">Locale</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    /// <param name="args">Locale arguments</param>
    /// <returns>Paragraph</returns>
    protected async Task<Paragraph> GetParagraph(string resourceKey, Language lang, Font font, params object[] args)
    {
        return await GetParagraph(resourceKey, string.Empty, lang, font, args);
    }

    /// <summary>
    /// Get paragraph
    /// </summary>
    /// <param name="resourceKey">Locale</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    /// <param name="args">Locale arguments</param>
    /// <returns>Paragraph</returns>
    protected async virtual Task<Paragraph> GetParagraphAsync(string resourceKey, Language lang, Font font, params object[] args)
    {
        return await GetParagraphAsync(resourceKey, string.Empty, lang, font, args);
    }

    /// <summary>
    /// Get paragraph
    /// </summary>
    /// <param name="resourceKey">Locale</param>
    /// <param name="indent">Indent</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    /// <param name="args">Locale arguments</param>
    /// <returns>Paragraph</returns>
    protected async virtual Task<Paragraph> GetParagraphAsync(string resourceKey, string indent, Language lang, Font font, params object[] args)
    {
        var formatText = await _localizationService.GetResourceAsync(resourceKey, lang.Id);
        return new Paragraph(indent + (args.Any() ? string.Format(formatText, args) : formatText), font);
    }

    /// <summary>
    /// Get paragraph
    /// </summary>
    /// <param name="resourceKey">Locale</param>
    /// <param name="indent">Indent</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    /// <param name="args">Locale arguments</param>
    /// <returns>Paragraph</returns>
    protected async Task<Paragraph> GetParagraph(string resourceKey, string indent, Language lang, Font font, params object[] args)
    {
        var formatText = await _localizationService.GetResourceAsync(resourceKey, lang.Id);
        return new Paragraph(indent + (args.Any() ? string.Format(formatText, args) : formatText), font);
    }

    /// <summary>
    /// Get paragraph
    /// </summary>
    /// <param name="resourceKey">Locale</param>
    /// <param name="text">Test</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    /// <returns>Paragraph</returns>
    protected async virtual Task<PdfPCell> GetParagraphAsync(string resourceKey, string text, Language lang, Font font)
    {
        var fontBold = GetFont();
        fontBold.SetStyle(Font.BOLD);

        var cellItem = GetPdfCell("", font);
        Phrase phrase = new Phrase("", font);
        Chunk chunk = new Chunk(await _localizationService.GetResourceAsync(resourceKey, lang.Id) + " ", fontBold);
        phrase.Add(chunk);
        chunk = new Chunk(text, font);
        phrase.Add(chunk);
        cellItem.Phrase.Add(phrase);
        cellItem.Phrase.Add(new Phrase(Environment.NewLine));
        cellItem.Border = Rectangle.NO_BORDER;

        return cellItem;
    }

    /// <summary>
    /// Get PDF cell
    /// </summary>
    /// <param name="resourceKey">Locale</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    /// <returns>PDF cell</returns>
    protected virtual async Task<PdfPCell> GetPdfCellAsync(string resourceKey, Language lang, Font font)
    {
        return new PdfPCell(new Phrase(await _localizationService.GetResourceAsync(resourceKey, lang.Id), font));
    }

    /// <summary>
    /// Get customer first name
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer full name
    /// </returns>
    public virtual async Task<string> GetCustomerFirstNameAsync(OrderItem orderItem)
    {
        string? customerAttributeName = string.Empty;
        string firstName = string.Empty;

        if (orderItem != null)
        {
            var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);

            if (order != null)
            {
                var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
                if (billingAddress != null)
                    firstName = billingAddress.FirstName;
            }

            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            if (product != null)
                (customerAttributeName, _, _) = await GetCustomerNameAttribute(ApolloDefaults.CustomerFirstName, orderItem.AttributesXml, product, false);

            if (!string.IsNullOrEmpty(customerAttributeName))
                firstName = customerAttributeName;
        }

        return firstName;
    }

    /// <summary>
    /// Get customer first name
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer full name
    /// </returns>
    public virtual async Task<string> GetCustomerLastNameAsync(OrderItem orderItem)
    {
        string? customerAttributeName = null;
        string lastName = string.Empty;

        if (orderItem != null)
        {
            var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);

            if (order != null)
            {
                var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
                if (billingAddress != null)
                    lastName = billingAddress.LastName;
            }

            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            if (product != null)
                (customerAttributeName, _, _) = await GetCustomerNameAttribute(ApolloDefaults.CustomerLastName, orderItem.AttributesXml, product, false);

            if (!string.IsNullOrEmpty(customerAttributeName))
                lastName = customerAttributeName;
        }

        return lastName;
    }

    /// <summary>
    /// Get full name
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer full name
    /// </returns>
    public virtual async Task<(string?, string?, string?)> GetCustomerNameAttribute(string? attributeName, string? attributesXml, Product? product = null, bool removeAttribute = false)
    {
        string customerAttributeValue = string.Empty;
        string attributeDescription = string.Empty;

        if (string.IsNullOrEmpty(attributeName) || string.IsNullOrEmpty(attributesXml) || product == null)
            return (customerAttributeValue, attributesXml, attributeDescription);

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        int customerNameAttributeId = 0;
        if (_apolloCoreSettings.ReportFirstNameProductAttributeId != 0 && attributeName == ApolloDefaults.CustomerFirstName)
            customerNameAttributeId = _apolloCoreSettings.ReportFirstNameProductAttributeId;
        else if (_apolloCoreSettings.ReportLastNameProductAttributeId != 0 && attributeName == ApolloDefaults.CustomerLastName)
            customerNameAttributeId = _apolloCoreSettings.ReportLastNameProductAttributeId;
        else
        {
            var customerNameAttribute = (await _productAttributeService.GetAllProductAttributesAsync()).Where(x => x.Name == attributeName).FirstOrDefault();
            if (customerNameAttribute != null)
                customerNameAttributeId = customerNameAttribute.Id;
        }

        if (customerNameAttributeId != 0)
        {
            var attributeMappings = await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id);
            var customerNameAttributeMapping = attributeMappings.Where(x => x.ProductAttributeId == customerNameAttributeId).FirstOrDefault();
            if (customerNameAttributeMapping != null && attributesXml != null)
            {
                var customerAttributeValues = _productAttributeParser.ParseValues(attributesXml, customerNameAttributeMapping.Id).FirstOrDefault();
                if (customerAttributeValues != null)
                    customerAttributeValue = customerAttributeValues.ToString();

                if (removeAttribute)
                    attributesXml = _productAttributeParser.RemoveProductAttribute(attributesXml, customerNameAttributeMapping);
            }
        }

        // Product Attributes
        if (!string.IsNullOrEmpty(attributesXml))
        {
            //attributes
            attributeDescription = await _productAttributeFormatter.FormatAttributesAsync(product, attributesXml, customer, store);
            attributeDescription = _htmlFormatter.ConvertHtmlToPlainText(attributeDescription, true, true);
        }

        return (customerAttributeValue, attributesXml, attributeDescription);
    }

    protected virtual void GenerateBarCode(string qRCode, string filePath)
    {
        var generator = new PayloadGenerator.Url(qRCode);

        QRCodeGenerator qrGenerator = new QRCodeGenerator();
        QRCodeData qrCodeData = qrGenerator.CreateQrCode(generator, QRCodeGenerator.ECCLevel.Q);
        var qrCode = new QRCode(qrCodeData);
        var qrCodeAsBitmap = qrCode.GetGraphic(20);
        qrCodeAsBitmap.Save(filePath, System.Drawing.Imaging.ImageFormat.Jpeg);
    }


    /// <summary>
    /// Print QR Code 
    /// </summary>
    /// <param name="lang">Language</param>
    /// <param name="order">Order</param>
    /// <param name="titleFont">Title font</param>
    /// <param name="font">Text font</param>
    /// <param name="addressTable">PDF table for address</param>
    protected virtual PdfPCell PrintQRCodeInfo(Language lang, string id, Font titleFont, Font font, PdfPTable table)
    {
        var cellQRCode = new PdfPCell { Border = Rectangle.NO_BORDER };

        string qRCodeData = _webHelper.GetStoreLocation() + "Plugins/EventTickets/TicketRequest?type=report&requestid=" + id;

        string fileName = String.Format("{0:00}{1:00000}", 1, id);
        var filePath = _fileProvider.Combine(_fileProvider.MapPath("~/wwwroot/files/exportimport"), fileName);
        string qRCodeImgPath = filePath + ".jpg";
        GenerateBarCode(qRCodeData, qRCodeImgPath);
        var qRCode = Image.GetInstance(qRCodeImgPath);

        qRCode.Alignment = GetAlignment(lang, false);
        qRCode.ScaleToFit(150f, 150f);
        cellQRCode.AddElement(qRCode);
        cellQRCode.BorderWidth = 0;

        return cellQRCode;

    }

    #endregion

    #region Methods

    /// <summary>
    /// Write PDF invoice to the specified stream
    /// </summary>
    /// <param name="stream">Stream to save PDF</param>
    /// <param name="order">Order</param>
    /// <param name="language">Language; null to use a language used when placing an order</param>
    /// <param name="store">Store</param>
    /// <param name="vendor">Vendor to limit products; null to print all products. If specified, then totals won't be printed</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// </returns>
    public override async Task PrintOrderToPdfAsync(Stream stream, Order order, Language? language = null, Store? store = null, Vendor? vendor = null)
    {
        ArgumentNullException.ThrowIfNull(order);

        //store info
        store ??= await _storeContext.GetCurrentStoreAsync();

        var orderStore = order.StoreId == 0 || order.StoreId == store?.Id ?
            store : await _storeService.GetStoreByIdAsync(order.StoreId);

        //language info
        language ??= await _languageService.GetLanguageByIdAsync(order.CustomerLanguageId);

        if (language?.Published != true)
            language = await _workContext.GetWorkingLanguageAsync();

        //by default _pdfSettings contains settings for the current active store
        //and we need PdfSettings for the store which was used to place an order
        //so let's load it based on a store of the current order
        var pdfSettingsByStore = await _settingService.LoadSettingAsync<PdfSettings>(orderStore.Id);

        byte[]? logo = null;
        var logoPicture = await _pictureService.GetPictureByIdAsync(pdfSettingsByStore.LogoPictureId);
        if (logoPicture != null)
        {
            logo = await _pictureService.LoadPictureBinaryAsync(logoPicture);

            if (logoPicture.MimeType == MimeTypes.ImageSvg)
            {
                await using var logoStream = new MemoryStream(logo);
                logo = await _pictureService.ConvertSvgToPngAsync(logoStream);
            }
        }

        if (await _apolloCoreService.IsEventTicketOrderAsync(order))
        {
            var fileName = $"ticket_order_{order.OrderGuid.ToString()}.pdf";
            var filePath = _fileProvider.Combine(_fileProvider.MapPath("~/wwwroot/files/exportimport"), fileName);
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                var orders = new List<Order> { order };
                await PrintOrdersToPdfAsync(fileStream, orders, language, vendor);
                await PrintOrdersToPdfAsync(stream, orders, language, vendor);
            }
        }
        else
        {
            var date = await _dateTimeHelper.ConvertToUserTimeAsync(order.CreatedOnUtc, DateTimeKind.Utc);

            //a vendor should have access only to products
            var orderItems = await _orderService.GetOrderItemsAsync(order.Id, vendorId: vendor?.Id ?? 0);

            var column1Lines = string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn1) ?
                new List<string>()
                : pdfSettingsByStore.InvoiceFooterTextColumn1
                    .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries)
                    .ToList();

            var column2Lines = string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn2) ?
                new List<string>()
                : pdfSettingsByStore.InvoiceFooterTextColumn2
                    .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries)
                    .ToList();

            var document = new InvoiceDocument
            {
                StoreUrl = orderStore.Url?.Trim('/'),
                Language = language,
                Font = ResolvePdfFont(language, pdfSettingsByStore),
                ImageTargetSize = pdfSettingsByStore.ImageTargetSize,
                OrderDateUser = date.ToString("D", new CultureInfo(language.LanguageCulture)),
                LogoData = logo,
                OrderNumberText = order.CustomOrderNumber,
                PageSize = pdfSettingsByStore.LetterPageSizeEnabled ? PdfPageSize.Letter : PdfPageSize.A4,
                BillingAddress = await GetBillingAddressAsync(vendor, language, order),
                ShippingAddress = await GetShippingAddressAsync(language, order),
                Products = await GetOrderProductItemsAsync(order, orderItems, language),
                ShowSkuInProductList = _catalogSettings.ShowSkuOnProductDetailsPage,
                ShowVendorInProductList = _vendorSettings.ShowVendorOnOrderDetailsPage,
                CheckoutAttributes = vendor is null ? _htmlFormatter.ConvertHtmlToPlainText(order.CheckoutAttributeDescription, true, true) : string.Empty, //vendors cannot see checkout attributes
                Totals = vendor is null ? await GetTotalsAsync(language, order) : new(), //vendors cannot see totals
                OrderNotes = await GetOrderNotesAsync(pdfSettingsByStore, order, language),
                FooterTextColumn1 = column1Lines,
                FooterTextColumn2 = column2Lines,
                GetResourceAsync = async (string resourceKey, int languageId) => await _localizationService.GetResourceAsync(resourceKey, languageId)
            };

            await using var pdfStream = new MemoryStream();
            document.Generate(pdfStream);

            pdfStream.Position = 0;
            await pdfStream.CopyToAsync(stream);
        }
    }

    /// <summary>
    /// Print orders to PDF
    /// </summary>
    /// <param name="stream">Stream</param>
    /// <param name="orders">Orders</param>
    /// <param name="languageId">Language identifier; 0 to use a language used when placing an order</param>
    /// <param name="vendorId">Vendor identifier to limit products; 0 to print all products. If specified, then totals won't be printed</param>
    /// 
    protected virtual async Task PrintTicket(PdfSettings pdfSettingsByStore, Document doc, Language lang, OrderItem orderItem, string transactionId)
    {
        var renderer = EngineContext.Current.Resolve<IEventTicketPdfRenderer>();
        if (renderer != null)
            await renderer.PrintTicketAsync(pdfSettingsByStore, doc, lang, orderItem, transactionId);
    }

    protected virtual async Task PrintTicketConditionsAsync(Document doc, Language lang, Font titleFont, Font bodyFont)
    {
        var renderer = EngineContext.Current.Resolve<IEventTicketPdfRenderer>();
        if (renderer != null)
            await renderer.PrintTicketConditionsAsync(doc, lang, titleFont, bodyFont);
    }

    public override async Task PrintOrdersToPdfAsync(Stream stream, IList<Order> orders, Language language = null, Vendor vendor = null)
    {
        bool isTicket = false;

        isTicket = await _apolloCoreService.IsEventTicketOrderAsync(orders);

        if (!isTicket)
            await base.PrintOrdersToPdfAsync(stream, orders, language, vendor);
        else
        {
            if (stream == null)
                throw new ArgumentNullException(nameof(stream));

            if (orders == null)
                throw new ArgumentNullException(nameof(orders));

            var pageSize = PageSize.A4;

            if (_pdfSettings.LetterPageSizeEnabled)
            {
                pageSize = PageSize.Letter;
            }

            var doc = new Document(pageSize);
            var pdfWriter = PdfWriter.GetInstance(doc, stream);
            doc.Open();

            //fonts
            var titleFont = GetFont();
            titleFont.SetStyle(Font.BOLD);
            titleFont.Color = BaseColor.Black;
            var font = GetFont();
            var attributesFont = GetFont();
            attributesFont.SetStyle(Font.ITALIC);

            var ordCount = orders.Count;
            var ordNum = 0;

            foreach (var order in orders)
            {
                //by default _pdfSettings contains settings for the current active store
                //and we need PdfSettings for the store which was used to place an order
                //so let's load it based on a store of the current order
                var pdfSettingsByStore = await _settingService.LoadSettingAsync<PdfSettings>(order.StoreId);

                var lang = await _languageService.GetLanguageByIdAsync(language == null || language.Id == 0 ? order.CustomerLanguageId : language.Id);
                if (lang == null || !lang.Published)
                    lang = await _workContext.GetWorkingLanguageAsync();

                //header
                await PrintHeaderAsync(pdfSettingsByStore, lang, order, font, titleFont, doc);

                //addresses
                await PrintAddressesAsync(vendor?.Id ?? 0, lang, titleFont, order, font, doc);

                await PrintTicketConditionsAsync(doc, lang, titleFont, font);

                //a vendor should have access only to products
                bool first = true;
                var orderItems = await _orderService.GetOrderItemsAsync(order.Id, vendorId: vendor?.Id ?? 0);
                foreach (var orderItem in orderItems)
                {
                    if (await _apolloCoreService.IsEventTicketAsync(orderItem.ProductId))
                    {
                        if (!first)
                            doc.NewPage();

                        await PrintTicket(pdfSettingsByStore, doc, lang, orderItem, order.AuthorizationTransactionId);
                        first = false;
                    }
                }

                //footer
                PrintFooter(pdfSettingsByStore, pdfWriter, pageSize, lang, font);

                ordNum++;
                if (ordNum < ordCount)
                {
                    doc.NewPage();
                }
            }

            doc.Close();
        }
    }

    /// <summary>
    /// Print footer
    /// </summary>
    /// <param name="pdfSettingsByStore">PDF settings</param>
    /// <param name="pdfWriter">PDF writer</param>
    /// <param name="pageSize">Page size</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    protected void PrintFooter(PdfSettings pdfSettingsByStore, PdfWriter pdfWriter, Rectangle pageSize, Language lang, Font font)
    {
        if (string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn1) && string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn2))
            return;

        var column1Lines = string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn1)
            ? new List<string>()
            : pdfSettingsByStore.InvoiceFooterTextColumn1
                .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries)
                .ToList();
        var column2Lines = string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn2)
            ? new List<string>()
            : pdfSettingsByStore.InvoiceFooterTextColumn2
                .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries)
                .ToList();

        if (!column1Lines.Any() && !column2Lines.Any())
            return;

        var totalLines = Math.Max(column1Lines.Count, column2Lines.Count);
        const float margin = 43;

        //if you have really a lot of lines in the footer, then replace 9 with 10 or 11
        var footerHeight = totalLines * 9;
        var directContent = pdfWriter.DirectContent;
        directContent.MoveTo(pageSize.GetLeft(margin), pageSize.GetBottom(margin) + footerHeight);
        directContent.LineTo(pageSize.GetRight(margin), pageSize.GetBottom(margin) + footerHeight);
        directContent.Stroke();

        var footerTable = new PdfPTable(2)
        {
            WidthPercentage = 100f,
            RunDirection = GetDirection(lang)
        };
        footerTable.SetTotalWidth(new float[] { 250, 250 });

        //column 1
        if (column1Lines.Any())
        {
            var column1 = new PdfPCell(new Phrase())
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_LEFT
            };

            foreach (var footerLine in column1Lines)
            {
                column1.Phrase.Add(new Phrase(footerLine, font));
                column1.Phrase.Add(new Phrase(Environment.NewLine));
            }

            footerTable.AddCell(column1);
        }
        else
        {
            var column = new PdfPCell(new Phrase(" ")) { Border = Rectangle.NO_BORDER };
            footerTable.AddCell(column);
        }

        //column 2
        if (column2Lines.Any())
        {
            var column2 = new PdfPCell(new Phrase())
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_LEFT
            };

            foreach (var footerLine in column2Lines)
            {
                column2.Phrase.Add(new Phrase(footerLine, font));
                column2.Phrase.Add(new Phrase(Environment.NewLine));
            }

            footerTable.AddCell(column2);
        }
        else
        {
            var column = new PdfPCell(new Phrase(" ")) { Border = Rectangle.NO_BORDER };
            footerTable.AddCell(column);
        }

        footerTable.WriteSelectedRows(0, totalLines, pageSize.GetLeft(margin), pageSize.GetBottom(margin) + footerHeight, directContent);
    }

    /// <summary>
    /// Print footer
    /// </summary>
    /// <param name="pdfSettingsByStore">PDF settings</param>
    /// <param name="pdfWriter">PDF writer</param>
    /// <param name="pageSize">Page size</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    protected virtual async Task PrintFooterAsync(PdfWriter pdfWriter, Rectangle pageSize, Language lang, Font font)
    {
        //by default _pdfSettings contains settings for the current active store
        //and we need PdfSettings for the store which was used to place an order
        //so let's load it based on a store of the current order
        var pdfSettingsByStore = await _settingService.LoadSettingAsync<PdfSettings>();

        if (string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn1) && string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn2))
            return;

        var column1Lines = string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn1)
            ? new List<string>()
            : pdfSettingsByStore.InvoiceFooterTextColumn1
                .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries)
                .ToList();
        var column2Lines = string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn2)
            ? new List<string>()
            : pdfSettingsByStore.InvoiceFooterTextColumn2
                .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries)
                .ToList();

        if (!column1Lines.Any() && !column2Lines.Any())
            return;

        var totalLines = Math.Max(column1Lines.Count, column2Lines.Count);
        const float margin = 43;

        //if you have really a lot of lines in the footer, then replace 9 with 10 or 11
        var footerHeight = totalLines * 9;
        var directContent = pdfWriter.DirectContent;
        directContent.MoveTo(pageSize.GetLeft(margin), pageSize.GetBottom(margin) + footerHeight);
        directContent.LineTo(pageSize.GetRight(margin), pageSize.GetBottom(margin) + footerHeight);
        directContent.Stroke();

        var footerTable = new PdfPTable(2)
        {
            WidthPercentage = 100f,
            RunDirection = GetDirection(lang)
        };
        footerTable.SetTotalWidth(new float[] { 250, 250 });

        //column 1
        if (column1Lines.Any())
        {
            var column1 = new PdfPCell(new Phrase())
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_LEFT
            };

            foreach (var footerLine in column1Lines)
            {
                column1.Phrase.Add(new Phrase(footerLine, font));
                column1.Phrase.Add(new Phrase(Environment.NewLine));
            }

            footerTable.AddCell(column1);
        }
        else
        {
            var column = new PdfPCell(new Phrase(" ")) { Border = Rectangle.NO_BORDER };
            footerTable.AddCell(column);
        }

        //column 2
        if (column2Lines.Any())
        {
            var column2 = new PdfPCell(new Phrase())
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_LEFT
            };

            foreach (var footerLine in column2Lines)
            {
                column2.Phrase.Add(new Phrase(footerLine, font));
                column2.Phrase.Add(new Phrase(Environment.NewLine));
            }

            footerTable.AddCell(column2);
        }
        else
        {
            var column = new PdfPCell(new Phrase(" ")) { Border = Rectangle.NO_BORDER };
            footerTable.AddCell(column);
        }

        footerTable.WriteSelectedRows(0, totalLines, pageSize.GetLeft(margin), pageSize.GetBottom(margin) + footerHeight, directContent);
    }

    protected async Task PrintProductHeader(int vendorId, Language lang, Font titleFont, Document doc, Font font, Font attributesFont)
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

        var cellProductItem = await GetPdfCell("Plugin.Apollo.Core.Admin.PdfReport", lang, titleFont);
        //cellProductItem.BackgroundColor = BaseColor.LightGray;
        //cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        cellProductItem.Border = Rectangle.NO_BORDER;
        headerTable.AddCell(cellProductItem);

        //SKU       

        cellProductItem = await GetPdfCell("Plugin.Apollo.Core.Admin.PdfReport.Category", lang, titleFont);
        //cellProductItem.BackgroundColor = BaseColor.LightGray;
        //cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        cellProductItem.Border = Rectangle.NO_BORDER;
        headerTable.AddCell(cellProductItem);

        //Vendor name
        var dateString = "Date: " + DateTime.UtcNow;
        cellProductItem = GetPdfCell(dateString, titleFont);
        cellProductItem.Border = Rectangle.NO_BORDER;
        headerTable.AddCell(cellProductItem);

        doc.Add(headerTable);
        doc.Add(new Paragraph(" "));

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
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task PrintHeaderAsync(PdfSettings pdfSettingsByStore, Language lang, Order order, Font font, Font titleFont, Document doc)
    {
        //logo
        var logoPicture = await _pictureService.GetPictureByIdAsync(pdfSettingsByStore.LogoPictureId);
        var logoExists = logoPicture != null;

        //header
        var headerTable = new PdfPTable(logoExists ? 2 : 1)
        {
            RunDirection = GetDirection(lang)
        };
        headerTable.DefaultCell.Border = Rectangle.NO_BORDER;

        //store info
        var store = await _storeService.GetStoreByIdAsync(order.StoreId) ?? await _storeContext.GetCurrentStoreAsync();
        var anchor = new Anchor(store.Url.Trim('/'), font)
        {
            Reference = store.Url
        };

        var cellHeader = GetPdfCell(string.Format(await _localizationService.GetResourceAsync("PDFInvoice.Order#", lang.Id), order.CustomOrderNumber), titleFont);
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.Phrase.Add(new Phrase(anchor));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.Phrase.Add(await GetParagraphAsync("PDFInvoice.OrderDate", lang, font,
            (await _dateTimeHelper.ConvertToUserTimeAsync(order.CreatedOnUtc, DateTimeKind.Utc)).ToString("D", new CultureInfo(lang.LanguageCulture))));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.HorizontalAlignment = Element.ALIGN_LEFT;
        cellHeader.Border = Rectangle.NO_BORDER;

        headerTable.AddCell(cellHeader);

        if (logoExists)
            headerTable.SetWidths(lang.Rtl ? new[] { 0.2f, 0.8f } : new[] { 0.8f, 0.2f });
        headerTable.WidthPercentage = 100f;

        //logo               
        if (logoExists)
        {
            var (pictureUrl, _) = await _pictureService.GetPictureUrlAsync(logoPicture, pdfSettingsByStore.ImageTargetSize, false);
            var logoFilePath = await _thumbService.GetThumbLocalPathAsync(pictureUrl);
            var logo = Image.GetInstance(logoFilePath);
            logo.Alignment = GetAlignment(lang, true);
            float size = 100;
            if (_apolloCoreSettings.LogoSize != 0)
                size = _apolloCoreSettings.LogoSize;
            logo.ScaleToFit(size, size);

            var cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER };
            cellLogo.AddElement(logo);
            headerTable.AddCell(cellLogo);
        }

        doc.Add(headerTable);
    }

    /// <summary>
    /// Print footer
    /// </summary>
    /// <param name="pdfSettingsByStore">PDF settings</param>
    /// <param name="pdfWriter">PDF writer</param>
    /// <param name="pageSize">Page size</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    protected virtual void PrintFormattedFooter(PdfSettings pdfSettingsByStore, PdfWriter pdfWriter, Rectangle pageSize, Language lang, Font font)
    {
        if (string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn1) && string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn2))
            return;

        var column1Lines = string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn1)
            ? new List<string>()
            : pdfSettingsByStore.InvoiceFooterTextColumn1
                .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries)
                .ToList();
        var column2Lines = string.IsNullOrEmpty(pdfSettingsByStore.InvoiceFooterTextColumn2)
            ? new List<string>()
            : pdfSettingsByStore.InvoiceFooterTextColumn2
                .Split(new[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries)
                .ToList();

        if (!column1Lines.Any() && !column2Lines.Any())
            return;

        var totalLines = Math.Max(column1Lines.Count, column2Lines.Count);
        const float margin = 43;

        //if you have really a lot of lines in the footer, then replace 9 with 10 or 11
        var footerHeight = totalLines * 9;
        var directContent = pdfWriter.DirectContent;
        directContent.MoveTo(pageSize.GetLeft(margin), pageSize.GetBottom(margin) + footerHeight);
        directContent.LineTo(pageSize.GetRight(margin), pageSize.GetBottom(margin) + footerHeight);
        directContent.Stroke();

        var footerTable = new PdfPTable(2)
        {
            WidthPercentage = 100f,
            RunDirection = GetDirection(lang)
        };
        footerTable.SetTotalWidth(new float[] { 250, 250 });

        //column 1
        if (column1Lines.Any())
        {
            var column1 = new PdfPCell(new Phrase())
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_LEFT
            };

            foreach (var footerLine in column1Lines)
            {
                column1.Phrase.Add(new Phrase(footerLine, font));
                column1.Phrase.Add(new Phrase(Environment.NewLine));
            }

            footerTable.AddCell(column1);
        }
        else
        {
            var column = new PdfPCell(new Phrase(" ")) { Border = Rectangle.NO_BORDER };
            footerTable.AddCell(column);
        }

        //column 2
        if (column2Lines.Any())
        {
            var column2 = new PdfPCell(new Phrase())
            {
                Border = Rectangle.NO_BORDER,
                HorizontalAlignment = Element.ALIGN_LEFT
            };

            foreach (var footerLine in column2Lines)
            {
                column2.Phrase.Add(new Phrase(footerLine, font));
                column2.Phrase.Add(new Phrase(Environment.NewLine));
            }

            footerTable.AddCell(column2);
        }
        else
        {
            var column = new PdfPCell(new Phrase(" ")) { Border = Rectangle.NO_BORDER };
            footerTable.AddCell(column);
        }

        footerTable.WriteSelectedRows(0, totalLines, pageSize.GetLeft(margin), pageSize.GetBottom(margin) + footerHeight, directContent);
    }

    /// <summary>
    /// Print addresses
    /// </summary>
    /// <param name="vendorId">Vendor identifier</param>
    /// <param name="lang">Language</param>
    /// <param name="titleFont">Title font</param>
    /// <param name="order">Order</param>
    /// <param name="font">Text font</param>
    /// <param name="doc">Document</param>
    protected virtual async Task PrintAddressesAsync(int vendorId, Language lang, Font titleFont, Order order, Font font, Document doc)
    {
        var addressTable = new PdfPTable(2) { RunDirection = GetDirection(lang) };
        addressTable.DefaultCell.Border = Rectangle.NO_BORDER;
        addressTable.WidthPercentage = 100f;
        addressTable.SetWidths(new[] { 50, 50 });

        //billing info
        await PrintBillingInfoAsync(vendorId, lang, titleFont, order, font, addressTable);
        addressTable.HorizontalAlignment = Element.ALIGN_CENTER;

        var qrTable = new PdfPTable(1) { RunDirection = GetDirection(lang) };
        qrTable.DefaultCell.Border = Rectangle.NO_BORDER;
        qrTable.DefaultCell.PaddingLeft = 25;

        //shipping info
        PrintQRCodeInfo(lang, order.Id, order.AuthorizationTransactionId, font, qrTable, 160f);

        addressTable.AddCell(qrTable);

        doc.Add(addressTable);
    }

    /// <summary>
    /// Print shipping info
    /// </summary>
    /// <param name="lang">Language</param>
    /// <param name="order">Order</param>
    /// <param name="titleFont">Title font</param>
    /// <param name="font">Text font</param>
    /// <param name="addressTable">PDF table for address</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task PrintShippingInfoAsync(Language lang, Order order, Font titleFont, Font font, PdfPTable addressTable)
    {
        var shippingAddressPdf = new PdfPTable(1)
        {
            RunDirection = GetDirection(lang)
        };
        shippingAddressPdf.DefaultCell.Border = Rectangle.NO_BORDER;

        if (order.ShippingStatus != ShippingStatus.ShippingNotRequired)
        {
            //cell = new PdfPCell();
            //cell.Border = Rectangle.NO_BORDER;
            const string indent = "   ";

            if (!order.PickupInStore)
            {
                if (order.ShippingAddressId == null || await _addressService.GetAddressByIdAsync(order.ShippingAddressId.Value) is not Address shippingAddress)
                    throw new NopException($"Shipping is required, but address is not available. Order ID = {order.Id}");

                shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.ShippingInformation", lang, titleFont));
                if (!string.IsNullOrEmpty(shippingAddress.Company))
                    shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Company", indent, lang, font, shippingAddress.Company));
                shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Name", indent, lang, font, shippingAddress.FirstName + " " + shippingAddress.LastName));
                if (_addressSettings.PhoneEnabled)
                    shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Phone", indent, lang, font, shippingAddress.PhoneNumber));
                if (_addressSettings.FaxEnabled && !string.IsNullOrEmpty(shippingAddress.FaxNumber))
                    shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Fax", indent, lang, font, shippingAddress.FaxNumber));
                if (_addressSettings.StreetAddressEnabled)
                    shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Address", indent, lang, font, shippingAddress.Address1));
                if (_addressSettings.StreetAddress2Enabled && !string.IsNullOrEmpty(shippingAddress.Address2))
                    shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Address2", indent, lang, font, shippingAddress.Address2));
                if (_addressSettings.CityEnabled || _addressSettings.StateProvinceEnabled ||
                    _addressSettings.CountyEnabled || _addressSettings.ZipPostalCodeEnabled)
                {
                    var addressLine = $"{indent}{shippingAddress.City}, " +
                        $"{(!string.IsNullOrEmpty(shippingAddress.County) ? $"{shippingAddress.County}, " : string.Empty)}" +
                        $"{(await _stateProvinceService.GetStateProvinceByAddressAsync(shippingAddress) is StateProvince stateProvince ? await _localizationService.GetLocalizedAsync(stateProvince, x => x.Name, lang.Id) : string.Empty)} " +
                        $"{shippingAddress.ZipPostalCode}";
                    shippingAddressPdf.AddCell(new Paragraph(addressLine, font));
                }

                if (_addressSettings.CountryEnabled && await _countryService.GetCountryByAddressAsync(shippingAddress) is Country country)
                {
                    shippingAddressPdf.AddCell(
                        new Paragraph(indent + await _localizationService.GetLocalizedAsync(country, x => x.Name, lang.Id), font));
                }
                //custom attributes
                var customShippingAddressAttributes = await _addressAttributeFormatter
                    .FormatAttributesAsync(shippingAddress.CustomAttributes, $"<br />{indent}");
                if (!string.IsNullOrEmpty(customShippingAddressAttributes))
                {
                    var text = _htmlFormatter.ConvertHtmlToPlainText(customShippingAddressAttributes, true, true);
                    shippingAddressPdf.AddCell(new Paragraph(indent + text, font));
                }

                shippingAddressPdf.AddCell(new Paragraph(" "));
            }
            else if (order.PickupAddressId.HasValue && await _addressService.GetAddressByIdAsync(order.PickupAddressId.Value) is Address pickupAddress)
            {
                shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Pickup", lang, titleFont));

                if (!string.IsNullOrEmpty(pickupAddress.Address1))
                    shippingAddressPdf.AddCell(new Paragraph(
                        $"{indent}{string.Format(await _localizationService.GetResourceAsync("Plugins.Apollo.Core.Pdf.Address", lang.Id), pickupAddress.Address1)}",
                        font));

                if (!string.IsNullOrEmpty(pickupAddress.City))
                    shippingAddressPdf.AddCell(new Paragraph($"{indent}{pickupAddress.City}", font));

                if (!string.IsNullOrEmpty(pickupAddress.County))
                    shippingAddressPdf.AddCell(new Paragraph($"{indent}{pickupAddress.County}", font));

                if (await _countryService.GetCountryByAddressAsync(pickupAddress) is Country country)
                    shippingAddressPdf.AddCell(
                        new Paragraph($"{indent}{await _localizationService.GetLocalizedAsync(country, x => x.Name, lang.Id)}", font));

                if (!string.IsNullOrEmpty(pickupAddress.ZipPostalCode))
                    shippingAddressPdf.AddCell(new Paragraph($"{indent}{pickupAddress.ZipPostalCode}", font));

                shippingAddressPdf.AddCell(new Paragraph(" "));
            }

            shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.ShippingMethod", indent, lang, font, order.ShippingMethod));
            shippingAddressPdf.AddCell(new Paragraph());

            addressTable.AddCell(shippingAddressPdf);
        }
        else
        {
            shippingAddressPdf.AddCell(new Paragraph());
            addressTable.AddCell(shippingAddressPdf);
        }
    }

    /// <summary>
    /// Print billing info
    /// </summary>
    /// <param name="vendorId">Vendor identifier</param>
    /// <param name="lang">Language</param>
    /// <param name="titleFont">Title font</param>
    /// <param name="order">Order</param>
    /// <param name="font">Text font</param>
    /// <param name="addressTable">Address PDF table</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task PrintBillingInfoAsync(int vendorId, Language lang, Font titleFont, Order order, Font font, PdfPTable addressTable)
    {
        const string indent = "   ";
        var billingAddressPdf = new PdfPTable(1) { RunDirection = GetDirection(lang) };
        billingAddressPdf.DefaultCell.Border = Rectangle.NO_BORDER;

        billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.BillingInformation", lang, titleFont));

        var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);

        if (_addressSettings.CompanyEnabled && !string.IsNullOrEmpty(billingAddress.Company))
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Company", indent, lang, font, billingAddress.Company));

        billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Name", indent, lang, font, billingAddress.FirstName + " " + billingAddress.LastName));

        if (_addressSettings.PhoneEnabled)
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Phone", indent, lang, font, billingAddress.PhoneNumber));

        if (_addressSettings.FaxEnabled && !string.IsNullOrEmpty(billingAddress.FaxNumber))
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Fax", indent, lang, font, billingAddress.FaxNumber));

        if (_addressSettings.StreetAddressEnabled)
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Address", indent, lang, font, billingAddress.Address1));

        if (_addressSettings.StreetAddress2Enabled && !string.IsNullOrEmpty(billingAddress.Address2))
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.Address2", indent, lang, font, billingAddress.Address2));

        if (_addressSettings.CityEnabled || _addressSettings.StateProvinceEnabled ||
            _addressSettings.CountyEnabled || _addressSettings.ZipPostalCodeEnabled)
        {
            var addressLine = $"{indent}{billingAddress.City}, " +
                $"{(!string.IsNullOrEmpty(billingAddress.County) ? $"{billingAddress.County}, " : string.Empty)}" +
                $"{(await _stateProvinceService.GetStateProvinceByAddressAsync(billingAddress) is StateProvince stateProvince ? await _localizationService.GetLocalizedAsync(stateProvince, x => x.Name, lang.Id) : string.Empty)} " +
                $"{billingAddress.ZipPostalCode}";
            billingAddressPdf.AddCell(new Paragraph(addressLine, font));
        }

        if (_addressSettings.CountryEnabled && await _countryService.GetCountryByAddressAsync(billingAddress) is Country country)
            billingAddressPdf.AddCell(new Paragraph(indent + await _localizationService.GetLocalizedAsync(country, x => x.Name, lang.Id), font));

        //VAT number
        if (!string.IsNullOrEmpty(order.VatNumber))
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.VATNumber", indent, lang, font, order.VatNumber));

        //custom attributes
        var customBillingAddressAttributes = await _addressAttributeFormatter
            .FormatAttributesAsync(billingAddress.CustomAttributes, $"<br />{indent}");
        if (!string.IsNullOrEmpty(customBillingAddressAttributes))
        {
            var text = _htmlFormatter.ConvertHtmlToPlainText(customBillingAddressAttributes, true, true);
            billingAddressPdf.AddCell(new Paragraph(indent + text, font));
        }

        //vendors payment details
        if (vendorId == 0)
        {
            //payment method
            var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(order.PaymentMethodSystemName);
            var paymentMethodStr = paymentMethod != null
                ? await _localizationService.GetLocalizedFriendlyNameAsync(paymentMethod, lang.Id)
                : order.PaymentMethodSystemName;
            if (!string.IsNullOrEmpty(paymentMethodStr))
            {
                billingAddressPdf.AddCell(new Paragraph(" "));
                billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.Core.Pdf.PaymentMethod", indent, lang, font, paymentMethodStr));
                billingAddressPdf.AddCell(new Paragraph());
            }

            //custom values
            var customValues = new CustomValues();
            customValues.FillByXml(order.CustomValuesXml, true);
            if (customValues != null)
            {
                foreach (var item in customValues)
                {
                    billingAddressPdf.AddCell(new Paragraph(" "));
                    billingAddressPdf.AddCell(new Paragraph(indent + item.Name + ": " + item.Value, font));
                    billingAddressPdf.AddCell(new Paragraph());
                }
            }
        }

        addressTable.AddCell(billingAddressPdf);
    }

    /// <summary>
    /// Print QR Code 
    /// </summary>
    /// <param name="lang">Language</param>
    /// <param name="order">Order</param>
    /// <param name="titleFont">Title font</param>
    /// <param name="font">Text font</param>
    /// <param name="addressTable">PDF table for address</param>
    protected virtual void PrintQRCodeInfo(Language lang, int id, string transactionId, Font font, PdfPTable addressTable, float size)
    {
        var qrCodePdf = new PdfPTable(1);

        var cellQRCode = new PdfPCell { Border = Rectangle.NO_BORDER };

        string qrCodeData = _webHelper.GetStoreLocation() + "Plugins/EventTickets/TicketRequest?type=ticket&requestid=" + id;
        string fileName = String.Format("{0:00}{1:00000}", 1, id);
        var filePath = _fileProvider.Combine(_fileProvider.MapPath("~/wwwroot/files/exportimport"), fileName);
        string qrCodeImgPath = filePath + ".jpg";
        GenerateBarCode(qrCodeData, qrCodeImgPath);
        var qrCode = Image.GetInstance(qrCodeImgPath);

        qrCode.Alignment = GetAlignment(lang, false);
        qrCode.ScaleToFit(size, size);

        cellQRCode.AddElement(qrCode);
        cellQRCode.HorizontalAlignment = Element.ALIGN_CENTER;
        cellQRCode.Padding = 10;
        cellQRCode.PaddingLeft = 20;
        cellQRCode.Border = Rectangle.NO_BORDER;

        qrCodePdf.AddCell(cellQRCode);
        qrCodePdf.HorizontalAlignment = Element.ALIGN_CENTER;

        var cellTicketItem = GetPdfCell(id.ToString() + "-" + transactionId, font);
        cellTicketItem.Border = Rectangle.NO_BORDER;
        cellTicketItem.HorizontalAlignment = Element.ALIGN_CENTER;
        cellTicketItem.Padding = 5;
        cellTicketItem.PaddingTop = 2;
        cellTicketItem.PaddingBottom = 10;
        qrCodePdf.AddCell(cellTicketItem);

        addressTable.AddCell(qrCodePdf);

    }

    #endregion

}
