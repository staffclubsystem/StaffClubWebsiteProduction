using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;

using Nop.Core;
using Nop.Core.Domain;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Vendors;
using Nop.Core.Events;
using Nop.Core.Http;
using Nop.Services.Attributes;
using Nop.Services.Blogs;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Html;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.News;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Stores;

namespace Nop.Services.Messages;

/// <summary>
/// Message token provider
/// </summary>
public partial class CustomMessageTokenProvider : MessageTokenProvider
{
    #region Fields

    protected readonly IAttributeService<CustomerAttribute, CustomerAttributeValue> _customerAttributeService;
    protected readonly IAttributeParser<CustomerAttribute, CustomerAttributeValue> _customerAttributeParser;
    protected readonly IPictureService _pictureService;

    #endregion

    #region Ctor

    public CustomMessageTokenProvider(CatalogSettings catalogSettings,
        CurrencySettings currencySettings,
        IActionContextAccessor actionContextAccessor,
        IAddressService addressService,
        IAttributeFormatter<AddressAttribute, AddressAttributeValue> addressAttributeFormatter,
        IAttributeFormatter<CustomerAttribute, CustomerAttributeValue> customerAttributeFormatter,
        IAttributeFormatter<VendorAttribute, VendorAttributeValue> vendorAttributeFormatter,
        IBlogService blogService,
        ICountryService countryService,
        ICurrencyService currencyService,
        ICustomerService customerService,
        IDateTimeHelper dateTimeHelper,
        IEventPublisher eventPublisher,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        IHtmlFormatter htmlFormatter,
        ILanguageService languageService,
        ILocalizationService localizationService,
        ILogger logger,
        INewsService newsService,
        IOrderService orderService,
        IPaymentPluginManager paymentPluginManager,
        IPaymentService paymentService,
        IPriceFormatter priceFormatter,
        IPictureService pictureService,
        IProductService productService,
        IRewardPointService rewardPointService,
        IShipmentService shipmentService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        IStoreService storeService,
        IUrlHelperFactory urlHelperFactory,
        IUrlRecordService urlRecordService,
        IWorkContext workContext,
        MessageTemplatesSettings templatesSettings,
        PaymentSettings paymentSettings,
        StoreInformationSettings storeInformationSettings,
        TaxSettings taxSettings,
        IAttributeService<CustomerAttribute, CustomerAttributeValue> customerAttributeService,
        IAttributeParser<CustomerAttribute, CustomerAttributeValue> customerAttributeParser) : base(catalogSettings,
            currencySettings,
            actionContextAccessor,
            addressService,
            addressAttributeFormatter,
            customerAttributeFormatter,
            vendorAttributeFormatter,
            blogService,
            countryService,
            currencyService,
            customerService,
            dateTimeHelper,
            eventPublisher,
            genericAttributeService,
            giftCardService,
            htmlFormatter,
            languageService,
            localizationService,
            logger,
            newsService,
            orderService,
            paymentPluginManager,
            paymentService,
            priceFormatter,
            productService,
            rewardPointService,
            shipmentService,
            stateProvinceService,
            storeContext,
            storeService,
            urlHelperFactory,
            urlRecordService,
            workContext,
            templatesSettings,
            paymentSettings,
            storeInformationSettings, 
            taxSettings)
    {
        _customerAttributeService = customerAttributeService;
        _customerAttributeParser = customerAttributeParser;
        _pictureService = pictureService;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Add customer tokens
    /// </summary>
    /// <param name="tokens">List of already added tokens</param>
    /// <param name="customer">Customer</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task AddCustomerTokensAsync(IList<Token> tokens, Customer customer)
    {
        tokens.Add(new Token("Customer.Email", customer.Email));
        tokens.Add(new Token("Customer.Username", customer.Username));
        tokens.Add(new Token("Customer.FullName", await _customerService.GetCustomerFullNameAsync(customer)));
        tokens.Add(new Token("Customer.FirstName", customer.FirstName));
        tokens.Add(new Token("Customer.LastName", customer.LastName));
        tokens.Add(new Token("Customer.VatNumber", customer.VatNumber));
        tokens.Add(new Token("Customer.VatNumberStatus", ((VatNumberStatus)customer.VatNumberStatusId).ToString()));

        var customAttributesXml = customer.CustomCustomerAttributesXML;
        var formatAttributes = await _customerAttributeFormatter.FormatAttributesAsync(customAttributesXml);
        tokens.Add(new Token("Customer.CustomAttributes", formatAttributes, true));

        var msn = string.Empty;
        var customerAttributes = await _customerAttributeService.GetAllAttributesAsync();
        foreach (var attribute in customerAttributes)
        {
            if (attribute.Name.Equals("Member Number", StringComparison.InvariantCultureIgnoreCase))
            {
                var enteredText = _customerAttributeParser.ParseValues(customAttributesXml, attribute.Id);
                msn = enteredText.FirstOrDefault()?.ToString();    
                break;
            }
        }
       
        tokens.Add(new Token("Customer.MemberServiceNumber", msn, true));

        //note: we do not use SEO friendly URLS for these links because we can get errors caused by having .(dot) in the URL (from the email address)
        var passwordRecoveryUrl = await RouteUrlAsync(routeName: NopRouteNames.Standard.PASSWORD_RECOVERY_CONFIRM, routeValues: new { token = await _genericAttributeService.GetAttributeAsync<string>(customer, NopCustomerDefaults.PasswordRecoveryTokenAttribute), guid = customer.CustomerGuid });
        var accountActivationUrl = await RouteUrlAsync(routeName: NopRouteNames.Standard.ACCOUNT_ACTIVATION, routeValues: new { token = await _genericAttributeService.GetAttributeAsync<string>(customer, NopCustomerDefaults.AccountActivationTokenAttribute), guid = customer.CustomerGuid });
        var emailRevalidationUrl = await RouteUrlAsync(routeName: NopRouteNames.Standard.EMAIL_REVALIDATION, routeValues: new { token = await _genericAttributeService.GetAttributeAsync<string>(customer, NopCustomerDefaults.EmailRevalidationTokenAttribute), guid = customer.CustomerGuid });
        
        tokens.Add(new Token("Customer.PasswordRecoveryURL", passwordRecoveryUrl, true));
        tokens.Add(new Token("Customer.AccountActivationURL", accountActivationUrl, true));
        tokens.Add(new Token("Customer.EmailRevalidationURL", emailRevalidationUrl, true));
        tokens.Add(new Token("Customer.Company", customer.Company));

        //event notification
        await _eventPublisher.EntityTokensAddedAsync(customer, tokens);
    }


    /// <summary>
    /// Add product tokens
    /// </summary>
    /// <param name="tokens">List of already added tokens</param>
    /// <param name="product">Product</param>
    /// <param name="languageId">Language identifier</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public override async Task AddProductTokensAsync(IList<Token> tokens, Product product, int languageId)
    {
        tokens.Add(new Token("Product.ID", product.Id));
        tokens.Add(new Token("Product.Name", await _localizationService.GetLocalizedAsync(product, x => x.Name, languageId)));
        tokens.Add(new Token("Product.ShortDescription", await _localizationService.GetLocalizedAsync(product, x => x.ShortDescription, languageId), true));
        tokens.Add(new Token("Product.FullDescription", await _localizationService.GetLocalizedAsync(product, x => x.FullDescription, languageId), true));
        tokens.Add(new Token("Product.SKU", product.Sku));
        tokens.Add(new Token("Product.StockQuantity", await _productService.GetTotalStockQuantityAsync(product)));

        var seName = await _urlRecordService.GetSeNameAsync(product);
        var productUrl = await RouteUrlAsync(routeName: "ProductDetails", routeValues: new { SeName = seName });
        tokens.Add(new Token("Product.ProductURLForCustomer", productUrl, true));

        var pictures = await _pictureService.GetPicturesByProductIdAsync(product.Id, 1);
        var picture = pictures.FirstOrDefault();
        var pictureUrl = picture != null
            ? (await _pictureService.GetPictureUrlAsync(picture, 550)).Url
            : await _pictureService.GetDefaultPictureUrlAsync(550);
        tokens.Add(new Token("Product.Image", pictureUrl, true));

        //event notification
        await _eventPublisher.EntityTokensAddedAsync(product, tokens);
    }

    #endregion
}