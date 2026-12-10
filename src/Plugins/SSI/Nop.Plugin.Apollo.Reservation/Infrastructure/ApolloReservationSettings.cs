using System.Security.Cryptography.X509Certificates;
using Nop.Core.Configuration;
using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.Reservation.Settings;

public class ApolloReservationSettings : ApolloSharedSettings, ISettings
{
    public ApolloReservationSettings()
    {
        Enabled = false;
        PublicKey = string.Empty;
        PrivateKey = string.Empty;
        DeleteTablesOnUninstall = false;
        DeleteConfigurationDataOnUninstall = false;

        AccommodationEnabled = false;
        BookingEnabled = false;
        RentalEnabled = false;
        RoomTypeIds = string.Empty;
        MaximumNumberOfNights = 0;
        AccommodationURLPattern = string.Empty;
        AccommodationOptionsURLPattern = string.Empty;
        BookingURLPattern = string.Empty;
        AppointmentURLPattern = string.Empty;
        RentalURLPattern = string.Empty;
        CustomBookingFormStyles = string.Empty;

    }


    public bool Enabled { get; set; }

    public string PublicKey { get; set; }

    public string PrivateKey { get; set; }

    public bool TestMode { get; set; }

    public bool DeleteTablesOnUninstall { get; set; }

    public bool DeleteConfigurationDataOnUninstall { get; set; }

    public bool AccommodationEnabled { get; set; }

    public bool BookingEnabled { get; set; }

    public bool AppointmentEnabled { get; set; }

    public bool RentalEnabled { get; set; }

    public string RoomTypeIds { get; set; }

    public int MaximumNumberOfNights { get; set; }

    public string AccommodationURLPattern { get; set; }

    public string AccommodationOptionsURLPattern { get; set; }

    public string BookingURLPattern { get; set; }

    public string AppointmentURLPattern { get; set; }

    public string RentalURLPattern { get; set; }

    public string CustomBookingFormStyles { get; set; }

    public bool BookingsAllowMultipleAttributes { get; set; }
}

public class ApolloAccessSettings : ISettings
{
    public bool AccessSystem { get; set; }

    public bool AccessAccommodation { get; set; }

    public bool AccessBooking { get; set; }

    public bool AccessAppointment { get; set; }

    public bool AccessRental { get; set; }
}