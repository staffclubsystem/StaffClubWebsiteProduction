using System.Drawing;

using Nop.Core.Infrastructure;
using Nop.Services.Configuration;

using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Reservation.Domain;

public enum ReservationAvailabilityStatus
{

    /// <summary>
    ///     Closed
    /// </summary>
    Closed = 1,

    /// <summary>
    ///     Booked
    /// </summary>
    Booked = 2,

    /// <summary>
    ///     Available
    /// </summary>
    Available = 3,

    /// <summary>
    ///     Not Available
    /// </summary>
    NotAvailable = 4,

    /// <summary>
    ///     Low Availability
    /// </summary>
    LowAvailability = 5,

    /// <summary>
    ///    Deposit Paid
    /// </summary>
    DepositPaid = 6,

    /// <summary>
    ///     Not Paid
    /// </summary>
    NotPaid = 7,

    /// <summary>
    ///     Paid
    /// </summary>
    Paid = 8,

    /// <summary>
    ///     Items picked up for Rental
    /// </summary>
    Processing = 10,

    /// <summary>
    ///     Items picked up for Rental
    /// </summary>
    PickedUp = 20,

    /// <summary>
    ///     Items returned for Rental
    /// </summary>
    Returned = 30,

    /// <summary>
    ///     Configuration
    /// </summary>
    Configuration = 100,

}

public enum AccommodationAvailabilityColor
{
    Green = 0,
    Brown = 1,
    Gray = 2,
    Black = 3,
    Coral = 4,
    Maroon = 5,
    IndianRed = 6,
    Olive = 7,
    Lime = 8,
    AquaMarine = 9,
    Aqua = 10,
    DarkSeaGreen = 11,
    LightGreen = 12,
    Navy = 13,
    SteelBlue = 14,
    Pink = 15,
    Purple = 16,
    OrangeRed = 17
}

public class AccommodationAvailabilityExtensions
{

    /// <summary>
    ///     Gets the AccommodationAvailability
    /// </summary>
    ///

    public ReservationAvailabilityStatus AvailabilityStatus(ReservationAvailability aa)
    {
        switch (aa.Status)
        {
            case 1:
                return ReservationAvailabilityStatus.Closed;
            case 2:
                return ReservationAvailabilityStatus.Booked;
            case 3:
                return ReservationAvailabilityStatus.Available;
            case 4:
                return ReservationAvailabilityStatus.NotAvailable;
            case 5:
                return ReservationAvailabilityStatus.LowAvailability;
            case 6:
                return ReservationAvailabilityStatus.DepositPaid;
            case 7:
                return ReservationAvailabilityStatus.NotPaid;
            case 8:
                return ReservationAvailabilityStatus.Paid;
            case 10:
                return ReservationAvailabilityStatus.Processing;
            case 20:
                return ReservationAvailabilityStatus.PickedUp;
            case 30:
                return ReservationAvailabilityStatus.Returned;
            case 100:
                return ReservationAvailabilityStatus.Configuration;
        }

        return 0;
    }

    /// <summary>
    ///     Gets the color for the status
    /// </summary>

    public static async Task<string> AvailabilityColourForStatus(int status)
    {

        var settingService = EngineContext.Current.Resolve<ISettingService>();         
        var apolloStatusColorSettings = await settingService.LoadSettingAsync<ApolloStatusColorSettings>();

        Color color;

        switch (status)
        {

            case 1:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusClosed); //Blue
                break;
            
            case 2:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusBooked); //Red
                break;
            
            case 3:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusAvailable); //Green
                break;
            
            case 4:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusNotAvailable); //DarkCyan
                break;
            
            case 5:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusLowAvailability); //Orange,
                break;
            
            case 6:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusDepositPaid); //Fuchsia
                break;
            
            case 7:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusNotPaid); //Red
                break;
            
            case 8:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusPaid); //Green
                break;

            case 10:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusProcessing); // Coral
                break;

            case 20:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusProcessing); // Olive
                break;
            
            case 30:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusReturned); // Purple
                break;
            
            case 100:
                color = ColorTranslator.FromHtml(apolloStatusColorSettings.ApolloAvailabilityStatusConfiguration); // BlueGrey
                break;

            case 0:
            default:
                color = ColorTranslator.FromHtml("#FFFFFF");
                break;
        }

        string colour = System.Drawing.ColorTranslator.ToHtml(color);

        return colour.ToLowerInvariant();
    }

    /// <summary>
    ///     Gets the status from the color
    /// </summary>
    public static ReservationAvailabilityStatus AvailabilityColourStatus(string status)
    {
        ReservationAvailabilityStatus result = 0;

        switch (status)
        {
            case "#0000FF": // Blue
                result = ReservationAvailabilityStatus.Closed;
                break;
            case "#FF0000": // Red
                result = ReservationAvailabilityStatus.Booked;
                break;
            case "#008000": // Green
                result = ReservationAvailabilityStatus.Available;
                break;
            case "#008B8B": // DarkCyan
                result = ReservationAvailabilityStatus.NotAvailable;
                break;
            case "#FFA500": // Orange
                result = ReservationAvailabilityStatus.LowAvailability;
                break;
            case "#FF00FF": // Fuchsia
                result = ReservationAvailabilityStatus.DepositPaid;
                break;
        }

        return (result);
    }

    /// <summary>
    ///     Gets the status as a Color
    /// </summary>
    public static async Task<string> AvailabilityStatusColor(ReservationAvailability aa, int notifyAdminForQuantityBelow)
    {
        string result = await AvailabilityColourForStatus(aa.Status);
        if ((ReservationAvailabilityStatus)aa.Status == ReservationAvailabilityStatus.Available)
        {
            if (aa.Available > 1 && aa.Remaining == 0)
                result = await AvailabilityColourForStatus((int)ReservationAvailabilityStatus.NotAvailable);
            else if (aa.Available == 1 && aa.Remaining == 1)
                result = await AvailabilityStatusColorUser(aa);
            else if (aa.Available > 0 && aa.Remaining <= notifyAdminForQuantityBelow)
                result = await AvailabilityColourForStatus((int)ReservationAvailabilityStatus.LowAvailability);
            else
                result = await AvailabilityStatusColorUser(aa);
        }

        return result;

    }

    /// <summary>
    ///     Gets the status as a color for the user
    /// </summary>
    public static async Task<string> AvailabilityStatusColorUser(ReservationAvailability aa, bool accommodation = false)
    {

        string result = await AvailabilityColourForStatus(aa.Status);
        if (accommodation && aa.EndDate.Date.AddDays(-1) <= DateTime.Now.Date)
            result = "#D3D3D3";
        else if (!accommodation && aa.RelatedDate.Date < DateTime.Now.Date)
            result = "#D3D3D3";
        else if ((ReservationAvailabilityStatus)aa.Status == ReservationAvailabilityStatus.Available)
        {
            switch (aa.Color)
            {
                case 0: // "Green"
                    result = "#008000";
                    break;
                case 1: // "Brown"
                    result = "#6E2C00";
                    break;
                case 2: // "Gray"
                    result = "#808080";
                    break;
                case 3: // "Black"
                    result = "#000000";
                    break;
                case 4: // "Coral"
                    result = "#FF7F50";
                    break;
                case 5: // "Maroon"
                    result = "#800000";
                    break;
                case 6: // "India Red"
                    result = "#CD5C5C";
                    break;
                case 7: //  "Olive"
                    result = "#808000";
                    break;
                case 8: //  "Lime"
                    result = "#00FF00";
                    break;
                case 9: //  "AquaMarine"
                    result = "#66CDAA";
                    break;
                case 10://  "Aqua"
                    result = "#00FFFF";
                    break;
                case 11: // "Dark Sea Green"
                    result = "#8FBC8B";
                    break;
                case 12: // "Light Green"
                    result = "#98FB98";
                    break;
                case 13: // "Navy"
                    result = "#1F618D";
                    break;
                case 14: // "Steel Blue"
                    result = "#1F618D";
                    break;
                case 15: // "Pink"
                    result = "#FF69B4";
                    break;
                case 16: // "Purple"
                    result = "#800080";
                    break;
                case 17: // "Orange Red"
                    result = "#FF4500";
                    break;

            }
        }

        return result;
    }

    /// <summary>
    ///     Gets the status as a color for the user
    /// </summary>
    public static string AvailabilityStatusColorNameUser(ReservationAvailability aa)
    {

        string result;

        switch (aa.Color)
        {
            case 0: // "Green"
                result = "Green";
                break;
            case 1: // "Brown"
                result = "Brown";
                break;
            case 2: // "Gray"
                result = "Gray";
                break;
            case 3: // "Black"
                result = "Black";
                break;
            case 4: // "Coral"
                result = "Coral";
                break;
            case 5: // "Maroon"
                result = "Maroon";
                break;
            case 6: // "Indian Red"
                result = "IndianRed";
                break;
            case 7: //  "Olive"
                result = "Olive";
                break;
            case 8: //  "Lime"
                result = "Lime";
                break;
            case 9: //  "Aqua Marine"
                result = "AquaMarine";
                break;
            case 10://  "Aqua"
                result = "Aqua";
                break;
            case 11: // "Dark Sea Green"
                result = "DarkSeaGreen";
                break;
            case 12: // "Light Green"
                result = "LightGreen";
                break;
            case 13: // "Navy"
                result = "Navy";
                break;
            case 14: // "Stee lBlue"
                result = "SteelBlue";
                break;
            case 15: // "Pink"
                result = "Pink";
                break;
            case 16: // "Purple"
                result = "Purple";
                break;
            case 17: // "Orange Red"
                result = "OrangeRed";
                break;
            default: // "White"
                result = "White";
                break;
        }

        return result;
    }

}
