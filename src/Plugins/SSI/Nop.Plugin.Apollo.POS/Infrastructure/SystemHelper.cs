using Nop.Core.Domain.Security;

namespace Nop.Plugin.Apollo.POS;

/// <summary>
/// Represents Apollo Default Values
/// </summary>
public class ApolloPOSDefaults
{

    /// <summary>
    /// System Name
    /// </summary>
    public static string SystemName => "Apollo.POS";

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

    /// <summary>
    /// Gets a name of generic attribute to store the value of 'ApolloReminderTask'
    /// </summary>
    public static string ApolloReminderDate => "ApolloReminderDate";

    /// <summary>
    /// Gets a system name of 'member' customer role
    /// </summary>
    public static string MemberRoleName => "Member";

    /// <summary>
    /// Gets a system name of 'member' customer role
    /// </summary>
    public static string AssociateMemberRoleName => "Associate Member";

    /// <summary>
    /// Gets the default POS Checkout System Mode
    /// </summary>
    public static string POSCheckoutSystemMode => "POSCheckoutSystemMode";

    /// <summary>
    /// Gets a name of generic attribute to store the value of 'SelectedPaymentMethod'
    /// </summary>
    public static string SelectedPaymentMethod => "POSSelectedPaymentMethod";

    /// <summary>
    /// Gets a name of generic attribute to store the value of 'SelectedShippingOption'
    /// </summary>
    public static string SelectedShippingMethod => "POSSelectedShippingMethod";

    /// <summary>
    /// Gets a name of generic attribute to store the value of 'SelectedShippingOption'
    /// </summary>
    public static string SelectedShippingMethodOption => "POSSelectedShippingOption";

    /// <summary>
    /// Gets a name of generic attribute to store the value of 'SelectedShoppingCartCategoryId'
    /// </summary>
    public static string SelectedShoppingCartCategoryId => "SelectedShoppingCartCategoryId";

    /// <summary>
    /// Gets a name of generic attribute to store the value of 'SelectedShoppingCartCategory'
    /// </summary>
    public static string SelectedShoppingCartProductId => "SelectedShoppingCartProductId";

    /// <summary>
    /// Gets a name of generic attribute to store the value of 'SelectedShoppingCartCategory'
    /// </summary>
    public static string SelectedShoppingCartProductVariantId => "SelectedShoppingCartProductVariantId";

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

/// <summary>
/// Represents Apollo helper
/// </summary>
public class SystemHelper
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
        Operate = 4,

        /// <summary>
        /// Supervisor 
        /// </summary>
        Supervisor = 5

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
        /// Appintment Event
        /// </summary>
        AppointmentEvent = 11,

        /// <summary>
        /// Option Booking
        /// </summary>
        OptionBooking = 12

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

    #endregion

    #region Methods

    PermissionRecord _noAccess = new PermissionRecord
    {
        Name = "Admin area. No Access",
        SystemName = "NoAccess",
        Category = "Access"
    };

    PermissionRecord _managePlugins = new PermissionRecord
    {
        Name = "Admin area.Manage Plugins",
        SystemName = "Configuration.ManagePlugins",
        Category = "Configuration"
    };

    PermissionRecord _manageApolloSupervisor = new PermissionRecord
    {
        Name = "Admin area. Store Supervisor",
        SystemName = "ApolloStoreManager.Supervisor",
        Category = "ApolloStoreManager"
    };

    PermissionRecord _manageApolloStoreManager = new PermissionRecord
    {
        Name = "Admin area. Store Manager",
        SystemName = "ApolloStoreManager.Manager",
        Category = "ApolloStoreManager"
    };

    PermissionRecord _manageApolloOperator = new PermissionRecord
    {
        Name = "Admin area. Store Operator",
        SystemName = "ApolloStoreManager.Operator",
        Category = "ApolloStoreManager"
    };

    public PermissionRecord GetAccessPermission(AccessMode accessMode)
    {
        switch (accessMode)
        {
            case AccessMode.Testing:
                return _managePlugins;

            case AccessMode.Configure:
                return _managePlugins;

            case AccessMode.Supervisor:
                return _manageApolloSupervisor;

            case AccessMode.Manage:
                return _manageApolloStoreManager;

            case AccessMode.Operate:
                return _manageApolloOperator;

        }

        return _noAccess;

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
        public static string SystemName => "Apollo.POS";

        /// <summary>
        /// Private system key for system access
        /// </summary>
        public static string PrivateSystemKey => "4a0b85f3-51ba-4163-b390-683c6d2f1111";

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

