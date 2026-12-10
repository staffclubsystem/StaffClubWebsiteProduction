using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Core.Domain;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Forums;
using Nop.Core.Domain.Gdpr;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Tax;
using Nop.Core.Events;
using Nop.Services.Authentication;
using Nop.Services.Authentication.External;
using Nop.Services.Authentication.MultiFactor;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.ExportImport;
using Nop.Services.Gdpr;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Tax;
using Nop.Web.Factories;

using Nop.Plugin.Apollo.Core.Models;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Security;
using Nop.Services.Attributes;

namespace Nop.Plugin.Apollo.Core.Controllers.Public;

public partial class CustomCustomerController : Web.Controllers.CustomerController
{

    #region Fields

    protected readonly IApolloCoreService _apolloCoreService;

    #endregion

    #region Ctor

    public CustomCustomerController(AddressSettings addressSettings,
        CaptchaSettings captchaSettings,
        CustomerSettings customerSettings,
        DateTimeSettings dateTimeSettings,
        IDownloadService downloadService,
        ForumSettings forumSettings,
        GdprSettings gdprSettings,
        HtmlEncoder htmlEncoder,
        IAttributeParser<AddressAttribute, AddressAttributeValue> addressAttributeParser,
        IAttributeParser<CustomerAttribute, CustomerAttributeValue> customerAttributeParser,
        IAttributeService<CustomerAttribute, CustomerAttributeValue> customerAttributeService,
        IAddressModelFactory addressModelFactory,
        IAddressService addressService,
        IAuthenticationService authenticationService,
        ICountryService countryService,
        ICurrencyService currencyService,
        ICustomerActivityService customerActivityService,
        ICustomerModelFactory customerModelFactory,
        ICustomerRegistrationService customerRegistrationService,
        ICustomerService customerService,
        IEventPublisher eventPublisher,
        IExportManager exportManager,
        IExternalAuthenticationService externalAuthenticationService,
        IGdprService gdprService,
        IGenericAttributeService genericAttributeService,
        IGiftCardService giftCardService,
        ILocalizationService localizationService,
        ILogger logger,
        IMultiFactorAuthenticationPluginManager multiFactorAuthenticationPluginManager,
        INewsLetterSubscriptionService newsLetterSubscriptionService,
        INotificationService notificationService,
        IOrderService orderService,
        IPermissionService permissionService,
        IPictureService pictureService,
        IPriceFormatter priceFormatter,
        IProductService productService,
        IShoppingCartService shoppingCartService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        ITaxService taxService,
        IWebHelper webHelper,
        IWorkContext workContext,
        IWorkflowMessageService workflowMessageService,
        LocalizationSettings localizationSettings,
        MediaSettings mediaSettings,
        MultiFactorAuthenticationSettings multiFactorAuthenticationSettings,
        StoreInformationSettings storeInformationSettings,
        TaxSettings taxSettings,
        IApolloCoreService apolloCoreService) : base(addressSettings,
            captchaSettings,
            customerSettings,
            dateTimeSettings,
            forumSettings,
            gdprSettings,
            htmlEncoder,
            addressModelFactory,
            addressService,
            addressAttributeParser,
            customerAttributeParser,
            customerAttributeService,
            authenticationService,
            countryService,
            currencyService,
            customerActivityService,
            customerModelFactory,
            customerRegistrationService,
            customerService,
            downloadService,
            eventPublisher,
            exportManager,
            externalAuthenticationService,
            gdprService,
            genericAttributeService,
            giftCardService,
            localizationService,
            logger,
            multiFactorAuthenticationPluginManager,
            newsLetterSubscriptionService,
            notificationService,
            orderService,
            permissionService,
            pictureService,
            priceFormatter,
            productService,
            stateProvinceService,
            storeContext,
            taxService,
            workContext,
            workflowMessageService,
            localizationSettings,
            mediaSettings,
            multiFactorAuthenticationSettings,
            storeInformationSettings,
            taxSettings)
    {
        _apolloCoreService = apolloCoreService;
    }

    #endregion

    #region Methods

    public virtual async Task<IActionResult> CustomerCalendar()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (!(await _customerService.IsRegisteredAsync(customer)))
            return Challenge();

        var model = new CustomerCalendarModel();

        model.EventId = 0;

        return View("~/Plugins/SSI.Apollo.Core/Views/FrontView/CustomerCalendar.cshtml", model);
    }

    [IgnoreAntiforgeryToken]
    [HttpPost, ActionName("GoToCustomerOrder")]
    public async Task<IActionResult> GoToCustomerOrder(int id)
    {
        if (id == 0)
            return Json(new { Success = false });

        var orderItem = await _orderService.GetOrderItemByIdAsync(id);
        if (orderItem == null)
            return Json(new { Success = false });

        //try to get an order with the specified id
        var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);        
        if (order == null)
            return Json(new { Success = false });

        return Json(new { Id = order.Id });
    }

    [IgnoreAntiforgeryToken]
    [HttpPost, ActionName("GetCustomerCalendarLocale")]
    public async Task<IActionResult> GetCustomerCalendarLocale()
    {
        string locale = await _apolloCoreService.GetProductLanguageLocaleAsync();
        return Content(locale);
    }

    #endregion

}