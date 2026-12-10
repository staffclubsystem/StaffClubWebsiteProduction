using System.Globalization;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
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
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Vendors;

using iTextSharp.text;
using iTextSharp.text.pdf;

using Nop.Plugin.Apollo.OrderWorkflow.Settings;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

/// <summary>
/// PDF service
/// </summary>
public partial class OrderWorkflowPdfService : IOrderWorkflowPdfService
{

    #region Fields

    protected readonly AddressSettings _addressSettings;
    protected readonly CatalogSettings _catalogSettings;
    protected readonly CurrencySettings _currencySettings;
    protected readonly IAttributeFormatter<AddressAttribute, AddressAttributeValue> _addressAttributeFormatter;
    protected readonly IAddressService _addressService;
    protected readonly ICountryService _countryService;
    protected readonly ICurrencyService _currencyService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly ILanguageService _languageService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IMeasureService _measureService;
    protected readonly IOrderService _orderService;
    protected readonly INopFileProvider _fileProvider;
    protected readonly IPictureService _pictureService;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly IProductService _productService;
    protected readonly ISettingService _settingService;
    protected readonly IShipmentService _shipmentService;
    protected readonly IStateProvinceService _stateProvinceService;
    protected readonly IStoreContext _storeContext;
    protected readonly IStoreService _storeService;
    protected readonly IVendorService _vendorService;
    protected readonly IThumbService _thumbService;
    protected readonly IWorkContext _workContext;
    protected readonly MeasureSettings _measureSettings;
    protected readonly PdfSettings _pdfSettings;
    protected readonly TaxSettings _taxSettings;
    protected readonly VendorSettings _vendorSettings;
    protected readonly IHtmlFormatter _htmlFormatter;
    protected readonly OrderWorkflowSettings _orderWorkflowSettings;

    #endregion

    #region Ctor

    public OrderWorkflowPdfService(AddressSettings addressSettings,
        CatalogSettings catalogSettings,
        CurrencySettings currencySettings,
        IAttributeFormatter<AddressAttribute, AddressAttributeValue> addressAttributeFormatter,
        IAddressService addressService,
        ICountryService countryService,
        ICurrencyService currencyService,
        IDateTimeHelper dateTimeHelper,
        ILanguageService languageService,
        ILocalizationService localizationService,
        IMeasureService measureService,
        INopFileProvider fileProvider,
        IOrderService orderService,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductService productService,
        ISettingService settingService,
        IShipmentService shipmentService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        IStoreService storeService,
        IVendorService vendorService,
        IThumbService thumbService,
        IWorkContext workContext,
        MeasureSettings measureSettings,
        PdfSettings pdfSettings,
        TaxSettings taxSettings,
        VendorSettings vendorSettings,
        IHtmlFormatter htmlFormatter,
        OrderWorkflowSettings orderWorkflowSettings)
    {
        _addressSettings = addressSettings;
        _addressService = addressService;
        _catalogSettings = catalogSettings;
        _countryService = countryService;
        _currencySettings = currencySettings;
        _addressAttributeFormatter = addressAttributeFormatter;
        _currencyService = currencyService;
        _dateTimeHelper = dateTimeHelper;
        _languageService = languageService;
        _localizationService = localizationService;
        _measureService = measureService;
        _fileProvider = fileProvider;
        _orderService = orderService;
        _pictureService = pictureService;
        _priceFormatter = priceFormatter;
        _productService = productService;
        _settingService = settingService;
        _shipmentService = shipmentService;
        _storeContext = storeContext;
        _stateProvinceService = stateProvinceService;
        _storeService = storeService;
        _vendorService = vendorService;
        _thumbService = thumbService;
        _workContext = workContext;
        _measureSettings = measureSettings;
        _pdfSettings = pdfSettings;
        _taxSettings = taxSettings;
        _vendorSettings = vendorSettings;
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
    /// Print order notes
    /// </summary>
    /// <param name="pdfSettingsByStore">PDF settings</param>
    /// <param name="order">Order</param>
    /// <param name="lang">Language</param>
    /// <param name="titleFont">Title font</param>
    /// <param name="doc">Document</param>
    /// <param name="font">Font</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task PrintOrderNotesAsync(PdfSettings pdfSettingsByStore, Order order, Language lang, Font titleFont, Document doc, Font font)
    {
        if (!pdfSettingsByStore.RenderOrderNotes)
            return;

        var orderNotes = (await _orderService.GetOrderNotesByOrderIdAsync(order.Id, true))
            .OrderByDescending(on => on.CreatedOnUtc)
            .ToList();

        if (!orderNotes.Any())
            return;

        var notesHeader = new PdfPTable(1)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };

        var cellOrderNote = await GetPdfCellAsync("Plugins.Apollo.OrderWorkflow.Pdf.OrderNotes", lang, titleFont);
        cellOrderNote.Border = Rectangle.NO_BORDER;
        notesHeader.AddCell(cellOrderNote);
        doc.Add(notesHeader);
        doc.Add(new Paragraph(" "));

        var notesTable = new PdfPTable(2)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };
        notesTable.SetWidths(lang.Rtl ? new[] { 70, 30 } : new[] { 30, 70 });

        //created on
        cellOrderNote = await GetPdfCellAsync("Plugins.Apollo.OrderWorkflow.Pdf.OrderNotes.CreatedOn", lang, font);
        cellOrderNote.BackgroundColor = BaseColor.LightGray;
        cellOrderNote.HorizontalAlignment = Element.ALIGN_CENTER;
        notesTable.AddCell(cellOrderNote);

        //note
        cellOrderNote = await GetPdfCellAsync("Plugins.Apollo.OrderWorkflow.Pdf.OrderNotes.Note", lang, font);
        cellOrderNote.BackgroundColor = BaseColor.LightGray;
        cellOrderNote.HorizontalAlignment = Element.ALIGN_CENTER;
        notesTable.AddCell(cellOrderNote);

        foreach (var orderNote in orderNotes)
        {
            cellOrderNote = GetPdfCell(await _dateTimeHelper.ConvertToUserTimeAsync(orderNote.CreatedOnUtc, DateTimeKind.Utc), font);
            cellOrderNote.HorizontalAlignment = Element.ALIGN_LEFT;
            notesTable.AddCell(cellOrderNote);

            cellOrderNote = GetPdfCell(_htmlFormatter.ConvertHtmlToPlainText(_orderService.FormatOrderNoteText(orderNote), true, true), font);
            cellOrderNote.HorizontalAlignment = Element.ALIGN_LEFT;
            notesTable.AddCell(cellOrderNote);

            //should we display a link to downloadable files here?
            //I think, no. Anyway, PDFs are printable documents and links (files) are useful here
        }

        doc.Add(notesTable);
    }

    /// <summary>
    /// Print totals
    /// </summary>
    /// <param name="vendorId">Vendor identifier</param>
    /// <param name="lang">Language</param>
    /// <param name="order">Order</param>
    /// <param name="font">Text font</param>
    /// <param name="titleFont">Title font</param>
    /// <param name="doc">PDF document</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task PrintTotalsAsync(int vendorId, Language lang, Order order, Font font, Font titleFont, Document doc)
    {
        //vendors cannot see totals
        if (vendorId != 0)
            return;

        //subtotal
        var totalsTable = new PdfPTable(1)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };
        totalsTable.DefaultCell.Border = Rectangle.NO_BORDER;

        var languageId = lang.Id;

        //order subtotal
        if (order.CustomerTaxDisplayType == TaxDisplayType.IncludingTax &&
            !_taxSettings.ForceTaxExclusionFromOrderSubtotal)
        {
            //including tax

            var orderSubtotalInclTaxInCustomerCurrency =
                _currencyService.ConvertCurrency(order.OrderSubtotalInclTax, order.CurrencyRate);
            var orderSubtotalInclTaxStr = await _priceFormatter.FormatPriceAsync(orderSubtotalInclTaxInCustomerCurrency, true,
                order.CustomerCurrencyCode, languageId, true);

            var p = GetPdfCell($"{await _localizationService.GetResourceAsync("Plugins.Apollo.OrderWorkflow.Pdf.Sub-Total", languageId)} {orderSubtotalInclTaxStr}", font);
            p.HorizontalAlignment = Element.ALIGN_RIGHT;
            p.Border = Rectangle.NO_BORDER;
            totalsTable.AddCell(p);
        }
        else
        {
            //excluding tax

            var orderSubtotalExclTaxInCustomerCurrency = 
                _currencyService.ConvertCurrency(order.OrderSubtotalExclTax, order.CurrencyRate);
            var orderSubtotalExclTaxStr = await _priceFormatter.FormatPriceAsync(orderSubtotalExclTaxInCustomerCurrency, true,
                order.CustomerCurrencyCode, languageId, false);

            var p = GetPdfCell($"{await _localizationService.GetResourceAsync("Plugins.Apollo.OrderWorkflow.Pdf.Sub-Total", languageId)} {orderSubtotalExclTaxStr}", font);
            p.HorizontalAlignment = Element.ALIGN_RIGHT;
            p.Border = Rectangle.NO_BORDER;
            totalsTable.AddCell(p);
        }

        //discount (applied to order subtotal)
        if (order.OrderSubTotalDiscountExclTax > decimal.Zero)
        {
            //order subtotal
            if (order.CustomerTaxDisplayType == TaxDisplayType.IncludingTax &&
                !_taxSettings.ForceTaxExclusionFromOrderSubtotal)
            {
                //including tax

                var orderSubTotalDiscountInclTaxInCustomerCurrency =  
                    _currencyService.ConvertCurrency(order.OrderSubTotalDiscountInclTax, order.CurrencyRate);
                var orderSubTotalDiscountInCustomerCurrencyStr = await _priceFormatter.FormatPriceAsync(
                    -orderSubTotalDiscountInclTaxInCustomerCurrency, true, order.CustomerCurrencyCode, languageId, true);

                var p = GetPdfCell($"{await _localizationService.GetResourceAsync("Plugins.Apollo.OrderWorkflow.Pdf.Discount", languageId)} {orderSubTotalDiscountInCustomerCurrencyStr}", font);
                p.HorizontalAlignment = Element.ALIGN_RIGHT;
                p.Border = Rectangle.NO_BORDER;
                totalsTable.AddCell(p);
            }
            else
            {
                //excluding tax

                var orderSubTotalDiscountExclTaxInCustomerCurrency =  
                    _currencyService.ConvertCurrency(order.OrderSubTotalDiscountExclTax, order.CurrencyRate);
                var orderSubTotalDiscountInCustomerCurrencyStr = await _priceFormatter.FormatPriceAsync(
                    -orderSubTotalDiscountExclTaxInCustomerCurrency, true, order.CustomerCurrencyCode, languageId, false);

                var p = GetPdfCell($"{await _localizationService.GetResourceAsync("Plugins.Apollo.OrderWorkflow.Pdf.Discount", languageId)} {orderSubTotalDiscountInCustomerCurrencyStr}", font);
                p.HorizontalAlignment = Element.ALIGN_RIGHT;
                p.Border = Rectangle.NO_BORDER;
                totalsTable.AddCell(p);
            }
        }

        //shipping
        if (order.ShippingStatus != ShippingStatus.ShippingNotRequired)
        {
            if (order.CustomerTaxDisplayType == TaxDisplayType.IncludingTax)
            {
                //including tax
                var orderShippingInclTaxInCustomerCurrency =  
                    _currencyService.ConvertCurrency(order.OrderShippingInclTax, order.CurrencyRate);
                var orderShippingInclTaxStr = await _priceFormatter.FormatShippingPriceAsync(
                    orderShippingInclTaxInCustomerCurrency, true, order.CustomerCurrencyCode, languageId, true);

                var p = GetPdfCell($"{ await _localizationService.GetResourceAsync("Plugins.Apollo.OrderWorkflow.Pdf.Shipping", languageId)} {orderShippingInclTaxStr}", font);
                p.HorizontalAlignment = Element.ALIGN_RIGHT;
                p.Border = Rectangle.NO_BORDER;
                totalsTable.AddCell(p);
            }
            else
            {
                //excluding tax
                var orderShippingExclTaxInCustomerCurrency =  
                    _currencyService.ConvertCurrency(order.OrderShippingExclTax, order.CurrencyRate);
                var orderShippingExclTaxStr =  await _priceFormatter.FormatShippingPriceAsync(
                    orderShippingExclTaxInCustomerCurrency, true, order.CustomerCurrencyCode, languageId, false);

                var p = GetPdfCell($"{await _localizationService.GetResourceAsync("Plugins.Apollo.OrderWorkflow.Pdf.Shipping", languageId)} {orderShippingExclTaxStr}", font);
                p.HorizontalAlignment = Element.ALIGN_RIGHT;
                p.Border = Rectangle.NO_BORDER;
                totalsTable.AddCell(p);
            }
        }

        //tax
        var taxStr = string.Empty;
        var taxRates = new SortedDictionary<decimal, decimal>();
        bool displayTax;
        var displayTaxRates = true;
        if (_taxSettings.HideTaxInOrderSummary && order.CustomerTaxDisplayType == TaxDisplayType.IncludingTax)
        {
            displayTax = false;
        }
        else
        {
            if (order.OrderTax == 0 && _taxSettings.HideZeroTax)
            {
                displayTax = false;
                displayTaxRates = false;
            }
            else
            {
                taxRates = _orderService.ParseTaxRates(order, order.TaxRates);

                displayTaxRates = _taxSettings.DisplayTaxRates && taxRates.Any();
                displayTax = !displayTaxRates;

                var orderTaxInCustomerCurrency = _currencyService.ConvertCurrency(order.OrderTax, order.CurrencyRate);
                taxStr = await _priceFormatter.FormatPriceAsync(orderTaxInCustomerCurrency, true, order.CustomerCurrencyCode,
                    false, languageId);
            }
        }

        if (displayTax)
        {
            var p = GetPdfCell($"{await _localizationService.GetResourceAsync("Plugins.Apollo.OrderWorkflow.Pdf.Tax", languageId)} {taxStr}", font);
            p.HorizontalAlignment = Element.ALIGN_RIGHT;
            p.Border = Rectangle.NO_BORDER;
            totalsTable.AddCell(p);
        }

        if (displayTaxRates)
        {
            foreach (var item in taxRates)
            {
                var taxRate = string.Format(await _localizationService.GetResourceAsync("Plugins.Apollo.OrderWorkflow.Pdf.TaxRate", languageId),
                    _priceFormatter.FormatTaxRate(item.Key));
                var taxValue = await _priceFormatter.FormatPriceAsync(
                    _currencyService.ConvertCurrency(item.Value, order.CurrencyRate), true, order.CustomerCurrencyCode,
                    false, languageId);

                var p = GetPdfCell($"{taxRate} {taxValue}", font);
                p.HorizontalAlignment = Element.ALIGN_RIGHT;
                p.Border = Rectangle.NO_BORDER;
                totalsTable.AddCell(p);
            }
        }

        //order total
        var orderTotalInCustomerCurrency = _currencyService.ConvertCurrency(order.OrderTotal, order.CurrencyRate);
        var orderTotalStr = await _priceFormatter.FormatPriceAsync(orderTotalInCustomerCurrency, true, order.CustomerCurrencyCode, false, languageId);

        var pTotal = GetPdfCell($"{await _localizationService.GetResourceAsync("Plugins.Apollo.OrderWorkflow.Pdf.OrderTotal", languageId)} {orderTotalStr}", titleFont);
        pTotal.HorizontalAlignment = Element.ALIGN_RIGHT;
        pTotal.Border = Rectangle.NO_BORDER;
        totalsTable.AddCell(pTotal);

        doc.Add(totalsTable);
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
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task PrintAddressesAsync(int vendorId, Language lang, Font titleFont, Order order, Font font, Document doc)
    {
        var addressTable = new PdfPTable(2) { RunDirection = GetDirection(lang) };
        addressTable.DefaultCell.Border = Rectangle.NO_BORDER;
        addressTable.WidthPercentage = 100f;
        addressTable.SetWidths(new[] { 50, 50 });

        //billing info
        await PrintBillingInfoAsync(vendorId, lang, titleFont, order, font, addressTable);

        //shipping info
        await PrintShippingInfoAsync(lang, order, titleFont, font, addressTable);

        doc.Add(addressTable);
        doc.Add(new Paragraph(" "));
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

            if (order.ShippingAddressId == null || await _addressService.GetAddressByIdAsync(order.ShippingAddressId.Value) is not Address shippingAddress)
                throw new NopException($"Shipping is required, but address is not available. Order ID = {order.Id}");

            shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.ShippingInformation", lang, titleFont));
            if (!string.IsNullOrEmpty(shippingAddress.Company))
                shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Company", indent, lang, font, shippingAddress.Company));
            shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Name", indent, lang, font, shippingAddress.FirstName + " " + shippingAddress.LastName));
            if (_addressSettings.PhoneEnabled)
                shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Phone", indent, lang, font, shippingAddress.PhoneNumber));
            if (_addressSettings.FaxEnabled && !string.IsNullOrEmpty(shippingAddress.FaxNumber))
                shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Fax", indent, lang, font, shippingAddress.FaxNumber));
            if (_addressSettings.StreetAddressEnabled)
                shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Address", indent, lang, font, shippingAddress.Address1));
            if (_addressSettings.StreetAddress2Enabled && !string.IsNullOrEmpty(shippingAddress.Address2))
                shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Address2", indent, lang, font, shippingAddress.Address2));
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

            shippingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.ShippingMethod", indent, lang, font, order.ShippingMethod));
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

        billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.BillingInformation", lang, titleFont));

        var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);

        if (_addressSettings.CompanyEnabled && !string.IsNullOrEmpty(billingAddress.Company))
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Company", indent, lang, font, billingAddress.Company));

        billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Name", indent, lang, font, billingAddress.FirstName + " " + billingAddress.LastName));

        if (_addressSettings.PhoneEnabled)
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Phone", indent, lang, font, billingAddress.PhoneNumber));

        if (_addressSettings.FaxEnabled && !string.IsNullOrEmpty(billingAddress.FaxNumber))
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Fax", indent, lang, font, billingAddress.FaxNumber));

        if (_addressSettings.StreetAddressEnabled)
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Address", indent, lang, font, billingAddress.Address1));

        if (_addressSettings.StreetAddress2Enabled && !string.IsNullOrEmpty(billingAddress.Address2))
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.Address2", indent, lang, font, billingAddress.Address2));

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
            billingAddressPdf.AddCell(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.VATNumber", indent, lang, font, order.VatNumber));

        //custom attributes
        var customBillingAddressAttributes = await _addressAttributeFormatter
            .FormatAttributesAsync(billingAddress.CustomAttributes, $"<br />{indent}");
        if (!string.IsNullOrEmpty(customBillingAddressAttributes))
        {
            var text = _htmlFormatter.ConvertHtmlToPlainText(customBillingAddressAttributes, true, true);
            billingAddressPdf.AddCell(new Paragraph(indent + text, font));
        }

        addressTable.AddCell(billingAddressPdf);
    }

    /// <summary>
    /// Print products
    /// </summary>
    /// <param name="vendorId">Vendor identifier</param>
    /// <param name="lang">Language</param>
    /// <param name="titleFont">Title font</param>
    /// <param name="doc">Document</param>
    /// <param name="order">Order</param>
    /// <param name="font">Text font</param>
    /// <param name="attributesFont">Product attributes font</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task PrintProductsAsync(int vendorId, Language lang, Font titleFont, Document doc, Order order, Font font, Font attributesFont)
    {
        var productsHeader = new PdfPTable(1)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };
        var cellProducts = await GetPdfCellAsync("Plugins.Apollo.Core.Pdf.OrderItems", lang, titleFont);
        cellProducts.Border = Rectangle.NO_BORDER;
        productsHeader.AddCell(cellProducts);
        doc.Add(productsHeader);
        doc.Add(new Paragraph(" "));

        //a vendor should have access only to products
        var orderItems = await _orderService.GetOrderItemsAsync(order.Id, vendorId: vendorId);

        var count = 4 + (_catalogSettings.ShowSkuOnProductDetailsPage ? 1 : 0)
                    + (_vendorSettings.ShowVendorOnOrderDetailsPage ? 1 : 0);

        var productsTable = new PdfPTable(count)
        {
            RunDirection = GetDirection(lang),
            WidthPercentage = 100f
        };

        var widths = new Dictionary<int, int[]>
        {
            { 4, new[] { 50, 20, 10, 20 } },
            { 5, new[] { 45, 15, 15, 10, 15 } },
            { 6, new[] { 40, 13, 13, 12, 10, 12 } }
        };

        productsTable.SetWidths(lang.Rtl ? widths[count].Reverse().ToArray() : widths[count]);

        //product name
        var cellProductItem = await GetPdfCellAsync("Plugins.Apollo.Core.Pdf.ProductName", lang, font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        //SKU
        if (_catalogSettings.ShowSkuOnProductDetailsPage)
        {
            cellProductItem = await GetPdfCellAsync("Plugins.Apollo.Core.Pdf.SKU", lang, font);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            productsTable.AddCell(cellProductItem);
        }

        //Vendor name
        if (_vendorSettings.ShowVendorOnOrderDetailsPage)
        {
            cellProductItem = await GetPdfCellAsync("Plugins.Apollo.Core.Pdf.VendorName", lang, font);
            cellProductItem.BackgroundColor = BaseColor.LightGray;
            cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
            productsTable.AddCell(cellProductItem);
        }

        //price
        cellProductItem = await GetPdfCellAsync("Plugins.Apollo.Core.Pdf.ProductPrice", lang, font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        //qty
        cellProductItem = await GetPdfCellAsync("Plugins.Apollo.Core.Pdf.ProductQuantity", lang, font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        //total
        cellProductItem = await GetPdfCellAsync("Plugins.Apollo.Core.Pdf.ProductTotal", lang, font);
        cellProductItem.BackgroundColor = BaseColor.LightGray;
        cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
        productsTable.AddCell(cellProductItem);

        var vendors = _vendorSettings.ShowVendorOnOrderDetailsPage ? await _vendorService.GetVendorsByProductIdsAsync(orderItems.Select(item => item.ProductId).ToArray()) : new List<Vendor>();

        foreach (var orderItem in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);

            var pAttribTable = new PdfPTable(1) { RunDirection = GetDirection(lang) };
            pAttribTable.DefaultCell.Border = Rectangle.NO_BORDER;

            //product name
            var name = await _localizationService.GetLocalizedAsync(product, x => x.Name, lang.Id);
            pAttribTable.AddCell(new Paragraph(name, font));
            cellProductItem.AddElement(new Paragraph(name, font));
            //attributes
            if (!string.IsNullOrEmpty(orderItem.AttributeDescription))
            {
                var attributesParagraph =
                    new Paragraph(_htmlFormatter.ConvertHtmlToPlainText(orderItem.AttributeDescription, true, true),
                        attributesFont);
                pAttribTable.AddCell(attributesParagraph);
            }

            //rental info
            if (product.IsRental)
            {
                var rentalStartDate = orderItem.RentalStartDateUtc.HasValue
                    ? _productService.FormatRentalDate(product, orderItem.RentalStartDateUtc.Value)
                    : string.Empty;
                var rentalEndDate = orderItem.RentalEndDateUtc.HasValue
                    ? _productService.FormatRentalDate(product, orderItem.RentalEndDateUtc.Value)
                    : string.Empty;
                var rentalInfo = string.Format(await _localizationService.GetResourceAsync("Order.Rental.FormattedDate"),
                    rentalStartDate, rentalEndDate);

                var rentalInfoParagraph = new Paragraph(rentalInfo, attributesFont);
                pAttribTable.AddCell(rentalInfoParagraph);
            }

            productsTable.AddCell(pAttribTable);

            //SKU
            if (_catalogSettings.ShowSkuOnProductDetailsPage)
            {
                var sku = await _productService.FormatSkuAsync(product, orderItem.AttributesXml);
                cellProductItem = GetPdfCell(sku ?? string.Empty, font);
                cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
                productsTable.AddCell(cellProductItem);
            }

            //Vendor name
            if (_vendorSettings.ShowVendorOnOrderDetailsPage)
            {
                var vendorName = vendors.FirstOrDefault(v => v.Id == product.VendorId)?.Name ?? string.Empty;
                cellProductItem = GetPdfCell(vendorName, font);
                cellProductItem.HorizontalAlignment = Element.ALIGN_CENTER;
                productsTable.AddCell(cellProductItem);
            }

            //price
            string unitPrice;
            if (order.CustomerTaxDisplayType == TaxDisplayType.IncludingTax)
            {
                //including tax
                var unitPriceInclTaxInCustomerCurrency =
                    _currencyService.ConvertCurrency(orderItem.UnitPriceInclTax, order.CurrencyRate);
                unitPrice = await _priceFormatter.FormatPriceAsync(unitPriceInclTaxInCustomerCurrency, true,
                    order.CustomerCurrencyCode, lang.Id, true);
            }
            else
            {
                //excluding tax
                var unitPriceExclTaxInCustomerCurrency =
                    _currencyService.ConvertCurrency(orderItem.UnitPriceExclTax, order.CurrencyRate);
                unitPrice = await _priceFormatter.FormatPriceAsync(unitPriceExclTaxInCustomerCurrency, true,
                    order.CustomerCurrencyCode, lang.Id, false);
            }

            cellProductItem = GetPdfCell(unitPrice, font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

            //qty
            cellProductItem = GetPdfCell(orderItem.Quantity, font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);

            //total
            string subTotal;
            if (order.CustomerTaxDisplayType == TaxDisplayType.IncludingTax)
            {
                //including tax
                var priceInclTaxInCustomerCurrency =
                    _currencyService.ConvertCurrency(orderItem.PriceInclTax, order.CurrencyRate);
                subTotal = await _priceFormatter.FormatPriceAsync(priceInclTaxInCustomerCurrency, true, order.CustomerCurrencyCode,
                    lang.Id, true);
            }
            else
            {
                //excluding tax
                var priceExclTaxInCustomerCurrency =
                    _currencyService.ConvertCurrency(orderItem.PriceExclTax, order.CurrencyRate);
                subTotal = await _priceFormatter.FormatPriceAsync(priceExclTaxInCustomerCurrency, true, order.CustomerCurrencyCode,
                    lang.Id, false);
            }

            cellProductItem = GetPdfCell(subTotal, font);
            cellProductItem.HorizontalAlignment = Element.ALIGN_LEFT;
            productsTable.AddCell(cellProductItem);
        }

        doc.Add(productsTable);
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

        var cellHeader = GetPdfCell(string.Format(await _localizationService.GetResourceAsync("Plugins.Apollo.OrderWorkflow.Pdf.Order#", lang.Id), order.CustomOrderNumber), titleFont);
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.Phrase.Add(new Phrase(anchor));
        cellHeader.Phrase.Add(new Phrase(Environment.NewLine));
        cellHeader.Phrase.Add(await GetParagraphAsync("Plugins.Apollo.OrderWorkflow.Pdf.OrderDate", lang, font, (await _dateTimeHelper.ConvertToUserTimeAsync(order.CreatedOnUtc, DateTimeKind.Utc)).ToString("D", new CultureInfo(lang.LanguageCulture))));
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

    #endregion

    #region Methods

    /// <summary>
    /// Print an order to PDF
    /// </summary>
    /// <param name="order">Order</param>
    /// <param name="languageId">Language identifier; 0 to use a language used when placing an order</param>
    /// <param name="vendorId">Vendor identifier to limit materials; 0 to print all materials. If specified, then totals won't be printed</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains a path of generated file
    /// </returns>
    public virtual async Task<string> PrintOrderToPdfAsync(Order order, int languageId = 0, int vendorId = 0)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        var fileName = $"order_{order.OrderGuid}_{CommonHelper.GenerateRandomDigitCode(4)}.pdf";
        var filePath = _fileProvider.Combine(_fileProvider.MapPath("~/wwwroot/files/exportimport"), fileName);
        await using (var fileStream = new FileStream(filePath, FileMode.Create))
        {
            var orders = new List<Order> { order };
            await PrintOrdersToPdfAsync(fileStream, orders, languageId, vendorId);
        }

        return filePath;
    }

    /// <summary>
    /// Print orders to PDF
    /// </summary>
    /// <param name="stream">Stream</param>
    /// <param name="orders">Orders</param>
    /// <param name="languageId">Language identifier; 0 to use a language used when placing an order</param>
    /// <param name="vendorId">Vendor identifier to limit materials; 0 to print all materials. If specified, then totals won't be printed</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task PrintOrdersToPdfAsync(Stream stream, IList<Order> orders, int languageId = 0, int vendorId = 0)
    {
        if (stream == null)
            throw new ArgumentNullException(nameof(stream));

        if (orders == null)
            throw new ArgumentNullException(nameof(orders));

        var pageSize = PageSize.A4;

        if (_pdfSettings.LetterPageSizeEnabled) 
            pageSize = PageSize.Letter;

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

            var lang = await _languageService.GetLanguageByIdAsync(languageId == 0 ? order.CustomerLanguageId : languageId);
            if (lang == null || !lang.Published)
                lang = await _workContext.GetWorkingLanguageAsync();

            //header
            await PrintHeaderAsync(pdfSettingsByStore, lang, order, font, titleFont, doc);

            //addresses
            await PrintAddressesAsync(vendorId, lang, titleFont, order, font, doc);

            //materials
            await PrintProductsAsync(vendorId, lang, titleFont, doc, order, font, attributesFont);

            //totals
            await PrintTotalsAsync(vendorId, lang, order, font, titleFont, doc);

            //order notes
            await PrintOrderNotesAsync(pdfSettingsByStore, order, lang, titleFont, doc, font);

            //footer
            PrintFooter(pdfSettingsByStore, pdfWriter, pageSize, lang, font);

            ordNum++;
            if (ordNum < ordCount) 
                doc.NewPage();
        }

        doc.Close();
    }

    #endregion
}