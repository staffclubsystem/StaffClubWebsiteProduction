using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Messages;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Services.Customers;
using Nop.Services.Messages;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class ClubWorkflowMessageService : WorkflowMessageService
{
    public ClubWorkflowMessageService(
        Nop.Core.Domain.Common.CommonSettings commonSettings,
        EmailAccountSettings emailAccountSettings,
        Nop.Services.Common.IAddressService addressService,
        Nop.Services.Affiliates.IAffiliateService affiliateService,
        ICustomerService customerService,
        IEmailAccountService emailAccountService,
        Nop.Core.Events.IEventPublisher eventPublisher,
        Nop.Services.Localization.ILanguageService languageService,
        Nop.Services.Localization.ILocalizationService localizationService,
        IMessageTemplateService messageTemplateService,
        IMessageTokenProvider messageTokenProvider,
        Nop.Services.Orders.IOrderService orderService,
        Nop.Services.Catalog.IProductService productService,
        IQueuedEmailService queuedEmailService,
        Nop.Core.IStoreContext storeContext,
        Nop.Services.Stores.IStoreService storeService,
        ITokenizer tokenizer,
        MessagesSettings messagesSettings)
        : base(commonSettings, emailAccountSettings, addressService, affiliateService, customerService,
            emailAccountService, eventPublisher, languageService, localizationService, messageTemplateService,
            messageTokenProvider, orderService, productService, queuedEmailService, storeContext, storeService,
            tokenizer, messagesSettings)
    {
    }

    public virtual async Task<IList<int>> SendCustomerAccountRequestMessageAsync(Customer customer, int languageId)
    {
        ArgumentNullException.ThrowIfNull(customer);

        var store = await _storeContext.GetCurrentStoreAsync();
        languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

        var messageTemplates = await GetActiveMessageTemplatesAsync(
            ClubMembershipDefaults.AccountRequestTemplateName, store.Id);
        if (!messageTemplates.Any())
            return new List<int>();

        var commonTokens = new List<Token>();
        await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, customer);

        return await messageTemplates.SelectAwait(async messageTemplate =>
        {
            var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

            var tokens = new List<Token>(commonTokens);
            await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);

            await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

            var (toEmail, toName) = await GetStoreOwnerNameAndEmailAsync(emailAccount);

            var (replyToEmail, replyToName) = await GetCustomerReplyToNameAndEmailAsync(messageTemplate, customer);

            return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName,
                replyToEmailAddress: replyToEmail, replyToName: replyToName);
        }).ToListAsync();
    }
}
