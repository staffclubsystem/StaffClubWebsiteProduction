using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Seo;
using Nop.Core.Domain.Stores;
using Nop.Core.Domain.Tax;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.ScheduleTasks;
using Nop.Services.Security;
using Nop.Services.Seo;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;

using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Services;

public class ReservationInstallService : ApolloInstallService, IReservationInstallService
{

    int _maximumNumberOfNights = 28;

    private const string APOLLO_TASK_TYPE = "Nop.Plugin.Apollo.Core.Tasks.ApolloTask, Nop.Plugin.Apollo.Core";

    #region Fields

    CoreSystemHelper _systemHelper = new CoreSystemHelper();

    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly ApolloReservationSettings _apolloReservationSettings;

    #endregion

    #region Ctor
    public ReservationInstallService(ILocalizationService localizationService,
        ISettingService settingService,
        INopFileProvider fileProvider,
        IStoreContext storeContext,
        IRepository<EmailAccount> emailAccountRepository,
        IRepository<MessageTemplate> messageTemplateRepository,
        IRepository<Store> storeRepository,
        IRepository<Picture> pictureRepository,
        IRepository<Product> productRepository,
        IRepository<ProductAttribute> productAttributeRepository,
        IRepository<ProductTag> productTagRepository,
        IRepository<ProductProductTagMapping> productProductTagMappingRepository,
        IRepository<ProductTemplate> productTemplateRepository,
        IRepository<Category> categoryRepository,
        IRepository<CategoryTemplate> categoryTemplateRepository,
        IRepository<TaxCategory> taxCategoryRepository,
        IRepository<UrlRecord> urlRecordRepository,
        IProductAttributeService productAttributeService,
        INopDataProvider dataProvider,
        IProductTypeExtensionsService productTypeExtensionsService,
        ICustomerService customerService,
        IStaticCacheManager cacheManager,
        IPermissionService permissionService,
        IRepository<PermissionRecord> permissionRecordRepository,
        IScheduleTaskService scheduleTaskService,
        IUrlRecordService urlRecordService,
        IApolloCoreService apolloCoreService,
        IProductAvailabilityService productAvailabilityService,
        ApolloCoreSettings apolloCoreSettings,
        ApolloReservationSettings apolloReservationSettings) : base (localizationService,
            settingService,
            fileProvider,
            storeContext,
            emailAccountRepository,
            messageTemplateRepository,
            storeRepository,
            pictureRepository,
            productRepository,
            productAttributeRepository,
            productTagRepository,
            productProductTagMappingRepository,
            productTemplateRepository,
            categoryRepository,
            categoryTemplateRepository,
            taxCategoryRepository,
            urlRecordRepository,
            productAttributeService,
            dataProvider,
            productTypeExtensionsService,
            customerService,
            cacheManager,
            permissionService,
            permissionRecordRepository,
            scheduleTaskService,
            urlRecordService,
            apolloCoreService,
            apolloCoreSettings)
    {
        _productAvailabilityService = productAvailabilityService;
        _apolloReservationSettings = apolloReservationSettings;
    }

    #endregion

    #region Utilities

    protected new async Task DeleteProductAsync(Product product)
    {
        await _productAvailabilityService.DeleteAllProductAvailabilityByProductIdAsync(product.Id);
        await base.DeleteProductAsync(product);
    }

    protected virtual string GetSamplesPath()
    {
        string filePath = _fileProvider.MapPath("~/Plugins/SSI.Apollo.Reservation/Content/Images/");
        return filePath;
    }

    #endregion

    #region Methods

    public async Task InstallLocalisationAsync(bool install)
    {
        var resourcesList = new Dictionary<string, string>
        {
            ["Plugin.Apollo.Reservation.Title"] = "ApolloReservation",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.Configuration"] = "Configuration",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.Closed"] = "Closed",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.Booked"] = "Booked",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.Available"] = "Available",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.NotAvailable"] = "Not Available",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.LowAvailability"] = "Low Vacancy",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.DepositPaid"] = "DepositPaid",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.Paid"] = "Paid",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.NotPaid"] = "Not Paid",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.OutOfStock.ExcessRequest"] = "Not enough availabilities remaining to make this Booking {0}",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.OutOfStock.InvalidQuantity"] = "Not enough availabilities remaining to make this Booking (Invalid Quantity)",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.OutOfStock.NotAvailable"] = "Not enough availabilities remaining to make this Booking (Not Available)",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.OutOfStock.TotalExcessRequest"] = "Not enough availabilities remaining to make this Booking (Total Excess Request)",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.PickedUp"] = "Picked Up",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.Returned"] = "Returned",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.NoRentalAvailability"] = "There is no items available to rent for this dates entered",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.RentalDatesAdjusted"] = "The Rental Dates have been adjusted to match availability",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.AppointmentDateAdjusted"] = "The Appointment date has been adjusted to match availability",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.AccommodationRequestAdjusted"] = "The Search dates have been adjusted to match availability",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.NoAccommodationAvailability"] = "There is currently no appointment times for the date selected",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.NoAppointmentAvailability"] = "There is currently no appointment times for the date selected",
            ["Plugin.Apollo.Reservation.AvailabilityStatus.DateAfterSelection"] = "Select a return Date that is after the leaving Date",

            ["Plugin.Apollo.Reservation.AccommodationOrderForm.StartDate"] = "Start Date",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.SelectNewStartDate"] = "Select New Start Date",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.PageTitle"] = "Booking Form",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.Instructions"] = "<p style=\"text-align: center;\"><span style=\"font-size: 11pt;\">Please enter the options for this booking. <span style=\"color: #800080; \">Select the number of Nights to book.</span><span style=\"color: #0000ff;\"> Rooms = Number of Rooms to Book. Click Book to select the options</span>.<span style=\"color: #008000;\"> Check the Total Price and then click <b>Book</b> to add to cart then follow the checkout process to make a booking.</span></span></p>",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.Instructions.Selected"] = "<p style=\"text-align: center;\"><span style=\"font-size: 11pt;\">Please enter the options for this booking. <span style=\"color: #800080; \">Select the number of Days to book.</span><span style=\"color: #0000ff;\"> Selected = Number to Book. Click Book to select the options</span>.<span style=\"color: #008000;\"> Check the Total Price and then click <b>Book</b> to add to cart then follow the checkout process to make a booking.</span></span></p>",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.RequiredInstructions"] = "<p style=\"text-align: center;\"><span style=\"font-size: 11pt;\">Please select any additional options you require. </span></p>",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.NumberOfNights"] = "Number of Nights",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.NumberOfDays"] = "Number of Days",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.Unit"] = "Rooms",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.Selected"] = "Selected",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.Total"] = "Total",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.Book"] = "Book",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.Description"] = "Description",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.SelectOptions"] = "Select Booking Options",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.Price"] = "Price",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.OneRoom"] = "You can only book one room on this order",
            ["Plugin.Apollo.Reservation.AccommodationOrderForm.MoreDetails"] = "Hover to show full details",

            ["Plugin.Apollo.Reservation.BookingOrderForm.StartDate"] = "Start Date",
            ["Plugin.Apollo.Reservation.BookingOrderForm.SelectNewStartDate"] = "Select New Start Date",
            ["Plugin.Apollo.Reservation.BookingOrderForm.PageTitle"] = "Booking Form",
            ["Plugin.Apollo.Reservation.BookingOrderForm.Instructions"] = "<p style=\"text-align: center;\"><span style=\"font-size: 11pt;\">Please enter the options for this booking. <span style=\"color: #0000ff;\">Rem = Remaining Spots. Click Book to select this option</span>. <span style=\"color: #800080;\">Enter the number of spots to book in Qty</span>.<span style=\"color: #008000;\"> Check the Total Price and then click <b>Book</b> to add to cart then follow the checkout process to make a booking.</span></span></p>",
            ["Plugin.Apollo.Reservation.BookingOrderForm.Unit"] = "Bookings",
            ["Plugin.Apollo.Reservation.BookingOrderForm.Total"] = "Total",
            ["Plugin.Apollo.Reservation.BookingOrderForm.Book"] = "Book",
            ["Plugin.Apollo.Reservation.BookingOrderForm.Description"] = "Description",
            ["Plugin.Apollo.Reservation.BookingOrderForm.Remaining"] = "Rem",
            ["Plugin.Apollo.Reservation.BookingOrderForm.CanBook"] = "Can Book",
            ["Plugin.Apollo.Reservation.BookingOrderForm.Sites"] = "Sites",
            ["Plugin.Apollo.Reservation.BookingOrderForm.BookQty"] = "Qty",
            ["Plugin.Apollo.Reservation.BookingOrderForm.SelectOptions"] = "Select Booking Options",
            ["Plugin.Apollo.Reservation.BookingOrderForm.Price"] = "Price",
            ["Plugin.Apollo.Reservation.BookingOrderForm.MoreDetails"] = "Hover to show full details",

            ["Plugin.Apollo.Reservation.Fields.Event"] = "Event",
            ["Plugin.Apollo.Reservation.Fields.Event.Hint"] = "Event",
            ["Plugin.Apollo.Reservation.Fields.Note"] = "Note",
            ["Plugin.Apollo.Reservation.Fields.Note.Hint"] = "Enter a Note to be displayed to the customer",
            ["Plugin.Apollo.Reservation.Fields.Description"] = "Description",
            ["Plugin.Apollo.Reservation.Fields.Description.Hint"] = "Enter an Admin Description",
            ["Plugin.Apollo.Reservation.Fields.EventStartDateTimeUtc"] = "Start Date",
            ["Plugin.Apollo.Reservation.Fields.EventStartDateTimeUtc.Hint"] = "Enter the Start Date for this availability",
            ["Plugin.Apollo.Reservation.Fields.EventEndDateTimeUtc"] = "End Date",
            ["Plugin.Apollo.Reservation.Fields.EventEndDateTimeUtc.Hint"] = "Enter the End Date for this availability",
            ["Plugin.Apollo.Reservation.Fields.IsDelete"] = "IsDelete",
            ["Plugin.Apollo.Reservation.Fields.IsDelete.Hint"] = "Click to Delete this Availability",
            ["Plugin.Apollo.Reservation.Fields.StatusId"] = "Status",
            ["Plugin.Apollo.Reservation.Fields.StatusId.Hint"] = "Availability Status",
            ["Plugin.Apollo.Reservation.Fields.ProductCost"] = "Cost",
            ["Plugin.Apollo.Reservation.Fields.ProductCost.Hint"] = "Availability Product Cost",
            ["Plugin.Apollo.Reservation.Fields.Available"] = "Available",
            ["Plugin.Apollo.Reservation.Fields.Available.Hint"] = "Enter the total number of Availabilities that can be purchased",
            ["Plugin.Apollo.Reservation.Fields.Remaining"] = "Remaining",
            ["Plugin.Apollo.Reservation.Fields.Remaining.Hint"] = "Enter the number of Availabilities Remaining that can be purchased",
            ["Plugin.Apollo.Reservation.Fields.Name"] = "Name",
            ["Plugin.Apollo.Reservation.Fields.Name.Hint"] = "Name",
            ["Plugin.Apollo.Reservation.Fields.WaitingList"] = "Waiting List",
            ["Plugin.Apollo.Reservation.Fields.WaitingList.Hint"] = "You can save a waiting list for this Availability",
            ["Plugin.Apollo.Reservation.Fields.Color"] = "Colour",
            ["Plugin.Apollo.Reservation.Fields.Color.Hint"] = "Select a background colour for the display of this availability in the Calendar",
            ["Plugin.Apollo.Reservation.Fields.Day"] = "Day",
            ["Plugin.Apollo.Reservation.Fields.Day.Hint"] = "Select a day for this configuration",
            ["Plugin.Apollo.Reservation.AlreadyInShoppingCart"] = "Product {0} is already Booked in Shopping Cart",
            ["Plugin.Apollo.Reservation.SelectOneProductToBook"] = "Select at least one Product for Add to Cart ",
            ["Plugin.Apollo.Reservation.DisplayBookings.Description"] = "If you have the correct access permissions assigned to your account then the following functions can be utilised to Display and Update the Order for this Booking. <br /> - To display the order click Go To <br /> - To update the order payment status click Mark As Paid",
            ["Plugin.Apollo.Reservation.DisplayBookings.BookingDetails"] = "Booking Details",
            ["Plugin.Apollo.Reservation.AlreadyInShoppingCart.Product"] = "Sorry we can not add Bookings and Products in the same order",
            ["Plugin.Apollo.Reservation.AlreadyInShoppingCart.Booking"] = "Sorry we can not add Products and Bookings in the same order",


            ["Plugin.Apollo.Reservation.Sales"] = "Booking Sales",
            ["Plugin.Apollo.Reservation.Sales.Details"] = "By default the Order list below displays the previous number of days sales defined by the current settings.<br />Select the search parameters below and click <b>Search</b> to display the required list before printing a report.<br /><br />",
            ["Plugin.Apollo.Reservation.Sales.SetAsPaid"] = "Set all Selected Orders as Paid",
            ["Plugin.Apollo.Reservation.Sales.NoOrders"] = "No orders were found for the required search criteria",
            ["Plugin.Apollo.Reservation.Sales.Values.Fields.Name"] = "Name",
            ["Plugin.Apollo.Reservation.Sales.Values.Fields.AttributeDescription"] = "Product Details",
            ["Plugin.Apollo.Reservation.Sales.Values.Fields.CustomerEmail"] = "Customer",
            ["Plugin.Apollo.Reservation.Sales.Values.Fields.OrderId"] = "Order",
            ["Plugin.Apollo.Reservation.Sales.Values.Fields.PaymentStatus"] = "Status",
            ["Plugin.Apollo.Reservation.Sales.Values.Fields.PaymentDate"] = "Payment Date",
            ["Plugin.Apollo.Reservation.Sales.Values.Fields.Price"] = "Price",
            ["Plugin.Apollo.Reservation.Sales.Values.Fields.Quantity"] = "Quantity",
            ["Plugin.Apollo.Reservation.Sales.Values.Fields.TotalPrice"] = "Total",
            ["Plugin.Apollo.Reservation.Sales.Values.Fields.PaymentMethod"] = "Payment Method",
            ["Plugin.Apollo.Reservation.Sales.Values.fields.Action"] = "Edit",

            ["Plugin.Apollo.Reservation.Admin.Accommodation.Manage"] = "Booking Calendar",
            ["Plugin.Apollo.Reservation.Admin.Booking.Manage"] = "Event Booking Calendar",
            ["Plugin.Apollo.Reservation.Admin.Appointment.Manage"] = "Appointment Calendar",
            ["Plugin.Apollo.Reservation.Admin.Rental.Manage"] = "Rental Products Calendar",
            ["Plugin.Apollo.Reservation.Admin.Configuration.Manage"] = "Manage Configuration",
            ["Plugin.Apollo.Reservation.Admin.PdfReport"] = "PDF Report",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.All"] = "Report All",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Selected"] = "Report Selected",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.ParticipantList"] = "Participant List",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.AppointmentReport"] = "Appointment Report",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.OrderList"] = "Order List",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.DailyReport"] = "Daily Report",
            ["Plugin.Apollo.Reservation.Admin.ExportToExcel.All.Summary"] = "Export Summary (all found)",

            ["Plugin.Apollo.Reservation.Admin.PdfReport"] = "Bookings Report",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Category"] = "Category",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Customer"] = "Customer",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Date"] = "Date",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Time"] = "Time",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.FirstName"] = "First Name",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.LastName"] = "Last Name",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Email"] = "Email Address",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Street"] = "Street",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Postcode"] = "Postcode",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Suburb"] = "Town",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Signature"] = "Town",

            ["Plugin.Apollo.Reservation.Admin.PdfReport.OrderNumber"] = "Order Number",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.OrderDetails"] = "Product Details",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.PaidDate"] = "Paid Date",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Order"] = "Order",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Payment"] = "Payment",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Method"] = "Method",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.ReportDate"] = "Report Date {0}",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Promo"] = "Promo Information",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Course"] = "Course: {0}",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.Event"] = "Event: {0}",
            ["Plugin.Apollo.Reservation.Admin.PdfReport.BookingDetails"] = "Booking Details",

            ["Plugin.Apollo.Reservation.Sales.Fields.FromDate"] = "Booking Start Date",
            ["Plugin.Apollo.Reservation.Sales.Fields.FromDate.Hint"] = "Select From Date of Booking",
            ["Plugin.Apollo.Reservation.Sales.Fields.ToDate"] = "Booking End Date",
            ["Plugin.Apollo.Reservation.Sales.Fields.ToDate.Hint"] = "Select To Date of Booking",

            ["Plugin.Apollo.Reservation.Sales.Fields.NotPaid"] = "Order Not Paid",
            ["Plugin.Apollo.Reservation.Sales.Fields.NotPaid.Hint"] = "Select to display Bookings Not Paid",

            ["Plugin.Apollo.Reservation.Sales.Fields.PaymentMethod"] = "Payment Method",
            ["Plugin.Apollo.Reservation.Sales.Fields.PaymentMethod.Hint"] = "Select Payment Method",

            ["Plugin.Apollo.Reservation.Sales.Fields.OrderbyName"] = "Order by Name",
            ["Plugin.Apollo.Reservation.Sales.Fields.OrderbyName.Hint"] = "Select Order by Name",

            ["Plugin.Apollo.Reservation.Sales.Fields.CustomerName"] = "Search by Customer",
            ["Plugin.Apollo.Reservation.Sales.Fields.CustomerName.Hint"] = "Enter the customer name to search",


            ["Plugin.Apollo.Reservation.ExcelFileUploadTip"] = "Uploaded File Date Format must be dd/MM/yyyy in Short Date Format",
            ["Plugin.Apollo.Reservation.SampleExcel"] = "Sample Excel",

            ["Plugin.Apollo.Reservation.Fields.GroupProductId"] = "Order Product",
            ["Plugin.Apollo.Reservation.Fields.GroupProductId.Hint"] = "Select the Group Product for the search",

            ["Plugin.Apollo.Reservation.Fields.AssociatedProductId"] = "Associated Product",
            ["Plugin.Apollo.Reservation.Fields.AssociatedProductId.Hint"] = "Select Associated Product for the search",

            ["Plugin.Apollo.Reservation.Fields.AccommodationAvailabilityId"] = "Event or Course",
            ["Plugin.Apollo.Reservation.Fields.AccommodationAvailabilityId.Hint"] = "Select the event or course for the search",

            ["Plugin.Apollo.Reservation.Admin.Calendar.SelectGroupProduct"] = "Please select the product",
            ["Plugin.Apollo.Reservation.Admin.Calendar.SelectAssociateProduct"] = "Please select the Room or Resource",
            ["Plugin.Apollo.Reservation.Admin.Calendar.SelectDate"] = "Date: ",
            ["Plugin.Apollo.Reservation.Admin.Calendar.SelectEvent"] = "Please select the option",
            ["Plugin.Apollo.Reservation.Admin.Calendar.DisplayBookings"] = "Display Bookings",
            ["Plugin.Apollo.Reservation.Admin.Calendar.InvalidStartDate"] = "Invalid Start Date or must be less than End Date",
            ["Plugin.Apollo.Reservation.Admin.Calendar.InvalidEndDate"] = "Invalid End Date or must be greater than Start Date",

            ["Plugin.Apollo.Reservation.ProductTemplate.Calendar.Information"] = "Information",
            ["Plugin.Apollo.Reservation.ProductTemplate.Calendar.Details"] = "Use the arrows to select the month or year. Then click on a green unit selector if it is available for the date you wish to make a booking",
            ["Plugin.Apollo.Reservation.Calendar.Appointment.Information"] = "<li>A: -Slots Available </li><li>R: -Slots Remaining </li>",
            ["Plugin.Apollo.Reservation.Calendar.Appointment.StatusInformation"] = "When the status is set to Available and you have selected a colour in the config then that colour will be displayed on the Calendar not the Available status colour",

            ["Plugin.Apollo.Reservation.MakeBooking"] = "Make a Booking for this Product",
            ["Plugin.Apollo.Reservation.ProductAddedToCart"] = "This booking has been added to the shopping cart",

            ["Plugin.Apollo.Reservation.ActivityLog.OrderPickedUp"] = "Items for order (Order number = {0}) were picked up",
            ["Plugin.Apollo.Reservation.ActivityLog.OrderReturned"] = "Items for order (Order number = {0}) were returned",

            ["Plugin.Apollo.Reservation.Fields.AvailabilityStartDate"] = "Start Time",
            ["Plugin.Apollo.Reservation.Fields.AvailabilityEndDate"] = "End Time",
            ["Plugin.Apollo.Reservation.Fields.AvailabilityDuration"] = "Duration",
            ["Plugin.Apollo.Reservation.Fields.Quantity"] = "Quantity",
            ["Plugin.Apollo.Reservation.Fields.ProductName"] = "Product Name",

            ["Plugin.Apollo.Reservation.AppointmentProductSettings.Fields.ProductId"] = "Product",
            ["Plugin.Apollo.Reservation.AppointmentProductSettings.Fields.AvailabilityStartDate"] = "Start Time",
            ["Plugin.Apollo.Reservation.AppointmentProductSettings.Fields.AvailabilityEndDate"] = "End Time",
            ["Plugin.Apollo.Reservation.AppointmentProductSettings.Fields.Duration"] = "Duration",
            ["Plugin.Apollo.Reservation.AppointmentProductSettings.Fields.Quantity"] = "Quantity",

            ["Plugin.Apollo.Reservation.Fields.ProductId"] = "Product",
            ["Plugin.Apollo.Reservation.Fields.DateError"] = "End Date must be after the Start Date",

            ["Plugin.Apollo.Reservation.AppointmentProductSettings.AddNew"] = "Add New Appointment Product Settings",
            ["Plugin.Apollo.Reservation.AppointmentProductSettings.Edit"] = "Edit Appointment Product Settings",

            ["Plugin.Apollo.Reservation.AppointmentProductSettings.SelectProduct"] = "Please Select the Product",
            ["Plugin.Apollo.Reservation.AppointmentProductDefaultSettings.Note"] = "<b>Appointment Availability Default Settings</b><br />The default Settings which are used to automatically populate the time selection options presented to the customer. Ensure the End Time entered is after the Start Time.",
            ["Plugin.Apollo.Reservation.AppointmentProductSettings.Note"] = "<b>Appointment Product Availability Settings</b><br />Appointment settings can be created for a specific Product which override the Default Settings above. Click Add New and Select the Product and enter the requested values which will be used to automatically populate the time selection options presented to the customer. Ensure the End Time entered is after the Start Time.",

            ["Plugin.Apollo.Reservation.AppointmentProductConfiguration.GroupProductId"] = "Group Product",
            ["Plugin.Apollo.Reservation.AppointmentProductConfiguration.GroupProductId.Hint"] = "Select the Group Product for the search",
            ["Plugin.Apollo.Reservation.AppointmentProductConfiguration.AssociatedProductId"] = "Associated Product",
            ["Plugin.Apollo.Reservation.AppointmentProductConfiguration.AssociatedProductId.Hint"] = "Select Associated Product for the search",

            ["Plugin.Apollo.Reservation.AppointmentProductConfiguration.SelectProduct"] = "Please Select the Product",
            ["Plugin.Apollo.Reservation.AppointmentProductConfiguration.Note"] = "<b>Appointment Availability Weekly Schedule</b><br />Appointment Configurations Settings can be created for a specific days which override the Settings above. Select the required product details and click Search. Click Add New and Select the Product and Enter the requested values which will be used to automatically populate the time selection options presented to the customer. Ensure the End Time entered is after the Start Time.",
            ["Plugin.Apollo.Reservation.AppointmentProductConfiguration.AddNew"] = "Add New Weekly Schedule Settings",
            ["Plugin.Apollo.Reservation.AppointmentProductConfiguration.Edit"] = "Edit Product Configuration Settings",
            ["Plugin.Apollo.Reservation.AppointmentProductConfiguration.SelectColor"] = "Please Select the Color",
            ["Plugin.Apollo.Reservation.AppointmentProductConfiguration.SelectDay"] = "Please Select the Day",

            ["Plugin.Apollo.Reservation.Attributes.BookingDate"] = "Booking Date",

            ["Plugin.Apollo.Reservation.ProductTypeExtensionSettings.Fields.ProductId"] = "Apollo Product",
            ["Plugin.Apollo.Reservation.ProductTypeExtensionSettings.Fields.ProductTypeId"] = "Apollo Product Type",
            ["Plugin.Apollo.Reservation.ProductTypeExtensionSettings.SelectProduct"] = "Please Select the Apollo Product",
            ["Plugin.Apollo.Reservation.ProductTypeExtensionSettings.SelectProductType"] = "Please Select the Apollo Product Type",
            ["Plugin.Apollo.Reservation.ProductTypeExtensionSettings.SelectRecordType"] = "Please Select the Record Type",
            ["Plugin.Apollo.Reservation.ProductTypeExtensionSettings.Note"] = "Apollo Product Configuration defines the Apollo Type for a Product",
            ["Plugin.Apollo.Reservation.ProductTypeExtensionSettings.AddNew"] = "Add New Product Configuration",
            ["Plugin.Apollo.Reservation.ProductTypeExtensionSettings.Edit"] = "Edit Product Type Settings",
            ["Plugin.Apollo.Reservation.ProductTypeExtensionSettings.SearchProductName"] = "Search Product Name",
            ["Plugin.Apollo.Reservation.ProductTypeExtensionSettings.SearchProductName.Hint"] = "Enter the product name and click search",

            ["Plugin.Apollo.Reservation.GeneralEventProductSettings.SelectProduct"] = "Please Select the Product",
            ["Plugin.Apollo.Reservation.GeneralEventProductSettings.Note"] = "<b>General Event Default Settings</b><br />The default Settings which are used to automatically populate the time selection options presented to the customer. Ensure the End Time entered is after the Start Time.",
            ["Plugin.Apollo.Reservation.GeneralEventProductSettings.Note"] = "<b>General Event Product Settings</b><br />General Event settings can be created for a specific Product which override the Default Settings above. Click Add New and Select the Product and enter the requested values which will be used to automatically populate the time selection options presented to the customer. Ensure the End Time entered is after the Start Time.",
            ["Plugin.Apollo.Reservation.GeneralEventProductSettings.AddNew"] = "Add New Weekly Schedule Settings",
            ["Plugin.Apollo.Reservation.GeneralEventProductSettings.Edit"] = "Edit Product Configuration Settings",

            ["Plugin.Apollo.Reservation.GeneralEventProductSettings.Fields.ProductId"] = "Product",
            ["Plugin.Apollo.Reservation.GeneralEventProductSettings.Fields.AvailabilityStartDate"] = "Start Time",
            ["Plugin.Apollo.Reservation.GeneralEventProductSettings.Fields.AvailabilityEndDate"] = "End Time",
            ["Plugin.Apollo.Reservation.GeneralEventProductSettings.Fields.Duration"] = "Duration",
            ["Plugin.Apollo.Reservation.GeneralEventProductSettings.Fields.Quantity"] = "Quantity",

            ["Plugin.Apollo.Reservation.Fields.ProductTypeId"] = "Please Select Apollo Product Type",
            ["Plugin.Apollo.Reservation.Fields.RecordTypeId"] = "Please Select Apollo Record Type",
            ["Plugin.Apollo.Reservation.Fields.ProductType"] = "Please Select Apollo Product Type",
            ["Plugin.Apollo.Reservation.Fields.RecordTypes"] = "Please Select Apollo Record Type",

            ["Admin.ContentManagement.MessageTemplates.Description.OrderPlaced.CustomerNotification.Accommodation"] = "Order Placed Customer Notification Accommodation Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderPlaced.CustomerNotification.Booking"] = "Order Placed Customer Notification Accommodation Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderPlaced.CustomerNotification.Appointment"] = "Order Placed Customer Notification Accommodation Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderPlaced.CustomerNotification.Rental"] = "Order Placed Customer Notification Accommodation Template",

            ["Admin.ContentManagement.MessageTemplates.Description.OrderCompleted.CustomerNotification.Accommodation"] = "Order Completed Customer Notification Accommodation Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCompleted.CustomerNotification.Booking"] = "Order Completed Customer Notification Booking Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCompleted.CustomerNotification.Appointment"] = "Order Completed Customer Notification Appointment Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCompleted.CustomerNotification.Rental"] = "Order Completed Customer Notification Rental Template",

            ["Admin.ContentManagement.MessageTemplates.Description.OrderCompleted.EmailListNotification.Accommodation"] = "Order Completed Email List Notification Accommodation Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCompleted.EmailListNotification.Booking"] = "Order Completed Email List Notification Booking Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCompleted.EmailListNotification.Appointment"] = "Order Completed Email List Notification Notification Appointment Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCompleted.EmailListNotification.Rental"] = "Order Completed Email List Notification Notification Rental Template",

            ["Admin.ContentManagement.MessageTemplates.Description.OrderCancelled.CustomerNotification.Accommodation"] = "Order Cancelled Customer Notification Accommodation Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCancelled.CustomerNotification.Booking"] = "Order Cancelled Customer Notification Booking Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCancelled.CustomerNotification.Appointment"] = "Order Cancelled Customer Notification Appointment Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCancelled.CustomerNotification.Rental"] = "Order Cancelled Customer Notification Rental Template",

            ["Admin.ContentManagement.MessageTemplates.Description.OrderCancelled.EmailListNotification.Accommodation"] = "Order Cancelled Email List Notification Accommodation Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCancelled.EmailListNotification.Booking"] = "Order Cancelled Email List Notification Booking Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCancelled.EmailListNotification.Appointment"] = "Order Cancelled Email List Notificationn Appointment Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderCancelled.EmailListNotification.Rental"] = "Order Cancelled Email List Notification Rental Template",

            ["Admin.ContentManagement.MessageTemplates.Description.OrderReminder.CustomerNotification.Accommodation"] = "Order Reminder Customer Notification Accommodation Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderReminder.CustomerNotification.Booking"] = "Order Reminder Customer Notification Booking Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderReminder.CustomerNotification.Appointment"] = "Order Reminder Customer Notification Appointment Template",
            ["Admin.ContentManagement.MessageTemplates.Description.OrderReminder.CustomerNotification.Rental"] = "Order Reminder Customer Notification Rental Template",

            ["Plugin.Apollo.Reservation.Products.AccommodationSearch.GroupProductList"] = "Select Event",
            ["Plugin.Apollo.Reservation.Products.AccommodationSearch.StartDate"] = "Check-In Date",
            ["Plugin.Apollo.Reservation.Products.AccommodationSearch.EndDate"] = "Check-Out Date",
            ["Plugin.Apollo.Reservation.Products.AccommodationSearch.RoomType"] = "Room Type",
            ["Plugin.Apollo.Reservation.Products.AccommodationSearch.RoomType.All"] = "All Room Types",
            ["Plugin.Apollo.Reservation.Products.AccommodationSearch.RoomType.None"] = "No Room Types",
            ["Plugin.Apollo.Reservation.Products.AccommodationSearch.Search"] = "Search Accommodation",
            ["Plugin.Apollo.Reservation.Products.AccommodationSearch.Search.Button"] = "Search",

            ["Plugin.Apollo.Reservation.CustomerInfo.Note"] = "Please enter the Customer Option Information below",

            ["Plugin.Apollo.Reservation.PdfReport.Address"] = "Please enter Company name and Address",

            ["Plugin.Apollo.Reservation.OnlySimpleProducts"] = "Only simple products can be added to the cart",

            ["Plugin.Apollo.Reservation.ShoppingCart.Rental.FormattedDate"] = "Pickup date: {0} - Return date: {1}",
            ["Plugin.Apollo.Reservation.Order.Rental.FormattedDate"] = "Pickup date: {0} - Return date: {1}",
            ["Plugin.Apollo.Reservation.Messages.PlaceOrder"] = "The stock quantity has been reduced by placing the order #{0}",

            ["Plugin.Apollo.Reservation.FormattedAttributes.PriceAdjustment.CalendarRental"] = " Selected",

            ["Plugin.Apollo.Reservation.AccommodationOrderForm.EndDate"] = "Select End Date",

            ["Plugin.Apollo.Reservation.UseDateSelector"] = "Use Date Selector",
            ["Plugin.Apollo.Reservation.UseDateSelector.Hint"] = "Select this option to use the Date Selector on Booking Form",
            ["Plugin.Apollo.Reservation.DefaultStartLeadtime"] = "Start Leadtime",
            ["Plugin.Apollo.Reservation.DefaultStartLeadtime.Hint"] = "Enter the default start lead time",
            ["Plugin.Apollo.Reservation.DefaultEndLeadtime"] = "End Leadtime",
            ["Plugin.Apollo.Reservation.DefaultEndLeadtime.Hint"] = "Enter the default end lead time",
            ["Plugin.Apollo.Reservation.DefaultLookaheadDays"] = "LookaheadDays",
            ["Plugin.Apollo.Reservation.DefaultLookaheadDays.Hint"] = "Enter the number of days for selection look ahead ",
            ["Plugin.Apollo.Reservation.CustomBookingFormStyles"] = "Custom Booking Form Style",
            ["Plugin.Apollo.Reservation.CustomBookingFormStyles.Hint"] = "Enter the CSS for custom booking form style format",

        };

        if (install)
        {
            //add or update locales

            await _localizationService.AddOrUpdateLocaleResourceAsync(resourcesList);

        }
        else
        {
            foreach(var item in resourcesList)
                await _localizationService.DeleteLocaleResourceAsync(item.Key);
        }
    }

    public async Task InstallPermissionsAsync(bool install)
    {

        if (install)
        {
            var permissions = new List<PermissionRecord>();

            PermissionRecord manageApollo = _systemHelper.GetAccessPermission(CoreSystemHelper.AccessMode.Manage);
            var permissionRecord = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == manageApollo.Name);
            if (permissionRecord == null || permissionRecord.Count() == 0)
            {
                await _permissionRecordRepository.InsertAsync(manageApollo);
                permissions.Add(manageApollo);
            }

            PermissionRecord operateApollo = _systemHelper.GetAccessPermission(CoreSystemHelper.AccessMode.Operate);
            permissionRecord = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == operateApollo.Name);
            if (permissionRecord == null || permissionRecord.Count() == 0)
            {
                await _permissionRecordRepository.InsertAsync(operateApollo);
                permissions.Add(operateApollo);
            }

            var customerRole = (await _customerService.GetAllCustomerRolesAsync()).Where(cr => cr.Name == "Administrators").FirstOrDefault();
            if (customerRole != null)
            {
                foreach (var permission in permissions)
                {
                    var mapping = await _permissionService.GetMappingByPermissionRecordIdAsync(permission.Id);
                    if (mapping != null && mapping.Count() == 0)
                    {
                        var prcrm = new PermissionRecordCustomerRoleMapping { CustomerRoleId = customerRole.Id, PermissionRecordId = permission.Id };
                        await _permissionService.InsertPermissionRecordCustomerRoleMappingAsync(prcrm);
                    }
                }

                await _cacheManager.ClearAsync();
            }
        }
        else
        {
            PermissionRecord manageApollo = _systemHelper.GetAccessPermission(CoreSystemHelper.AccessMode.Manage);
            var permissionRecords = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == manageApollo.Name);
            foreach (var record in permissionRecords)
                await _permissionRecordRepository.DeleteAsync(record);

            PermissionRecord operateApollo = _systemHelper.GetAccessPermission(CoreSystemHelper.AccessMode.Operate);
            permissionRecords = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == operateApollo.Name);
            foreach (var record in permissionRecords)
                await _permissionRecordRepository.DeleteAsync(record);
        }

    }

    public async Task InstallCommonAsync(bool install)
    {

        var productAttributes = new List<ProductAttribute>
        {
            // Group Products

            new ProductAttribute
            {
                Name = "Document Link"
            },
            new ProductAttribute
            {
                Name = "Calendar First Day"
            },
            new ProductAttribute
            {
                Name = "Document Link"
            },
            new ProductAttribute
            {
                Name = "Calendar Multiselect"
            },
            new ProductAttribute
            {
                Name = "Calendar Title"
            },
            new ProductAttribute
            {
                Name = "Booking Selected"
            },

            // Simple Products

            new ProductAttribute
            {
                Name = "Email List"
            },
            new ProductAttribute
            {
                Name = "Booking Start Date"
            },
            new ProductAttribute
            {
                Name = "Booking End Date"
            },
            new ProductAttribute
            {
                Name = "Booking Type"
            },
            new ProductAttribute
            {
                Name = "Appointment Date"
            },
            new ProductAttribute
            {
                Name = "Appointment Time"
            },
            new ProductAttribute
            {
                Name = "Appointment Type"
            },
            new ProductAttribute
            {
                Name = "Booking Date"
            },
            new ProductAttribute
            {
                Name = "Start Time"
            },
            new ProductAttribute
            {
                Name = "Finish Time"
            },
            new ProductAttribute
            {
                Name = "Duration"
            },
            new ProductAttribute
            {
                Name = "Number of Days"
            },
            new ProductAttribute
            {
                Name = "Baby Cot Required ?"
            },
            new ProductAttribute
            {
                Name = "Extra Single Bed and Linen Required ?"
            },
            new ProductAttribute
            {
                Name = "High Chair Required ?"
            },
            new ProductAttribute
            {
                Name = "Linen Required for Queen Bed ?"
            },
            new ProductAttribute
            {
                Name = "No. of Single Bed Linen ?"
            },
            new ProductAttribute
            {
                Name = "Single Room"
            },
            new ProductAttribute
            {
                Name = "Double Room"
            },
            new ProductAttribute
            {
                Name = "Family Room"
            },
            new ProductAttribute
            {
                Name = "Course Cuisine"
            },
            new ProductAttribute
            {
                Name = "Course Level"
            },
            new ProductAttribute
            {
                Name = "Boat Dive - Gear Size"
            },
            new ProductAttribute
            {
                Name = "Boat Dive - Gear Hire"
            },

        };

        List<string> doNotDisplayAttributes = new List<string>();

        doNotDisplayAttributes.Add("Booking Start Date");
        doNotDisplayAttributes.Add("Booking End Date");
        doNotDisplayAttributes.Add("Booking Date");
        doNotDisplayAttributes.Add("Start Time");
        doNotDisplayAttributes.Add("Finish Time");
        doNotDisplayAttributes.Add("Appointment Date");
        doNotDisplayAttributes.Add("Appointment Time");
        doNotDisplayAttributes.Add("Email List");
        doNotDisplayAttributes.Add("Number of Days");

        List<string> searchRoomAttributes = new List<string>();

        searchRoomAttributes.Add("Single Room");
        searchRoomAttributes.Add("Double Room");
        searchRoomAttributes.Add("Family Room");

        if (install)
        {
            foreach (var productAttribute in productAttributes)
            {
                var pAttributes = _productAttributeRepository.Table.FirstOrDefault(pa => pa.Name == productAttribute.Name);
                if (pAttributes == null)
                    await _productAttributeRepository.InsertAsync(productAttribute);
            }

            _apolloReservationSettings.ProductAttributeIds = AddAttributesToListListAsync(doNotDisplayAttributes, _apolloReservationSettings.ProductAttributeIds);
            await _settingService.SaveSettingAsync(_apolloReservationSettings, x => x.ProductAttributeIds);
            await _apolloCoreService.SetHiddenProductAttributeIds(_apolloReservationSettings.ProductAttributeIds);

            _apolloReservationSettings.RoomTypeIds = AddAttributesToListListAsync(searchRoomAttributes, _apolloReservationSettings.RoomTypeIds);
            await _settingService.SaveSettingAsync(_apolloReservationSettings, x => x.RoomTypeIds);

        }
        else
        {
            // Uninstall sample data for All Stores
            var productAttributeIds = RemoveAttributesFromListListAsync(doNotDisplayAttributes, _apolloReservationSettings.ProductAttributeIds);
            await _settingService.SaveSettingAsync(_apolloReservationSettings, x => x.ProductAttributeIds);
            await _apolloCoreService.SetHiddenProductAttributeIds(productAttributeIds);

            _apolloReservationSettings.RoomTypeIds = RemoveAttributesFromListListAsync(searchRoomAttributes, _apolloReservationSettings.RoomTypeIds);
            await _settingService.SaveSettingAsync(_apolloReservationSettings, x => x.RoomTypeIds);

            foreach (var productAttribute in productAttributes)
            {
                var pAttributes = _productAttributeRepository.Table.FirstOrDefault(pa => pa.Name == productAttribute.Name);
                if (pAttributes != null)
                    await _productAttributeRepository.DeleteAsync(pAttributes);
            }
        }
    }

    public virtual Task InstallApolloTasksAsync(bool install)
    {
        return Task.CompletedTask;
        // No tasks to install at this stage but method is here for future use
    }

    #endregion

    #region Accommodation Methods

    public async Task InstallAccommodationProductsAsync(bool install)
    {
        //default store
        var defaultStore = _storeRepository.Table.FirstOrDefault();
        if (defaultStore == null)
            throw new Exception("No default store could be loaded");

        //products
        var allProducts = new List<Product>();

        //related products
        var relatedProducts = new List<RelatedProduct>();

        //pictures
        var pictureService = EngineContext.Current.Resolve<IPictureService>();
        var sampleImagesPath = GetSamplesPath();

        var productTemplates = new List<ProductTemplate>
        {
            new ProductTemplate
            {
                Name = "Accommodation Calendar",
                ViewPath = "ProductTemplate.Accommodation",
                DisplayOrder = 200,
                IgnoredProductTypes = ""
            }
        };

        if (install)
            await _productTemplateRepository.InsertAsync(productTemplates);
        else
        {
            var template = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Accommodation");
            if (template != null)
                await _productTemplateRepository.DeleteAsync(template);
        }

        var eaGeneral = _emailAccountRepository.Table.FirstOrDefault();
        if (eaGeneral == null)
            throw new Exception("Default email account cannot be loaded");

        var messageTemplates = new List<MessageTemplate>
        {
            new MessageTemplate
            {
                Name = "OrderPlaced.CustomerNotification.Accommodation",
                Subject = "Accommodation Order receipt from %Store.Name%.",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Thanks for buying from <a href=\"%Store.URL%\">%Store.Name%</a>. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCompleted.CustomerNotification.Accommodation",
                Subject = "%Store.Name%. Your Accommodation order completed",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Your order has been completed. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCompleted.EmailListNotification.Accommodation",
                Subject = "%Store.Name%. Accommodation booking created",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Dear %Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}A booking has been created. Below is the summary of the details.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCancelled.CustomerNotification.Accommodation",
                Subject = "%Store.Name%. Your Accommodation order cancelled",
                Body = $"<p><a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />Hello %Order.CustomerFullName%,{Environment.NewLine}<br />Your order has been cancelled. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />Order Number: % Order.OrderNumber %{ Environment.NewLine}< br />   Order Details: <a href = \"%Order.OrderURLForCustomer%\" target=\"_blank\">% Order.OrderURLForCustomer %</ a >{ Environment.NewLine}< br />Date Ordered: % Order.CreatedOn %{ Environment.NewLine}< br />{ Environment.NewLine}< br /> % Order.Product(s) %{ Environment.NewLine}</p>",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCancelled.EmailListNotification.Accommodation",
                Subject = "%Store.Name%. Accommodation booking cancelled",
                Body = $"<p><a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />Dear %Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />This booking has been cancelled. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />Order Number: % Order.OrderNumber %{ Environment.NewLine}<br />   Order Details: <a href = \"%Order.OrderURLForCustomer%\" target=\"_blank\">% Order.OrderURLForCustomer %</a>{ Environment.NewLine}< br />{ Environment.NewLine}< br /> % Order.Product(s) %</ p>{ Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderReminder.CustomerNotification.Accommodation",
                Subject = "Accommodation Booking Reminder from %Store.Name%.",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Thanks for booking with <a href=\"%Store.URL%\">%Store.Name%</a>. This is a reminder for your Booking.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            }
        };

        if (install)
            await _messageTemplateRepository.InsertAsync(messageTemplates);
        else
        {
            var template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderPlaced.CustomerNotification.Accommodation");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCompleted.CustomerNotification.Accommodation");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCompleted.EmailListNotification.Accommodation");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCancelled.CustomerNotification.Accommodation");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCancelled.EmailListNotification.Accommodation");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderReminder.CustomerNotification.Accommodation");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
        }

        var taxCategories = new List<TaxCategory>
        {
            new TaxCategory
            {
                Name = "Accommodation",
                DisplayOrder = 100
            }
        };

        if (install)
            await _taxCategoryRepository.InsertAsync(taxCategories);
        else
        {
            foreach (var taxCategory in taxCategories)
            {
                var tCategory = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == taxCategory.Name);
                if (tCategory != null)
                    await _taxCategoryRepository.DeleteAsync(tCategory);
            }
        }

        var categoryTemplateInGridAndLines = _categoryTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "CategoryTemplate.ProductsInGridOrLines");
        if (categoryTemplateInGridAndLines == null)
            throw new Exception("Category template cannot be loaded");

        //categories
        var allCategories = new List<Category>();

        if (install)
        {
            var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Accommodations");
            if (category == null || category.Deleted)
            {
                if (category == null)
                {
                    category = new Category
                    {
                        Name = "Accommodations",
                        CategoryTemplateId = categoryTemplateInGridAndLines.Id,
                        AllowCustomersToSelectPageSize = false,
                        PageSize = 6,
                        PictureId = await InsertPictureAsync(sampleImagesPath + "category_accommodation.jpeg", "Accommodations"),
                        Published = true,
                        DisplayOrder = 1,
                        CreatedOnUtc = DateTime.UtcNow,
                        UpdatedOnUtc = DateTime.UtcNow,
                        ShowOnHomepage = true
                    };

                    await _categoryRepository.InsertAsync(category);
                }

                category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Accommodations");

                if (category != null)
                {
                    if (category.Deleted)
                    {
                        category.Deleted = false;
                        await _categoryRepository.UpdateAsync(category);
                    }

                    allCategories.Add(category);

                    await _urlRecordRepository.InsertAsync(new UrlRecord
                    {
                        EntityId = category.Id,
                        EntityName = typeof(Category).Name,
                        LanguageId = 0,
                        IsActive = true,
                        Slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true)
                    });
                }
            }

            category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "eBike Rentals");
            if (category == null || category.Deleted)
            {
                if (category == null)
                {
                    category = new Category
                    {
                        Name = "eBike Rentals",
                        CategoryTemplateId = categoryTemplateInGridAndLines.Id,
                        AllowCustomersToSelectPageSize = false,
                        PageSize = 6,
                        PictureId = (await InsertPictureAsync(sampleImagesPath + "category_eBikes.jpeg", "eBike Rentals")),
                        Published = true,
                        DisplayOrder = 1,
                        CreatedOnUtc = DateTime.UtcNow,
                        UpdatedOnUtc = DateTime.UtcNow,
                        ShowOnHomepage = true
                    };

                    await _categoryRepository.InsertAsync(category);
                }

                category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "eBike Rentals");

                if (category != null)
                {
                    if (category.Deleted)
                    {
                        category.Deleted = false;
                        await _categoryRepository.UpdateAsync(category);
                    }

                    allCategories.Add(category);

                    await _urlRecordRepository.InsertAsync(new UrlRecord
                    {
                        EntityId = category.Id,
                        EntityName = typeof(Category).Name,
                        LanguageId = 0,
                        IsActive = true,
                        Slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true)
                    });
                }
            }
        }
        else
        {
            var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Accommodations");
            if (category != null)
            {
                var slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true);
                var urlRecord = _urlRecordRepository.Table.FirstOrDefault(u => u.Slug == slug);
                if (urlRecord != null)
                    await _urlRecordRepository.DeleteAsync(urlRecord);

                await _categoryRepository.DeleteAsync(category);
            }

            category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "eBike Rentals");
            if (category != null)
            {
                var slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true);
                var urlRecord = _urlRecordRepository.Table.FirstOrDefault(u => u.Slug == slug);
                if (urlRecord != null)
                    await _urlRecordRepository.DeleteAsync(urlRecord);

                await _categoryRepository.DeleteAsync(category);
            }
        }

        //Accommodation
        await InstallAccommodationAsync(install, allProducts, sampleImagesPath, pictureService, relatedProducts);

        //Accommodation Rentals
        await InstallCalendarRentalsAsync(install, allProducts, sampleImagesPath, pictureService, relatedProducts);

        //search engine names
        foreach (var product in allProducts)
        {
            if (install)
            {
                await _urlRecordRepository.InsertAsync(new UrlRecord
                {
                    EntityId = product.Id,
                    EntityName = typeof(Product).Name,
                    LanguageId = 0,
                    IsActive = true,
                    Slug = await _urlRecordService.ValidateSeNameAsync(product, string.Empty, product.Name, true)
                });

                var pte = new ProductTypeExtension();

                pte.ProductId = product.Id;

                if (product.Name == "Template - Apollo Search Stays" || product.Name == "Single Room" || 
                    product.Name == "Double Room" || product.Name == "Family Room")
                    pte.ProductTypeId = CoreSystemHelper.SystemMode.AccommodationOption;
                else if (product.Name == "Giant Fastroad - Information")
                    pte.ProductTypeId = CoreSystemHelper.SystemMode.Information;
                else if (product.Name == "eBike Rental" || product.Name == "Momentum Transend" ||
                    product.Name == "Momentum Lafree" || product.Name == "Giant Fastroad")
                    pte.ProductTypeId = CoreSystemHelper.SystemMode.CalendarRental;
                else
                    pte.ProductTypeId = CoreSystemHelper.SystemMode.Calendar;

                pte.RecordTypeId = CoreSystemHelper.RecordType.Configuration;
                pte.AvailabilityEndDate = DateTime.Now;
                pte.AvailabilityStartDate = DateTime.Now;
                await _productTypeExtensionsService.InsertProductTypeExtension(pte);

            }
        }
    }

    protected async Task InstallAccommodationAsync(bool install, List<Product> allProducts, string sampleImagesPath,
        IPictureService pictureService, List<RelatedProduct> relatedProducts)
    {

        var date = DateTime.UtcNow;

        if (install)
        {

            #region Apollo Long Stay

            var productTemplateGroupedProduct = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Grouped");
            if (productTemplateGroupedProduct == null)
                throw new Exception("Grouped Product template could not be loaded");

            var productTemplateAccommodation = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Accommodation");
            if (productTemplateAccommodation == null)
                throw new Exception("Accommodation Calendar template could not be loaded");

            int taxCategory = 0;
            var tc = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == "Accommodation");
            if (tc != null)
                taxCategory = tc.Id;

            var productApolloLongStay = new Product
            {
                ProductType = ProductType.GroupedProduct,
                VisibleIndividually = true,
                Name = "Template - Apollo Hotel Longstay",
                Sku = "AC-AHLS",
                ShortDescription = "Apollo Hotel - a fun getaway for all your holidays",
                FullDescription = "<p>Apollo Hotel - a fun getaway for all your holidays</p>",
                ProductTemplateId = productTemplateGroupedProduct.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = 1,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
            };

            await _productRepository.InsertAsync(productApolloLongStay);

            await InsertProductPictureAsync(productApolloLongStay, sampleImagesPath, "coffs_harbour.jfif");
            await InsertProductPictureAsync(productApolloLongStay, sampleImagesPath, "big_banana.jfif");

            var category = _categoryRepository.Table.Where(p => p.Name == "Accommodations").FirstOrDefault();
            if (category != null && productApolloLongStay != null)
            {
                InsertInstallationData(new ProductCategory
                {
                    ProductId = productApolloLongStay.Id,
                    CategoryId = category.Id,
                    DisplayOrder = 1
                });
            }

            if (productApolloLongStay != null)
            {
                allProducts.Add(productApolloLongStay);

                await AddProductTagAsync(productApolloLongStay, "hotel");
                await AddProductTagAsync(productApolloLongStay, "holidays");
                await AddProductTagAsync(productApolloLongStay, "long stay");

                var productApolloLongStay_unit_1 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloLongStay.Id,
                    Name = "Unit 1",
                    Sku = "AC-AHLS-Unit-1",
                    ShortDescription = "2 Bedroom self-contained Holiday Unit",
                    FullDescription = "2 Bedroom self-contained Holiday Unit<br>(sleeps upto 5 people)</br>Queen Bed,2 Single Beds and 1 Fold Up Bed</br>Optional Second Fold Up Bed(comes with Linen)</br>Optional Cot and High Chair(Please select the options)",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 110M,
                    OldPrice = 140M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 1,
                };

                await _productRepository.InsertAsync(productApolloLongStay_unit_1);

                await InsertProductPictureAsync(productApolloLongStay_unit_1, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloLongStay_unit_1);

                #region ProductAttributes_unit_1

                var productApolloLongStay_unit_1_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });

                var productApolloLongStay_unit_1_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });

                var productApolloLongStay_unit_1_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_1_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_1_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                var productApolloLongStay_unit_1_BabyCotRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Baby Cot Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 4
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_1_BabyCotRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_1_HighChairRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "High Chair Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 5
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_1_HighChairRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_1_LinenRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Linen Required for Queen Bed ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 6
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_1_LinenRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_1_SingleBedLinen = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "No. of Single Bed Linen ?").Id,
                    AttributeControlType = AttributeControlType.DropdownList,
                    DisplayOrder = 7
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_1_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "0",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_1_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "1",
                        DisplayOrder = 2,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_1_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "2",
                        DisplayOrder = 3,
                    });

                var productApolloLongStay_unit_1_ExtraSinglBed = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Extra Single Bed and Linen Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 8

                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_1_ExtraSinglBed.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                        PriceAdjustment = 20
                    });

                #endregion

                var productApolloLongStay_unit_2 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloLongStay.Id,
                    Name = "Unit 2",
                    Sku = "AC-AHLS-Unit-2",
                    ShortDescription = "2 Bedroom self-contained Holiday Unit",
                    FullDescription = "2 Bedroom self-contained Holiday Unit<br>(sleeps upto 5 people)</br>Queen Bed,2 Single Beds and 1 Fold Up Bed</br>Optional Second Fold Up Bed(comes with Linen)</br>Optional Cot and High Chair(Please select the options)",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 130M,
                    OldPrice = 160M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 2,
                };

                await _productRepository.InsertAsync(productApolloLongStay_unit_2);

                await InsertProductPictureAsync(productApolloLongStay_unit_2, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloLongStay_unit_2);

                #region ProductAttributes_unit_2

                var productApolloLongStay_unit_2_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });

                var productApolloLongStay_unit_2_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });

                var productApolloLongStay_unit_2_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_2_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_2_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                var productApolloLongStay_unit_2_BabyCotRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Baby Cot Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 4
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_2_BabyCotRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_2_HighChairRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "High Chair Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 5
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_2_HighChairRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_2_LinenRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Linen Required for Queen Bed ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 6
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_2_LinenRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_2_SingleBedLinen = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "No. of Single Bed Linen ?").Id,
                    AttributeControlType = AttributeControlType.DropdownList,
                    DisplayOrder = 7
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_2_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "0",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_2_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "1",
                        DisplayOrder = 2,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_2_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "2",
                        DisplayOrder = 3,
                    });

                var productApolloLongStay_unit_2_ExtraSinglBed = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Extra Single Bed and Linen Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 8

                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_2_ExtraSinglBed.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                        PriceAdjustment = 20
                    });

                #endregion

                var productApolloLongStay_unit_3 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloLongStay.Id,
                    Name = "Unit 3",
                    Sku = "AC-AHLS-Unit-3",
                    ShortDescription = "2 Bedroom self-contained Holiday Unit",
                    FullDescription = "2 Bedroom self-contained Holiday Unit<br>(sleeps upto 5 people)</br>Queen Bed,2 Single Beds and 1 Fold Up Bed</br>Optional Second Fold Up Bed(comes with Linen)</br>Optional Cot and High Chair(Please select the options)",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 150M,
                    OldPrice = 180M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 3,
                };

                await _productRepository.InsertAsync(productApolloLongStay_unit_3);

                await InsertProductPictureAsync(productApolloLongStay_unit_3, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloLongStay_unit_3);

                #region ProductAttributes_unit_3

                var productApolloLongStay_unit_3_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });

                var productApolloLongStay_unit_3_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });

                var productApolloLongStay_unit_3_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_3_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_3_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                var productApolloLongStay_unit_3_BabyCotRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Baby Cot Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 4
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_3_BabyCotRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_3_HighChairRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "High Chair Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 5
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_3_HighChairRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_3_LinenRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Linen Required for Queen Bed ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 6
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_3_LinenRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_3_SingleBedLinen = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "No. of Single Bed Linen ?").Id,
                    AttributeControlType = AttributeControlType.DropdownList,
                    DisplayOrder = 7
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_3_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "0",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_3_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "1",
                        DisplayOrder = 2,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_3_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "2",
                        DisplayOrder = 3,
                    });

                var productApolloLongStay_unit_3_ExtraSinglBed = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Extra Single Bed and Linen Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 8

                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_3_ExtraSinglBed.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                        PriceAdjustment = 20
                    });

                #endregion

                var productApolloLongStay_unit_4 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloLongStay.Id,
                    Name = "Unit 4",
                    Sku = "AC-AHLS-Unit-4",
                    ShortDescription = "2 Bedroom self-contained Holiday Unit",
                    FullDescription = "2 Bedroom self-contained Holiday Unit<br>(sleeps upto 5 people)</br>Queen Bed,2 Single Beds and 1 Fold Up Bed</br>Optional Second Fold Up Bed(comes with Linen)</br>Optional Cot and High Chair(Please select the options)",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 170M,
                    OldPrice = 0,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 4,
                };

                await _productRepository.InsertAsync(productApolloLongStay_unit_4);

                await InsertProductPictureAsync(productApolloLongStay_unit_4, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloLongStay_unit_4);

                #region ProductAttributes_unit_4

                var productApolloLongStay_unit_4_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_4.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });

                var productApolloLongStay_unit_4_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_4.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });

                var productApolloLongStay_unit_4_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_4.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_4_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_4_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                var productApolloLongStay_unit_4_BabyCotRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_4.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Baby Cot Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 4
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_4_BabyCotRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_4_HighChairRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_4.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "High Chair Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 5
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_4_HighChairRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_4_LinenRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_4.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Linen Required for Queen Bed ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 6
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_4_LinenRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_4_SingleBedLinen = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_4.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "No. of Single Bed Linen ?").Id,
                    AttributeControlType = AttributeControlType.DropdownList,
                    DisplayOrder = 7
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_4_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "0",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_4_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "1",
                        DisplayOrder = 2,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_4_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "2",
                        DisplayOrder = 3,
                    });

                var productApolloLongStay_unit_4_ExtraSinglBed = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_4.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Extra Single Bed and Linen Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 8

                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_4_ExtraSinglBed.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                        PriceAdjustment = 20
                    });

                #endregion

                var productApolloLongStay_unit_5 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloLongStay.Id,
                    Name = "Unit 5",
                    Sku = "AC-AHLS-Unit-5",
                    ShortDescription = "2 Bedroom self-contained Holiday Unit",
                    FullDescription = "2 Bedroom self-contained Holiday Unit<br>(sleeps upto 5 people)</br>Queen Bed,2 Single Beds and 1 Fold Up Bed</br>Optional Second Fold Up Bed(comes with Linen)</br>Optional Cot and High Chair(Please select the options)",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 110M,
                    OldPrice = 120M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 5,
                };

                await _productRepository.InsertAsync(productApolloLongStay_unit_5);

                await InsertProductPictureAsync(productApolloLongStay_unit_5, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloLongStay_unit_5);

                #region ProductAttributes_unit_5

                var productApolloLongStay_unit_5_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_5.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });

                var productApolloLongStay_unit_5_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_5.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });

                var productApolloLongStay_unit_5_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_5.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_5_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_5_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                var productApolloLongStay_unit_5_BabyCotRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_5.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Baby Cot Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 4
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_5_BabyCotRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_5_HighChairRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_5.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "High Chair Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 5
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_5_HighChairRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_5_LinenRequired = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_5.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Linen Required for Queen Bed ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 6
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_5_LinenRequired.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                    });

                var productApolloLongStay_unit_5_SingleBedLinen = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_5.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "No. of Single Bed Linen ?").Id,
                    AttributeControlType = AttributeControlType.DropdownList,
                    DisplayOrder = 7
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_5_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "0",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_5_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "1",
                        DisplayOrder = 2,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_5_SingleBedLinen.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "2",
                        DisplayOrder = 3,
                    });

                var productApolloLongStay_unit_5_ExtraSinglBed = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloLongStay_unit_5.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Extra Single Bed and Linen Required ?").Id,
                    AttributeControlType = AttributeControlType.Checkboxes,
                    DisplayOrder = 8

                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloLongStay_unit_5_ExtraSinglBed.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Yes",
                        DisplayOrder = 1,
                        PriceAdjustment = 20
                    });

                #endregion

                date = GetNextWeekday(System.DayOfWeek.Saturday).Date;

                int basePrice = 100;
                for (int i = 0; i < 4; i++)
                {

                    await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloLongStay_unit_1.Id,
                                    date.AddDays(i * 7), date.AddDays(i * 7 + 7), ProductAvailabilityStatus.Available,
                                    basePrice + (i * 10), "Note Displayed to Customer", 1, 1, ProductAvailabilityColor.Green);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloLongStay_unit_2.Id,
                                    date.AddDays(i * 7), date.AddDays(i * 7 + 7), ProductAvailabilityStatus.Available,
                                    basePrice + (i * 20), "Note Displayed to Customer", 1, 1, ProductAvailabilityColor.Green);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloLongStay_unit_3.Id,
                                    date.AddDays(i * 7), date.AddDays(i * 7 + 7), ProductAvailabilityStatus.Available,
                                    basePrice + (i * 30), "Note Displayed to Customer", 1, 1, ProductAvailabilityColor.Green);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloLongStay_unit_4.Id,
                                    date.AddDays(i * 7), date.AddDays(i * 7 + 7), ProductAvailabilityStatus.Available,
                                    basePrice + (i * 40), "Note Displayed to Customer", 1, 1, ProductAvailabilityColor.Green);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloLongStay_unit_5.Id,
                                    date.AddDays(i * 7), date.AddDays(i * 7 + 7), ProductAvailabilityStatus.NotAvailable,
                                    basePrice + (i * 50), "Note Displayed to Customer", 1, 1, ProductAvailabilityColor.Green);
                    basePrice += 20;
                }
            }

            #endregion

            #region Apollo Short Stay

            var productApolloShortStay = new Product
            {
                ProductType = ProductType.GroupedProduct,
                VisibleIndividually = true,
                Name = "Template - Apollo Hotel Shortstay",
                Sku = "AC-AHSS",
                ShortDescription = "Apollo Hotel - a fun getaway for all your holidays",
                FullDescription = "<p>Apollo Hotel - a fun getaway for all your holidays</p>",
                ProductTemplateId = productTemplateGroupedProduct.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = _maximumNumberOfNights,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
            };

            await _productRepository.InsertAsync(productApolloShortStay);
            category = _categoryRepository.Table.Where(p => p.Name == "Accommodations").FirstOrDefault();
            if (category != null && productApolloShortStay != null)
            {
                InsertInstallationData(new ProductCategory
                {
                    ProductId = productApolloShortStay.Id,
                    CategoryId = category.Id,
                    DisplayOrder = 1
                });
            }

            if (productApolloShortStay != null)
            {
                await InsertProductPictureAsync(productApolloShortStay, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloShortStay);

                await AddProductTagAsync(productApolloShortStay, "hotel");
                await AddProductTagAsync(productApolloShortStay, "holidays");
                await AddProductTagAsync(productApolloShortStay, "short stay");

                var productApolloShortStay_unit_1 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloShortStay.Id,
                    Name = "Room 1",
                    Sku = "AC-AHSS-Room-1",
                    ShortDescription = "1 self-contained Holiday Room in Share House",
                    FullDescription = "1 self-contained Holiday Room in Share House",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 0,
                    OldPrice = 22M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 1,
                };

                await _productRepository.InsertAsync(productApolloShortStay_unit_1);

                await InsertProductPictureAsync(productApolloShortStay_unit_1, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloShortStay_unit_1);

                var productApolloShortStay_unit_1_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloShortStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });
                var productApolloShortStay_unit_1_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloShortStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });
                var productApolloShortStay_unit_1_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloShortStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloShortStay_unit_1_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloShortStay_unit_1_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                var productApolloShortStay_unit_2 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloShortStay.Id,
                    Name = "Room 2",
                    Sku = "AC-AHSS-Room-2",
                    ShortDescription = "1 self-contained Holiday Room in Share House",
                    FullDescription = "1 self-contained Holiday Room in Share House",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 0,
                    OldPrice = 24M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 2,
                };
                await _productRepository.InsertAsync(productApolloShortStay_unit_2);
                await InsertProductPictureAsync(productApolloShortStay_unit_2, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloShortStay_unit_2);

                var productApolloShortStay_unit_2_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloShortStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });
                var productApolloShortStay_unit_2_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloShortStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });
                var productApolloShortStay_unit_2_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloShortStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloShortStay_unit_2_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloShortStay_unit_2_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                var productApolloShortStay_unit_3 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloShortStay.Id,
                    Name = "Room 3",
                    Sku = "AC-AHSS-Room-3",
                    ShortDescription = "1 self-contained Holiday Room in Share House",
                    FullDescription = "1 self-contained Holiday Room in Share House",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 0,
                    OldPrice = 50M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 3,
                };
                await _productRepository.InsertAsync(productApolloShortStay_unit_3);
                await InsertProductPictureAsync(productApolloShortStay_unit_3, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloShortStay_unit_3);

                var productApolloShortStay_unit_3_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloShortStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });
                var productApolloShortStay_unit_3_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloShortStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });
                var productApolloShortStay_unit_3_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloShortStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });

                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloShortStay_unit_3_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloShortStay_unit_3_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                date = GetNextWeekday(System.DayOfWeek.Monday).Date;

                for (int i = 0; i < _maximumNumberOfNights; i++)
                {
                    await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloShortStay_unit_1.Id,
                                    date.AddDays(i), date.AddDays(i + 1), ProductAvailabilityStatus.Available,
                                    20, "Note Displayed to Customer", 5, 5, ProductAvailabilityColor.Green);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloShortStay_unit_2.Id,
                                    date.AddDays(i), date.AddDays(i + 1), ProductAvailabilityStatus.Available,
                                    22, "Note Displayed to Customer", 5, 5, ProductAvailabilityColor.Green);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloShortStay_unit_3.Id,
                                    date.AddDays(i), date.AddDays(i + 1), ProductAvailabilityStatus.Available,
                                    20 + i, "Note Displayed to Customer", 5, 5, ProductAvailabilityColor.Green);
                }
            }

            #endregion

            #region Apollo Search

            var productApolloSearchStay = new Product
            {
                ProductType = ProductType.GroupedProduct,
                VisibleIndividually = true,
                Name = "Template - Apollo Search Stays",
                Sku = "AC-AHSST",
                ShortDescription = "Apollo Hotel - a fun getaway for all your holidays",
                FullDescription = "<p>Apollo Hotel - a fun getaway for all your holidays</p>",
                ProductTemplateId = productTemplateGroupedProduct.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = _maximumNumberOfNights,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
            };
            await _productRepository.InsertAsync(productApolloSearchStay);
            category = _categoryRepository.Table.Where(p => p.Name == "Accommodations").FirstOrDefault();
            if (category != null && productApolloSearchStay != null)
            {
                InsertInstallationData(new ProductCategory
                {
                    ProductId = productApolloSearchStay.Id,
                    CategoryId = category.Id,
                    DisplayOrder = 1
                });
            }

            if (productApolloSearchStay != null)
            {
                await InsertProductPictureAsync(productApolloSearchStay, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloSearchStay);

                await AddProductTagAsync(productApolloSearchStay, "hotel");
                await AddProductTagAsync(productApolloSearchStay, "holidays");
                await AddProductTagAsync(productApolloSearchStay, "search stay");

                var productApolloSearchStay_unit_1 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloSearchStay.Id,
                    Name = "Single Room",
                    Sku = "AC-AHSS-SR1",
                    ShortDescription = "1 self-contained Holiday Room in Share House",
                    FullDescription = "1 self-contained Holiday Room in Share House",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 0,
                    OldPrice = 22M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 1,
                };

                await _productRepository.InsertAsync(productApolloSearchStay_unit_1);

                await InsertProductPictureAsync(productApolloSearchStay_unit_1, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloSearchStay_unit_1);

                var productApolloSearchStay_unit_1_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloSearchStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });
                var productApolloSearchStay_unit_1_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloSearchStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });
                var productApolloSearchStay_unit_1_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloSearchStay_unit_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloSearchStay_unit_1_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloSearchStay_unit_1_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                var productApolloSearchStay_unit_2 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloSearchStay.Id,
                    Name = "Double Room",
                    Sku = "AC-AHSS-DR2",
                    ShortDescription = "1 self-contained Holiday Room in Share House",
                    FullDescription = "1 self-contained Holiday Room in Share House",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 0,
                    OldPrice = 24M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 2,
                };
                await _productRepository.InsertAsync(productApolloSearchStay_unit_2);
                await InsertProductPictureAsync(productApolloSearchStay_unit_2, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloSearchStay_unit_2);

                var productApolloSearchStay_unit_2_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloSearchStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });
                var productApolloSearchStay_unit_2_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloSearchStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });
                var productApolloSearchStay_unit_2_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloSearchStay_unit_2.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });
                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloSearchStay_unit_2_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloSearchStay_unit_2_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                var productApolloSearchStay_unit_3 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloSearchStay.Id,
                    Name = "Family Room",
                    Sku = "AC-AHSS-FR3",
                    ShortDescription = "1 self-contained Holiday Room in Share House",
                    FullDescription = "1 self-contained Holiday Room in Share House",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 0,
                    OldPrice = 50M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 3,
                };
                await _productRepository.InsertAsync(productApolloSearchStay_unit_3);
                await InsertProductPictureAsync(productApolloSearchStay_unit_3, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloSearchStay_unit_3);

                var productApolloSearchStay_unit_3_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloSearchStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking Start Date",
                    DisplayOrder = 1,
                    IsRequired = true
                });
                var productApolloSearchStay_unit_3_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloSearchStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                    AttributeControlType = AttributeControlType.Datepicker,
                    TextPrompt = "Please enter the Booking End Date",
                    DisplayOrder = 2,
                    IsRequired = true
                });
                var productApolloSearchStay_unit_3_BookingType = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloSearchStay_unit_3.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Type").Id,
                    AttributeControlType = AttributeControlType.RadioList,
                    TextPrompt = "Select the Booking Type",
                    DisplayOrder = 3,
                    IsRequired = true
                });

                InsertInstallationData(
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloSearchStay_unit_3_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Member",
                        DisplayOrder = 1,
                    },
                    new ProductAttributeValue
                    {
                        ProductAttributeMappingId = productApolloSearchStay_unit_3_BookingType.Id,
                        AttributeValueType = AttributeValueType.Simple,
                        Name = "Non Member",
                        DisplayOrder = 2,
                        PriceAdjustment = 5,
                    });

                date = GetNextWeekday(System.DayOfWeek.Monday).Date;

                for (int i = 0; i < _maximumNumberOfNights; i++)
                {

                    var pAttribute = _productAttributeRepository.Table.FirstOrDefault(pa => pa.Name == "Single Room");
                    if (pAttribute != null)
                    {
                        await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloSearchStay_unit_1.Id,
                                        date.AddDays(i), date.AddDays(i + 1), ProductAvailabilityStatus.Available,
                                        20, "Note Displayed to Customer", 3, 3, ProductAvailabilityColor.Green, "", "", pAttribute.Id);
                    }

                    pAttribute = _productAttributeRepository.Table.FirstOrDefault(pa => pa.Name == "Double Room");
                    if (pAttribute != null)
                    {
                        await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloSearchStay_unit_2.Id,
                                    date.AddDays(i), date.AddDays(i + 1), ProductAvailabilityStatus.Available,
                                    22, "Note Displayed to Customer", 3, 3, ProductAvailabilityColor.Green, "", "", pAttribute.Id);
                    }

                    pAttribute = _productAttributeRepository.Table.FirstOrDefault(pa => pa.Name == "Family Room");
                    if (pAttribute != null)
                    {
                        await _productAvailabilityService.InsertProductAvailabilityAsync(productApolloSearchStay_unit_3.Id,
                                    date.AddDays(i), date.AddDays(i + 1), ProductAvailabilityStatus.Available,
                                    20 + i, "Note Displayed to Customer", 3, 3, ProductAvailabilityColor.Green, "", "", pAttribute.Id);
                    }
                }
            }

            #endregion

        }
        else
        {
            await DeleteProductTagAsync("hotel");
            await DeleteProductTagAsync("holidays");
            await DeleteProductTagAsync("long stay");
            await DeleteProductTagAsync("short stay");
            await DeleteProductTagAsync("search stay");

            var product = _productRepository.Table.Where(p => p.Name == "Unit 1");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Unit 2");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Unit 3");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Unit 4");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Unit 5");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Template - Apollo Hotel Longstay");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Room 1");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Room 2");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Room 3");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Template - Apollo Hotel Shortstay");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Single Room");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Double Room");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Family Room");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Template - Apollo Search Stays");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }
        }


    }

    protected async Task InstallCalendarRentalsAsync(bool install, List<Product> allProducts, string sampleImagesPath,
        IPictureService pictureService, List<RelatedProduct> relatedProducts)
    {

        if (install)
        {

            var productTemplateGroupedProduct = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Grouped");
            if (productTemplateGroupedProduct == null)
                throw new Exception("Grouped Product template could not be loaded");

            var productTemplateAccommodation = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Accommodation");
            if (productTemplateAccommodation == null)
                throw new Exception("Accommodation Calendar template could not be loaded");

            int taxCategory = 0;
            var tc = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == "Rentals");
            if (tc != null)
                taxCategory = tc.Id;

            var productEBike = new Product
            {
                ProductType = ProductType.GroupedProduct,
                VisibleIndividually = true,
                Name = "eBike Rental",
                Sku = "AC-HEB",
                ShortDescription = "eBike are fun on your Holiday",
                FullDescription = "<p>eBike are fun on your Holiday</p>",
                ProductTemplateId = productTemplateGroupedProduct.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = 14,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
            };

            await _productRepository.InsertAsync(productEBike);

            var category = _categoryRepository.Table.Where(p => p.Name == "eBike Rentals").FirstOrDefault();
            if (category != null && productEBike != null)
            {
                InsertInstallationData(new ProductCategory
                {
                    ProductId = productEBike.Id,
                    CategoryId = category.Id,
                    DisplayOrder = 1
                });
            }

            if (productEBike != null)
            {
                await InsertProductPictureAsync(productEBike, sampleImagesPath, "product_eBikes.jpeg");

                var productEBike_CalendarTitle = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productEBike.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Calendar Title").Id,
                    AttributeControlType = AttributeControlType.TextBox,
                    TextPrompt = "Please enter the Calendar Display Format (e.g. Name,Space,Price,Space,Remaining",
                    DefaultValue = "Name",
                    DisplayOrder = 1,
                    IsRequired = true
                });

                var productEBike_CalendarMultiselect = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productEBike.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Calendar Multiselect").Id,
                    AttributeControlType = AttributeControlType.TextBox,
                    TextPrompt = "Please enter True to multiselect product variants",
                    DefaultValue = "True",
                    DisplayOrder = 2,
                    IsRequired = true
                });

                allProducts.Add(productEBike);

                await AddProductTagAsync(productEBike, "eBikes");

                var productEBike_1 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = true,
                    ParentGroupedProductId = productEBike.Id,
                    Name = "Momentum Transend",
                    Sku = "AC-HEB-1",
                    ShortDescription = "Rent a 2021 Momentum Transend E+ GTS Black M 27.5\" Wheel",
                    FullDescription = "<br /><p><strong>Key Features</strong></p><ul><li>Frame&nbsp;:&nbsp;ALUXX grade aluminium</li><li>Fork&nbsp;:&nbsp;ALUXX grade aluminium</li><li>Shifters&nbsp;:&nbsp;Shimano Nexus 7 RevoShifter. 7sp</li><li>Crankset&nbsp;:&nbsp;Alloy, 42T</li><li>Frame Size: S&nbsp; Rider Height: 5’3” to 5’8” Standover Height: 28.3\" (72 cm)</li><li>Frame Size: M Rider Height: 5’7” to 5’11” Standover Height: 29.9\" (76 cm)</li><li>Frame Size: L&nbsp; Rider Height: 5’10” to 6’4” Standover Height: 31.9\" (81 cm)</li><li>Giant SyncDrive Life Smart assist technology with 250W mid-frame motor.</li><li>Giant EnergyPak 500 with 6 AMP charger.</li><li>6 levels of support: Eco, Eco+, Normal, Sport, Sport+ and Auto assist mode.</li><li>Distance: 20-120 km depending on riding mode and terrain</li><li>Fully charges in less than 3 hours.</li><li>Maximum assisted speed: 25kmph.</li><li>ALUXX aluminium frameset with double diamond design.</li><li>Shimano Nexus 7-speed internal gear hub and twist shift.</li><li>Hydraulic disc brakes for safe braking.</li><li>27.5x2.35” tyres for smooth, confident handling on variable surfaces.</li><li>Giant E-bike app offers fitness and navigation functions and allows you to tune the power setting.</li></ul>",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 0,
                    OldPrice = 0M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = 14,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 1
                };

                if (productEBike_1 != null)
                {

                    await _productRepository.InsertAsync(productEBike_1);

                    category = _categoryRepository.Table.Where(p => p.Name == "eBike Rentals").FirstOrDefault();
                    if (category != null && productEBike_1 != null)
                    {
                        InsertInstallationData(new ProductCategory
                        {
                            ProductId = productEBike_1.Id,
                            CategoryId = category.Id,
                            DisplayOrder = 2
                        });
                    }

                    if (productEBike_1 != null)
                    {
                        await InsertProductPictureAsync(productEBike_1, sampleImagesPath, "product_eBike1.jpeg");

                        allProducts.Add(productEBike_1);

                        var productEBike_1_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                        {
                            ProductId = productEBike_1.Id,
                            ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                            AttributeControlType = AttributeControlType.Datepicker,
                            TextPrompt = "Please enter the Booking Start Date",
                            DisplayOrder = 1,
                            IsRequired = true
                        });

                        var productEBike_1_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                        {
                            ProductId = productEBike_1.Id,
                            ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                            AttributeControlType = AttributeControlType.Datepicker,
                            TextPrompt = "Please enter the Booking End Date",
                            DisplayOrder = 2,
                            IsRequired = true
                        });

                        var productEBike_1_NumberOfDays = InsertInstallationData(new ProductAttributeMapping
                        {
                            ProductId = productEBike_1.Id,
                            ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Number of Days").Id,
                            AttributeControlType = AttributeControlType.DropdownList,
                            TextPrompt = "Select the number of days for the Hire",
                            DisplayOrder = 3,
                            IsRequired = true
                        });

                        InsertInstallationData(
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "1 Day",
                                DisplayOrder = 1,
                                PriceAdjustment = 50,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "2 Days",
                                DisplayOrder = 2,
                                PriceAdjustment = 70,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "3 Days",
                                DisplayOrder = 3,
                                PriceAdjustment = 90,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "4 Days",
                                DisplayOrder = 4,
                                PriceAdjustment = 110,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "5 Days",
                                DisplayOrder = 5,
                                PriceAdjustment = 130,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "6 Days",
                                DisplayOrder = 6,
                                PriceAdjustment = 140,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "7 Days",
                                DisplayOrder = 7,
                                PriceAdjustment = 150,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "8 Days",
                                DisplayOrder = 8,
                                PriceAdjustment = 160,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "9 Days",
                                DisplayOrder = 9,
                                PriceAdjustment = 170,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "10 Days",
                                DisplayOrder = 10,
                                PriceAdjustment = 180,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "11 Days",
                                DisplayOrder = 11,
                                PriceAdjustment = 190,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "12 Days",
                                DisplayOrder = 12,
                                PriceAdjustment = 200,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "13 Day",
                                DisplayOrder = 13,
                                PriceAdjustment = 210,
                            },
                            new ProductAttributeValue
                            {
                                ProductAttributeMappingId = productEBike_1_NumberOfDays.Id,
                                AttributeValueType = AttributeValueType.Simple,
                                Name = "14 Days",
                                DisplayOrder = 14,
                                PriceAdjustment = 220,
                            }
                        );
                    }
                }

                var productEBike_2 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = true,
                    ParentGroupedProductId = productEBike.Id,
                    Name = "Momentum Lafree",
                    Sku = "AC-HEB-2",
                    ShortDescription = "Rent a Momentum Lafree E+ 2022 Anthracite M 26\" Wheel",
                    FullDescription = "<br /><p><strong>Key Features</strong></p><ul><li>Size Medium:</li><li>Rider Height: 170 cm to 180 cm</li><li>Standover Height: 72 cm</li><li>Colour: Anthracite</li><li>Motor: SyncDrive Life, 60Nm, powered by Yamaha</li><li>Battery: Giant EnergyPak 400, 36V Rechargeable Lithium-Ion</li><li>Controls: Giant RideControl One</li><li>Display: Giant RideControl One</li><li>Frame:&nbsp;ALUXX grade aluminium</li><li>Fork: ALUXX grade aluminium</li><li>Handlebar: Alloy</li><li>Stem: Alloy, adjustable angle</li><li>Seatpost: Alloy, 30.9mm</li><li>Saddle: Giant Comfort</li><li>Pedals: Platform</li><li>Shifters: Shimano SL-M315, 8 speed</li></ul>",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 0,
                    OldPrice = 0M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = 14,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 2,
                };

                await _productRepository.InsertAsync(productEBike_2);

                category = _categoryRepository.Table.Where(p => p.Name == "eBike Rentals").FirstOrDefault();
                if (category != null && productEBike_2 != null)
                {
                    InsertInstallationData(new ProductCategory
                    {
                        ProductId = productEBike_2.Id,
                        CategoryId = category.Id,
                        DisplayOrder = 3
                    });
                }

                if (productEBike_2 != null)
                {
                    await InsertProductPictureAsync(productEBike_2, sampleImagesPath, "product_eBike2.jpeg");

                    allProducts.Add(productEBike_2);

                    var productEBike_2_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                    {
                        ProductId = productEBike_2.Id,
                        ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                        AttributeControlType = AttributeControlType.Datepicker,
                        TextPrompt = "Please enter the Booking Start Date",
                        DisplayOrder = 1,
                        IsRequired = true
                    });

                    var productEBike_2_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                    {
                        ProductId = productEBike_2.Id,
                        ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                        AttributeControlType = AttributeControlType.Datepicker,
                        TextPrompt = "Please enter the Booking End Date",
                        DisplayOrder = 2,
                        IsRequired = true
                    });

                    var productEBike_2_NumberOfDays = InsertInstallationData(new ProductAttributeMapping
                    {
                        ProductId = productEBike_2.Id,
                        ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Number of Days").Id,
                        AttributeControlType = AttributeControlType.DropdownList,
                        TextPrompt = "Select the number of days for the Hire",
                        DisplayOrder = 3,
                        IsRequired = true
                    });

                    InsertInstallationData(
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "1 Day",
                            DisplayOrder = 1,
                            PriceAdjustment = 50,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "2 Days",
                            DisplayOrder = 2,
                            PriceAdjustment = 60,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "3 Days",
                            DisplayOrder = 3,
                            PriceAdjustment = 70,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "4 Days",
                            DisplayOrder = 4,
                            PriceAdjustment = 80,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "5 Days",
                            DisplayOrder = 5,
                            PriceAdjustment = 90,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "6 Days",
                            DisplayOrder = 6,
                            PriceAdjustment = 100,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "7 Days",
                            DisplayOrder = 7,
                            PriceAdjustment = 110,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "8 Days",
                            DisplayOrder = 8,
                            PriceAdjustment = 115,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "9 Days",
                            DisplayOrder = 9,
                            PriceAdjustment = 120,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "10 Days",
                            DisplayOrder = 10,
                            PriceAdjustment = 125,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "11 Days",
                            DisplayOrder = 11,
                            PriceAdjustment = 130,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "12 Days",
                            DisplayOrder = 12,
                            PriceAdjustment = 135,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "13 Day",
                            DisplayOrder = 13,
                            PriceAdjustment = 140,
                        },
                        new ProductAttributeValue
                        {
                            ProductAttributeMappingId = productEBike_2_NumberOfDays.Id,
                            AttributeValueType = AttributeValueType.Simple,
                            Name = "14 Days",
                            DisplayOrder = 14,
                            PriceAdjustment = 145,
                        }
                    );
                }

                var productEBike_3 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = true,
                    ParentGroupedProductId = productEBike.Id,
                    Name = "Giant Fastroad",
                    Sku = "AC-HEB-3",
                    ShortDescription = "Rent a 2021 Giant Fastroad E+EXP Black ML Men 27.5\" Wheel",
                    FullDescription = "<br /><p>The SyncDrive Pro motor deLivers smooth and powerful acceleration, and the durable aluminum frame is fully equipped with a rack, fenders and kickstand.</p><p><strong>Integrated battery</strong><br />The new EnergyPak Smart Compact 500 battery deLivers long-range power and is smoothly integrated into the frame for sleek design.</p><p><strong>Extra range</strong><br />Option to carry an EnergyPak Plus range extender, which provides 250Wh of additional power.</p><p><strong>Key Features</strong></p><ul><li>Frame: ALUXX grade Aluminium</li><li>Fork: ALUXX grade Aluminium, 12x100 thru-axle</li><li>Handlebar: Giant Connect XC Riser 31.8mm</li><li>Grips: Giant Contact Ergo</li><li>Stem: Giant Contact</li><li>Seatpost: Giant D-Fuse, alloy, 14mm offset</li><li>Saddle: Giant Sport</li><li>Pedals: Platform</li><li>Shifters: Shimano Tiagra</li><li>Brakes: Shimano BR-MT200, hydraulic disc, [F]180mm, [R]160mm</li><li>Brake: LeversShimano BL-MT201</li><li>Cassette: Shimano HG-50, 11-36, 10-speed</li><li>Crankset: Forged Alloy minimal Q-factor, 42T XS:165mm, S:165mm, M:170mm, M/L: 170mm, L:170mm, XL:170mm</li><li>Rims: Giant eX-2, Tubeless Ready</li><li>Hubs: Giant Performance Tracker Road, Sealed Bearing</li><li>Tires: Kenda Kwick Seven.5, 27.5x2.40&quot;</li></ul>",
                    ProductTemplateId = productTemplateAccommodation.Id,
                    AllowCustomerReviews = false,
                    Price = 0,
                    OldPrice = 0M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = 28,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 3
                };

                await _productRepository.InsertAsync(productEBike_3);

                category = _categoryRepository.Table.Where(p => p.Name == "eBike Rentals").FirstOrDefault();
                if (category != null && productEBike_3 != null)
                {
                    InsertInstallationData(new ProductCategory
                    {
                        ProductId = productEBike_3.Id,
                        CategoryId = category.Id,
                        DisplayOrder = 3
                    });
                }

                if (productEBike_3 != null)
                {
                    await InsertProductPictureAsync(productEBike_3, sampleImagesPath, "product_eBike3.jpeg");

                    allProducts.Add(productEBike_3);

                    var productEBike_3_BookingStartDate = InsertInstallationData(new ProductAttributeMapping
                    {
                        ProductId = productEBike_3.Id,
                        ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Start Date").Id,
                        AttributeControlType = AttributeControlType.Datepicker,
                        TextPrompt = "Please enter the Booking Start Date",
                        DisplayOrder = 1,
                        IsRequired = true
                    });

                    var productEBike_3_BookingEndDate = InsertInstallationData(new ProductAttributeMapping
                    {
                        ProductId = productEBike_3.Id,
                        ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking End Date").Id,
                        AttributeControlType = AttributeControlType.Datepicker,
                        TextPrompt = "Please enter the Booking End Date",
                        DisplayOrder = 2,
                        IsRequired = true
                    });

                    var date = GetNextWeekday(System.DayOfWeek.Monday).Date;

                    for (int i = 0; i < _maximumNumberOfNights; i++)
                    {
                        var startDate = date;
                        var endDate = startDate.AddDays(1);

                        // With this null check to avoid CS8604:
                        if (productEBike_1 != null)
                        {
                            await _productAvailabilityService.InsertProductAvailabilityAsync(productEBike_1.Id,
                                            startDate, endDate, ProductAvailabilityStatus.Available,
                                            0, "Note Displayed to Customer", 1, 1, ProductAvailabilityColor.Green);
                        }

                        if (productEBike_2 != null)
                        {
                            await _productAvailabilityService.InsertProductAvailabilityAsync(productEBike_2.Id,
                                        startDate, endDate, ProductAvailabilityStatus.Available,
                                        0, "Note Displayed to Customer", 1, 1, ProductAvailabilityColor.Green);
                        }

                        if (productEBike_3 != null)
                        {
                            await _productAvailabilityService.InsertProductAvailabilityAsync(productEBike_3.Id,
                                        startDate, endDate, ProductAvailabilityStatus.Available,
                                        60, "Note Displayed to Customer", 1, 1, ProductAvailabilityColor.Green);
                        }

                        date = date.AddDays(1);
                    }

                    var productTemplateRental = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Simple");
                    if (productTemplateRental == null)
                        throw new Exception("Simple Product template could not be loaded");

                    var productEBike_3I = new Product
                    {
                        ProductType = ProductType.SimpleProduct,
                        VisibleIndividually = true,
                        ParentGroupedProductId = 0,
                        Name = "Giant Fastroad - Information",
                        Sku = "AC-HEB-3I",
                        ShortDescription = "Rent a 2021 Giant Fastroad E+EXP Black ML Men 27.5\" Wheel",
                        FullDescription = "<br /><p>The SyncDrive Pro motor deLivers smooth and powerful acceleration, and the durable aluminum frame is fully equipped with a rack, fenders and kickstand.</p><p><strong>Integrated battery</strong><br />The new EnergyPak Smart Compact 500 battery deLivers long-range power and is smoothly integrated into the frame for sleek design.</p><p><strong>Extra range</strong><br />Option to carry an EnergyPak Plus range extender, which provides 250Wh of additional power.</p><p><strong>Key Features</strong></p><ul><li>Frame: ALUXX grade Aluminium</li><li>Fork: ALUXX grade Aluminium, 12x100 thru-axle</li><li>Handlebar: Giant Connect XC Riser 31.8mm</li><li>Grips: Giant Contact Ergo</li><li>Stem: Giant Contact</li><li>Seatpost: Giant D-Fuse, alloy, 14mm offset</li><li>Saddle: Giant Sport</li><li>Pedals: Platform</li><li>Shifters: Shimano Tiagra</li><li>Brakes: Shimano BR-MT200, hydraulic disc, [F]180mm, [R]160mm</li><li>Brake: LeversShimano BL-MT201</li><li>Cassette: Shimano HG-50, 11-36, 10-speed</li><li>Crankset: Forged Alloy minimal Q-factor, 42T XS:165mm, S:165mm, M:170mm, M/L: 170mm, L:170mm, XL:170mm</li><li>Rims: Giant eX-2, Tubeless Ready</li><li>Hubs: Giant Performance Tracker Road, Sealed Bearing</li><li>Tires: Kenda Kwick Seven.5, 27.5x2.40&quot;</li></ul>",
                        ProductTemplateId = productTemplateRental.Id,
                        AllowCustomerReviews = false,
                        Price = 60,
                        OldPrice = 0M,
                        IsShipEnabled = false,
                        IsFreeShipping = false,
                        Weight = 1,
                        Length = 1,
                        Width = 1,
                        Height = 1,
                        TaxCategoryId = taxCategory,
                        ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                        StockQuantity = 1,
                        NotifyAdminForQuantityBelow = 1,
                        AllowBackInStockSubscriptions = false,
                        DisplayStockAvailability = false,
                        LowStockActivity = LowStockActivity.DisableBuyButton,
                        BackorderMode = BackorderMode.NoBackorders,
                        OrderMinimumQuantity = 1,
                        OrderMaximumQuantity = 1,
                        Published = true,
                        CreatedOnUtc = DateTime.UtcNow,
                        UpdatedOnUtc = DateTime.UtcNow,
                        DisplayOrder = 1,
                        IsRental = true,
                        RentalPricePeriodId = 0,
                        RentalPriceLength = 1,
                        DisableBuyButton = true,
                        RequiredProductIds = productEBike_3 != null ? productEBike_3.Id.ToString() : string.Empty
                    };

                    await _productRepository.InsertAsync(productEBike_3I);

                    category = _categoryRepository.Table.Where(p => p.Name == "eBike Rentals").FirstOrDefault();
                    if (category != null && productEBike_3I != null)
                    {
                        InsertInstallationData(new ProductCategory
                        {
                            ProductId = productEBike_3I.Id,
                            CategoryId = category.Id,
                            DisplayOrder = 2
                        });
                    }

                    await InsertProductPictureAsync(productEBike_3I, sampleImagesPath, "product_eBike3.jpeg");

                    if (productEBike_3I != null)
                        allProducts.Add(productEBike_3I);
                }
            }
        }
        else
        {

            await DeleteProductTagAsync("eBikes");

            var product = _productRepository.Table.Where(p => p.Name == "Giant Fastroad - Information");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Giant Fastroad");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Momentum Transend");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Momentum Lafree");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "eBike Rental");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }
        }
    }

    #endregion

    #region Booking Methods

    public async Task InstallBookingProductsAsync(bool install)
    {

        var productTemplates = new List<ProductTemplate>
        {
            new ProductTemplate
            {
                Name = "Booking Calendar",
                ViewPath = "ProductTemplate.Booking",
                DisplayOrder = 300,
                IgnoredProductTypes = ""
            }
        };

        if (install)
            await _productTemplateRepository.InsertAsync(productTemplates);
        else
        {
            var template = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Booking");
            if (template != null)
                await _productTemplateRepository.DeleteAsync(template);
        }

        var eaGeneral = _emailAccountRepository.Table.FirstOrDefault();
        if (eaGeneral == null)
            throw new Exception("Default email account cannot be loaded");

        var messageTemplates = new List<MessageTemplate>
        {
            new MessageTemplate
            {
                Name = "OrderPlaced.CustomerNotification.Booking",
                Subject = "Booking Order receipt from %Store.Name%.",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Thanks for buying from <a href=\"%Store.URL%\">%Store.Name%</a>. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCompleted.CustomerNotification.Booking",
                Subject = "%Store.Name%. Your Booking order completed",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Your order has been completed. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCompleted.EmailListNotification.Booking",
                Subject = "%Store.Name%. Booking created",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Dear %Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}A booking has been created. Below is the summary of the details.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCancelled.CustomerNotification.Booking",
                Subject = "%Store.Name%. Your Booking order cancelled",
                Body = $"<p><a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />Hello %Order.CustomerFullName%,{Environment.NewLine}<br />Your order has been cancelled. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />Order Number: % Order.OrderNumber %{ Environment.NewLine}< br />   Order Details: <a href = \"%Order.OrderURLForCustomer%\" target=\"_blank\">% Order.OrderURLForCustomer %</ a >{ Environment.NewLine}< br />Date Ordered: % Order.CreatedOn %{ Environment.NewLine}< br />{ Environment.NewLine}< br /> % Order.Product(s) %{ Environment.NewLine}</p>",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCancelled.EmailListNotification.Booking",
                Subject = "%Store.Name%. Booking cancelled",
                Body = $"<p><a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />Dear %Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />This booking has been cancelled. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />Order Number: % Order.OrderNumber %{ Environment.NewLine}<br />   Order Details: <a href = \"%Order.OrderURLForCustomer%\" target=\"_blank\">% Order.OrderURLForCustomer %</a>{ Environment.NewLine}< br />{ Environment.NewLine}< br /> % Order.Product(s) %</ p>{ Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderReminder.CustomerNotification.Booking",
                Subject = "Booking Reminder from %Store.Name%.",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Thanks for booking with <a href=\"%Store.URL%\">%Store.Name%</a>. This is a reminder for your Booking.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            }
        };

        if (install)
            await _messageTemplateRepository.InsertAsync(messageTemplates);
        else
        {
            var template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderPlaced.CustomerNotification.Booking");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCompleted.CustomerNotification.Booking");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCompleted.EmailListNotification.Booking");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCancelled.CustomerNotification.Booking");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCancelled.EmailListNotification.Booking");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderReminder.CustomerNotification.Booking");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
        }

        var taxCategories = new List<TaxCategory>
        {
            new TaxCategory
            {
                Name = "Courses and Events",
                DisplayOrder = 100
            }
        };

        if (install)
            await _taxCategoryRepository.InsertAsync(taxCategories);
        else
        {
            foreach (var taxCategory in taxCategories)
            {
                var tCategory = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == taxCategory.Name);
                if (tCategory != null)
                    await _taxCategoryRepository.DeleteAsync(tCategory);
            }
        }

        //pictures
        var pictureService = EngineContext.Current.Resolve<IPictureService>();
        var sampleImagesPath = GetSamplesPath();

        var categoryTemplateInGridAndLines = _categoryTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "CategoryTemplate.ProductsInGridOrLines");
        if (categoryTemplateInGridAndLines == null)
            throw new Exception("Category template cannot be loaded");

        //categories
        var allCategories = new List<Category>();

        if (install)
        {
            var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Courses and Events");
            if (category == null || category.Deleted)
            {
                if (category == null)
                {
                    category = new Category
                    {
                        Name = "Courses and Events",
                        CategoryTemplateId = categoryTemplateInGridAndLines.Id,
                        AllowCustomersToSelectPageSize = false,
                        PageSize = 6,
                        PictureId = (await InsertPictureAsync(sampleImagesPath + "category_bookings.jpeg","Courses and Events")),
                        Published = true,
                        DisplayOrder = 1,
                        CreatedOnUtc = DateTime.UtcNow,
                        UpdatedOnUtc = DateTime.UtcNow,
                        ShowOnHomepage = true
                    };

                    await _categoryRepository.InsertAsync(category);
                }

                category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Courses and Events");

                if (category != null)
                {
                    if (category.Deleted)
                    {
                        category.Deleted = false;
                        await _categoryRepository.UpdateAsync(category);
                    }

                    allCategories.Add(category);

                    await _urlRecordRepository.InsertAsync(new UrlRecord
                    {
                        EntityId = category.Id,
                        EntityName = typeof(Category).Name,
                        LanguageId = 0,
                        IsActive = true,
                        Slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true)
                    });
                }
            }
        }
        else
        {
            var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Courses and Events");
            if (category != null)
            {
                var slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true);
                var urlRecord = _urlRecordRepository.Table.FirstOrDefault(u => u.Slug ==  slug);
                if (urlRecord != null)
                    await _urlRecordRepository.DeleteAsync(urlRecord);

                await _categoryRepository.DeleteAsync(category);
            }
        }

        //default store
        var defaultStore = _storeRepository.Table.FirstOrDefault();
        if (defaultStore == null)
            throw new Exception("No default store could be loaded");

        //products
        var allProducts = new List<Product>();

        //related products
        var relatedProducts = new List<RelatedProduct>();

        //Appointments
        await InstallBookingsAsync(install, allProducts, sampleImagesPath, pictureService, relatedProducts);

        //search engine names
        foreach (var product in allProducts)
        {
            if (install)
            {
                await _urlRecordRepository.InsertAsync(new UrlRecord
                {
                    EntityId = product.Id,
                    EntityName = typeof(Product).Name,
                    LanguageId = 0,
                    IsActive = true,
                    Slug = await _urlRecordService.ValidateSeNameAsync(product, string.Empty, product.Name, true)
                });

                var pte = new ProductTypeExtension();
                pte.ProductId = product.Id;
                pte.ProductTypeId = CoreSystemHelper.SystemMode.CalendarBooking;
                pte.RecordTypeId = CoreSystemHelper.RecordType.Configuration;
                pte.AvailabilityEndDate = DateTime.Now;
                pte.AvailabilityStartDate = DateTime.Now;
                await _productTypeExtensionsService.InsertProductTypeExtension(pte);

            }
        }

    }

    protected async Task InstallBookingsAsync(bool install, List<Product> allProducts, string sampleImagesPath,
        IPictureService pictureService, List<RelatedProduct> relatedProducts)
    {
        if (install)
        {
            var productTemplateGroupedProduct = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Grouped");
            if (productTemplateGroupedProduct == null)
                throw new Exception("Grouped Product template could not be loaded");

            var productTemplateBooking = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Booking");
            if (productTemplateBooking == null)
                throw new Exception("Booking Calendar template could not be loaded");

            int taxCategory = 0;
            var tc = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == "Courses and Events");
            if (tc != null)
                taxCategory = tc.Id;

            var productBookingType = new Product
            {
                ProductType = ProductType.GroupedProduct,
                VisibleIndividually = true,
                Name = "Template - Booking Type Product",
                Sku = "BP-1",
                ShortDescription = "Book a range of Time Slot Products",
                FullDescription = "<p>Book a range of Time Slot Products</p>",
                ProductTemplateId = productTemplateGroupedProduct.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 28M,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = _maximumNumberOfNights,
                Published = true,
                DisplayOrder = 1,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
            };

            await _productRepository.InsertAsync(productBookingType);

            var category = _categoryRepository.Table.Where(p => p.Name == "Courses and Events").FirstOrDefault();
            if (category != null)
            {
                InsertInstallationData(new ProductCategory
                {
                    ProductId = productBookingType.Id,
                    CategoryId = category.Id,
                    DisplayOrder = 1
                }); ;
            }

            allProducts.Add(productBookingType);

            await InsertProductPictureAsync(productBookingType, sampleImagesPath, "product_events.jpeg");

            await AddProductTagAsync(productBookingType, "conference bookings");
            await AddProductTagAsync(productBookingType, "professional bookings");
            await AddProductTagAsync(productBookingType, "training session bookings");
            await AddProductTagAsync(productBookingType, "registering sessions");

            var productBookingType_1 = new Product
            {
                ProductType = ProductType.SimpleProduct,
                VisibleIndividually = false,
                ParentGroupedProductId = productBookingType.Id,
                Name = "Diving Course",
                Sku = "BP-DC",
                ShortDescription = "Learn how to Dive",
                FullDescription = "<p><span style=\"font-size: 11pt; color: #0000ff;\">Imagine you and your new scuba friends exploring a local bay, feeding small fish with crumbs of bread from your hands during your scuba diving course.</span></p><p><span style = \"font-size: 11pt; color: #008000;\"> Have a look around at the small stingrays swimming by and the tiny fish with whiskers fanning through the sand looking for worms, whilst the Blue Gropers tempt you with their eyes to feed them as you scuba dive the local bay.</span></p><p><span style = \"font-size: 11pt; color: #0000ff;\"> Discover a new world! </span></p>",
                ProductTemplateId = productTemplateBooking.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 290M,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 8,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = _maximumNumberOfNights,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
                DisplayOrder = 1,
            };

            await _productRepository.InsertAsync(productBookingType_1);

            await InsertProductPictureAsync(productBookingType_1, sampleImagesPath, "product_events.jpeg");

            allProducts.Add(productBookingType_1);

            var productAttributeBookingDate1 = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Date").Id,
                AttributeControlType = AttributeControlType.Datepicker,
                TextPrompt = "Please enter the Booking Date",
                DisplayOrder = 1,
                IsRequired = true
            });

            var productAttributeStartTime1 = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Start Time").Id,
                AttributeControlType = AttributeControlType.TextBox,
                TextPrompt = "Please enter the Start Time",
                DisplayOrder = 2,
                IsRequired = true
            });

            var productAttributeFinishTime1 = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Finish Time").Id,
                AttributeControlType = AttributeControlType.TextBox,
                TextPrompt = "Please enter the Finish Time",
                DisplayOrder = 3,
                IsRequired = true
            });

            var productAttributeGearHire = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Boat Dive - Gear Hire").Id,
                AttributeControlType = AttributeControlType.DropdownList,
                TextPrompt = "Is Gear Hire required?",
                DisplayOrder = 4,
                DefaultValue = "Not Required",
                IsRequired = false
            });

            InsertInstallationData(
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeGearHire.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Basic Pack",
                    DisplayOrder = 1,
                    PriceAdjustment = 60,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeGearHire.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Full Dive Pack",
                    DisplayOrder = 2,
                    PriceAdjustment = 90,
                });

            var productAttributeGearSize = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Boat Dive - Gear Size").Id,
                AttributeControlType = AttributeControlType.DropdownList,
                TextPrompt = "Select Size Required",
                DisplayOrder = 5,
                DefaultValue = "Please select",
                IsRequired = false,
                ConditionAttributeXml = "<Attributes><ProductAttribute ID=" + productAttributeGearHire.Id.ToString() + "><ProductAttributeValue><Value></Value></ProductAttributeValue></ProductAttribute></Attributes>"
            });

            InsertInstallationData(
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeGearSize.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "X-Small",
                    DisplayOrder = 1,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeGearSize.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Small",
                    DisplayOrder = 2,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeGearSize.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Medium",
                    DisplayOrder = 3,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeGearSize.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Large",
                    DisplayOrder = 3,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeGearSize.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "X-Large",
                    DisplayOrder = 3,
                });

            var product = _productRepository.Table.Where(p => p.Name == "Diving Course" && !p.Deleted).FirstOrDefault();
            if (product != null)
            {
                int id = 0;
                foreach (var productAttributeMapping in await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id))
                {
                    if (productAttributeMapping.TextPrompt == "Is Gear Hire required?")
                        id = productAttributeMapping.Id;
                }
                foreach (var productAttributeMapping in await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id))
                {
                    if (productAttributeMapping.TextPrompt == "Select Size Required")
                    {
                        productAttributeMapping.ConditionAttributeXml
                            = "<Attributes><ProductAttribute ID=\"" + id.ToString() + "\"><ProductAttributeValue><Value></Value></ProductAttributeValue></ProductAttribute></Attributes>";
                        await _productAttributeService.UpdateProductAttributeMappingAsync(productAttributeMapping);
                    }
                }
            }

            var productBookingType_2 = new Product
            {
                ProductType = ProductType.SimpleProduct,
                VisibleIndividually = false,
                ParentGroupedProductId = productBookingType.Id,
                Name = "Cooking Course",
                Sku = "BP-CC",
                ShortDescription = "Learn how to Cook",
                FullDescription = "<p><span style=\"font-size: 11pt; color: #ff6600;\">Learning how to cook at home can be liberating, fun and at times overwhelming. </span></p><p><span style = \"font-size: 11pt; color: #800080;\"> Attend this one day course and learn recipies and tips to find things you love and feel great about cooking.</span></p>",
                ProductTemplateId = productTemplateBooking.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 40M,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 10,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = _maximumNumberOfNights,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
                DisplayOrder = 1,
            };

            await _productRepository.InsertAsync(productBookingType_2);

            await InsertProductPictureAsync(productBookingType_2, sampleImagesPath, "product_events.jpeg");

            allProducts.Add(productBookingType_2);

            var productAttributeBookingDate2 = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_2.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Date").Id,
                AttributeControlType = AttributeControlType.Datepicker,
                TextPrompt = "Please enter the Booking Date",
                DisplayOrder = 1,
                IsRequired = true
            });

            var productAttributeStartTime2 = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_2.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Start Time").Id,
                AttributeControlType = AttributeControlType.TextBox,
                TextPrompt = "Please enter the Start Time",
                DisplayOrder = 2,
                IsRequired = true
            });

            var productAttributeCourseCuisine2 = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_2.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Course Cuisine").Id,
                AttributeControlType = AttributeControlType.DropdownList,
                TextPrompt = "Please select the course cusine",
                DisplayOrder = 3,
                IsRequired = true
            });

            InsertInstallationData(
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeCourseCuisine2.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "French",
                    DisplayOrder = 1,
                    PriceAdjustment = 0
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeCourseCuisine2.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Italian",
                    PriceAdjustment = 0,
                    DisplayOrder = 2,
                    IsPreSelected = true,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeCourseCuisine2.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Chinese",
                    PriceAdjustment = 0,
                    DisplayOrder = 3
                });

            var productAttributeCourseLevel2 = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_2.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Course Level").Id,
                AttributeControlType = AttributeControlType.DropdownList,
                TextPrompt = "Please select the course level",
                DisplayOrder = 4,
                IsRequired = true
            });

            InsertInstallationData(
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeCourseLevel2.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Beginner",
                    DisplayOrder = 1,
                    PriceAdjustment = 0
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeCourseLevel2.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Intermediate",
                    PriceAdjustment = 0,
                    DisplayOrder = 2,
                    IsPreSelected = true,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeCourseLevel2.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Advanced",
                    PriceAdjustment = 0,
                    DisplayOrder = 3
                });

            var productBookingType_3 = new Product
            {
                ProductType = ProductType.SimpleProduct,
                VisibleIndividually = false,
                ParentGroupedProductId = productBookingType.Id,
                Name = "Remedial Massage",
                Sku = "BP-RM",
                ShortDescription = "Get a great Remedial Massage",
                FullDescription = "<p><span style=\"font-size: 11pt; color: #00ccff;\">In the same way that you take medication to cure an illness, remedial massages are an effective treatment for the treatment of various pains and injuries. Get a massage today</span></p>",
                ProductTemplateId = productTemplateBooking.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 100M,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = _maximumNumberOfNights,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
                DisplayOrder = 1,
            };

            await _productRepository.InsertAsync(productBookingType_3);

            await InsertProductPictureAsync(productBookingType_3, sampleImagesPath, "product_events.jpeg");

            allProducts.Add(productBookingType_3);

            var productAttributeBookingDate3 = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_3.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Booking Date").Id,
                AttributeControlType = AttributeControlType.Datepicker,
                TextPrompt = "Please enter the Booking Date",
                DisplayOrder = 1,
                IsRequired = true
            });

            var productAttributeStartTime3 = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_3.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Start Time").Id,
                AttributeControlType = AttributeControlType.TextBox,
                TextPrompt = "Please enter the Start Time",
                DisplayOrder = 2,
                IsRequired = true
            });

            var productAttributeDuration3 = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = productBookingType_3.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Duration").Id,
                AttributeControlType = AttributeControlType.DropdownList,
                TextPrompt = "Please select the duration",
                DisplayOrder = 3,
                IsRequired = true
            });

            InsertInstallationData(
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeDuration3.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "45 Mins",
                    DisplayOrder = 1,
                    PriceAdjustment = -20
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeDuration3.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "60 Mins",
                    PriceAdjustment = 0,
                    DisplayOrder = 2,
                    IsPreSelected = true,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeDuration3.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "90 Mins",
                    PriceAdjustment = 40,
                    DisplayOrder = 3
                });

            var date = GetNextWeekday(System.DayOfWeek.Monday).Date;

            for (int i = 0; i < _maximumNumberOfNights; i++)
            {

                var startDate = date.AddHours(9);
                var endDate = startDate.AddHours(5);

                await _productAvailabilityService.InsertProductAvailabilityAsync(productBookingType_1.Id,
                                startDate, endDate, ProductAvailabilityStatus.Available,
                                280, "Note Displayed to Customer", 8, 8, ProductAvailabilityColor.IndianRed);

                startDate = date.AddHours(12);
                endDate = startDate.AddHours(4);

                await _productAvailabilityService.InsertProductAvailabilityAsync(productBookingType_2.Id,
                                startDate, endDate, ProductAvailabilityStatus.Available,
                                20, "Note Displayed to Customer", 10, 10, ProductAvailabilityColor.SteelBlue);

                startDate = startDate.AddDays(1);
                endDate = startDate.AddHours(1);

                await _productAvailabilityService.InsertProductAvailabilityAsync(productBookingType_3.Id,
                                startDate, endDate, ProductAvailabilityStatus.Available,
                                80, "Note Displayed to Customer", 1, 1, ProductAvailabilityColor.Brown);

                date = date.AddDays(3);
            }

        }
        else
        {
            await DeleteProductTagAsync("conference bookings");
            await DeleteProductTagAsync("professional bookings");
            await DeleteProductTagAsync("training session bookings");
            await DeleteProductTagAsync("registering sessions");

            var product = _productRepository.Table.Where(p => p.Name == "Diving Course");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Cooking Course");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Remedial Massage");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Template - Booking Type Product");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }
        }
    }

    #endregion

    #region Appointment Methods

    public async Task InstallAppointmentProductsAsync(bool install)
    {

        var eaGeneral = _emailAccountRepository.Table.FirstOrDefault();
        if (eaGeneral == null)
            throw new Exception("Default email account cannot be loaded");

        var messageTemplates = new List<MessageTemplate>
        {
            new MessageTemplate
            {
                Name = "OrderPlaced.CustomerNotification.Appointment",
                Subject = "Appointment Order receipt from %Store.Name%.",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Thanks for buying from <a href=\"%Store.URL%\">%Store.Name%</a>. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCompleted.CustomerNotification.Appointment",
                Subject = "%Store.Name%. Your Appointment order completed",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Your order has been completed. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCompleted.EmailListNotification.Appointment",
                Subject = "%Store.Name%. Appointment created",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Dear %Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}A booking has been created. Below is the summary of the details.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCancelled.CustomerNotification.Appointment",
                Subject = "%Store.Name%. Your Appointment order cancelled",
                Body = $"<p><a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />Hello %Order.CustomerFullName%,{Environment.NewLine}<br />Your order has been cancelled. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />Order Number: % Order.OrderNumber %{ Environment.NewLine}< br />   Order Details: <a href = \"%Order.OrderURLForCustomer%\" target=\"_blank\">% Order.OrderURLForCustomer %</ a >{ Environment.NewLine}< br />Date Ordered: % Order.CreatedOn %{ Environment.NewLine}< br />{ Environment.NewLine}< br /> % Order.Product(s) %{ Environment.NewLine}</p>",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCancelled.EmailListNotification.Appointment",
                Subject = "%Store.Name%. Appointment cancelled",
                Body = $"<p><a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />Dear %Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />This booking has been cancelled. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />Order Number: % Order.OrderNumber %{ Environment.NewLine}<br />   Order Details: <a href = \"%Order.OrderURLForCustomer%\" target=\"_blank\">% Order.OrderURLForCustomer %</a>{ Environment.NewLine}< br />{ Environment.NewLine}< br /> % Order.Product(s) %</ p>{ Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderReminder.CustomerNotification.Appointment",
                Subject = "Appointment Booking Reminder from %Store.Name%.",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Thanks for booking with <a href=\"%Store.URL%\">%Store.Name%</a>. This is a reminder for your Booking.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            }
        };

        if (install)
            await _messageTemplateRepository.InsertAsync(messageTemplates);
        else
        {
            var template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderPlaced.CustomerNotification.Appointment");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCompleted.CustomerNotification.Appointment");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCompleted.EmailListNotification.Appointment");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCancelled.CustomerNotification.Appointment");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCancelled.EmailListNotification.Appointment");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderReminder.CustomerNotification.Appointment");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
        }

        var taxCategories = new List<TaxCategory>
        {
            new TaxCategory
            {
                Name = "Appointments",
                DisplayOrder = 400
            }
        };

        if (install)
            await _taxCategoryRepository.InsertAsync(taxCategories);
        else
        {
            foreach (var taxCategory in taxCategories)
            {
                var tCategory = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == taxCategory.Name);
                if (tCategory != null)
                    await _taxCategoryRepository.DeleteAsync(tCategory);
            }
        }

        //pictures
        var pictureService = EngineContext.Current.Resolve<IPictureService>();
        var sampleImagesPath = GetSamplesPath();

        var categoryTemplateInGridAndLines = _categoryTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "CategoryTemplate.ProductsInGridOrLines");
        if (categoryTemplateInGridAndLines == null)
            throw new Exception("Category template cannot be loaded");

        //categories
        var allCategories = new List<Category>();

        if (install)
        {
            var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Appointments");
            if (category == null || category.Deleted)
            {
                if (category == null)
                {
                    category = new Category
                    {
                        Name = "Appointments",
                        CategoryTemplateId = categoryTemplateInGridAndLines.Id,
                        AllowCustomersToSelectPageSize = false,
                        PageSize = 6,
                        PictureId = (await InsertPictureAsync(sampleImagesPath + "category_appointments.jpeg","Appointments")),
                        Published = true,
                        DisplayOrder = 1,
                        CreatedOnUtc = DateTime.UtcNow,
                        UpdatedOnUtc = DateTime.UtcNow,
                        ShowOnHomepage = true
                    };

                    await _categoryRepository.InsertAsync(category);
                }

                category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Appointments");

                if (category != null)
                {
                    if (category.Deleted)
                    {
                        category.Deleted = false;
                        await _categoryRepository.UpdateAsync(category);
                    }

                    allCategories.Add(category);

                    await _urlRecordRepository.InsertAsync(new UrlRecord
                    {
                        EntityId = category.Id,
                        EntityName = typeof(Category).Name,
                        LanguageId = 0,
                        IsActive = true,
                        Slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true)
                    });
                }
            }
        }
        else
        {
            var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Appointments");
            if (category != null)
            {
                var slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true);
                var urlRecord = _urlRecordRepository.Table.FirstOrDefault(u => u.Slug == slug);
                if (urlRecord != null)
                    await _urlRecordRepository.DeleteAsync(urlRecord);

                await _categoryRepository.DeleteAsync(category);
            }
        }

        //default store
        var defaultStore = _storeRepository.Table.FirstOrDefault();
        if (defaultStore == null)
            throw new Exception("No default store could be loaded");

        //products
        var allProducts = new List<Product>();

        //related products
        var relatedProducts = new List<RelatedProduct>();

        //Appointments
        await InstallAppointmentsAsync(install, allProducts, sampleImagesPath, pictureService, relatedProducts);

        //search engine names
        foreach (var product in allProducts)
        {
            if (install)
            {
                await _urlRecordRepository.InsertAsync(new UrlRecord
                {
                    EntityId = product.Id,
                    EntityName = typeof(Product).Name,
                    LanguageId = 0,
                    IsActive = true,
                    Slug = await _urlRecordService.ValidateSeNameAsync(product, string.Empty, product.Name, true)
                });

                var pte = new ProductTypeExtension();
                pte.ProductId = product.Id;
                if (product.Name == "Template - Apollo Search Stays" ||
                    product.Name == "Template - Appointment Type Product" ||
                    product.Name == "Doctor Appointment (Joe)" ||
                    product.Name == "Doctor Appointment (Frank)")
                    pte.ProductTypeId = CoreSystemHelper.SystemMode.Appointment;
                else
                    pte.ProductTypeId = CoreSystemHelper.SystemMode.AppointmentEvent;

                pte.RecordTypeId = CoreSystemHelper.RecordType.Configuration;
                pte.AvailabilityEndDate = DateTime.Now;
                pte.AvailabilityStartDate = DateTime.Now;
                await _productTypeExtensionsService.InsertProductTypeExtension(pte);
            }
        }

    }

    protected async Task InstallAppointmentsAsync(bool install, List<Product> allProducts, string sampleImagesPath,
        IPictureService pictureService, List<RelatedProduct> relatedProducts)
    {
        if (install)
        {
            #region Product Setup

            var productTemplateGroupedProduct = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Grouped");
            if (productTemplateGroupedProduct == null)
                throw new Exception("Grouped Product template could not be loaded");

            var productTemplateAppointment = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Simple");
            if (productTemplateAppointment == null)
                throw new Exception("Simple Product template could not be loaded");

            int taxCategory = 0;
            var tc = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == "Courses and Events");
            if (tc != null)
                taxCategory = tc.Id;

            var category = _categoryRepository.Table.Where(p => p.Name == "Appointments").FirstOrDefault();

            #endregion

            #region Appointment Product 1

            var appointmentProductType1 = new Product
            {
                ProductType = ProductType.GroupedProduct,
                VisibleIndividually = true,
                Name = "Template - Appointment Type Product",
                Sku = "AP-1",
                ShortDescription = "Book a range of Appointment Slots Products",
                FullDescription = "<p>Book a range of Appointment Slots Products</p>",
                ProductTemplateId = productTemplateGroupedProduct.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = _maximumNumberOfNights,
                Published = true,
                DisplayOrder = 1,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
            };

            await _productRepository.InsertAsync(appointmentProductType1);

            if (category != null)
            {
                InsertInstallationData(new ProductCategory
                {
                    ProductId = appointmentProductType1.Id,
                    CategoryId = category.Id,
                    DisplayOrder = 1
                });
            }

            allProducts.Add(appointmentProductType1);

            await InsertProductPictureAsync(appointmentProductType1, sampleImagesPath, "product_appointments.jpeg");

            await AddProductTagAsync(appointmentProductType1, "appointment bookings");
            await AddProductTagAsync(appointmentProductType1, "professional bookings");

            var appointmentProductType1_1 = new Product
            {
                ProductType = ProductType.SimpleProduct,
                VisibleIndividually = true,
                ParentGroupedProductId = appointmentProductType1.Id,
                Name = "Doctor Appointment (Joe)",
                Sku = "AP-DA1",
                ShortDescription = "Make a Doctors Appointment",
                FullDescription = "<p><span style=\"font-size: 11pt; color: #0000ff;\">Make a Doctors Appointment</span></p>",
                ProductTemplateId = productTemplateAppointment.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = 5,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
                DisplayOrder = 1,
            };

            await _productRepository.InsertAsync(appointmentProductType1_1);
            allProducts.Add(appointmentProductType1_1);

            await InsertProductPictureAsync(appointmentProductType1_1, sampleImagesPath, "product_appointments.jpeg");

            var productAttributeAppointmentDate = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = appointmentProductType1_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Appointment Date").Id,
                AttributeControlType = AttributeControlType.Datepicker,
                TextPrompt = "Please enter the Appointment Date",
                DisplayOrder = 1,
                IsRequired = true
            });

            var productAttributeAppointmentTime = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = appointmentProductType1_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Appointment Time").Id,
                AttributeControlType = AttributeControlType.TextBox,
                TextPrompt = "Please enter the Appointment Time",
                DisplayOrder = 2,
                IsRequired = true
            });

            var productAttributeAppointmentType = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = appointmentProductType1_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Appointment Type").Id,
                AttributeControlType = AttributeControlType.DropdownList,
                TextPrompt = "Please enter the Appointment Type",
                DisplayOrder = 3,
                IsRequired = true
            });

            InsertInstallationData(
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeAppointmentType.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "General",
                    DisplayOrder = 1,
                    PriceAdjustment = 40,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeAppointmentType.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Specialist",
                    DisplayOrder = 2,
                    PriceAdjustment = 70,
                });

            var appointmentProductType1_2 = new Product
            {
                ProductType = ProductType.SimpleProduct,
                VisibleIndividually = true,
                ParentGroupedProductId = appointmentProductType1.Id,
                Name = "Doctor Appointment (Frank)",
                Sku = "AP-DA2",
                ShortDescription = "Make a Doctors Appointment",
                FullDescription = "<p><span style=\"font-size: 11pt; color: #0000ff;\">Make a Doctors Appointment</span></p>",
                ProductTemplateId = productTemplateAppointment.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = 3,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
                DisplayOrder = 1,
            };

            await _productRepository.InsertAsync(appointmentProductType1_2);
            allProducts.Add(appointmentProductType1_2);

            await InsertProductPictureAsync(appointmentProductType1_2, sampleImagesPath, "product_appointments.jpeg");

            productAttributeAppointmentDate = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = appointmentProductType1_2.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Appointment Date").Id,
                AttributeControlType = AttributeControlType.Datepicker,
                TextPrompt = "Please enter the Appointment Date",
                DisplayOrder = 1,
                IsRequired = true
            });

            productAttributeAppointmentTime = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = appointmentProductType1_2.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Appointment Time").Id,
                AttributeControlType = AttributeControlType.TextBox,
                TextPrompt = "Please enter the Appointment Time",
                DisplayOrder = 2,
                IsRequired = true
            });

            productAttributeAppointmentType = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = appointmentProductType1_2.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Appointment Type").Id,
                AttributeControlType = AttributeControlType.DropdownList,
                TextPrompt = "Please enter the Appointment Type",
                DisplayOrder = 3,
                IsRequired = true
            });

            InsertInstallationData(
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeAppointmentType.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "General",
                    DisplayOrder = 1,
                    PriceAdjustment = 60,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeAppointmentType.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Specialist",
                    DisplayOrder = 2,
                    PriceAdjustment = 90,
                });

            #endregion

            #region Appointment Product 2

            var appointmentProductType2 = new Product
            {
                ProductType = ProductType.GroupedProduct,
                VisibleIndividually = true,
                Name = "Template - Car Wash Service",
                Sku = "AP-2",
                ShortDescription = "Book a range of Appointment Slots Products",
                FullDescription = "<p>Book a range of Appointment Slots Products</p>",
                ProductTemplateId = productTemplateGroupedProduct.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = 1,
                Published = true,
                DisplayOrder = 1,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
            };

            await _productRepository.InsertAsync(appointmentProductType2);

            if (category != null)
            {
                InsertInstallationData(new ProductCategory
                {
                    ProductId = appointmentProductType2.Id,
                    CategoryId = category.Id,
                    DisplayOrder = 1
                });
            }

            allProducts.Add(appointmentProductType2);

            await InsertProductPictureAsync(appointmentProductType2, sampleImagesPath, "product_carwash.jpg");

            await AddProductTagAsync(appointmentProductType2, "car wash");

            var appointmentProductType2_1 = new Product
            {
                ProductType = ProductType.SimpleProduct,
                VisibleIndividually = true,
                ParentGroupedProductId = appointmentProductType2.Id,
                Name = "Template - Car Wash",
                Sku = "AP-CW1",
                ShortDescription = "Make an Appointment for a Car Wash",
                FullDescription = "<p><span style=\"font-size: 11pt; color: #0000ff;\">Make an Appointment for a Car Wash</span></p>",
                ProductTemplateId = productTemplateAppointment.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = 3,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
                DisplayOrder = 1,
            };

            await _productRepository.InsertAsync(appointmentProductType2_1);

            allProducts.Add(appointmentProductType2_1);

            await InsertProductPictureAsync(appointmentProductType2_1, sampleImagesPath, "product_carwash.jpg");

            productAttributeAppointmentDate = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = appointmentProductType2_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Appointment Date").Id,
                AttributeControlType = AttributeControlType.Datepicker,
                TextPrompt = "Please enter the Appointment Date",
                DisplayOrder = 1,
                IsRequired = true
            });

            productAttributeAppointmentTime = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = appointmentProductType2_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Appointment Time").Id,
                AttributeControlType = AttributeControlType.TextBox,
                TextPrompt = "Please enter the Appointment Time",
                DisplayOrder = 2,
                IsRequired = true
            });

            productAttributeAppointmentType = InsertInstallationData(new ProductAttributeMapping
            {
                ProductId = appointmentProductType2_1.Id,
                ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Appointment Type").Id,
                AttributeControlType = AttributeControlType.DropdownList,
                TextPrompt = "Please enter the Appointment Type",
                DisplayOrder = 3,
                IsRequired = true
            });

            InsertInstallationData(
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeAppointmentType.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Basic Wash",
                    DisplayOrder = 1,
                    PriceAdjustment = 80,
                },
                new ProductAttributeValue
                {
                    ProductAttributeMappingId = productAttributeAppointmentType.Id,
                    AttributeValueType = AttributeValueType.Simple,
                    Name = "Full Wash",
                    DisplayOrder = 2,
                    PriceAdjustment = 120,
                });

            var date = GetNextWeekday(System.DayOfWeek.Thursday).Date;

            for (int i = 0; i < 8; i++)
            {
                for (int days = 0; days < 4; days++)
                {
                    var startDate = date.AddHours(10);
                    var endDate = startDate.AddHours(1);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(appointmentProductType2_1.Id,
                                    startDate, endDate, ProductAvailabilityStatus.Available,
                                    20, "Note Displayed to Customer", 3, 3, ProductAvailabilityColor.Navy);

                    startDate = endDate;
                    endDate = startDate.AddHours(1);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(appointmentProductType2_1.Id,
                                    startDate, endDate, ProductAvailabilityStatus.Available,
                                    20, "Note Displayed to Customer", 3, 3, ProductAvailabilityColor.Navy);

                    startDate = endDate;
                    endDate = startDate.AddHours(1);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(appointmentProductType2_1.Id,
                                    startDate, endDate, ProductAvailabilityStatus.Available,
                                    20, "Note Displayed to Customer", 3, 3, ProductAvailabilityColor.Navy);

                    startDate = endDate;
                    endDate = startDate.AddHours(1);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(appointmentProductType2_1.Id,
                                    startDate, endDate, ProductAvailabilityStatus.Available,
                                    20, "Note Displayed to Customer", 3, 3, ProductAvailabilityColor.Navy);

                    startDate = endDate;
                    endDate = startDate.AddHours(1);

                    await _productAvailabilityService.InsertProductAvailabilityAsync(appointmentProductType2_1.Id,
                                    startDate, endDate, ProductAvailabilityStatus.Available,
                                    20, "Note Displayed to Customer", 3, 3, ProductAvailabilityColor.Navy);

                    date = date.AddDays(1);
                }

                await _productAvailabilityService.InsertProductAvailabilityAsync(appointmentProductType2_1.Id,
                    date, date.AddDays(3), ProductAvailabilityStatus.Closed,
                    0, "Closed", 0, 0, ProductAvailabilityColor.Navy);

                date = date.AddDays(3);

            }

            #endregion
        }
        else
        {
            #region Product Delete

            await DeleteProductTagAsync("appointment bookings");
            await DeleteProductTagAsync("professional bookings");
            await DeleteProductTagAsync("car wash");

            var product = _productRepository.Table.Where(p => p.Name == "Doctor Appointment (Joe)");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Doctor Appointment (Frank)");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Template - Appointment Type Product");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Template - Car Wash");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Template - Car Wash Service");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            #endregion
        }
    }

    #endregion

    #region Rental Methods

    public async Task InstallRentalProductsAsync(bool install)
    {

        var eaGeneral = _emailAccountRepository.Table.FirstOrDefault();
        if (eaGeneral == null)
            throw new Exception("Default email account cannot be loaded");

        var messageTemplates = new List<MessageTemplate>
        {
            new MessageTemplate
            {
                Name = "OrderPlaced.CustomerNotification.Rental",
                Subject = "Rental Order receipt from %Store.Name%.",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Thanks for buying from <a href=\"%Store.URL%\">%Store.Name%</a>. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCompleted.CustomerNotification.Rental",
                Subject = "%Store.Name%. Your Rental order completed",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Your order has been completed. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCompleted.EmailListNotification.Rental",
                Subject = "%Store.Name%. Rental created",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Dear %Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}A booking has been created. Below is the summary of the details.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCancelled.CustomerNotification.Rental",
                Subject = "%Store.Name%. Your Rental order cancelled",
                Body = $"<p><a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />Hello %Order.CustomerFullName%,{Environment.NewLine}<br />Your order has been cancelled. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />Order Number: % Order.OrderNumber %{ Environment.NewLine}< br />   Order Details: <a href = \"%Order.OrderURLForCustomer%\" target=\"_blank\">% Order.OrderURLForCustomer %</ a >{ Environment.NewLine}< br />Date Ordered: % Order.CreatedOn %{ Environment.NewLine}< br />{ Environment.NewLine}< br /> % Order.Product(s) %{ Environment.NewLine}</p>",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderCancelled.EmailListNotification.Rental",
                Subject = "%Store.Name%. Rental cancelled",
                Body = $"<p><a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />Dear %Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />This booking has been cancelled. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />Order Number: % Order.OrderNumber %{ Environment.NewLine}<br />   Order Details: <a href = \"%Order.OrderURLForCustomer%\" target=\"_blank\">% Order.OrderURLForCustomer %</a>{ Environment.NewLine}< br />{ Environment.NewLine}< br /> % Order.Product(s) %</ p>{ Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
            new MessageTemplate
            {
                Name = "OrderReminder.CustomerNotification.Rental",
                Subject = "Rental Booking Reminder from %Store.Name%.",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Thanks for booking with <a href=\"%Store.URL%\">%Store.Name%</a>. This is a reminder for your Booking.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            }
        };

        if (install)
            await _messageTemplateRepository.InsertAsync(messageTemplates);
        else
        {
            var template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderPlaced.CustomerNotification.Rental");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCompleted.CustomerNotification.Rental");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCompleted.EmailListNotification.Rental");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCancelled.CustomerNotification.Rental");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderCancelled.EmailListNotification.Rental");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
            template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderReminder.CustomerNotification.Rental");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
        }

        var taxCategories = new List<TaxCategory>
        {
            new TaxCategory
            {
                Name = "Rentals",
                DisplayOrder = 100
            }
        };

        if (install)
            await _taxCategoryRepository.InsertAsync(taxCategories);
        else
        {
            foreach (var taxCategory in taxCategories)
            {
                var tCategory = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == taxCategory.Name);
                if (tCategory != null)
                    await _taxCategoryRepository.DeleteAsync(tCategory);
            }
        }

        //pictures
        var pictureService = EngineContext.Current.Resolve<IPictureService>();
        var sampleImagesPath = GetSamplesPath();

        var categoryTemplateInGridAndLines = _categoryTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "CategoryTemplate.ProductsInGridOrLines");
        if (categoryTemplateInGridAndLines == null)
            throw new Exception("Category template cannot be loaded");

        //categories
        var allCategories = new List<Category>();

        if (install)
        {
            var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Rentals");
            if (category == null || category.Deleted)
            {
                if (category == null)
                {
                    category = new Category
                    {
                        Name = "Rentals",
                        CategoryTemplateId = categoryTemplateInGridAndLines.Id,
                        AllowCustomersToSelectPageSize = false,
                        PageSize = 6,
                        PictureId = (await InsertPictureAsync(sampleImagesPath + "category_rentals.jpeg","Rentals")),
                        Published = true,
                        DisplayOrder = 1,
                        CreatedOnUtc = DateTime.UtcNow,
                        UpdatedOnUtc = DateTime.UtcNow,
                        ShowOnHomepage = true
                    };

                    await _categoryRepository.InsertAsync(category);
                }

                category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Rentals");

                if (category != null)
                {
                    if (category.Deleted)
                    {
                        category.Deleted = false;
                        await _categoryRepository.UpdateAsync(category);
                    }

                    allCategories.Add(category);

                    await _urlRecordRepository.InsertAsync(new UrlRecord
                    {
                        EntityId = category.Id,
                        EntityName = typeof(Category).Name,
                        LanguageId = 0,
                        IsActive = true,
                        Slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true)
                    });
                }
            }
        }
        else
        {
            var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Rentals");
            if (category != null)
            {
                var slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true);
                var urlRecord = _urlRecordRepository.Table.FirstOrDefault(u => u.Slug == slug);
                if (urlRecord != null)
                    await _urlRecordRepository.DeleteAsync(urlRecord);

                await _categoryRepository.DeleteAsync(category);
            }
        }

        //default store
        var defaultStore = _storeRepository.Table.FirstOrDefault();
        if (defaultStore == null)
            throw new Exception("No default store could be loaded");

        //products
        var allProducts = new List<Product>();

        //related products
        var relatedProducts = new List<RelatedProduct>();

        //Rentals
        await InstallRentalsAsync(install, allProducts, sampleImagesPath, pictureService, relatedProducts);

        //search engine names
        foreach (var product in allProducts)
        {
            if (install)
            {
                await _urlRecordRepository.InsertAsync(new UrlRecord
                {
                    EntityId = product.Id,
                    EntityName = typeof(Product).Name,
                    LanguageId = 0,
                    IsActive = true,
                    Slug = await _urlRecordService.ValidateSeNameAsync(product, string.Empty, product.Name, true)
                });

                var pte = new ProductTypeExtension();
                pte.ProductId = product.Id;
                pte.ProductTypeId = CoreSystemHelper.SystemMode.Rental;
                pte.RecordTypeId = CoreSystemHelper.RecordType.Configuration;
                pte.AvailabilityEndDate = DateTime.Now;
                pte.AvailabilityStartDate = DateTime.Now;
                await _productTypeExtensionsService.InsertProductTypeExtension(pte);

            }
        }
    }

    protected async Task InstallRentalsAsync(bool install, List<Product> allProducts, string sampleImagesPath,
        IPictureService pictureService, List<RelatedProduct> relatedProducts)
    {

        if (install)
        {
            var productTemplateGroupedProduct = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Grouped");
            if (productTemplateGroupedProduct == null)
                throw new Exception("Grouped Product template could not be loaded");

            var productTemplateRental = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Simple");
            if (productTemplateRental == null)
                throw new Exception("Simple Product template could not be loaded");

            int taxCategory = 0;
            var tc = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == "Courses and Events");
            if (tc != null)
                taxCategory = tc.Id;

            var productRentalType = new Product
            {
                ProductType = ProductType.GroupedProduct,
                VisibleIndividually = true,
                Name = "Template - Rental Type Product",
                Sku = "RP-1",
                ShortDescription = "Book a range of Rental Products",
                FullDescription = "<p>Book a range of Rental Products</p>",
                ProductTemplateId = productTemplateGroupedProduct.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = _maximumNumberOfNights,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
                DisplayOrder = 1,
                RentalPriceLength = 0,
                RentalPricePeriodId = 0,
            };

            await _productRepository.InsertAsync(productRentalType);

            var category = _categoryRepository.Table.Where(p => p.Name == "Rentals").FirstOrDefault();
            if (category != null)
            {
                InsertInstallationData(new ProductCategory
                {
                    ProductId = productRentalType.Id,
                    CategoryId = category.Id,
                    DisplayOrder = 1
                });
            }

            await InsertProductPictureAsync(productRentalType, sampleImagesPath, "product_rentals.jpeg");
            await AddProductTagAsync(productRentalType, "Rental");
            allProducts.Add(productRentalType);

            var productRentalType_1 = new Product
            {
                ProductType = ProductType.SimpleProduct,
                VisibleIndividually = true,
                ParentGroupedProductId = productRentalType.Id,
                Name = "Chainsaw 300mm (12in) Cordless",
                Sku = "RP-CS1",
                ShortDescription = "This chainsaw is perfect for pruning and horticulture jobs. Lightweight and very easy to use. Standard 30 day hire Period",
                FullDescription = "<div class=\"product - name\"><p><strong><span style=\"font-size: 11pt;\">Required Transport and Safety Equipment</span ></strong></p><ul style=\"list-style-type: disc;\"><li><span style=\"font-size: 11pt;\">Suitable protective clothing is required</span></li><li><span style=\"font-size: 11pt;\">Suitable protective mask is required</span></li><li><span style=\"font-size: 11pt;\">Suitable eye protection is required</span></li><li><span style=\"font-size: 11pt;\">Hearing protection is required</span></li><li><span style=\"font-size: 11pt;\">Protective gloves are required</span></li></ul><p><span style=\"font-size: 11pt;\">This item will fit in your car</span></p><p><span style=\"font-size: 11pt; color: rgb(0, 0, 255);\">Not sure if this is the item you are looking for?</span></p><p><span style=\"font-size: 11pt; color: rgb(0, 128, 0);\">Ask an expert: Ph 999 - 999</span></p></div> ",
                ProductTemplateId = productTemplateRental.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = _maximumNumberOfNights,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
                DisplayOrder = 2,
                IsRental = true,
                RentalPricePeriodId = 0,
                RentalPriceLength = 30
            };
            await _productRepository.InsertAsync(productRentalType_1);

            await InsertProductPictureAsync(productRentalType_1, sampleImagesPath, "product_rentals1.jpeg");

            allProducts.Add(productRentalType_1);

            taxCategory = 0;
            tc = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == "Rentals");
            if (tc != null)
                taxCategory = tc.Id;

            var productRentalType_2 = new Product
            {
                ProductType = ProductType.SimpleProduct,
                VisibleIndividually = true,
                ParentGroupedProductId = productRentalType.Id,
                Name = "Chainsaw 300mm (12in) Electric",
                Sku = "RP-CS2",
                ShortDescription = "This chainsaw is perfect for pruning and horticulture jobs. Lightweight and very easy to use.",
                FullDescription = "<div class=\"product - name\"><p><strong><span style=\"font-size: 11pt;\">Required Transport and Safety Equipment</span ></strong></p><ul style=\"list-style-type: disc;\"><li><span style=\"font-size: 11pt;\">Suitable protective clothing is required</span></li><li><span style=\"font-size: 11pt;\">Suitable protective mask is required</span></li><li><span style=\"font-size: 11pt;\">Suitable eye protection is required</span></li><li><span style=\"font-size: 11pt;\">Hearing protection is required</span></li><li><span style=\"font-size: 11pt;\">Protective gloves are required</span></li></ul><p><span style=\"font-size: 11pt;\">This item will fit in your car</span></p><p><span style=\"font-size: 11pt; color: rgb(0, 0, 255);\">Not sure if this is the item you are looking for?</span></p><p><span style=\"font-size: 11pt; color: rgb(0, 128, 0);\">Ask an expert: Ph 999 - 999</span></p></div> ",
                ProductTemplateId = productTemplateRental.Id,
                AllowCustomerReviews = false,
                Price = 70M,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = _maximumNumberOfNights,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
                DisplayOrder = 1,
                IsRental = true,
                RentalPriceLength = 9999,
                RentalPricePeriodId = 0
            };
            await _productRepository.InsertAsync(productRentalType_2);

            await InsertProductPictureAsync(productRentalType_2, sampleImagesPath, "product_rentals2.jpeg");
            allProducts.Add(productRentalType_2);

            var date = GetNextWeekday(System.DayOfWeek.Monday).Date;

            for (int i = 0; i < 60; i++)
            {

                var startDate = date;
                var endDate = startDate;

                await _productAvailabilityService.InsertProductAvailabilityAsync(productRentalType_1.Id,
                                startDate, endDate, ProductAvailabilityStatus.Available,
                                50, "Note Displayed to Customer", 5, 5, ProductAvailabilityColor.IndianRed);

                await _productAvailabilityService.InsertProductAvailabilityAsync(productRentalType_2.Id,
                                startDate, endDate, ProductAvailabilityStatus.Available,
                                60, "Note Displayed to Customer", 5, 5, ProductAvailabilityColor.SteelBlue);
                date = date.AddDays(1);
            }

        }
        else
        {
            await DeleteProductTagAsync("rental");

            var product = _productRepository.Table.Where(p => p.Name == "Chainsaw 300mm (12in) Cordless");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Chainsaw 300mm (12in) Electric");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Template - Rental Type Product");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }
        }
    }

    #endregion

}