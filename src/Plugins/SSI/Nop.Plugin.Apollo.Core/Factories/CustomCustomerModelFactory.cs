using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Forums;
using Nop.Core.Domain.Gdpr;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Tax;
using Nop.Core.Domain.Vendors;
using Nop.Services.Authentication.External;
using Nop.Services.Authentication.MultiFactor;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Gdpr;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Seo;
using Nop.Services.Configuration;
using Nop.Services.Stores;
using Nop.Services.Security;
using Nop.Services.Attributes;
using Nop.Web.Models.Customer;
using Nop.Web.Factories;

using Nop.Plugin.Apollo.Core.Models;
using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.Core.Factories;

/// <summary>
/// Represents the customer model factory
/// </summary>
public partial class CustomCustomerModelFactory : CustomerModelFactory
{

    #region Fields

    protected readonly ISettingService _settingService;
    protected readonly ApolloCoreSettings _apolloCoreSettings;

    #endregion

    #region Ctor

    public CustomCustomerModelFactory(AddressSettings addressSettings,
        CaptchaSettings captchaSettings,
        CatalogSettings catalogSettings,
        CommonSettings commonSettings,
        CustomerSettings customerSettings,
        DateTimeSettings dateTimeSettings,
        ExternalAuthenticationSettings externalAuthenticationSettings,
        ForumSettings forumSettings,
        GdprSettings gdprSettings,
        IAddressModelFactory addressModelFactory,
        IAuthenticationPluginManager authenticationPluginManager,
        ICountryService countryService,
        IAttributeParser<CustomerAttribute, CustomerAttributeValue> customerAttributeParser,
        IAttributeService<CustomerAttribute, CustomerAttributeValue> customerAttributeService,
        ICustomerService customerService,
        IDateTimeHelper dateTimeHelper,
        IExternalAuthenticationModelFactory externalAuthenticationModelFactory,
        IExternalAuthenticationService externalAuthenticationService,
        IGdprService gdprService,
        IGenericAttributeService genericAttributeService,
        ILocalizationService localizationService,
        IMultiFactorAuthenticationPluginManager multiFactorAuthenticationPluginManager,
        INewsLetterSubscriptionService newsLetterSubscriptionService,
        INewsLetterSubscriptionTypeService newsLetterSubscriptionTypeService,
        IOrderService orderService,
        IPermissionService permissionService,
        IPictureService pictureService,
        IProductService productService,
        IReturnRequestService returnRequestService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        IStoreMappingService storeMappingService,
        IUrlRecordService urlRecordService,
        IWorkContext workContext,
        MediaSettings mediaSettings,
        OrderSettings orderSettings,
        RewardPointsSettings rewardPointsSettings,
        SecuritySettings securitySettings,
        TaxSettings taxSettings,
        VendorSettings vendorSettings,
        ISettingService settingService,
        ApolloCoreSettings apolloCoreSettings) : base(addressSettings,
            captchaSettings,
            catalogSettings,
            commonSettings,
            customerSettings,
            dateTimeSettings,
            externalAuthenticationSettings,
            forumSettings,
            gdprSettings,
            addressModelFactory,
            customerAttributeParser,
            customerAttributeService,
            authenticationPluginManager,
            countryService,
            customerService,
            dateTimeHelper,
            externalAuthenticationModelFactory,
            externalAuthenticationService,
            gdprService,
            genericAttributeService,
            localizationService,
            multiFactorAuthenticationPluginManager,
            newsLetterSubscriptionService,
            newsLetterSubscriptionTypeService,
            orderService,
            permissionService,
            pictureService,
            productService,
            returnRequestService,
            stateProvinceService,
            storeContext,
            storeMappingService,
            urlRecordService,
            workContext,
            mediaSettings,
            orderSettings,
            rewardPointsSettings,
            securitySettings,
            taxSettings,
            vendorSettings)
    {
        _settingService = settingService;
        _apolloCoreSettings = apolloCoreSettings;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Prepare the customer navigation model
    /// </summary>
    /// <param name="selectedTabId">Identifier of the selected tab</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer navigation model
    /// </returns>
    public override async Task<CustomerNavigationModel> PrepareCustomerNavigationModelAsync(int selectedTabId = 0)
    {

        var model = await base.PrepareCustomerNavigationModelAsync(selectedTabId);
        var navItems = model.CustomerNavigationItems;

        // Apollo : add Customer Calendar to menu
        if (_apolloCoreSettings.Enabled && _apolloCoreSettings.DisplayCustomerCalendar)
        {
            navItems.Insert(
                navItems.IndexOf(navItems.SingleOrDefault(n => n.Tab == (int)CustomerNavigationEnum.Orders)),
                new CustomerNavigationItemModel
                {
                    RouteName = "Nop.Plugin.Apollo.Core.CustomerCalendar",
                    Title = await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Account.CustomerCalendar"),
                    Tab = (int)CustomCustomerNavigationEnum.CustomerCalendar,
                    ItemClass = "customer-calendar"
                });
        }

        model.SelectedTab = (int)(CustomCustomerNavigationEnum)selectedTabId;

        return model;
    }

    #endregion
}