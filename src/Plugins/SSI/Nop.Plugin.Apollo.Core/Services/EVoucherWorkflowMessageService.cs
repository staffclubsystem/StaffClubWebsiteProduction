using System.Text;
using Nop.Core;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Orders;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Infrastructure;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Messages;
using Nop.Services.Orders;

namespace Nop.Plugin.Apollo.Core.Services;

public class EVoucherWorkflowMessageService : WorkflowMessageService, IEVoucherWorkflowMessageService
{
    private readonly IApolloCoreService _apolloCoreService;
    private readonly ITicketService _ticketService;
    private readonly INopFileProvider _fileProvider;
    private readonly IAddressService _addressService;

    public EVoucherWorkflowMessageService(
        Nop.Core.Domain.Common.CommonSettings commonSettings,
        EmailAccountSettings emailAccountSettings,
        IAddressService addressService,
        Nop.Services.Affiliates.IAffiliateService affiliateService,
        ICustomerService customerService,
        IEmailAccountService emailAccountService,
        Nop.Core.Events.IEventPublisher eventPublisher,
        Nop.Services.Localization.ILanguageService languageService,
        Nop.Services.Localization.ILocalizationService localizationService,
        IMessageTemplateService messageTemplateService,
        IMessageTokenProvider messageTokenProvider,
        IOrderService orderService,
        IProductService productService,
        IQueuedEmailService queuedEmailService,
        IStoreContext storeContext,
        Nop.Services.Stores.IStoreService storeService,
        ITokenizer tokenizer,
        MessagesSettings messagesSettings,
        IApolloCoreService apolloCoreService,
        ITicketService ticketService,
        INopFileProvider fileProvider)
        : base(commonSettings, emailAccountSettings, addressService, affiliateService, customerService,
            emailAccountService, eventPublisher, languageService, localizationService, messageTemplateService,
            messageTokenProvider, orderService, productService, queuedEmailService, storeContext, storeService,
            tokenizer, messagesSettings)
    {
        _apolloCoreService = apolloCoreService;
        _ticketService = ticketService;
        _fileProvider = fileProvider;
        _addressService = addressService;
    }

    public virtual async Task<IList<int>> SendEVoucherOrderCompletedCustomerNotificationAsync(Order order, int languageId)
    {
        ArgumentNullException.ThrowIfNull(order);

        var store = await _storeService.GetStoreByIdAsync(order.StoreId) ?? await _storeContext.GetCurrentStoreAsync();
        languageId = await EnsureLanguageIsActiveAsync(languageId, store.Id);

        var messageTemplates = await GetActiveMessageTemplatesAsync(
            EVoucherDefaults.CompletedCustomerNotificationTemplateName, store.Id);
        if (!messageTemplates.Any())
            return new List<int>();

        var barcodeHtml = await BuildBarcodeLinksHtmlAsync(order);
        string attachmentFilePath = null;
        string attachmentFileName = null;

        var pdfPath = _fileProvider.MapPath($"~/{EVoucherDefaults.VoucherPdfRelativeFolder}/voucher_{order.OrderGuid}_{DateTime.Now:yyyy-MM-dd-HH-mm-ss}.pdf");
        if (_fileProvider.FileExists(pdfPath))
        {
            attachmentFilePath = pdfPath;
            attachmentFileName = _fileProvider.GetFileName(pdfPath);
        }

        var commonTokens = new List<Token>();
        await _messageTokenProvider.AddOrderTokensAsync(commonTokens, order, languageId);
        await _messageTokenProvider.AddCustomerTokensAsync(commonTokens, order.CustomerId);
        commonTokens.Add(new Token("EVoucher.BarcodeList", barcodeHtml, true));

        var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);

        return await messageTemplates.SelectAwait(async messageTemplate =>
        {
            var emailAccount = await GetEmailAccountOfMessageTemplateAsync(messageTemplate, languageId);

            var tokens = new List<Token>(commonTokens);
            await _messageTokenProvider.AddStoreTokensAsync(tokens, store, emailAccount, languageId);
            await _eventPublisher.MessageTokensAddedAsync(messageTemplate, tokens);

            var toEmail = billingAddress?.Email;
            var toName = billingAddress != null
                ? $"{billingAddress.FirstName} {billingAddress.LastName}"
                : string.Empty;

            if (string.IsNullOrWhiteSpace(toEmail))
                return 0;

            return await SendNotificationAsync(messageTemplate, emailAccount, languageId, tokens, toEmail, toName,
                attachmentFilePath, attachmentFileName);
        }).ToListAsync();
    }

    protected virtual async Task<string> BuildBarcodeLinksHtmlAsync(Order order)
    {
        var sb = new StringBuilder();
        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);

        foreach (var orderItem in orderItems)
        {
            if (!await _apolloCoreService.IsEVoucherAsync(orderItem.ProductId))
                continue;

            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            if (product == null || string.IsNullOrWhiteSpace(product.Sku))
                continue;

            sb.Append("<div><strong>");
            sb.Append(System.Net.WebUtility.HtmlEncode(product.Name));
            sb.Append("</strong><br />");

            var tickets = await _ticketService.GetTicketsByOrderIdAndSkuAsync(order.Id, product.Sku);
            if (tickets.Count == 0)
            {
                sb.Append("<span style=\"font-family:arial;color: red\"><strong>Barcode list unavailable</strong></span><br />");
            }
            else
            {
                foreach (var ticket in tickets)
                {
                    sb.Append("<span style=\"font-family:arial;color: red\">Barcode: ");
                    sb.AppendFormat("<a class=\"link\" href=\"{0}\">{1}</a></span><br />",
                        System.Net.WebUtility.HtmlEncode(ticket.Link ?? string.Empty),
                        System.Net.WebUtility.HtmlEncode(ticket.BarCode ?? string.Empty));
                }
            }

            sb.Append("</div>");
        }

        return sb.ToString();
    }
}
