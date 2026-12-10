using iTextSharp.text;
using iTextSharp.text.pdf;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Core.Infrastructure;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Shipping;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// iText mailing-label PDF generator (legacy PDFHelper parity).
/// </summary>
public class MailingLabelPdfService : IMailingLabelPdfService
{
    private const string SettingPageWidth = "MailingLabels.Page.Width";
    private const string SettingPageHeight = "MailingLabels.Page.Height";
    private const string SettingMarginTop = "MailingLabels.Margin.Top";
    private const string SettingMarginLeft = "MailingLabels.Margin.Left";
    private const string SettingMarginBottom = "MailingLabels.Margin.Bottom";
    private const string SettingMarginRight = "MailingLabels.Margin.Right";

    private readonly ISettingService _settingService;
    private readonly ILocalizationService _localizationService;
    private readonly IAddressService _addressService;
    private readonly IStateProvinceService _stateProvinceService;
    private readonly ICountryService _countryService;
    private readonly IShippingMethodsService _shippingMethodsService;
    private readonly INopFileProvider _fileProvider;

    public MailingLabelPdfService(
        ISettingService settingService,
        ILocalizationService localizationService,
        IAddressService addressService,
        IStateProvinceService stateProvinceService,
        ICountryService countryService,
        IShippingMethodsService shippingMethodsService,
        INopFileProvider fileProvider)
    {
        _settingService = settingService;
        _localizationService = localizationService;
        _addressService = addressService;
        _stateProvinceService = stateProvinceService;
        _countryService = countryService;
        _shippingMethodsService = shippingMethodsService;
        _fileProvider = fileProvider;
    }

    /// <inheritdoc />
    public string BuildFileName(string prefix)
    {
        var safePrefix = string.IsNullOrWhiteSpace(prefix) ? "mailinglabels" : prefix.Trim();
        var random = CommonHelper.GenerateRandomDigitCode(4);
        return $"{safePrefix}_{DateTime.Now:yyyy-MM-dd-HH-mm-ss}_{random}.pdf";
    }

    /// <inheritdoc />
    public async Task<bool> PrintCustomerMailingLabelsToPdfAsync(Stream stream, IList<MailingLabelCustomerDto> customers)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (customers == null || customers.Count == 0)
            return false;

        var pageSize = await GetLabelPageSizeAsync();
        var margins = await GetLabelMarginsAsync();
        var doc = new Document(pageSize, margins.Left, margins.Right, margins.Top, margins.Bottom);
        PdfWriter.GetInstance(doc, stream);
        doc.Open();

        var headerFont = CreateFont(6f, Font.ITALIC);
        var bodyFont = CreateFont(11f, Font.NORMAL);
        var customerLabel = await _localizationService.GetResourceAsync("PdfMailingLabels.Customer");
        var wrotePage = false;

        foreach (var customer in customers)
        {
            if (wrotePage)
                doc.NewPage();

            // One sticker page per customer — tight leading so full address stays on the label stock.
            doc.Add(CreateLabelParagraph(
                $"{customerLabel} #{customer.MemberServiceNumber}",
                headerFont,
                Element.ALIGN_RIGHT));

            AddLabelBodyLine(doc, customer.FullName, bodyFont);
            AddLabelBodyLine(doc, customer.Address1, bodyFont);
            AddLabelBodyLine(doc, customer.Address2, bodyFont);
            AddLabelBodyLine(doc, customer.City, bodyFont);

            var stateLine = $"{customer.StateProvinceName}, {customer.ZipPostalCode}".Trim().Trim(',');
            if (!string.IsNullOrWhiteSpace(stateLine.Replace(",", string.Empty).Trim()))
                AddLabelBodyLine(doc, stateLine, bodyFont);

            wrotePage = true;
        }

        doc.Close();
        return wrotePage;
    }

    /// <inheritdoc />
    public async Task<bool> PrintOrderMailingLabelsToPdfAsync(Stream stream, IList<Order> orders)
    {
        ArgumentNullException.ThrowIfNull(stream);
        if (orders == null || orders.Count == 0)
            return false;

        var pageSize = await GetLabelPageSizeAsync();
        var margins = await GetLabelMarginsAsync();
        var doc = new Document(pageSize, margins.Left, margins.Right, margins.Top, margins.Bottom);
        PdfWriter.GetInstance(doc, stream);
        doc.Open();

        var headerFont = CreateFont(6f, Font.ITALIC);
        var bodyFont = CreateFont(11f, Font.NORMAL);
        var orderLabel = await _localizationService.GetResourceAsync("PdfPackagingSlip.Order");
        if (string.IsNullOrWhiteSpace(orderLabel) || orderLabel.StartsWith("PdfPackagingSlip.", StringComparison.Ordinal))
            orderLabel = await _localizationService.GetResourceAsync("PdfMailingLabels.Order");

        var shippingMethods = await _shippingMethodsService.GetAllShippingMethodsAsync();
        var wrotePage = false;

        foreach (var order in orders)
        {
            if (wrotePage)
                doc.NewPage();

            var orderNumber = string.IsNullOrWhiteSpace(order.CustomOrderNumber)
                ? order.Id.ToString()
                : order.CustomOrderNumber;

            // One sticker page per order — tight leading so full address stays on the label stock.
            doc.Add(CreateLabelParagraph($"{orderLabel} #{orderNumber}", headerFont, Element.ALIGN_RIGHT));

            if (order.ShippingAddressId.HasValue)
            {
                var address = await _addressService.GetAddressByIdAsync(order.ShippingAddressId.Value);
                if (address != null)
                {
                    AddLabelBodyLine(doc, $"{address.FirstName} {address.LastName}".Trim(), bodyFont);

                    var shippingMethod = shippingMethods.FirstOrDefault(method =>
                        !string.IsNullOrEmpty(order.ShippingMethod) &&
                        string.Equals(method.Name, order.ShippingMethod, StringComparison.OrdinalIgnoreCase));

                    if (shippingMethod != null)
                    {
                        var useCountry = await _settingService.GetSettingByKeyAsync(
                            $"{shippingMethod.Id}.Country", false);
                        var useAddress2 = await _settingService.GetSettingByKeyAsync(
                            $"{shippingMethod.Id}.Address2", false);
                        var useState = await _settingService.GetSettingByKeyAsync(
                            $"{shippingMethod.Id}.State", false);

                        string line1;
                        if (useCountry)
                        {
                            var country = await _countryService.GetCountryByAddressAsync(address);
                            line1 = country?.Name ?? string.Empty;
                        }
                        else
                        {
                            line1 = address.Address1 ?? string.Empty;
                        }

                        AddLabelBodyLine(doc, line1, bodyFont);

                        if (useAddress2)
                            AddLabelBodyLine(doc, address.Address2, bodyFont);

                        if (useState)
                        {
                            var state = await _stateProvinceService.GetStateProvinceByAddressAsync(address);
                            var localityParts = new List<string>();
                            if (!string.IsNullOrWhiteSpace(address.City))
                                localityParts.Add(address.City.Trim());
                            if (!string.IsNullOrWhiteSpace(state?.Abbreviation))
                                localityParts.Add(state.Abbreviation.Trim());
                            if (!string.IsNullOrWhiteSpace(address.ZipPostalCode))
                                localityParts.Add(address.ZipPostalCode.Trim());

                            var localityLine = string.Join(" ", localityParts);
                            if (!string.IsNullOrWhiteSpace(localityLine))
                                AddLabelBodyLine(doc, localityLine, bodyFont);
                        }
                    }
                    // Method not matched — name only (legacy still emits a page).
                }
            }

            wrotePage = true;
        }

        doc.Close();
        return wrotePage;
    }

    private async Task<Rectangle> GetLabelPageSizeAsync()
    {
        var widthInches = await _settingService.GetSettingByKeyAsync(SettingPageWidth, 3.54f);
        var heightInches = await _settingService.GetSettingByKeyAsync(SettingPageHeight, 1.14f);
        return new Rectangle(widthInches * 72f, heightInches * 72f);
    }

    private async Task<(float Top, float Left, float Bottom, float Right)> GetLabelMarginsAsync()
    {
        var top = await _settingService.GetSettingByKeyAsync(SettingMarginTop, 0.05f) * 72f;
        var left = await _settingService.GetSettingByKeyAsync(SettingMarginLeft, 0.2f) * 72f;
        var bottom = await _settingService.GetSettingByKeyAsync(SettingMarginBottom, 0f) * 72f;
        var right = await _settingService.GetSettingByKeyAsync(SettingMarginRight, 0.2f) * 72f;
        return (top, left, bottom, right);
    }

    private Font CreateFont(float size, int style)
    {
        try
        {
            var fontPath = _fileProvider.MapPath("~/Plugins/SSI.Apollo.Core/Content/Fonts/Calibri Regular.ttf");
            if (!_fileProvider.FileExists(fontPath))
                fontPath = _fileProvider.MapPath("~/App_Data/Pdf/FreeSerif.ttf");

            if (_fileProvider.FileExists(fontPath))
            {
                var baseFont = BaseFont.CreateFont(fontPath, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
                return new Font(baseFont, size, style);
            }
        }
        catch
        {
            // fall through to Helvetica
        }

        return new Font(Font.HELVETICA, size, style);
    }

    /// <summary>
    /// Adds a body line when text is present. Uses fixed single-line leading so a full
    /// address (header + name + up to 4 address lines) fits on 3.54×1.14 in label stock.
    /// </summary>
    private static void AddLabelBodyLine(Document doc, string text, Font font)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        doc.Add(CreateLabelParagraph(text, font, Element.ALIGN_LEFT));
    }

    private static Paragraph CreateLabelParagraph(string text, Font font, int alignment)
    {
        // iText default leading (~1.5× font size) overflows the sticker; use near-single spacing.
        var fontSize = font.Size > 0 ? font.Size : 11f;
        var paragraph = new Paragraph(text ?? string.Empty, font)
        {
            Alignment = alignment,
            SpacingBefore = 0f,
            SpacingAfter = 0f
        };
        paragraph.SetLeading(fontSize + 1f, 0f);
        return paragraph;
    }
}
