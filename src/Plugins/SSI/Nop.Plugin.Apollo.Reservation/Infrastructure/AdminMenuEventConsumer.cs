using Microsoft.AspNetCore.Http;

using Nop.Core;
using Nop.Services.Common;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Web.Areas.Admin.Models.Common;
using Nop.Web.Framework.Events;
using Nop.Web.Framework.Menu;

using Nop.Plugin.Apollo.Core;

using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Services;

/// <summary>
/// Represents the plugin event consumer
/// </summary>
public class AdminMenuEventConsumer :
    BaseAdminMenuCreatedEventConsumer,
    IConsumer<SystemWarningCreatedEvent>
{

    #region Fields

    protected readonly IAdminMenu _adminMenu;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly ILocalizationService _localizationService;
    protected readonly IShipmentService _shipmentService;
    protected readonly IPermissionService _permissionService;
    protected readonly IWorkContext _workContext;
    protected readonly IReservationService _reservationService;
    protected readonly ApolloReservationSettings _apolloReservationSettings;

    #endregion

    #region Ctor

    public AdminMenuEventConsumer(IAdminMenu adminMenu,
        IGenericAttributeService genericAttributeService,
        IHttpContextAccessor httpContextAccessor,
        ILocalizationService localizationService,
        IShipmentService shipmentService,
        IPermissionService permissionService,
        IPluginManager<IPlugin> pluginManager,
        IWorkContext workContext,
        IReservationService reservationService,
        ApolloReservationSettings apolloReservationSettings) : base(pluginManager)
    {
        _adminMenu = adminMenu;
        _genericAttributeService = genericAttributeService;
        _httpContextAccessor = httpContextAccessor;
        _localizationService = localizationService;
        _shipmentService = shipmentService;
        _permissionService = permissionService;
        _workContext = workContext;
        _reservationService = reservationService;
        _apolloReservationSettings = apolloReservationSettings;
    }

    #endregion

    #region Utitites

    /// <summary>
    /// Checks is the current customer has rights to access this menu item
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the true if access is granted, otherwise false
    /// </returns>
    protected override async Task<bool> CheckAccessAsync()
    {
        return await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate) || 
               await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage);
    }

    /// <summary>
    /// Gets the menu item
    /// </summary>
    /// <param name="plugin">The instance of <see cref="IPlugin"/> interface</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the instance of <see cref="AdminMenuItem"/>
    /// </returns>
    // In method GetAdminMenuItemAsync, ensure a non-null AdminMenuItem is always returned
    protected override async Task<AdminMenuItem> GetAdminMenuItemAsync(IPlugin plugin)
    {
        var descriptor = plugin.PluginDescriptor;

        var mainMenuItem = new ApolloCoreAdminMenuItem();
        ApolloCoreAdminMenuItem? accommodationCalendarMenuItem = null;
        ApolloCoreAdminMenuItem? generalEventsCalendarMenuItem = null;
        ApolloCoreAdminMenuItem? bookingCalendarMenuItem = null;
        ApolloCoreAdminMenuItem? appointmentCalendarMenuItem = null;
        ApolloCoreAdminMenuItem? rentalCalendarMenuItem = null;
        ApolloCoreAdminMenuItem? apolloSales = null;
        ApolloCoreAdminMenuItem? configureSystem = null;
        ApolloCoreAdminMenuItem? manageSystem = null;

        var vendor = await _workContext.GetCurrentVendorAsync();

        var lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Menu");
        if (lrs != null)
        {
            mainMenuItem.SystemName = "Nop.Plugin.Apollo.Reservation.Menu";
            mainMenuItem.Title = lrs;
            mainMenuItem.IconClass = "far fa-calendar-days";
            mainMenuItem.Visible = true;

            if (_apolloReservationSettings.Enabled && await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate))
            {
                if (_apolloReservationSettings.AccommodationEnabled)
                {
                    bool accessAccommodation = await _reservationService.CheckSystemAccessAsync(CoreSystemHelper.SystemMode.Calendar);
                    bool accessAccommodationOption = await _reservationService.CheckSystemAccessAsync(CoreSystemHelper.SystemMode.AccommodationOption);
                    bool accessSiteReservation = await _reservationService.CheckSystemAccessAsync(CoreSystemHelper.SystemMode.SiteReservation);
                    lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Calendar");
                    if ((accessAccommodation || accessAccommodationOption || accessSiteReservation) && lrs != null)
                    {
                        accommodationCalendarMenuItem = new ApolloCoreAdminMenuItem()
                        {
                            SystemName = "Nop.Plugin.Apollo.Reservation.Accommodation",
                            Title = lrs,
                            Url = _adminMenu.GetMenuItemUrl("ApolloReservation", "AccommodationCalendar"),
                            Visible = true,
                            IconClass = "fa fa-genderless",
                        };
                    }
                }

                if (_apolloReservationSettings.BookingEnabled)
                {
                    bool accessBooking = await _reservationService.CheckSystemAccessAsync(CoreSystemHelper.SystemMode.CalendarBooking);
                    lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Booking");
                    if (accessBooking && lrs != null)
                    {
                        bookingCalendarMenuItem = new ApolloCoreAdminMenuItem()
                        {
                            SystemName = "Nop.Plugin.Apollo.Reservation.Booking",
                            Title = lrs,
                            Url = _adminMenu.GetMenuItemUrl("ApolloReservation", "BookingCalendar"),
                            Visible = true,
                            IconClass = "fa fa-genderless",
                        };
                    }
                }

                if (_apolloReservationSettings.AppointmentEnabled)
                {
                    bool accessAppointment = await _reservationService.CheckSystemAccessAsync(CoreSystemHelper.SystemMode.Appointment);
                    lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Appointment");
                    if (accessAppointment && lrs != null)
                    {
                        appointmentCalendarMenuItem = new ApolloCoreAdminMenuItem()
                        {
                            SystemName = "Nop.Plugin.Apollo.Reservation.Appointment",
                            Title = lrs,
                            Url = _adminMenu.GetMenuItemUrl("ApolloReservation", "AppointmentCalendar"),
                            Visible = true,
                            IconClass = "fa fa-genderless",
                        };
                    }
                }

                if (_apolloReservationSettings.RentalEnabled)
                {
                    bool accessRental = await _reservationService.CheckSystemAccessAsync(CoreSystemHelper.SystemMode.Rental);
                    lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Rental");
                    if (accessRental && lrs != null)
                    {
                        rentalCalendarMenuItem = new ApolloCoreAdminMenuItem()
                        {
                            SystemName = "Nop.Plugin.Apollo.Reservation.Rental",
                            Title = lrs,
                            Url = _adminMenu.GetMenuItemUrl("ApolloReservation", "RentalCalendar"),
                            Visible = true,
                            IconClass = "fa fa-genderless",
                        };
                    }
                }

                lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.GeneralEvents");
                if (lrs != null)
                {
                    generalEventsCalendarMenuItem = new ApolloCoreAdminMenuItem()
                    {
                        SystemName = "Nop.Plugin.Apollo.Reservation.GeneralEvents",
                        Title = "General Events",
                        Url = _adminMenu.GetMenuItemUrl("ApolloReservation", "GeneralEventsCalendar"),
                        Visible = true,
                        IconClass = "fa fa-calendar"
                    };
                }

                if (await _reservationService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
                {
                    lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.ApolloSales");
                    if (lrs != null)
                    {
                        apolloSales = new ApolloCoreAdminMenuItem()
                        {
                            SystemName = "Nop.Plugin.Apollo.Reservation.ApolloSales",
                            Title = lrs,
                            Url = _adminMenu.GetMenuItemUrl("ApolloReservation", "ApolloSales"),
                            Visible = true,
                            IconClass = "fa fa-genderless",
                        };
                    }

                    lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Manage");
                    if (lrs != null)
                    {
                        manageSystem = new ApolloCoreAdminMenuItem()
                        {
                            SystemName = "Nop.Plugin.Apollo.Reservation.Manage",
                            Title = lrs,
                            Url = _adminMenu.GetMenuItemUrl("ApolloReservation", "Manage"),
                            Visible = true,
                            IconClass = "fa fa-genderless",
                        };
                    }
                }

                if (accommodationCalendarMenuItem != null)
                    mainMenuItem.ChildNodes.Add(accommodationCalendarMenuItem);

                if (generalEventsCalendarMenuItem != null)
                    mainMenuItem.ChildNodes.Add(generalEventsCalendarMenuItem);

                if (bookingCalendarMenuItem != null)
                    mainMenuItem.ChildNodes.Add(bookingCalendarMenuItem);

                if (appointmentCalendarMenuItem != null)
                    mainMenuItem.ChildNodes.Add(appointmentCalendarMenuItem);

                if (rentalCalendarMenuItem != null)
                    mainMenuItem.ChildNodes.Add(rentalCalendarMenuItem);

                if (apolloSales != null)
                    mainMenuItem.ChildNodes.Add(apolloSales);

                if (manageSystem != null)
                    mainMenuItem.ChildNodes.Add(manageSystem);

                if (await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_PLUGINS) && vendor == null)
                {
                    lrs = await _localizationService.GetResourceAsync("Plugin.Apollo.Reservation.Configure");
                    if (lrs != null)
                    {
                        configureSystem = new ApolloCoreAdminMenuItem()
                        {
                            SystemName = "Nop.Plugin.Apollo.Reservation.Configure",
                            Title = lrs,
                            Url = _adminMenu.GetMenuItemUrl("ApolloReservation", "Configure"),
                            Visible = true,
                            IconClass = "fa fa-genderless",
                        };
                    }

                    if (configureSystem != null)
                        mainMenuItem.ChildNodes.Add(configureSystem);
                }
            }
        }

        // Ensure a non-null AdminMenuItem is always returned
        return mainMenuItem;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Handle customer permanently deleted event
    /// </summary>
    /// <param name="eventMessage">Event message</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    //public async Task HandleEventAsync(CustomerPermanentlyDeleted eventMessage)
    //{
    //    //delete customer's details
    //}

    ///// <summary>
    ///// Handle model prepared event
    ///// </summary>
    ///// <param name="eventMessage">Event message</param>
    ///// <returns>A task that represents the asynchronous operation</returns>
    //public async Task HandleEventAsync(ModelPreparedEvent<BaseNopModel> eventMessage)
    //{
    //    if (eventMessage.Model is not CustomerNavigationModel navigationModel)
    //        return;
    //}

    ///// <summary>
    ///// Handle model received event
    ///// </summary>
    ///// <param name="eventMessage">Event message</param>
    ///// <returns>A task that represents the asynchronous operation</returns>
    //public async Task HandleEventAsync(ModelReceivedEvent<BaseNopModel> eventMessage)
    //{
    //    if (eventMessage.Model is not ShipmentModel shipmentModel)
    //        return;
    //}

    /// <summary>
    /// Handle system warning created event
    /// </summary>
    /// <param name="eventMessage">Event message</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public Task HandleEventAsync(SystemWarningCreatedEvent eventMessage)
    {
        //if (!_settings.MerchantIdRequired)
        //    return Task.CompletedTask;

        ////the plugin was updated, but no merchant ID was specified
        //var warning = _settings.SetCredentialsManually
        //    ? "PayPal Commerce plugin. Merchant ID is required for payments, please specify it on the plugin configuration page"
        //    : "PayPal Commerce plugin. PayPal account ID of the merchant was not set correctly when updating the plugin. " +
        //        "You should either complete onboarding process again on the plugin configuration page or " +
        //        "set the ID yourself on the All Settings page (you can find this ID in your PayPal account)";
        //eventMessage.SystemWarnings.Add(new() { Level = SystemWarningLevel.Warning, DontEncode = false, Text = warning });

        return Task.CompletedTask;
    }

    #endregion

    #region Properties

    /// <summary>
    /// Gets the plugin system name
    /// </summary>
    protected override string PluginSystemName => SystemHelper.ApolloDefaults.SystemName;

    /// <summary>
    /// Menu item insertion type
    /// </summary>
    protected override MenuItemInsertType InsertType => MenuItemInsertType.TryBeforeThanAfter;

    /// <summary>
    /// The system name of the menu item after with need to insert the current one
    /// </summary>
    protected override string AfterMenuSystemName => CoreSystemHelper.ApolloMenuSystem.FourthMenu;

    /// <summary>
    /// The system name of the menu item before with need to insert the current one
    /// </summary>
    protected override string BeforeMenuSystemName => CoreSystemHelper.ApolloMenuSystem.BaseBeforeMenu;

    #endregion
}