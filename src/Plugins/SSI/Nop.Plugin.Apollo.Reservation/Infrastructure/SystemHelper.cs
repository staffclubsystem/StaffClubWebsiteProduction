using Nop.Plugin.Apollo.Core;

namespace Nop.Plugin.Apollo.Reservation;

/// <summary>
/// Represents Apollo Default Values
/// </summary>
public class ApolloDefaults
{

    /// <summary>
    /// Mollie payment method system name
    /// </summary>
    public static string SystemName => "Apollo.Reservation";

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
public class SystemHelper : CoreSystemHelper
{

    #region Constants

    #endregion

    #region Methods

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

    public class ApolloReservationDefaults
    {


    }
}