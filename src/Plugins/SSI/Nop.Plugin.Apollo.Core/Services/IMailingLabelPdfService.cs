using Nop.Core.Domain.Orders;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Customer row for mailing-label PDF generation.
/// </summary>
public class MailingLabelCustomerDto
{
    public string MemberServiceNumber { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Address1 { get; set; } = string.Empty;

    public string Address2 { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string StateProvinceName { get; set; } = string.Empty;

    public string ZipPostalCode { get; set; } = string.Empty;
}

/// <summary>
/// Prints small-page mailing label PDFs (legacy Staff Club parity).
/// </summary>
public interface IMailingLabelPdfService
{
    /// <summary>
    /// Prints one label page per customer. Returns false when nothing was written.
    /// </summary>
    Task<bool> PrintCustomerMailingLabelsToPdfAsync(Stream stream, IList<MailingLabelCustomerDto> customers);

    /// <summary>
    /// Prints one label page per order shipping address. Returns false when nothing was written.
    /// </summary>
    Task<bool> PrintOrderMailingLabelsToPdfAsync(Stream stream, IList<Order> orders);

    /// <summary>
    /// Builds a download filename with the given prefix (e.g. mailinglabels / purchasemailinglabels).
    /// </summary>
    string BuildFileName(string prefix);
}
