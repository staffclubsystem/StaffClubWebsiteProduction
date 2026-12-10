using Nop.Core.Domain.Security;

namespace Nop.Plugin.Misc.ImportExportManager;

/// <summary>
/// Represents System helper
/// </summary>
public class SystemHelper
{

    #region Constants

    /// <summary>
    /// Represents pluign access mode
    /// </summary>
    public enum AccessMode
    {
        /// <summary>
        /// Testing
        /// </summary>
        NoAccess = 0,

        /// <summary>
        /// Testing
        /// </summary>
        Testing = 1,

        /// <summary>
        /// Configure 
        /// </summary>
        Configure = 2,

        /// <summary>
        /// Supervisor 
        /// </summary>
        Supervisor = 3,

        /// <summary>
        /// Manage 
        /// </summary>
        Manage = 4,

        /// <summary>
        /// Operate 
        /// </summary>
        Operate = 5

    }

    /// <summary>
    /// Represents pluign system mode
    /// </summary>
    public enum SystemMode
    {
        /// <summary>
        /// Testing
        /// </summary>
        NoAccess = 0,

        /// <summary>
        /// Testing
        /// </summary>
        Accommodation = 1,

        /// <summary>
        /// Bookings 
        /// </summary>
        Booking = 2,

        /// <summary>
        /// Appointments 
        /// </summary>
        Appointment = 3,

        /// <summary>
        /// Rentals 
        /// </summary>
        Rental = 4,

        /// <summary>
        /// Order Workflow 
        /// </summary>
        OrderWorkflow = 5,

        /// <summary>
        /// System 
        /// </summary>
        System = 9
    }

    /// <summary>
    /// Represents pluign record mode
    /// </summary>
    public enum RecordType
    {
        /// <summary>
        /// Testing
        /// </summary>
        AllTypes = 0,

        /// <summary>
        /// Testing
        /// </summary>
        Configuation = 1,

        /// <summary>
        /// Testing
        /// </summary>
        Setting = 2,
    }

    #endregion

    #region Methods

    PermissionRecord noAccess = new PermissionRecord
    {
        Name = "Admin area. No Access",
        SystemName = "NoAccess",
        Category = "Access"
    };

    PermissionRecord managePlugins = new PermissionRecord
    {
        Name = "Admin area.Manage Plugins",
        SystemName = "Configuration.ManagePlugins",
        Category = "Configuration"
    };

    PermissionRecord manageImportExportManager = new PermissionRecord
    {
        Name = "Admin area. Manage Import Export",
        SystemName = "ImportExportManager.Manage",
        Category = "ImportExportManager"
    };

    PermissionRecord operateImportExportManager = new PermissionRecord
    {
        Name = "Admin area. Operate Import Export",
        SystemName = "ImportExportManager.Operate",
        Category = "ImportExportManager"
    };

    public PermissionRecord GetAccessPermission(AccessMode accessMode)
    {
        switch (accessMode)
        {
            case AccessMode.Testing:
                return managePlugins;

            case AccessMode.Configure:
                return managePlugins;

            case AccessMode.Manage:
                return manageImportExportManager;

            case AccessMode.Operate:
                return operateImportExportManager;
        }

        return noAccess;

    }

    public Guid DateToGuid(DateTime accessDate)
    {
        var date = new DateTime(accessDate.Year, accessDate.Month, accessDate.Day, accessDate.Hour, accessDate.Minute, 00);
        var guid = date.ToGuid();
        return guid;
    }

    public DateTime GuidToDate(Guid accessGuid)
    {
        var date = accessGuid.ToDateTime();
        return date;
    }

    public string GetDomainNameFromHost(string url)
    {
        string domain = string.Empty;
        if (url.Contains("localhost"))
            domain = "localhost";
        if (url != null)
        {
            string[] names = url.Split(".");
            for (int count = 1; count < names.Count(); count++)
            {
                domain += names[count];
                if (count + 1 < names.Count())
                    domain += ".";
            }
        }

        domain = domain.Replace("/", "");
        return domain;
    }

    #endregion

    public class CustomMetadataClass
    {
        public string PluginVersion = "";
        public string Shop = "";
        public string IpAddress = "";
        public string ShopRootUrl = "";
        public string ShopVersion = "";
        public string Partner = "";
    }

}

public class ImportExportManagerDefaults
{

    /// <summary>
    /// Mollie payment method system name
    /// </summary>
    public static string SystemName => "Misc.ImportExportManager";

    /// <summary>
    /// Mollie payment method system key
    /// </summary>
    public static string SystemKey => "92fea131-82ec-4843-a0e6-e262dd9f4837";

    /// <summary>
    /// Mollie payment method public key
    /// </summary>
    public static string PublicKey => "470b8b36-f410-4691-aaf6-e07ed227e5ad";

}

public static class StringExtension
{
    public static string Truncate(this string s, int length)
    {
        return string.IsNullOrEmpty(s) || s.Length <= length ? s
            : length <= 0 ? string.Empty
            : s.Substring(0, length);
    }
}

public static class DateTimeExtensions
{
    public static Guid ToGuid(this DateTime dt)
    {
        var bytes = BitConverter.GetBytes(dt.Ticks);

        Array.Resize(ref bytes, 16);

        return new Guid(bytes);
    }
}

public static class GuidExtensions
{
    public static DateTime ToDateTime(this Guid guid)
    {
        var bytes = guid.ToByteArray();

        Array.Resize(ref bytes, 8);

        return new DateTime(BitConverter.ToInt64(bytes));
    }
}

