namespace Nop.Plugin.Apollo.OrderWorkflow;

/// <summary>
/// Represents Mollie helper
/// </summary>
public class SystemHelper
{

    #region Constants

    /// <summary>
    /// Gets a name of generic attribute to store the value of 'LastVisitedPage'
    /// </summary>
    public static string OrderWorkflowSalesIsPaid => "OrderWorkflowSalesIsPaid";

    #endregion

    #region Methods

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

    public class OrderWorkflowDefaults
    {

        /// <summary>
        /// Mollie payment method system name
        /// </summary>
        public static string SystemName => "Apollo.OrderWorkflow";

        /// <summary>
        /// System key
        /// </summary>
        public static string SystemKey => "c262d228-675c-4e63-989c-40d4eed326c2";

        /// <summary>
        /// License System key
        /// </summary>
        public static string LicenceSystemKey => "c262d228-675c-4e63-989c-B41a00010000";

        /// <summary>
        /// Public key
        /// </summary>
        public static string PublicKey => "c262d228-675c-4e63-989c-B41a00010000";

    }

    public class CustomMetadataClass
    {
        public string PluginVersion = string.Empty;
        public string Shop = string.Empty;
        public string IpAddress = string.Empty;
        public string ShopRootUrl = string.Empty;
        public string ShopVersion = string.Empty;
        public string Partner = string.Empty;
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

