using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Core;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.Reservation.Settings;
using Nop.Services.Configuration;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Web.Infrastructure;

namespace Nop.Plugin.Apollo.Reservation;

public partial class RouteProvider : BaseRouteProvider, IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        //get language pattern
        //it's not needed to use language pattern in AJAX requests and for actions returning the result directly (e.g. file to download),
        //use it only for URLs of pages that the user can go to
        var lang = GetLanguageRoutePattern();

        string urlPattern = "";
        var settingService = EngineContext.Current.Resolve<ISettingService>();
        var storeContext = EngineContext.Current.Resolve<IStoreContext>();

        var storeScope =  storeContext.GetCurrentStore().Id;         
        var apolloReservationSettings = settingService.LoadSettingAsync<ApolloReservationSettings>(storeScope).GetAwaiter().GetResult();

        urlPattern = "accommodation" + "/{SeName}";
        var setting = apolloReservationSettings.AccommodationURLPattern;
        if (!string.IsNullOrEmpty(setting))
            urlPattern = setting + "/{SeName}";
        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Front.Accommodation", urlPattern,
            new { controller = "ApolloReservation", action = "AccommodationFront" });

        urlPattern = "accommodationoptions" + "/{SeName}";
        setting = apolloReservationSettings.AccommodationOptionsURLPattern;
        if (!string.IsNullOrEmpty(setting))
            urlPattern = setting + "/{SeName}";
        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Front.AccommodationOptions", urlPattern,

            new { controller = "ApolloReservation", action = "AccommodationFront" });
        urlPattern = "booking" + "/{SeName}";
        setting = apolloReservationSettings.BookingURLPattern;
        if (!string.IsNullOrEmpty(setting))
            urlPattern = setting + "/{SeName}";
        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Front.Booking", urlPattern,
            new { controller = "ApolloReservation", action = "AccommodationFront" });

        urlPattern = "appointment" + "/{SeName}";
        setting = apolloReservationSettings.AppointmentURLPattern;
        if (!string.IsNullOrEmpty(setting))
            urlPattern = setting + "/{SeName}";
        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Front.Appointment", urlPattern,
            new { controller = "ApolloReservation", action = "AccommodationFront" });

        urlPattern = "rental" + "/{SeName}";
        setting = apolloReservationSettings.RentalURLPattern;
        if (!string.IsNullOrEmpty(setting))
            urlPattern = setting + "/{SeName}";
        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Front.Rental", urlPattern,
            new { controller = "ApolloReservation", action = "AccommodationFront" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.AccommodationSearch",
            "AccommodationSearch",
            new { controller = "AccommodationSearch", action = "AccommodationFullSearch" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.AccommodationOrderForm", 
            "AccommodationOrderForm",
            new { controller = "ApolloReservation", action = "AccommodationOrderForm" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.AccommodationOrderFormDateSelector",
            "AccommodationOrderFormDateSelector",
            new { controller = "ApolloReservation", action = "AccommodationOrderFormDateSelector" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.BookingOrderForm", 
            "BookingOrderForm",
            new { controller = "ApolloReservation", action = "BookingOrderForm" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.GetPriceForAppointmentTime", 
            "GetPriceForAppointmentTime",
            new { controller = "ApolloReservation", action = "GetPriceForAppointmentTime" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.GetCalendarFirstDay", 
            "GetCalendarFirstDay",
            new { controller = "ApolloReservation", action = "GetCalendarFirstDay" });

        endpointRouteBuilder.MapControllerRoute("GetCalendarDefaultDate", 
            "GetCalendarDefaultDate",
            new { controller = "ApolloReservation", action = "GetCalendarDefaultDate" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.GetCalendarLocale", 
            "GetCalendarLocale",
            new { controller = "ApolloReservation", action = "GetCalendarLocale" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.GetAllAccommodationEvents", 
            "GetAllAccommodationEvents",
                new { controller = "ApolloReservation", action = "GetAllAccommodationEvents" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.GetAllReservationEvents",
            "GetAllReservationEvents",
                new { controller = "ApolloReservation", action = "GetAllReservationEvents" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.GetAllBookingEvents", 
            "GetAllBookingEvents",
                new { controller = "ApolloReservation", action = "GetAllBookingEvents" });

        endpointRouteBuilder.MapControllerRoute("Nop.Plugin.Apollo.Core.GetAllCustomerEvents", 
            "GetAllCustomerEvents",
            new { controller = "ApolloReservation", action = "GetAllCustomerEvents" });

        endpointRouteBuilder.MapControllerRoute("AddProductsToCart-Accommodation", 
            "addaccommodationproductstocart/details/{productId:min(0)}/{shoppingCartTypeId:min(0)}",
            new { controller = "ReservationShoppingCart", action = "AddProductsToCart_Accommodation" });

        endpointRouteBuilder.MapControllerRoute("AddProductsToCart-AccommodationOption",
            "addaccommodationoptionproductstocart/details/{productId:min(0)}/{shoppingCartTypeId:min(0)}",
            new { controller = "ReservationShoppingCart", action = "AddProductsToCart_AccommodationOption" });

        endpointRouteBuilder.MapControllerRoute("AddProductsToCart-ReservationSites",
            "addreservationsitesproductstocart/details/{productId:min(0)}/{shoppingCartTypeId:min(0)}",
            new { controller = "ReservationShoppingCart", action = "AddProductsToCart_ReservationSites" });

        endpointRouteBuilder.MapControllerRoute("AddProductsToCart-Booking", 
            "addbookingproductstocart/details/{productId:min(0)}/{shoppingCartTypeId:min(0)}",
            new { controller = "ReservationShoppingCart", action = "AddProductsToCart_Booking" });

        endpointRouteBuilder.MapControllerRoute("AddProductsToCart-Rental", 
            "addrentalproductstocart/details/{productId:min(0)}/{shoppingCartTypeId:min(0)}",
            new { controller = "ReservationShoppingCart", action = "AddProductsToCart_Rental" });

        endpointRouteBuilder.MapControllerRoute("AddProductsToCart-Appointment", 
            "addappointmentproductstocart/details/{productId:min(0)}/{shoppingCartTypeId:min(0)}",
            new { controller = "ReservationShoppingCart", action = "AddProductsToCart_Appointment" });

        endpointRouteBuilder.MapControllerRoute("AddProductsToCart-GeneralEvent",
            "addgeneraleventproductstocart/details/{productId:min(0)}/{shoppingCartTypeId:min(0)}",
            new { controller = "ReservationShoppingCart", action = "AddProductsToCart_GeneralEvent" });

        endpointRouteBuilder.MapControllerRoute("AddProductsToCart-OptionBooking",
            "addoptionbookingproductsToCart/details/{productId:min(0)}/{shoppingCartTypeId:min(0)}",
            new { controller = "ReservationShoppingCart", action = "AddProductsToCart_OptionBooking" });

        endpointRouteBuilder.MapControllerRoute("Apollo.Reservation.AppointmentProductSettingsCreateOrUpdate",
            "Plugins/AppointmentProductSettings/AppointmentProductSettingsCreateOrUpdate",
            new { controller = "AppointmentProductSettings", action = "AppointmentProductSettingsCreateOrUpdate", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute("Apollo.Reservation.ProductAppointmentConfigurationCreateOrUpdate",
            "Plugins/AppointmentProductConfiguration/AppointmentProductConfigurationCreateOrUpdate",
            new { controller = "AppointmentProductConfiguration", action = "AppointmentProductConfigurationCreateOrUpdate", area = AreaNames.ADMIN });

        endpointRouteBuilder.MapControllerRoute("Apollo.Reservation.GeneralEventProductSettingsCreateOrUpdate",
            "Plugins/GeneralEventProductSettings/GeneralEventProductSettingsCreateOrUpdate",
            new { controller = "GeneralEventProductSettings", action = "GeneralEventProductSettingsCreateOrUpdate", area = AreaNames.ADMIN });

    }

    public int Priority
    {
        get { return 100; }
    }
}
