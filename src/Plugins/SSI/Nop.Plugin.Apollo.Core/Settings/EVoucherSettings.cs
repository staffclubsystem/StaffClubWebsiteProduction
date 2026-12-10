using Nop.Core.Configuration;

namespace Nop.Plugin.Apollo.Core.Settings;

/// <summary>
/// eVoucher / ticket stock settings (legacy Product.Tickets.*).
/// </summary>
public class EVoucherSettings : ISettings
{
    /// <summary>
    /// Comma-separated SKUs that map to Excel sheet names for import.
    /// </summary>
    public string SkuList { get; set; } = string.Empty;

    /// <summary>
    /// When true, allocate Available barcodes when the order is paid.
    /// </summary>
    public bool AutoAllocate { get; set; } = true;
}
