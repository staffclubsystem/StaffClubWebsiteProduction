using System.Globalization;

using Nop.Core.Domain.Common;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Localization;
using Nop.Core.Infrastructure;
using Nop.Services.Localization;
using Nop.Services.Helpers;
using Nop.Services.Media;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Vendors;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Stores;
using Nop.Services.Vendors;
using Nop.Services.Html;

using iTextSharp.text;
using iTextSharp.text.pdf;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

public class OrderItemPdfService : IOrderItemPdfService
{
    #region Fields

    protected readonly AddressSettings _addressSettings;
    protected readonly CatalogSettings _catalogSettings;
    protected readonly CurrencySettings _currencySettings;
    protected readonly ICurrencyService _currencyService;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly IProductService _productService;
    protected readonly VendorSettings _vendorSettings;
    protected readonly IVendorService _vendorService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly ILanguageService _languageService;
    protected readonly ILocalizationService _localizationService;
    protected readonly INopFileProvider _fileProvider;     
    protected readonly IPictureService _pictureService;     
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;
    protected readonly IStoreService _storeService;
    protected readonly IThumbService _thumbService;
    protected readonly IWorkContext _workContext;   
    protected readonly PdfSettings _pdfSettings;
    protected readonly IOrderService _orderService;
    protected readonly IPaymentService _paymentService;
    protected readonly IPaymentPluginManager _paymentPluginManager;
    protected readonly IAddressService _addressService;
    protected readonly IHtmlFormatter _htmlFormatter;
    protected readonly OrderWorkflowSettings _orderWorkflowSettings;

    #endregion

    #region Ctor

    public OrderItemPdfService(AddressSettings addressSettings,
        CatalogSettings catalogSettings,
        CurrencySettings currencySettings,
        ICurrencyService currencyService,
        IDateTimeHelper dateTimeHelper,
        ILanguageService languageService,
        ILocalizationService localizationService,
        IMeasureService measureService,
        INopFileProvider fileProvider,
        IOrderService orderService,
        IPaymentService paymentService,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductService productService,
        ISettingService settingService,
        IStoreContext storeContext,
        IStoreService storeService,
        IThumbService thumbService,
        IVendorService vendorService,
        IWorkContext workContext,
        MeasureSettings measureSettings,
        PdfSettings pdfSettings,
        TaxSettings taxSettings,
        VendorSettings vendorSettings,
        IPaymentPluginManager paymentPluginManager,
        IAddressService addressService,
        IHtmlFormatter htmlFormatter,
        OrderWorkflowSettings orderWorkflowSettings)
    {
        _addressSettings = addressSettings;
        _catalogSettings = catalogSettings;
        _currencySettings = currencySettings;
        _currencyService = currencyService;
        _priceFormatter = priceFormatter;
        _productService = productService;
        _vendorSettings = vendorSettings;
        _vendorService = vendorService;
        _dateTimeHelper = dateTimeHelper;
        _languageService = languageService;
        _localizationService = localizationService;       
        _fileProvider = fileProvider;       
        _pictureService = pictureService;      
        _settingService = settingService;
        _storeContext = storeContext;
        _storeService = storeService;
        _thumbService = thumbService;
        _workContext = workContext;    
        _pdfSettings = pdfSettings;
        _orderService=orderService;
        _paymentService = paymentService;
        _paymentPluginManager = paymentPluginManager;
        _addressService = addressService;
        _htmlFormatter = htmlFormatter;
        _orderWorkflowSettings = orderWorkflowSettings;
    }

    #endregion

    #region Utilities

    /// <summary>
    /// Get font
    /// </summary>
    /// <returns>Font</returns>
    protected virtual Font GetFont()
    {
        //nopCommerce supports Unicode characters
        //nopCommerce uses Free Serif font by default (~/App_Data/Pdf/FreeSerif.ttf file)
        //It was downloaded from http://savannah.gnu.org/projects/freefont
        return GetFont(_orderWorkflowSettings.FontFileName);
    }

    /// <summary>
    /// Get font
    /// </summary>
    /// <param name="fontFileName">Font file name</param>
    /// <returns>Font</returns>
    protected virtual Font GetFont(string fontFileName)
    {
        if (fontFileName == null)
            throw new ArgumentNullException(nameof(fontFileName));

        try
        {
            var fontPath = _fileProvider.Combine(_fileProvider.MapPath("~/Plugins/SSI.Apollo.OrderWorkflow/Content/Fonts/"), fontFileName);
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
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the pDF cell
    /// </returns>
    protected virtual async Task<PdfPCell> GetPdfCellAsync(string resourceKey, Language lang, Font font)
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
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the paragraph
    /// </returns>
    protected virtual async Task<Paragraph> GetParagraphAsync(string resourceKey, Language lang, Font font, params object[] args)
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
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the paragraph
    /// </returns>
    protected virtual async Task<Paragraph> GetParagraphAsync(string resourceKey, string indent, Language lang, Font font, params object[] args)
    {
        var formatText = await _localizationService.GetResourceAsync(resourceKey, lang.Id);
        return new Paragraph(indent + (args.Any() ? string.Format(formatText, args) : formatText), font);
    }

    /// <summary>
    /// Print footer
    /// </summary>
    /// <param name="pdfSettingsByStore">PDF settings</param>
    /// <param name="pdfWriter">PDF writer</param>
    /// <param name="pageSize">Page size</param>
    /// <param name="lang">Language</param>
    /// <param name="font">Font</param>
    protected virtual void PrintFooter(PdfSettings pdfSettingsByStore, PdfWriter pdfWriter, Rectangle pageSize, Language lang, Font font)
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
    /// Print header
    /// </summary>
    /// <param name="pdfSettingsByStore">PDF settings</param>
    /// <param name="lang">Language</param>
    /// <param name="order">Order</param>
    /// <param name="font">Text font</param>
    /// <param name="titleFont">Title font</param>
    /// <param name="doc">Document</param>
    protected virtual async Task PrintHeader(PdfSettings pdfSettingsByStore, Language lang, Order order, Font font, Font titleFont, Document doc)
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

        var cellHeader = GetPdfCell(string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Order#", lang.Id), order.CustomOrderNumber), titleFont);
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.Phrase.Add(new Phrase(anchor));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.Phrase.Add(await GetParagraphAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.OrderDate", lang, font, 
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
            logo.ScaleToFit(size, size);

            var cellLogo = new PdfPCell { Border = Rectangle.NO_BORDER };
            cellLogo.AddElement(logo);
            headerTable.AddCell(cellLogo);
        }

        doc.Add(headerTable);
    }

    protected virtual async Task PrintProductsAsync(int vendorId, Language lang, Font titleFont, Document doc, Font font, Font attributesFont)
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

        var cellProductItem = await GetPdfCellAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport", lang, titleFont);
        //cellProductItem.BackgroundColor = BaseColor.LightGray;
        //cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        cellProductItem.Border = Rectangle.NO_BORDER;
        headerTable.AddCell(cellProductItem);

        //SKU       
        
        cellProductItem = await GetPdfCellAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Category", lang, titleFont);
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

    public virtual async Task PrintOrdersToPdfAsync(Stream stream, IList<OrderItem> orderItems, int languageId = 0, int vendorId = 0)
    {
        if (stream == null)
            throw new ArgumentNullException(nameof(stream));

        if (orderItems == null)
            throw new ArgumentNullException(nameof(orderItems));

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

        // var ordCount = orderItems.Count;
        var lang = await _languageService.GetLanguageByIdAsync(languageId == 0 ? 1 : languageId);

        if (lang == null || !lang.Published)
            lang = (await _workContext.GetWorkingLanguageAsync());

        await PrintProductsAsync(vendorId, lang, titleFont, doc, font, attributesFont);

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

        var cellProductItem = await GetPdfCellAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Customer", lang, font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);


        //Order Details

        cellProductItem = await GetPdfCellAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.OrderDetails", lang, font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);


        //Payment 

        cellProductItem = await GetPdfCellAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Payment", lang, font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        // Paid Date

        cellProductItem = await GetPdfCellAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.PaidDate", lang, font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        // Payment Method

        cellProductItem = await GetPdfCellAsync("Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Method", lang, font);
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
            cellProductItem = GetPdfCell(customerId, font);

            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            productsTable.AddCell(cellProductItem);            
           
            var pAttribTable = new PdfPTable(1) { RunDirection = GetDirection(lang) };
            pAttribTable.DefaultCell.Border = Rectangle.NO_BORDER;

            // Order Details
            var getParentProduct = await _productService.GetProductByIdAsync(p.ParentGroupedProductId);
            if(getParentProduct != null)
            {
                pAttribTable.AddCell(new Paragraph(getParentProduct.Name, font));
                cellProductItem.AddElement(new Paragraph(getParentProduct.Name, font));
            }
            
            var name = await _localizationService.GetLocalizedAsync(p, x => x.Name, lang.Id);
            pAttribTable.AddCell(new Paragraph(name, font));
            cellProductItem.AddElement(new Paragraph(name, font));
            // Product Attributes
            if (!string.IsNullOrEmpty(orderItem.AttributeDescription))
            {
                var attributesParagraph =
                    new Paragraph(_htmlFormatter.ConvertHtmlToPlainText(orderItem.AttributeDescription, true, true), attributesFont);
                pAttribTable.AddCell(attributesParagraph);
            }
            productsTable.AddCell(pAttribTable);

            // Payment Status                
            var paymentStatus = await _localizationService.GetLocalizedEnumAsync(order.PaymentStatus);
            cellProductItem = GetPdfCell(paymentStatus, font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

            //Paid Date
            var paidDateUtc = "Not Paid";
            if (order.PaidDateUtc != null)
            {
                //Payment Status
                paidDateUtc = order.PaidDateUtc.ToString();
            }

            cellProductItem = GetPdfCell(paidDateUtc, font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

            //Payment Method
            var paymentMethod = string.IsNullOrEmpty(order.PaymentMethodSystemName) ? null : await _paymentPluginManager.LoadPluginBySystemNameAsync(order.PaymentMethodSystemName);
            var paymentMethodFriendlyName = paymentMethod != null ?
                await _localizationService.GetLocalizedFriendlyNameAsync(paymentMethod, (await _workContext.GetWorkingLanguageAsync()).Id) : order.PaymentMethodSystemName;
            cellProductItem = GetPdfCell(paymentMethodFriendlyName, font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

        }
        doc.Add(productsTable);
        
        doc.NewPage();
        doc.Close();
    }
}
