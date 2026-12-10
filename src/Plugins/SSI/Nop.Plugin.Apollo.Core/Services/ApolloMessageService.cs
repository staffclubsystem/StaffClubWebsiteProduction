using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Events;
using Nop.Core.Infrastructure;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Orders;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Stores;

using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Workflow message service
/// </summary>
public partial class ApolloMessageService : IApolloMessageService
{

    #region Fields

    protected readonly EmailAccountSettings _emailAccountSettings;
    protected readonly IAddressService _addressService;
    protected readonly IEmailAccountService _emailAccountService;
    protected readonly IEventPublisher _eventPublisher;
    protected readonly ILanguageService _languageService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IMessageTemplateService _messageTemplateService;
    protected readonly IMessageTokenProvider _messageTokenProvider;
    protected readonly IOrderService _orderService;
    protected readonly IQueuedEmailService _queuedEmailService;
    protected readonly IStoreContext _storeContext;
    protected readonly IStoreService _storeService;
    protected readonly ITokenizer _tokenizer;
    protected readonly INopFileProvider _fileProvider;
    protected readonly ISettingService _settingService;
    protected readonly IProductService _productService;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IApolloCoreService _apolloCoreService;

    #endregion

    #region Ctor

    public ApolloMessageService(EmailAccountSettings emailAccountSettings,
        IAddressService addressService,
        IEmailAccountService emailAccountService,
        IEventPublisher eventPublisher,
        ILanguageService languageService,
        ILocalizationService localizationService,
        IMessageTemplateService messageTemplateService,
        IMessageTokenProvider messageTokenProvider,
        IOrderService orderService,
        IQueuedEmailService queuedEmailService,
        IStoreContext storeContext,
        IStoreService storeService,
        ITokenizer tokenizer, 
        INopFileProvider fileProvider,
        ISettingService settingService,
        IProductService productService,
        IProductAttributeService productAttributeService,
        IApolloCoreService apolloCoreService)
    {
        _emailAccountSettings = emailAccountSettings;
        _addressService = addressService;
        _emailAccountService = emailAccountService;
        _eventPublisher = eventPublisher;
        _languageService = languageService;
        _localizationService = localizationService;
        _messageTemplateService = messageTemplateService;
        _messageTokenProvider = messageTokenProvider;
        _orderService = orderService;
        _queuedEmailService = queuedEmailService;
        _storeContext = storeContext;
        _storeService = storeService;
        _tokenizer = tokenizer;
        _fileProvider = fileProvider;
        _settingService = settingService;
        _productService = productService;
        _productAttributeService = productAttributeService;
        _apolloCoreService = apolloCoreService;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    #endregion

    #region Apollo Messages

    /// <summary>
    /// Sends an order placed notification to a customer
    /// </summary>
    /// <param name="order">Order instance</param>
    /// <param name="languageId">Message language identifier</param>
    /// <param name="attachmentFilePath">Attachment file path</param>
    /// <param name="attachmentFileName">Attachment file name. If specified, then this file name will be sent to a recipient. Otherwise, "AttachmentFilePath" name will be used.</param>
    /// <returns>Queued email identifier</returns>
    public async virtual Task<IList<int>> SendOrderReminderCustomerNotificationAsync(Order order, int languageId,
        string? attachmentFilePath = null, string? attachmentFileName = null)
    {
        ArgumentNullException.ThrowIfNull(order);

        var store = await _storeService.GetStoreByIdAsync(order.StoreId) ?? await _storeContext.GetCurrentStoreAsync();
        languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

        //Get settings for order
        var apolloCoreSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(store.Id);

        bool accommodation = false;
        bool booking = false;
        bool appointment = false;
        bool rental = false;
        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);

        foreach (var oi in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(oi.ProductId);
            if (_apolloCoreService.IsAccommodation(product) ||
                _apolloCoreService.IsCalendarRental(product) ||
                _apolloCoreService.IsAccommodationOptions(product) ||
                _apolloCoreService.IsReservationSite(product))
                accommodation = true;
            else if (_apolloCoreService.IsBooking(product))
                booking = true;
            else if (_apolloCoreService.IsAppointment(product) || 
                     _apolloCoreService.IsAppointmentEvent(product) ||
                     _apolloCoreService.IsOptionBooking(product) ||
                     _apolloCoreService.IsGeneralEvent(product))
                appointment = true;
            else if (_apolloCoreService.IsRental(product))
                rental = true;

            if (attachmentFilePath == null)
            {
                attachmentFileName = await _apolloCoreService.GetProductEmailAttachmentAsync(product.Id);
                if (!string.IsNullOrEmpty(attachmentFileName))
                    attachmentFilePath = _fileProvider.MapPath(apolloCoreSettings.AttachFileLocation);
            }
        }

        var messageTemplates = new List<MessageTemplate>();
        if (accommodation)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderReminder.CustomerNotification.Accommodation", store.Id)).ToList();
        else if (booking)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderReminder.CustomerNotification.Booking", store.Id)).ToList();
        else if (appointment)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderReminder.CustomerNotification.Appointment", store.Id)).ToList();
        else if (rental)
            messageTemplates = (await GetActiveMessageTemplatesAsync("OrderReminder.CustomerNotification.Rental", store.Id)).ToList();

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

    public async Task<string?> GetProductEmailAttachmentAsync(int productId)
    {
        string? file = null;

        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var documentLink = (await _productAttributeService.GetAllProductAttributesAsync()).Where(name => name.Name.Equals("Document Link")).FirstOrDefault();
            var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentProduct != null && documentLink != null)
            {
                var productAttributeMapping = (await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(parentProduct.Id))
                    .Where(attr => attr.ProductAttributeId == documentLink.Id);
                var firstMapping = productAttributeMapping.FirstOrDefault();
                if (firstMapping != null)
                    file = firstMapping.DefaultValue;
            }
        }

        return file;
    }

    /// <summary>
    /// Ensure language is active
    /// </summary>
    /// <param name="languageId">Language identifier</param>
    /// <param name="storeId">Store identifier</param>
    /// <returns>Return a value language identifier</returns>
    protected virtual async Task<int> EnsureLanguageIsActiveAsync(int languageId, int storeId)
    {
        //load language by specified ID
        var language = await _languageService.GetLanguageByIdAsync(languageId);

        if (language == null || !language.Published)
        {
            //load any language from the specified store
            language = (await _languageService.GetAllLanguagesAsync(storeId: storeId)).FirstOrDefault();
        }

        if (language == null || !language.Published)
        {
            //load any language
            language = (await _languageService.GetAllLanguagesAsync()).FirstOrDefault();
        }

        if (language == null)
            throw new Exception("No active language could be loaded");

        return language.Id;
    }

    /// <summary>
    /// Get active message templates by the name
    /// </summary>
    /// <param name="messageTemplateName">Message template name</param>
    /// <param name="storeId">Store identifier</param>
    /// <returns>List of message templates</returns>
    protected virtual async Task<IList<MessageTemplate>> GetActiveMessageTemplatesAsync(string messageTemplateName, int storeId)
    {
        //get message templates by the name
        var messageTemplates = await _messageTemplateService.GetMessageTemplatesByNameAsync(messageTemplateName, storeId);

        //no template found
        if (messageTemplates == null || !messageTemplates.Any())
            return new List<MessageTemplate>();

        //filter active templates
        messageTemplates = messageTemplates.Where(messageTemplate => messageTemplate.IsActive).ToList();

        return messageTemplates;
    }

    /// <summary>
    /// Get EmailAccount to use with a message templates
    /// </summary>
    /// <param name="messageTemplate">Message template</param>
    /// <param name="languageId">Language identifier</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the emailAccount
    /// </returns>
    protected virtual async Task<EmailAccount> GetEmailAccountOfMessageTemplateAsync(MessageTemplate messageTemplate, int languageId)
    {
        var emailAccountId = await _localizationService.GetLocalizedAsync(messageTemplate, mt => mt.EmailAccountId, languageId);
        //some 0 validation (for localizable "Email account" dropdownlist which saves 0 if "Standard" value is chosen)
        if (emailAccountId == 0)
            emailAccountId = messageTemplate.EmailAccountId;

        var emailAccount = (await _emailAccountService.GetEmailAccountByIdAsync(emailAccountId) ?? await _emailAccountService.GetEmailAccountByIdAsync(_emailAccountSettings.DefaultEmailAccountId)) ??
                           (await _emailAccountService.GetAllEmailAccountsAsync()).FirstOrDefault();
        if (emailAccount is null)
            throw new InvalidOperationException("No EmailAccount could be loaded.");

        return emailAccount;
    }

    /// <summary>
    /// Send notification
    /// </summary>
    /// <param name="messageTemplate">Message template</param>
    /// <param name="emailAccount">Email account</param>
    /// <param name="languageId">Language identifier</param>
    /// <param name="tokens">Tokens</param>
    /// <param name="toEmailAddress">Recipient email address</param>
    /// <param name="toName">Recipient name</param>
    /// <param name="attachmentFilePath">Attachment file path</param>
    /// <param name="attachmentFileName">Attachment file name</param>
    /// <param name="replyToEmailAddress">"Reply to" email</param>
    /// <param name="replyToName">"Reply to" name</param>
    /// <param name="fromEmail">Sender email. If specified, then it overrides passed "emailAccount" details</param>
    /// <param name="fromName">Sender name. If specified, then it overrides passed "emailAccount" details</param>
    /// <param name="subject">Subject. If specified, then it overrides subject of a message template</param>
    /// <returns>Queued email identifier</returns>
    public virtual async Task<int> SendNotificationAsync(MessageTemplate messageTemplate,
        EmailAccount emailAccount, int languageId, IEnumerable<Token> tokens,
        string toEmailAddress, string toName,
        string? attachmentFilePath = null, string? attachmentFileName = null,
        string? replyToEmailAddress = null, string? replyToName = null,
        string? fromEmail = null, string? fromName = null, string? subject = null)
    {
        ArgumentNullException.ThrowIfNull(messageTemplate);

        ArgumentNullException.ThrowIfNull(emailAccount);

        //retrieve localized message template data
        var bcc = await _localizationService.GetLocalizedAsync(messageTemplate, mt => mt.BccEmailAddresses, languageId);
        if (string.IsNullOrEmpty(subject))
            subject = await _localizationService.GetLocalizedAsync(messageTemplate, mt => mt.Subject, languageId);
        var body = await _localizationService.GetLocalizedAsync(messageTemplate, mt => mt.Body, languageId);

        //Replace subject and body tokens 
        var subjectReplaced = _tokenizer.Replace(subject, tokens, false);
        var bodyReplaced = _tokenizer.Replace(body, tokens, true);

        //limit name length
        toName = CommonHelper.EnsureMaximumLength(toName, 300);

        var email = new QueuedEmail
        {
            Priority = QueuedEmailPriority.High,
            From = !string.IsNullOrEmpty(fromEmail) ? fromEmail : emailAccount.Email,
            FromName = !string.IsNullOrEmpty(fromName) ? fromName : emailAccount.DisplayName,
            To = toEmailAddress,
            ToName = toName,
            ReplyTo = replyToEmailAddress,
            ReplyToName = replyToName,
            CC = string.Empty,
            Bcc = bcc,
            Subject = subjectReplaced,
            Body = bodyReplaced,
            AttachmentFilePath = attachmentFilePath,
            AttachmentFileName = attachmentFileName,
            AttachedDownloadId = messageTemplate.AttachedDownloadId,
            CreatedOnUtc = DateTime.UtcNow,
            EmailAccountId = emailAccount.Id,
            DontSendBeforeDateUtc = !messageTemplate.DelayBeforeSend.HasValue ? null
                : (DateTime?)(DateTime.UtcNow + TimeSpan.FromHours(messageTemplate.DelayPeriod.ToHours(messageTemplate.DelayBeforeSend.Value)))
        };

        await _queuedEmailService.InsertQueuedEmailAsync(email);

        return email.Id;
    }

    #endregion

}
