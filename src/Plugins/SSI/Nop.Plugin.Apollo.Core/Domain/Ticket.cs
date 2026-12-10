using Nop.Core;

namespace Nop.Plugin.Apollo.Core.Domain;

/// <summary>
/// eVoucher barcode inventory row (legacy Nop_Ticket).
/// </summary>
public class Ticket : BaseEntity
{
    /// <summary>
    /// Supplier order reference (legacy "Order" column).
    /// </summary>
    public string SupplierOrder { get; set; }

    /// <summary>
    /// Assigned nopCommerce order id (0 = unassigned).
    /// </summary>
    public int OrderId { get; set; }

    public string Sku { get; set; }

    public int StatusId { get; set; }

    public string Message { get; set; }

    public string From { get; set; }

    public string To { get; set; }

    public string Email { get; set; }

    public int Sent { get; set; }

    public string BarCode { get; set; }

    public string Link { get; set; }

    public bool Deleted { get; set; }

    public DateTime CreatedOnUtc { get; set; }
}
