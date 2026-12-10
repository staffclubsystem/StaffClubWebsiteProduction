using Nop.Core;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Core.Events;
using Nop.Core.Infrastructure;
using Nop.Services.Affiliates;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Stores;

using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Workflow message service
/// </summary>
public partial class CustomWorkflowMessageService : WorkflowMessageService
{

    #region Fields

    protected readonly INopFileProvider _fileProvider;
    protected readonly ISettingService _settingService;

    #endregion

    #region Ctor

    public CustomWorkflowMessageService(CommonSettings commonSettings,
        EmailAccountSettings emailAccountSettings,
        IAddressService addressService,
        IAffiliateService affiliateService,
        ICustomerService customerService,
        IEmailAccountService emailAccountService,
        IEventPublisher eventPublisher,
        ILanguageService languageService,
        ILocalizationService localizationService,
        IMessageTemplateService messageTemplateService,
        IMessageTokenProvider messageTokenProvider,
        IOrderService orderService,
        IProductService productService,
        IQueuedEmailService queuedEmailService,
        IStoreContext storeContext,
        IStoreService storeService,
        ITokenizer tokenizer,
        MessagesSettings messagesSettings,
        INopFileProvider fileProvider,
        ISettingService settingService) : base(commonSettings,
            emailAccountSettings,
            addressService,
            affiliateService,
            customerService,
            emailAccountService,
            eventPublisher,
            languageService,
            localizationService,
            messageTemplateService,
            messageTokenProvider,
            orderService,
            productService,
            queuedEmailService,
            storeContext,
            storeService,
            tokenizer,
            messagesSettings)
    {
        _fileProvider = fileProvider;
        _settingService = settingService;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    #endregion

    #region Order workflow

    /// <summary>
    /// Sends an order placed notification to a customer
    /// </summary>
    /// <param name="order">Order instance</param>
    /// <param name="languageId">Message language identifier</param>
    /// <param name="attachmentFilePath">Attachment file path</param>
    /// <param name="attachmentFileName">Attachment file name. If specified, then this file name will be sent to a recipient. Otherwise, "AttachmentFilePath" name will be used.</param>
    /// <returns>Queued email identifier</returns>
    public async override Task<IList<int>> SendOrderPlacedCustomerNotificationAsync(Order order, int languageId,
        string? attachmentFilePath = null, string? attachmentFileName = null)
    {
        ArgumentNullException.ThrowIfNull(order);

        var store = await _storeService.GetStoreByIdAsync(order.StoreId) ?? await _storeContext.GetCurrentStoreAsync();
        languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

        //Get settings for order
        var apolloCoreSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(store.Id);

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        bool accommodation = false;
        bool booking = false;
        bool appointment = false;
        bool rental = false;
        bool eventTicket = false;
        bool associateMembership = false;
        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);

        foreach (var oi in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(oi.ProductId);
            if (apolloCoreSettings.AssociateMembershipProductId > 0 &&
                oi.ProductId == apolloCoreSettings.AssociateMembershipProductId)
                associateMembership = true;
            else if (apolloCoreService.IsAccommodation(product) ||
                apolloCoreService.IsCalendarRental(product) ||
                apolloCoreService.IsAccommodationOptions(product) || 
                apolloCoreService.IsReservationSite(product))
                accommodation = true;
            else if (apolloCoreService.IsBooking(product))
                booking = true;
            else if (apolloCoreService.IsAppointment(product) || 
                     apolloCoreService.IsAppointmentEvent(product) ||
                     apolloCoreService.IsOptionBooking(product) ||
                     apolloCoreService.IsGeneralEvent(product))
                appointment = true;
            else if (apolloCoreService.IsRental(product))
                rental = true;
            else if (apolloCoreService.IsEventTicket(product))
                eventTicket = true;

            if (attachmentFilePath == null)
            {
                attachmentFileName = await apolloCoreService.GetProductEmailAttachmentAsync(product.Id);
                if (!string.IsNullOrEmpty(attachmentFileName))
                    attachmentFilePath = _fileProvider.MapPath(apolloCoreSettings.AttachFileLocation);
            }
        }

        var messageTemplates = new List<MessageTemplate>();
        if (associateMembership)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderPlaced.CustomerNotification.Membership.Associate", store.Id)).ToList();
        else if (accommodation)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderPlaced.CustomerNotification.Accommodation", store.Id)).ToList();
        else if (booking)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderPlaced.CustomerNotification.Booking", store.Id)).ToList();
        else if (appointment)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderPlaced.CustomerNotification.Appointment", store.Id)).ToList();
        else if (rental)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderPlaced.CustomerNotification.Rental", store.Id)).ToList();
        else if (eventTicket)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderPlaced.CustomerNotification.EventTicket", store.Id)).ToList();
        else
            return await base.SendOrderPlacedCustomerNotificationAsync(order, languageId, attachmentFilePath, attachmentFileName);

        if (!messageTemplates.Any())
            return new List<int>();

        //tokens
        var commonTokens = new List<Token>();
        await _messageTokenProvider.AddOrderTokensAsync(commonTokens, order, languageId);
        await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, order.CustomerId);

        var status = await messageTemplates.SelectAwait(async messageTemplate =>
        {
            //email account
            var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

            var tokens = new List<Token>(commonTokens);
            await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);

            //event notification
            await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);

            var toEmail = billingAddress.Email;
            var toName = $"{billingAddress.FirstName} {billingAddress.LastName}";

            return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName,
                attachmentFilePath, attachmentFileName);

        }).ToListAsync();

        return (status);
    }

    /// <summary>
    /// Sends an order completed notification to a customer
    /// </summary>
    /// <param name="order">Order instance</param>
    /// <param name="languageId">Message language identifier</param>
    /// <param name="attachmentFilePath">Attachment file path</param>
    /// <param name="attachmentFileName">Attachment file name. If specified, then this file name will be sent to a recipient. Otherwise, "AttachmentFilePath" name will be used.</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the queued email identifier
    /// </returns>
    public override async Task<IList<int>> SendOrderCompletedCustomerNotificationAsync(Order order, int languageId,
        string? attachmentFilePath = null, string? attachmentFileName = null)
    {
        ArgumentNullException.ThrowIfNull(order);

        var store = await _storeService.GetStoreByIdAsync(order.StoreId) ?? await _storeContext.GetCurrentStoreAsync();
        languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

        //Get settings for order
        var apolloCoreSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(store.Id);

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        bool accommodation = false;
        bool booking = false;
        bool appointment = false;
        bool rental = false;
        bool eventTicket = false;
        bool associateMembership = false;
        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
        var fullDistributionList = new List<string>();
        var allEVoucher = orderItems.Count > 0;

        foreach (var oi in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(oi.ProductId);
            if (apolloCoreSettings.AssociateMembershipProductId > 0 &&
                oi.ProductId == apolloCoreSettings.AssociateMembershipProductId)
                associateMembership = true;
            else if (apolloCoreService.IsAccommodation(product) ||
                apolloCoreService.IsCalendarRental(product) ||
                apolloCoreService.IsAccommodationOptions(product) || 
                apolloCoreService.IsReservationSite(product))
                accommodation = true;
            else if (apolloCoreService.IsBooking(product))
                booking = true;
            else if (apolloCoreService.IsAppointment(product) ||
                     apolloCoreService.IsAppointmentEvent(product) ||
                     apolloCoreService.IsOptionBooking(product) ||
                     apolloCoreService.IsGeneralEvent(product))
                appointment = true;
            else if (apolloCoreService.IsRental(product))
                rental = true;
            else if (apolloCoreService.IsEventTicket(product))
                eventTicket = true;

            if (!apolloCoreService.IsEVoucher(product))
                allEVoucher = false;

            if (attachmentFilePath == null)
            {
                attachmentFileName = await apolloCoreService.GetProductEmailAttachmentAsync(product.Id);
                if (!string.IsNullOrEmpty(attachmentFileName))
                    attachmentFilePath = _fileProvider.MapPath(apolloCoreSettings.AttachFileLocation);
            }

            var distributionList = await apolloCoreService.GetProductEmailDistributionListAsync(product.Id);
            foreach (var item in distributionList)
            {
                if (!fullDistributionList.Contains(item))
                    fullDistributionList.Add(item);
            }
        }

        var messageTemplates = new List<MessageTemplate>();
        if (associateMembership)
        {
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.CustomerNotification.Membership.Associate", store.Id)).ToList();
            if (string.IsNullOrEmpty(attachmentFilePath))
            {
                var pdfService = EngineContext.Current.Resolve<IPdfService>();

                attachmentFilePath = await pdfService.SaveOrderPdfToDiskAsync(order);
                attachmentFileName = $"associatemembership_{order.CustomerId}_{DateTime.Now:yyyy-MM-dd}.pdf";
            }
        }
        else if (accommodation)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.CustomerNotification.Accommodation", store.Id)).ToList();
        else if (booking)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.CustomerNotification.Booking", store.Id)).ToList();
        else if (appointment)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.CustomerNotification.Appointment", store.Id)).ToList();
        else if (rental)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.CustomerNotification.Rental", store.Id)).ToList();
        else if (eventTicket)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.CustomerNotification.EventTicket", store.Id)).ToList();
        else if (allEVoucher && order.ShippingStatus == ShippingStatus.Delivered)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.CustomerNotification.eVoucher", store.Id)).ToList();
        else
            return await base.SendOrderCompletedCustomerNotificationAsync(order, languageId, attachmentFilePath, attachmentFileName);

        if (!messageTemplates.Any())
            return new List<int>();

        //tokens
        var commonTokens = new List<Token>();
        await _messageTokenProvider.AddOrderTokensAsync(commonTokens, order, languageId);
        await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, order.CustomerId);

        var status = await messageTemplates.SelectAwait(async messageTemplate =>
        {
            //email account
            var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

            var tokens = new List<Token>(commonTokens);
            await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);

            //event notification
            await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);

            var toEmail = billingAddress.Email;
            var toName = $"{billingAddress.FirstName} {billingAddress.LastName}";

            return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName,
                attachmentFilePath, attachmentFileName);

        }).ToListAsync();

        messageTemplates = new List<MessageTemplate>();
        if (accommodation)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.EmailListNotification.Accommodation", store.Id)).ToList();
        else if (booking)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.EmailListNotification.Booking", store.Id)).ToList();
        else if (appointment)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.EmailListNotification.Appointment", store.Id)).ToList();
        else if (rental)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.EmailListNotification.Rental", store.Id)).ToList();
        else if (eventTicket)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCompleted.EmailListNotification.EventTicket", store.Id)).ToList();

        foreach (var item in fullDistributionList)
        {
            //tokens
            commonTokens = new List<Token>();
            await _messageTokenProvider.AddOrderTokensAsync(commonTokens, order, languageId);
            await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, order.CustomerId);

            status = await messageTemplates.SelectAwait(async messageTemplate =>
            {
            //email account
            var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

                var tokens = new List<Token>(commonTokens);
                await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);

            //event notification
            await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

                var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);

                var toEmail = item;
                var toName = "Distribution List Member";

                return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName,
                    attachmentFilePath, attachmentFileName);

            }).ToListAsync();
        }

        return status;

    }

    /// <summary>
    /// Sends an order cancelled notification to a customer
    /// </summary>
    /// <param name="order">Order instance</param>
    /// <param name="languageId">Message language identifier</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the queued email identifier
    /// </returns>
    public override async Task<IList<int>> SendOrderCancelledCustomerNotificationAsync(Order order, int languageId)
    {
        ArgumentNullException.ThrowIfNull(order);

        var store = await _storeService.GetStoreByIdAsync(order.StoreId) ?? await _storeContext.GetCurrentStoreAsync();
        languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

        //Get settings for order
        var apolloCoreSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(store.Id);

        var apolloCoreService = EngineContext.Current.Resolve<IApolloCoreService>();

        bool accommodation = false;
        bool booking = false;
        bool appointment = false;
        bool rental = false;
        bool eventTicket = false;
        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
        var fullDistributionList = new List<string>();

        foreach (var oi in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(oi.ProductId);
            if (apolloCoreService.IsAccommodation(product) ||
                apolloCoreService.IsCalendarRental(product) ||
                apolloCoreService.IsAccommodationOptions(product) ||
                apolloCoreService.IsReservationSite(product))
                accommodation = true;
            else if (apolloCoreService.IsBooking(product))
                booking = true;
            else if (apolloCoreService.IsAppointment(product) ||
                     apolloCoreService.IsAppointmentEvent(product) ||
                     apolloCoreService.IsOptionBooking(product) ||
                     apolloCoreService.IsGeneralEvent(product))
                appointment = true;
            else if (apolloCoreService.IsRental(product))
                rental = true;
            else if (apolloCoreService.IsEventTicket(product))
                eventTicket = true;

            var distributionList = await apolloCoreService.GetProductEmailDistributionListAsync(product.Id);
            foreach (var item in distributionList)
            {
                if (!fullDistributionList.Contains(item))
                    fullDistributionList.Add(item);
            }
        }

        var messageTemplates = new List<MessageTemplate>();
        if (accommodation)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCancelled.CustomerNotification.Accommodation", store.Id)).ToList();
        else if (booking)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCancelled.CustomerNotification.Booking", store.Id)).ToList();
        else if (appointment)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCancelled.CustomerNotification.Appointment", store.Id)).ToList();
        else if (rental)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCancelled.CustomerNotification.Rental", store.Id)).ToList();
        else if (eventTicket)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCancelled.CustomerNotification.EventTicket", store.Id)).ToList();
        else
            return await base.SendOrderCancelledCustomerNotificationAsync(order, languageId);

        if (!messageTemplates.Any())
            return new List<int>();

        //tokens
        var commonTokens = new List<Token>();
        await _messageTokenProvider.AddOrderTokensAsync(commonTokens, order, languageId);
        await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, order.CustomerId);

        var status = await messageTemplates.SelectAwait(async messageTemplate =>
        {
            //email account
            var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

            var tokens = new List<Token>(commonTokens);
            await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);

            //event notification
            await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);

            var toEmail = billingAddress.Email;
            var toName = $"{billingAddress.FirstName} {billingAddress.LastName}";

            return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName);

        }).ToListAsync();

        messageTemplates = new List<MessageTemplate>();
        if (accommodation)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCancelled.EmailListNotification.Accommodation", store.Id)).ToList();
        else if (booking)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCancelled.EmailListNotification.Booking", store.Id)).ToList();
        else if (appointment)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCancelled.EmailListNotification.Appointment", store.Id)).ToList();
        else if (rental)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCancelled.EmailListNotification.Rental", store.Id)).ToList();
        else if (rental)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderCancelled.EmailListNotification.EventTicket", store.Id)).ToList();

        foreach (var item in fullDistributionList)
        {
            //tokens
            commonTokens = new List<Token>();
            await _messageTokenProvider.AddOrderTokensAsync(commonTokens, order, languageId);
            await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, order.CustomerId);

            status = await messageTemplates.SelectAwait(async messageTemplate =>
            {
                //email account
                var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

                var tokens = new List<Token>(commonTokens);
                await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);

                //event notification
                await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

                var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);

                var toEmail = item;
                var toName = "Distribution List Member";

                return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName);

            }).ToListAsync();
        }

        return (status);
    }

    #endregion

}
