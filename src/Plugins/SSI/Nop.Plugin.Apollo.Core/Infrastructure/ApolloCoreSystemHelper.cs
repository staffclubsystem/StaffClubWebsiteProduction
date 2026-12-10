using Nop.Core.Domain.Security;
using Nop.Web.Framework.Menu;

namespace Nop.Plugin.Apollo.Core;

/// <summary>
/// Represents Apollo Default Values
/// </summary>
public class ApolloDefaults
{

    /// <summary>
    /// Customer first name attribute 
    /// </summary>
    public static string CustomerFirstName => "CustomerFirstName";

    /// <summary>
    /// Customer last name attribute 
    /// </summary>
    public static string CustomerLastName => "CustomerLastName";

    /// <summary>
    /// Gets a name of generic attribute to store the value of 'ApolloReminderTask'
    /// </summary>
    public static string ApolloReminderDate => "ApolloReminderDate";

    /// <summary>
    /// Gets a name of generic attribute to store the last daily system log analysis report date.
    /// </summary>
    public static string SystemLogAnalysisLastRunDate => "SystemLogAnalysisLastRunDate";

    /// <summary>
    /// Gets a name of generic attribute to store the last hourly system log error warning period.
    /// </summary>
    public static string SystemLogErrorWarningLastRunHour => "SystemLogErrorWarningLastRunHour";

    /// <summary>
    /// System key
    /// </summary>
    public static string SystemKey => "462b85f3-51ba-4163-b390-683c6d2f1111";

    /// <summary>
    /// License System key
    /// </summary>
    public static string LicenceSystemKey => "462b85f3-51ba-4163-b390-A83c";

    /// <summary>
    /// Public key
    /// </summary>
    public static string PublicKey => "462b85f3-51ba-4163-b390-683c6d2f1111";

}

/// <summary>
/// Represents Apollo helper
/// </summary>
public class CoreSystemHelper
{

    #region Constants

    public const string ApolloSystemDeleteDatabaseTables = "ApolloSystem.DeleteDatabaseTables";

    /// <summary>
    /// Represents plugin access mode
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
        /// Manage 
        /// </summary>
        Manage = 3,

        /// <summary>
        /// Operate 
        /// </summary>
        Operate = 4

    }

    /// <summary>
    /// Represents plugin system mode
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
        Calendar = 1,

        /// <summary>
        /// Bookings 
        /// </summary>
        CalendarBooking = 2,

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
        /// EventTickets 
        /// </summary>
        EventTickets = 6,

        /// <summary>
        /// AccommodationOption 
        /// </summary>
        AccommodationOption = 7,

        /// <summary>
        /// Information 
        /// </summary>
        Information = 8,

        /// <summary>
        /// System 
        /// </summary>
        System = 9,

        /// <summary>
        /// Rental Calendar 
        /// </summary>
        CalendarRental = 10,

        /// <summary>
        /// Appointment Event
        /// </summary>
        AppointmentEvent = 11,

        /// <summary>
        /// Option Booking
        /// </summary>
        OptionBooking = 12,

        /// <summary>
        /// Site Reservation
        /// </summary>
        SiteReservation = 13,

        /// <summary>
        /// eVoucher (barcode inventory / Ticket Order Processing)
        /// </summary>
        EVoucher = 14,

        /// <summary>
        /// Family Events and Christmas Events (Event Ticketing and Booking)
        /// </summary>
        FamilyEvents = 15,

        /// <summary>
        /// Family Events and Christmas Events (Event Ticketing and Booking)
        /// </summary>
        GeneralEvent = 16,

        /// <summary>
        /// Access All Products and Features (Full Access to all Apollo System Features)
        /// </summary>
        AccessAll = 100

    }

    /// <summary>
    /// Represents plugin record mode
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
        Configuration = 1,

        /// <summary>
        /// Testing
        /// </summary>
        Setting = 2,
    }

    /// <summary>
    /// Represents plugin system mode
    /// </summary>
    public enum RecordStatus
    {
        /// <summary>
        /// General
        /// </summary>
        Initialised = 0,

        /// <summary>
        /// Operating
        /// </summary>
        Operating = 10,

        /// <summary>
        /// ReportPrinted
        /// </summary>
        ReportPrinted = 20,

        /// <summary>
        /// Finalised
        /// </summary>
        Finalised = 30,
    }

    public class ApolloMenuSystem
    {

        /// <summary>
        /// Used for Admin Menu Ordering - The Menu Option apollo plugins should be positioned after 
        /// </summary>
        public static string BaseAfterMenu => "Reports";

        /// <summary>
        /// Used for Admin Menu Ordering - First Menu Option
        /// </summary>
        public static string FirstMenu => "Nop.Plugin.Apollo.POS.Menu";

        /// <summary>
        /// Used for Admin Menu Ordering - Second Menu Option
        /// </summary>
        public static string SecondMenu => "Nop.Plugin.Apollo.OrderWorkflow.Menu";

        /// <summary>
        /// Used for Admin Menu Ordering - Third Menu Option
        /// </summary>
        public static string ThirdMenu => "Nop.Plugin.Apollo.Reservation.Menu";

        /// <summary>
        /// Used for Admin Menu Ordering - Fourth Menu Option
        /// </summary>
        public static string FourthMenu => "Nop.Plugin.Apollo.EventTickets.Menu";

        /// <summary>
        /// Used for Admin Menu Ordering - Fifth Menu Option
        /// </summary>
        public static string FifthMenu => "Nop.Plugin.Apollo.ClubSystem.Menu";

        /// <summary>
        /// Used for Admin Menu Ordering - Sixth Menu Option
        /// </summary>
        public static string SixthMenu => "Nop.Plugin.Misc.ImportExportManager";

        /// <summary>
        /// Used for Admin Menu Ordering - The Menu Option apollo plugins should be positioned before 
        /// </summary>
        public static string BaseBeforeMenu => "Help";

    }

    #endregion

    #region Methods

    public PermissionRecord noAccess = new PermissionRecord
    {
        Name = "Admin area. No Access",
        SystemName = "NoAccess",
        Category = "Access"
    };

    public PermissionRecord managePlugins = new PermissionRecord
    {
        Name = "Admin area.Manage Plugins",
        SystemName = "Configuration.ManagePlugins",
        Category = "Configuration"
    };

    public PermissionRecord mangeApollo = new PermissionRecord
    {
        Name = "Admin area. Apollo Manage System",
        SystemName = "ApolloSystem.ManageApollo",
        Category = "ApolloSystem"
    };

    public PermissionRecord operateApollo = new PermissionRecord
    {
        Name = "Admin area. Apollo Operate System",
        SystemName = "ApolloSystem.OperateApollo",
        Category = "ApolloSystem"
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
                return mangeApollo;

            case AccessMode.Operate:
                return operateApollo;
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

    public class ApolloDefaults
    {

        /// <summary>
        /// Mollie payment method system name
        /// </summary>
        public static string SystemName => "Apollo.Core";

        /// <summary>
        /// Private system key for system access
        /// </summary>
        public static string PrivateSystemKey => "4a0b85f3-51ba-4163-b390-683c6d2f1111";

        /// <summary>
        /// Private demo key for demo access
        /// </summary>
        public static string PrivateDemoKey => "4a0b85f3-51ba-4163-b390-A83c";

    }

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

public class ApolloCorePermissionProvider
{
    public const string MANAGE_LICENSE = "ManageApolloCoreLicense";

    public const string MANAGE_CONFIGURATION = "ManageApolloCoreConfiguration";

    public const string MANAGE_APOLLO_FEATURES = "ManageApolloFeatures";

    public const string SHOW_DOCUMENTATIONS = "ShowApolloDocumentations";

    //public const string MANAGE_SMS_QUEUE = "ManageApolloSmsQueue";

    //public const string MANAGE_SMS_TEMPLATES = "ManageApolloSmsTemplates";

    //public const string MANAGE_SMS_CONFIGURATION = "ManageApolloSmsConfiguration";

    //public const string MANAGE_SMS_PROVIDERS = "ManageApolloSmsProviders";
}

public class ApolloCoreAdminMenuItem : AdminMenuItem
{
    public int DisplayOrder { get; set; }

    public ApolloCoreAdminMenuItem()
    {
        ((AdminMenuItem)this).SystemName = Guid.NewGuid().ToString();
    }
}
