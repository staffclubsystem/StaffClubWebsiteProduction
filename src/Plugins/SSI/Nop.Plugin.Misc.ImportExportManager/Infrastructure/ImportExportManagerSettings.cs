using Nop.Core.Configuration;

namespace Nop.Plugin.Misc.ImportExportManager.Settings;

public class ImportExportManagerSettings : ISettings
{
    public ImportExportManagerSettings()
    {
        PublicKey = "";
        PrivateKey = "";
        Enabled = false;
        ErrorLogging = false;
        ImportExportURLPattern = "";
    }

    public string PublicKey { get; set; }

    public string PrivateKey { get; set; }

    public bool Enabled { get; set; }

    public bool TestMode { get; set; }

    public bool DeleteAllOrders { get; set; }

    public bool ErrorLogging { get; set; }

    public string ImportExportURLPattern { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether customers must be importing by separated files
    /// </summary>
    public bool ExportImportSplitCustomersFile { get; set; }

    /// <summary>
    /// Gets or sets a value of max customers count in one file 
    /// </summary>
    public int ExportImportCustomersCountInOneFile { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether customers must be importing by separated files
    /// </summary>
    public bool ExportImportSplitOrdersFile { get; set; }

    /// <summary>
    /// Gets or sets a value of max customers count in one file 
    /// </summary>
    public int ExportImportOrdersCountInOneFile { get; set; }

    /// <summary>
    /// Gets or sets a list of shipping products for order flat file import
    /// </summary>
    public string ShippingProductsList { get; set; }

}
