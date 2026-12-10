# Nop.Plugin.Apollo.Core — Services Function Reference

This document lists all functions defined in the `Services/` folder of `Nop.Plugin.Apollo.Core`, organised by key service. Each section covers the interface contract and the corresponding implementation class.

---

## Table of Contents

1. [ApolloCoreService](#1-apollocoreservice)
2. [ApolloInstallService](#2-apolloinstallservice)
3. [ApolloMessageService](#3-apollomessageservice)
4. [ApolloPdfService](#4-apollopdfservice)
5. [ProductAvailabilityService](#5-productavailabilityservice)
6. [ProductOrderMappingService](#6-productordermappingservice)
7. [ProductTypeExtensionsService](#7-producttypeextensionsservice)
8. [CoreMenuEventConsumer](#8-coremenueventconsumer)
9. [nopCommerce Service Overrides](#9-nopcommerce-service-overrides)
   - [CustomCheckoutAttributeFormatter](#91-customcheckoutattributeformatter)
   - [CustomOrderProcessingService](#92-customorderprocessingservice)
   - [CustomOrderReportService](#93-customorderreportservice)
   - [CustomPriceCalculationService](#94-custompricecalculationservice)
   - [CustomPriceFormatter](#95-custompriceformatter)
   - [CustomProductAttributeFormatter](#96-customproductattributeformatter)
   - [CustomProductAttributeParser](#97-customproductattributeparser)
   - [CustomProductService](#98-customproductservice)
   - [CustomShoppingCartService](#99-customshoppingcartservice)
   - [CustomWorkflowMessageService](#910-customworkflowmessageservice)

---

## 1. ApolloCoreService

**Interface:** `IApolloCoreService` | **Implementation:** `ApolloCoreService`

The central shared service for the Apollo plugin suite. Provides utility, date/time, product type detection, product queries, pricing, settings, and checkout attribute helpers consumed by all other Apollo plugins.

### Utility

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `IsStoreTheme` | `Task<bool>` | `string theme, string defaultValue` | Yes | Checks whether the current store theme matches the given theme name |
| `GetStoreTheme` | `Task<string>` | `string defaultValue` | Yes | Returns the current active store theme name |
| `GetSupportedStoreTheme` | `Task<string>` | `string defaultValue` | Yes | Returns the supported store theme from settings |
| `GetRentalDescriptionAsync` | `Task<string>` | `OrderItem orderItem` | Yes | Gets the rental period description for an order item |
| `GetCustomerFullNameAsync` | `Task<string>` | _(none)_ | Yes | Returns the full name of the current customer |
| `GetCustomerFirstNameAsync` | `Task<string>` | _(none)_ | Yes | Returns the first name of the current customer |
| `GetCustomerLastNameAsync` | `Task<string>` | _(none)_ | Yes | Returns the last name of the current customer |
| `GetCustomerEmailDetailsAsync` | `Task<string>` | `OrderItem orderItem` | Yes | Gets customer email details from an order item's attributes |
| `GetCustomerFullNameDetailsAsync` | `Task<string>` | `OrderItem orderItem` | Yes | Gets customer full name from an order item's attributes |
| `GetCustomerFullNameAsync` | `Task<string>` | `Order order` | Yes | Returns the full name of the customer associated with an order |
| `UseBookingAttributesCheck` | `bool` | _(none)_ | No | Returns whether multiple booking attributes are required |
| `PrepareDefaultItemAsync` | `Task` | `IList<SelectListItem> items, bool withSpecialDefaultItem, string? defaultItemText` | Yes | Prepares a default "select" item for dropdown lists |
| `SaveFileDateExtension` | `string` | `string fileDownloadName, string contentType` | No | Generates a filename with a date-based extension |
| `GetHiddenProductAttributeIds` | `Task<string>` | _(none)_ | Yes | Returns the comma-separated list of hidden product attribute IDs |
| `SetHiddenProductAttributeIds` | `Task` | `string productAttributeIds` | Yes | Saves the hidden product attribute ID list to settings |
| `ConvertCostToCurrentStoreCurrency` | `Task<decimal>` | `decimal total` | Yes | Converts a cost value to the current store's primary currency |

### Language Resources

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `ExportResourcesToXmlAsync` | `Task<string>` | `Language language` | Yes | Exports all locale string resources for a language to XML format |

### Date / Time Functions

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetLocalisedDisplayTimeFormatAsync` | `Task<string>` | _(none)_ | Yes | Returns the localised time display format string |
| `GetLocalisedShortDateFormatAsync` | `Task<string>` | _(none)_ | Yes | Returns the localised short date format string |
| `GetLocalisedDisplayShortDateFormatAsync` | `Task<string>` | _(none)_ | Yes | Returns the localised short date display format string |
| `GetLocalisedLongDateFormatAsync` | `Task<string>` | _(none)_ | Yes | Returns the localised long date format string |
| `GetLocalisedDisplayLongDateFormatAsync` | `Task<string>` | _(none)_ | Yes | Returns the localised long date display format string |
| `GetLocalisedDateTimeAsync` | `Task<string>` | `DateTime datetime, Language lang, bool full` | Yes | Formats a DateTime to a localised string |
| `GetProductLanguageLocaleAsync` | `Task<string>` | _(none)_ | Yes | Returns the locale code for the current product language |
| `GetLocalisedTimeAsync` | `Task<string>` | `DateTime datetime, Language lang, bool full` | Yes | Formats a time component to a localised string |
| `GetLocalisedDateAsync` | `Task<string>` | `DateTime datetime, Language lang` | Yes | Formats a date component to a localised string |
| `GetTimeAsync` | `Task<string>` | `DateTime datetime, Language lang` | Yes | Returns a formatted time string for the given DateTime |
| `ParseSearchDates` | `Task<(DateTime? startDate, DateTime? endDate, int productType, int optionType)>` | `IFormCollection form` | Yes | Parses start/end date and product type values from a search form |

### Core Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `AuthorizeAsync` | `Task<bool>` | `CoreSystemHelper.AccessMode requestedAccess, string publicKey, string privateKey` | Yes | Validates API key authorisation for the requested access mode |
| `ApolloLogAsync` | `Task` | `LogLevel logLevel, string shortMessage, string fullMessage, Customer? customer` | Yes | Writes an entry to the nopCommerce system log |
| `CheckIfProductBookedAsync` | `Task<string>` | `IList<ShoppingCartItem> cart, int bookedProductId` | Yes | Checks whether a specific product is already booked in the cart |
| `GetApolloSystemProductAsync` | `Task<int>` | `int productId` | Yes | Returns the system product ID associated with an Apollo product |
| `GetApolloGetOptionBookingProductAsync` | `Task<int>` | `int productId` | Yes | Returns the option booking product ID for a given product |
| `IsApolloEditableProductAsync` | `Task<bool>` | `int productId` | Yes | Returns whether the product is editable within Apollo |
| `IsApolloSystemProductAsync` | `Task<bool>` | `int productId` | Yes | Returns whether the product is an Apollo system product |
| `IsApolloProductAsync` | `Task<bool>` | `int productId` | Yes | Returns whether the product is any Apollo product type |
| `IsApolloProduct` | `bool` | `Product product` | No | Synchronous check whether a product is an Apollo product |
| `IsAccommodation` | `bool` | `Product product` | No | Returns whether the product is an accommodation type |
| `IsAccommodationAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is an accommodation type |
| `IsAccommodationOptions` | `bool` | `Product product` | No | Returns whether the product is an accommodation options type |
| `IsAccommodationOptionsAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is an accommodation options type |
| `IsReservationSite` | `bool` | `Product product` | No | Returns whether the product is a reservation sites type |
| `IsReservationSiteAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is a reservation sites  type |
| `DisplayAccommodationOptionsAsync` | `Task<bool>` | `int groupProductId, int variantProductId` | Yes | Returns whether accommodation options should be displayed |
| `IsAppointment` | `bool` | `Product product` | No | Returns whether the product is an appointment type |
| `IsAppointmentAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is an appointment type |
| `IsAppointmentEvent` | `bool` | `Product product` | No | Returns whether the product is an appointment event type |
| `IsAppointmentEventAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is an appointment event type |
| `IsOptionBooking` | `bool` | `Product product` | No | Returns whether the product is an option booking type |
| `IsOptionBookingAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is an option booking type |
| `IsBooking` | `bool` | `Product product` | No | Returns whether the product is a booking type |
| `IsBookingAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is a booking type |
| `IsRental` | `bool` | `Product product` | No | Returns whether the product is a rental type |
| `IsRentalAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is a rental type |
| `IsCalendarRental` | `bool` | `Product product` | No | Returns whether the product is a calendar rental type |
| `IsCalendarRentalAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is a calendar rental type |
| `IsInformation` | `bool` | `Product product` | No | Returns whether the product is an information-only type |
| `IsInformationAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is an information type |
| `IsEventTicket` | `bool` | `Product product` | No | Returns whether the product is an event ticket type |
| `IsEventTicketAsync` | `Task<bool>` | `int productId` | Yes | Async check whether a product is an event ticket type |
| `IsEventTicketOrderAsync` | `Task<bool>` | `IList<Order> orders` | Yes | Returns whether any order in the list contains event tickets |
| `IsEventTicketOrderAsync` | `Task<bool>` | `Order order` | Yes | Returns whether a specific order contains event tickets |
| `IsRelatedProduct` | `bool` | `int eventId` | No | Returns whether a product is a related/linked product |

### Order Workflow

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `IsOrderWorkflowAsync` | `Task<bool>` | `int productId` | Yes | Returns whether a product uses the order workflow |
| `IsOrderWorkflow` | `bool` | `Product product` | No | Synchronous check whether a product uses the order workflow |
| `IsOrderWorkflowAsync` | `Task<bool>` | `IList<ShoppingCartModel.ShoppingCartItemModel> items` | Yes | Returns whether any cart item uses the order workflow |
| `IsOrderWorkflowCheckoutAttributeAsync` | `Task<bool>` | `CheckoutAttribute attribute` | Yes | Returns whether a checkout attribute belongs to an order workflow product |
| `GetAllAccommodationReminderOrders` | `Task<List<Order>>` | `int numberOfDays` | Yes | Returns all accommodation orders requiring a reminder within the given day window |

### Product Routines

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetProductShortDescriptionAsync` | `Task<string>` | `int productId` | Yes | Returns the short description of a product |
| `GetAllProducts` | `IList<Product>` | `int productType, int vendorId, int categoryId, bool showHidden` | No | Returns all products filtered by type, vendor, category, and visibility |
| `GetAllProductVariants` | `IList<Product>` | `int productType, int vendorId, int productId, bool showHidden` | No | Returns all product variants filtered by type, vendor, and parent product |
| `GetAllGroupProducts` | `IList<Product>` | `CoreSystemHelper.SystemMode productTypeId, CoreSystemHelper.RecordType recordTypeId, int vendorId` | No | Returns all grouped products of a given Apollo type |
| `GetAllAssociatedProducts` | `IList<Product>` | `CoreSystemHelper.SystemMode productTypeId, CoreSystemHelper.RecordType recordTypeId, int vendorId` | No | Returns all associated products of a given Apollo type |
| `GetAllApolloProducts` | `IList<Product>` | `CoreSystemHelper.SystemMode type, int vendorId, ProductType productType` | No | Returns all Apollo products optionally filtered by type and vendor |
| `GetProductNameAsync` | `Task<string>` | `int productId` | Yes | Returns the name of a product by ID |
| `GetProductBookingTypeAsync` | `Task<string>` | `int productTypeId, bool addDescription` | Yes | Returns the booking type name for a product type ID |
| `GetProductBookingTypeByIdAsync` | `Task<int>` | `string bookingType` | Yes | Returns the product type ID for a given booking type name |
| `GetAllProductBookingTypesAsync` | `Task<List<ProductAttribute>>` | _(none)_ | Yes | Returns all product attributes representing booking types |
| `GetAssociatedApolloProductsAsync` | `Task<IList<Product>>` | `int parentGroupedProductId, int storeId, int vendorId, bool showHidden` | Yes | Returns associated Apollo products for a grouped product |

### Product Attributes

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetProductBookingSelectedAsync` | `Task<bool>` | `int productId` | Yes | Returns whether a booking attribute is selected for a product |
| `GetProductNumberOfDaysPriceAsync` | `Task<(decimal, int)>` | `Product product` | Yes | Returns the per-day price and number of days for a product |
| `GetProductNumberOfDaysCountAsync` | `Task<int>` | `int productId` | Yes | Returns the number of days configured for a product |

### Orders

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetAllRecentOrders` | `Task<List<Order>>` | `int numberOfDays` | Yes | Returns all orders placed within the given number of days |

### Email Routines

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetProductEmailAttachmentAsync` | `Task<string>` | `int productId` | Yes | Returns the email attachment file path configured for a product |
| `GetProductEmailDistributionListAsync` | `Task<List<string>>` | `int productId` | Yes | Returns the email distribution list configured for a product |

### Price Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetProductPriceAsync` | `Task<decimal>` | `Product product` | Yes | Returns the price of a product |
| `GetProductPriceAsync` | `Task<decimal>` | `int productId, decimal productPrice` | Yes | Returns the adjusted price for a product given a base price |
| `GetProductPrimaryStoreCurrencyPriceAsync` | `Task<decimal>` | `Product product` | Yes | Returns the product price converted to the primary store currency |
| `GetProductPrimaryStoreCurrencyPriceAsync` | `Task<decimal>` | `int productId, decimal productPrice` | Yes | Returns a given price converted to the primary store currency |

### Settings

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetAllAppointmentDaysAsync` | `Task<IList<string>>` | _(none)_ | Yes | Returns all configured appointment day names |
| `GetAllAppointmentSettingDate` | `IList<DateTime>` | _(none)_ | No | Returns all appointment setting dates |
| `GetAppointmentSettingDate` | `DateTime` | `int day` | No | Returns the appointment setting date for a given day index |
| `GetAppointmentDay` | `int` | `DateTime date` | No | Returns the day index for a given appointment date |
| `GetAppointmentDayNameAsync` | `Task<string>` | `DateTime date` | Yes | Returns the localised day name for an appointment date |
| `GetProductDefaultSettings` | `Task<ProductDefaultSettings>` | `Vendor? vendor, int storeScope` | Yes | Returns the default product settings for a vendor/store scope |
| `SetProductDefaultSettings` | `Task` | `ProductDefaultSettings updatedSettings, int storeScope, Vendor? vendor` | Yes | Saves updated default product settings for a vendor/store scope |

### Vendor Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetVendorABNAsync` | `Task<string>` | `Vendor vendor` | Yes | Returns the ABN (Australian Business Number) for a vendor |

### Checkout Attributes

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `IsEventTicketsAsync` | `Task<bool>` | `IList<ShoppingCartModel.ShoppingCartItemModel> items` | Yes | Returns whether any cart item is an event ticket |
| `IsEventTicketsInCartAsync` | `Task<bool>` | _(none)_ | Yes | Returns whether the current cart contains event tickets |
| `IsEventTicketsCheckoutAttributeAsync` | `Task<bool>` | `ShoppingCartModel.CheckoutAttributeModel attribute` | Yes | Returns whether a checkout attribute model belongs to event tickets |
| `IsEventTicketsCheckoutAttribute` | `bool` | `CheckoutAttribute attribute` | No | Synchronous check whether a checkout attribute belongs to event tickets |

---

## 2. ApolloInstallService

**Interface:** `IApolloInstallService` | **Implementation:** `ApolloInstallService`

Manages plugin installation and uninstallation data operations. The interface is currently a stub; the implementation contains protected helper methods used internally during install/uninstall.

### Protected Helper Methods (Implementation)

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `DeleteProductAsync` | `Task` | `Product product` | Yes | Deletes a product and its associated data during uninstall |
| `AddProductTagAsync` | `Task` | `Product product, string tag` | Yes | Adds a tag to a product during install |
| `DeleteProductTagAsync` | `Task` | `string tag` | Yes | Removes a tag from all products during uninstall |
| `AddAttributesToListListAsync` | `Task<string>` | `List<string> attributes, string? attributeList` | Yes | Appends attribute IDs to a delimited list string |
| `RemoveAttributesFromListListAsync` | `Task<string>` | `List<string> attributes, string? attributeList` | Yes | Removes attribute IDs from a delimited list string |
| `InsertProductPictureAsync` | `Task<int>` | `Product? product, string imagesPath, string fileName, int displayOrder` | Yes | Inserts a picture and associates it with a product |
| `InsertPictureAsync` | `Task<int>` | `string fileName, string name` | Yes | Inserts a standalone picture record into the media store |
| `InstallTasksAsync` | `Task` | `bool install` | Yes | Registers or removes scheduled tasks for the plugin |

---

## 3. ApolloMessageService

**Interface:** `IApolloMessageService` | **Implementation:** `ApolloMessageService`

Handles Apollo-specific email notification workflows, extending the nopCommerce messaging infrastructure.

### Public Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `SendOrderReminderCustomerNotificationAsync` | `Task<IList<int>>` | `Order order, int languageId, string? attachmentFilePath, string? attachmentFileName` | Yes | Sends a booking/accommodation reminder notification email to the customer |
| `GetProductEmailAttachmentAsync` | `Task<string?>` | `int productId` | Yes | Returns the file path of the email attachment configured for a product |
| `SendNotificationAsync` | `Task<int>` | `MessageTemplate messageTemplate, EmailAccount emailAccount, int languageId, IList<Token> tokens, string toEmailAddress, string toName, ...` | Yes | Sends a notification email using a message template and token list |

### Protected Helper Methods (Implementation)

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `EnsureLanguageIsActiveAsync` | `Task<int>` | `int languageId, int storeId` | Yes | Validates the language is active; falls back to the default store language |
| `GetActiveMessageTemplatesAsync` | `Task<IList<MessageTemplate>>` | `string messageTemplateName, int storeId` | Yes | Returns all active message templates matching the given name |
| `GetEmailAccountOfMessageTemplateAsync` | `Task<EmailAccount>` | `MessageTemplate messageTemplate, int languageId` | Yes | Returns the email account configured for a message template |

---

## 4. ApolloPdfService

**Interface:** `IApolloPdfService` | **Implementation:** `ApolloPdfService`

Extends the nopCommerce `PdfService` to produce Apollo-branded PDF order documents with custom headers, footers, QR codes, and booking-specific product attribute formatting.

### Public Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `PrintFormattedHeaderAsync` | `Task` | `Document document` | Yes | Prints the Apollo-branded header block into a PDF document |
| `GetThumbLocalPathAsync` | `Task<string>` | `Picture picture, int targetSize, bool showDefaultPicture` | Yes | Returns the local file path for a picture thumbnail |
| `GetCustomerFirstNameAsync` | `Task<string>` | `OrderItem orderItem` | Yes | Extracts the customer first name from order item attributes |
| `GetCustomerLastNameAsync` | `Task<string>` | `OrderItem orderItem` | Yes | Extracts the customer last name from order item attributes |
| `GetCustomerNameAttribute` | `Task<(string?, string?, string?)>` | `string attributeName, string attributesXml, Product product, bool removeAttribute` | Yes | Extracts a named customer attribute value from product attribute XML |
| `PrintOrderToPdfAsync` | `Task` | `Stream stream, Order order, Language language, Store store, Vendor vendor` | Yes | Overrides the base PDF print method to render an Apollo-formatted order PDF |

### Protected Methods (Implementation)

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetFont` | `Font` | _(none)_ | No | Returns the default PDF font |
| `GetFont` | `Font` | `string fontFileName` | No | Returns a PDF font loaded from the specified file |
| `GetDirection` | `int` | `Language lang` | No | Returns the text direction (LTR/RTL) for a language |
| `GetAlignment` | `int` | `Language lang, bool isOpposite` | No | Returns the text alignment constant for a language |
| `GetPdfCell` | `Task<PdfPCell>` | `string resourceKey, Language lang, Font font` | Yes | Creates a PDF table cell from a locale resource string |
| `GetPdfCell` | `PdfPCell` | `object text, Font font` | No | Creates a PDF table cell from a plain text value |
| `GetParagraph` | `Task<Paragraph>` | `string resourceKey, Language lang, Font font, params object[] args` | Yes | Creates a PDF paragraph from a locale resource string |
| `GetParagraphAsync` | `Task<Paragraph>` | `string resourceKey, Language lang, Font font, params object[] args` | Yes | Async variant of `GetParagraph` |
| `GetParagraphAsync` | `Task<Paragraph>` | `string resourceKey, string indent, Language lang, Font font, params object[] args` | Yes | Creates an indented PDF paragraph from a locale resource string |
| `GetParagraph` | `Task<Paragraph>` | `string resourceKey, string indent, Language lang, Font font, params object[] args` | Yes | Creates an indented PDF paragraph (non-virtual variant) |
| `GetParagraphAsync` | `Task<PdfPCell>` | `string resourceKey, string text, Language lang, Font font` | Yes | Creates a PDF cell combining a resource label and a text value |
| `GetPdfCellAsync` | `Task<PdfPCell>` | `string resourceKey, Language lang, Font font` | Yes | Async variant of `GetPdfCell` using a resource key |
| `GenerateBarCode` | `void` | `string qRCode, string filePath` | No | Generates and saves a QR code image to the specified file path |
| `PrintQRCodeInfo` | `PdfPCell` | `Language lang, string id, Font titleFont, Font font, PdfPTable table` | No | Renders a QR code cell into a PDF table |
| `PrintFooter` | `void` | `PdfSettings pdfSettingsByStore, PdfWriter pdfWriter, Rectangle pageSize, Language lang, Font font` | No | Prints the standard PDF footer |
| `PrintFooterAsync` | `Task` | `PdfWriter pdfWriter, Rectangle pageSize, Language lang, Font font` | Yes | Async version of the PDF footer printer |
| `PrintProductHeader` | `Task` | `int vendorId, Language lang, Font titleFont, Document doc, Font font, Font attributesFont` | Yes | Prints the product section header in the PDF |
| `PrintHeaderAsync` | `Task` | `PdfSettings pdfSettingsByStore, Language lang, Order order, Font font, Font titleFont, Document doc` | Yes | Prints the order header block (store logo, address, order number) |
| `PrintFormattedFooter` | `void` | `PdfSettings pdfSettingsByStore, PdfWriter pdfWriter, Rectangle pageSize, Language lang, Font font` | No | Prints a formatted footer with store branding |
| `PrintAddressesAsync` | `Task` | `int vendorId, Language lang, Font titleFont, Order order, Font font, Document doc` | Yes | Prints billing and shipping address blocks |
| `PrintShippingInfoAsync` | `Task` | `Language lang, Order order, Font titleFont, Font font, PdfPTable addressTable` | Yes | Prints the shipping information section |
| `PrintBillingInfoAsync` | `Task` | `int vendorId, Language lang, Font titleFont, Order order, Font font, PdfPTable addressTable` | Yes | Prints the billing information section |
| `PrintQRCodeInfo` | `void` | `Language lang, int id, string transactionId, Font font, PdfPTable addressTable, float size` | No | Prints a QR code with transaction ID into the address table |

---

## 5. ProductAvailabilityService

**Interface:** `IProductAvailabilityService` | **Implementation:** `ProductAvailabilityService`

Manages the `ProductAvailability` records that represent bookable time slots, accommodation nights, appointment sessions, and rental periods. Also handles product attribute parsing for booking forms.

### Query Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetProductAvailabilityIdFromOrderMappingByShoppingCartId` | `int` | `int shoppingCartItemId` | No | Returns the availability ID linked to a shopping cart item via order mapping |
| `GetAllAccommodationAvailabilities` | `List<ProductAvailability>` | `int? productId, DateTime? relatedDate, ProductAvailabilityStatus? status` | No | Returns all accommodation availabilities filtered by product, date, and status |
| `GetAllAccommodationAvailabilitiesForProduct` | `List<ProductAvailability>` | `int productId, DateTime dateFrom, DateTime dateTo` | No | Returns accommodation availabilities for a product within a date range |
| `GetAllAccommodationAvailabilitiesByProduct` | `List<ProductAvailability>` | `int productId, DateTime? dateFrom, DateTime? dateTo` | No | Returns accommodation availabilities for a product with optional date bounds |
| `GetAllAccommodationAvailabilitiesForConfigurationByProduct` | `List<ProductAvailability>` | `int productId, DateTime? date` | No | Returns accommodation configuration availabilities for a product |
| `GetAllAppointmentAvailabilitiesForProduct` | `List<ProductAvailability>` | `int productId, DateTime dateFrom, DateTime dateTo` | No | Returns appointment availabilities for a product within a date range |
| `GetAllAppointmentEventAvailabilities` | `List<ProductAvailability>` | `int? productId, DateTime? relatedDate, ProductAvailabilityStatus? status` | No | Returns appointment event availabilities filtered by product, date, and status |
| `GetAllFutureAppointmentClosedDates` | `List<ProductAvailability>` | `int? productId` | No | Returns all future closed/blocked dates for appointment products |
| `GetAllAppointmentAvailabilityOptionsForProductAsync` | `Task<(List<ProductAvailability>, DateTime? startDate, DateTime? endDate, int step, string color)>` | `int productId, DateTime date` | Yes | Returns appointment availability options and calendar metadata for a product |
| `GetProductAvailabilityByDate` | `ProductAvailability?` | `int productId, DateTime relatedDate, DateTime endDate, out bool isException` | No | Returns a single availability record matching the given date range |
| `GetProductAvailabilityByDateTime` | `ProductAvailability?` | `int productId, DateTime relatedDate, DateTime endDate, out bool isException` | No | Returns a single availability record matching the given date and time range |
| `UseProductRentalConfigurationAsync` | `Task<bool>` | `int productId` | Yes | Returns whether a product uses the rental configuration mode |
| `GetProductAvailabilityByIdAsync` | `Task<ProductAvailability>` | `int id` | Yes | Returns a single availability record by its ID |

### CRUD Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `InsertProductAvailabilityAsync` | `Task<ProductAvailability>` | `ProductAvailability productAvailability` | Yes | Inserts a new availability record |
| `InsertProductAvailabilityAsync` | `Task<ProductAvailability>` | `int productId, DateTime relatedDate, DateTime endDate, ProductAvailabilityStatus status, decimal productCost, string note, int available, int remaining, ProductAvailabilityColor color, string description, string waitingList, int bookingType` | Yes | Inserts a new availability record from individual field values |
| `UpdateProductAvailabilityAsync` | `Task` | `ProductAvailability productAvailability` | Yes | Updates an existing availability record |
| `DeleteProductAvailabilityAsync` | `Task` | `ProductAvailability productAvailability` | Yes | Deletes an availability record by entity |
| `DeleteProductAvailabilityAsync` | `Task` | `int id` | Yes | Deletes an availability record by ID |
| `DeleteAllProductAvailabilityByProductIdAsync` | `Task` | `int productId` | Yes | Deletes all availability records for a given product |

### Price Routines

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetAppointmentProductOptionsPrice` | `int` | `int productId, DateTime relatedDate, DateTime endDate, out decimal totalPrice` | No | Calculates the total price for appointment product options and returns the option count |

### Product Attribute Parsing

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetProductAttributeAccommodationDatesAsync` | `Task<(DateTime? startDate, DateTime? endDate)>` | `Product product, IFormCollection form, List<string> errors` | Yes | Parses accommodation check-in and check-out dates from a product form submission |
| `ParseAppointmentDetails1` | `Task<(DateTime? startDate, int timeIndex, decimal price)>` | `Product product, IFormCollection form` | Yes | Parses a single appointment's date, time slot index, and price from a form |
| `ParseAppointmentDetails2` | `Task<(DateTime? startDate, int timeIndex, decimal price, DateTime? optionDate, int optionTimeIndex, decimal optionPrice)>` | `Product product, Product optionProduct, IFormCollection form` | Yes | Parses a two-slot appointment (main + option) from a form |
| `GetAttributeQuantityOverrideAsync` | `Task<int>` | `Product product, IFormCollection form, string attributeXml` | Yes | Returns a quantity override value from product attributes if applicable |
| `GetProductAttributesXmlAsync` | `Task<string>` | `Product product, Product optionProduct, IFormCollection form, DateTime startDate, List<string> errors` | Yes | Builds the full product attribute XML string from a booking form submission |

---

## 6. ProductOrderMappingService

**Interface:** `IProductOrderMappingService` | **Implementation:** `ProductOrderMappingService`

Manages the mapping between `ProductAvailability` records and order/shopping cart items, enabling availability tracking across the order lifecycle.

### CRUD Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `InsertProductOrderMappingAsync` | `Task<ProductOrderMapping>` | `ProductOrderMapping productOrderMapping` | Yes | Inserts a new product-to-order mapping record |
| `UpdateProductOrderMappingAsync` | `Task` | `ProductOrderMapping productOrderMapping` | Yes | Updates an existing product-to-order mapping record |
| `DeleteProductOrderMappingAsync` | `Task` | `ProductOrderMapping productOrderMapping` | Yes | Deletes a product-to-order mapping by entity |
| `DeleteProductOrderMappingsAsync` | `Task` | `int shoppingCartItemId` | Yes | Deletes all mappings associated with a shopping cart item |

### Query Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetProductOrderMappingsByShoppingCartItemId` | `IList<ProductOrderMapping>` | `int shoppingCartItemId` | No | Returns all mappings for a given shopping cart item |
| `GetProductOrderMappingsByShoppingCartItemIds` | `IList<ProductOrderMapping>` | `int[] shoppingCartItemIds` | No | Returns all mappings for an array of shopping cart item IDs |
| `GetProductOrderMappingsByProductAvailabilityId` | `IList<ProductOrderMapping>` | `int productAvailabilityId` | No | Returns all mappings for a given availability record |
| `GetProductOrderMappingsByOrderItemId` | `IList<ProductOrderMapping>` | `int orderItemId` | No | Returns all mappings for a given order item |
| `GetProductAvailabilityOrderMappingsByShoppingCartItemId` | `IList<ProductAvailabilityOrderMapping>` | `int shoppingCartItemId` | No | Returns availability-order mapping projections for a shopping cart item |
| `GetAllProductOrderMapping` | `IList<ProductOrderMapping>` | _(none)_ | No | Returns all product order mapping records |
| `GetProductOrderMappingByProductAvailabilityOrderItemId` | `int?` | `int productAvailabilityId` | No | Returns the order item ID mapped to a given availability record |
| `GetProductOrderMapping` | `ProductOrderMapping?` | `int productAvailabilityId, int orderItemId` | No | Returns a single mapping by availability ID and order item ID |

### Availability Totals

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetTotalRemainingForProductAvailabilityId` | `int` | `int productAvailabilityId, int totalNumberOfNightSpan` | No | Returns the remaining capacity for an availability slot |
| `GetTotalsForProductAvailabilityId` | `(int, int)` | `IList<ShoppingCartItem> cart, int productAvailabilityId` | No | Returns (booked, remaining) totals for an availability slot from the cart |
| `GetTotalsForProductAvailabilityIdAsync` | `Task<(int, int)>` | `IList<ShoppingCartItem> cart, int productAvailabilityId` | Yes | Async version of `GetTotalsForProductAvailabilityId` |

### Status Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `IsDeleteProductOrderMappingAsync` | `Task` | `int orderItemId` | Yes | Deletes the mapping for an order item if the order is cancelled or refunded |
| `GetProductOrderMappingStatus` | `int` | `int productAvailabilityId, int? orderItemId` | No | Returns the numeric status code for a mapping |
| `GetProductOrderMappingStatusColorAsync` | `Task<string>` | `ProductAvailability aa` | Yes | Returns a CSS colour string representing the current booking status |

---

## 7. ProductTypeExtensionsService

**Interface:** `IProductTypeExtensionsService` | **Implementation:** `ProductTypeExtensionsService`

Manages `ProductTypeExtension` records that store Apollo-specific configuration data (booking type, availability dates, system mode) per product.

### Query Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetAllProductTypeExtensions` | `Task<IPagedList<ProductTypeExtension>>` | `int productId, CoreSystemHelper.SystemMode productTypeId, CoreSystemHelper.RecordType recordTypeId, string? searchProductName, int pageIndex, int pageSize` | Yes | Returns a paged list of product type extension records with optional filters |
| `GetProductTypeExtensionById` | `Task<ProductTypeExtension?>` | `int id` | Yes | Returns a single product type extension record by its ID |
| `GetProductTypeExtensionByProductId` | `ProductTypeExtension?` | `int productId, CoreSystemHelper.RecordType recordTypeId` | No | Returns the first product type extension matching a product and record type |
| `GetProductTypeExtensionByProductId` | `ProductTypeExtension?` | `int productId, CoreSystemHelper.RecordType recordTypeId, CoreSystemHelper.SystemMode productTypeId` | No | Returns the first product type extension matching product, record type, and system mode |
| `GetProductTypeExtensionListByProductId` | `List<ProductTypeExtension?>` | `int productId, CoreSystemHelper.RecordType recordTypeId` | No | Returns all product type extensions for a given product and record type |

### CRUD Methods

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `InsertProductTypeExtension` | `Task` | `ProductTypeExtension productTypeExtension` | Yes | Inserts a new product type extension record |
| `UpdateProductTypeExtension` | `Task` | `ProductTypeExtension productTypeExtension` | Yes | Updates an existing product type extension record |
| `DeleteProductTypeExtension` | `Task` | `ProductTypeExtension productTypeExtension` | Yes | Deletes a product type extension record |

### Utility

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `CheckTableAccess` | `bool` | _(none)_ | No | Returns whether any dependent Apollo plugin (Reservation, OrderWorkflow, EventTickets) is currently installed and using the `ProductTypeExtension` table |

---

## 8. CoreMenuEventConsumer

**Class:** `EventConsumer` (in `CoreMenuEventConsumer.cs`)

Integrates the Apollo Core plugin into the nopCommerce admin navigation menu and handles system warning and page rendering events.

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `CheckAccessAsync` | `Task<bool>` | _(none)_ | Yes | Returns whether the current user has permission to see the Apollo admin menu |
| `GetAdminMenuItemAsync` | `Task<AdminMenuItem>` | `IPlugin plugin` | Yes | Builds and returns the Apollo admin menu item tree |
| `HandleEventAsync` | `Task` | `SystemWarningCreatedEvent eventMessage` | Yes | Handles the system warning event (e.g. checks plugin configuration health) |
| `HandleEventAsync` | `Task` | `PageRenderingEvent eventMessage` | Yes | Handles the page rendering event (e.g. injects scripts or meta tags) |

**Properties:**

| Property | Type | Value | Description |
|---|---|---|---|
| `PluginSystemName` | `string` | `CoreSystemHelper.ApolloDefaults.SystemName` | The system name used to identify this plugin in the menu |
| `InsertType` | `MenuItemInsertType` | `After` | Inserts the menu item after the specified anchor |
| `AfterMenuSystemName` | `string` | `"Help"` | The menu item after which Apollo is inserted |
| `BeforeMenuSystemName` | `string` | `"Local plugins"` | The menu item before which Apollo is inserted |

---

## 9. nopCommerce Service Overrides

These classes extend nopCommerce's built-in services to inject Apollo-specific booking, rental, and appointment logic into the standard e-commerce workflows.

---

### 9.1 CustomCheckoutAttributeFormatter

**Extends:** `CheckoutAttributeFormatter`

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `FormatAttributesAsync` | `Task<string>` | `string attributesXml, Customer customer, Store store, string separator, bool htmlEncode, bool renderHtml, bool allowHyperlinks` | Yes | Overrides attribute formatting to suppress or reformat Apollo booking attributes in checkout summaries |

---

### 9.2 CustomOrderProcessingService

**Extends:** `OrderProcessingService`

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `MoveShoppingCartItemsToOrderItemsAsync` | `Task` | `PlaceOrderContainer details, Order order` | Yes | Overrides cart-to-order conversion to create `ProductOrderMapping` records for Apollo availability slots |
| `CancelOrderAsync` | `Task` | `Order order, bool notifyCustomer` | Yes | Overrides order cancellation to release Apollo availability slots |
| `MarkOrderAsPaidAsync` | `Task` | `Order order` | Yes | Overrides the paid status transition to update Apollo availability records |

---

### 9.3 CustomOrderReportService

**Extends:** `OrderReportService`

No public method overrides. This class is reserved for future Apollo-specific order reporting customisations.

---

### 9.4 CustomPriceCalculationService

**Extends:** `PriceCalculationService`

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetFinalPriceAsync` | `Task<(decimal priceWithoutDiscounts, decimal finalPrice, decimal appliedDiscountAmount, List<Discount> appliedDiscounts)>` | `Product product, Customer customer, Store store, decimal additionalCharge, bool includeDiscounts, int quantity, DateTime? rentalStartDate, DateTime? rentalEndDate, ...` | Yes | Overrides final price calculation to apply Apollo booking-period pricing and group price rules |

---

### 9.5 CustomPriceFormatter

**Extends:** `PriceFormatter`

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `FormatRentalProductPeriodAsync` | `Task<string>` | `Product product, string price` | Yes | Overrides rental period price formatting to display Apollo-specific booking period labels |

---

### 9.6 CustomProductAttributeFormatter

**Extends:** `ProductAttributeFormatter`

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `FormatAttributesAsync` | `Task<string>` | `Product product, string attributesXml, Customer customer, Store store, string separator, bool htmlEncode, bool renderHtml, bool allowHyperlinks, bool showInAdmin` | Yes | Overrides attribute formatting to render Apollo booking attributes (dates, times, options) in a human-readable format |

---

### 9.7 CustomProductAttributeParser

**Extends:** `ProductAttributeParser`

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `IsConditionMetAsync` | `Task<bool?>` | `ProductAttributeMapping pam, string selectedAttributesXml` | Yes | Overrides attribute condition evaluation to handle Apollo booking attribute dependencies |
| `ParseRentalDates` | `void` | `Product product, IFormCollection form, out DateTime? startDate, out DateTime? endDate` | No | Overrides rental date parsing to extract Apollo booking dates from form submissions |
| `GetProductAttributesXmlAsync` | `Task<string>` | `Product product, IFormCollection form, List<string> errors` | Yes | Overrides attribute XML building to incorporate Apollo booking form data |

---

### 9.8 CustomProductService

**Extends:** `ProductService`

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetRentalPeriods` | `int` | `Product product, DateTime startDate, DateTime endDate` | No | Overrides rental period calculation to use Apollo booking configuration |
| `FormatRentalDate` | `string?` | `Product product, DateTime date` | No | Overrides rental date formatting to use Apollo localisation settings |

---

### 9.9 CustomShoppingCartService

**Extends:** `ShoppingCartService`

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `GetShoppingCartWarningsAsync` | `Task<IList<string>>` | `IList<ShoppingCartItem> shoppingCart, string checkoutAttributesXml, bool validateCheckoutAttributes` | Yes | Overrides cart-level validation to include Apollo availability and booking rule checks |
| `GetShoppingCartItemWarningsAsync` | `Task<IList<string>>` | `Customer customer, ShoppingCartType shoppingCartType, Product product, int storeId, string attributesXml, decimal customerEnteredPrice, DateTime? rentalStartDate, DateTime? rentalEndDate, int quantity, bool addRequiredProducts, int shoppingCartItemId, bool getStandardWarnings, bool getAttributesWarnings, bool getGiftCardWarnings, bool getRequiredProductWarnings, bool getRentalWarnings` | Yes | Overrides item-level validation to check Apollo availability, booking conflicts, and capacity |
| `GetShoppingCartItemAvailabilityWarnings` | `Task<IList<string>>` | `Product product, int quantity, int shoppingCartItemId` | Yes | Returns Apollo-specific availability warnings for a cart item |
| `DeleteShoppingCartItemAsync` | `Task` | `ShoppingCartItem shoppingCartItem, bool resetCheckoutData, bool ensureOnlyActiveCheckoutAttributes` | Yes | Overrides cart item deletion to release Apollo availability reservations |
| `ClearShoppingCartAsync` | `Task` | `Customer customer, int storeId` | Yes | Overrides cart clearing to release all Apollo availability reservations |
| `DeleteExpiredShoppingCartItemsAsync` | `Task<int>` | `DateTime olderThanUtc` | Yes | Overrides expired item cleanup to release Apollo availability reservations |
| `UpdateShoppingCartItemAsync` | `Task<IList<string>>` | `Customer customer, int shoppingCartItemId, string attributesXml, decimal customerEnteredPrice, DateTime? rentalStartDate, DateTime? rentalEndDate, int quantity, bool resetCheckoutData` | Yes | Overrides cart item update to re-validate and re-reserve Apollo availability |
| `MigrateShoppingCartAsync` | `Task` | `Customer fromCustomer, Customer toCustomer, bool includeCouponCodes` | Yes | Overrides cart migration (guest-to-registered) to transfer Apollo availability reservations |
| `GetUnitPriceAsync` | `Task<(decimal unitPrice, decimal discountAmount, List<Discount> appliedDiscounts)>` | `Product product, Customer customer, Store store, ShoppingCartType shoppingCartType, int quantity, string attributesXml, decimal customerEnteredPrice, DateTime? rentalStartDate, DateTime? rentalEndDate, bool includeDiscounts` | Yes | Overrides unit price calculation to apply Apollo booking-period pricing |
| `GetSubTotalAsync` | `Task<(decimal subTotal, decimal discountAmount, List<Discount> appliedDiscounts, int? maximumDiscountQty)>` | `ShoppingCartItem shoppingCartItem, bool includeDiscounts` | Yes | Overrides subtotal calculation to apply Apollo group pricing and booking rules |

---

### 9.10 CustomWorkflowMessageService

**Extends:** `WorkflowMessageService`

| Method | Return Type | Parameters | Async | Description |
|---|---|---|---|---|
| `SendOrderPlacedCustomerNotificationAsync` | `Task<IList<int>>` | `Order order, int languageId, string? attachmentFilePath, string? attachmentFileName` | Yes | Overrides the order placed notification to attach Apollo booking confirmation documents |
| `SendOrderCompletedCustomerNotificationAsync` | `Task<IList<int>>` | `Order order, int languageId, string? attachmentFilePath, string? attachmentFileName` | Yes | Overrides the order completed notification to attach Apollo booking documents |
| `SendOrderCancelledCustomerNotificationAsync` | `Task<IList<int>>` | `Order order, int languageId` | Yes | Overrides the order cancelled notification to include Apollo booking cancellation details |

---

## Licence

Private — Select Systems International. All rights reserved.
