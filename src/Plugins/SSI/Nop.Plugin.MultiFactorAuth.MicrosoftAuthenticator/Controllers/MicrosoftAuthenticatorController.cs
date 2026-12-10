using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;

using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;
using Nop.Web.Framework.Mvc.ModelBinding;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Models;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Services;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Settings;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Controllers;

[AutoValidateAntiforgeryToken]
[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
public class MicrosoftAuthenticatorController : BasePluginController
{
    #region Fields

    protected readonly MicrosoftAuthenticatorService _microsoftAuthenticatorService;
    protected readonly MicrosoftAuthenticatorSettings _microsoftAuthenticatorSettings;
    protected readonly ICustomerService _customerService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly ILocalizationService _localizationService;
    protected readonly INotificationService _notificationService;
    protected readonly IPermissionService _permissionService;
    protected readonly ISettingService _settingService;
    protected readonly IWorkContext _workContext;
    protected readonly IDataProtector _dataProtector;

    #endregion

    #region Ctor 

    public MicrosoftAuthenticatorController(MicrosoftAuthenticatorService MicrosoftAuthenticatorService,
        MicrosoftAuthenticatorSettings MicrosoftAuthenticatorSettings,
        ICustomerService customerService,
        IGenericAttributeService genericAttributeService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        IPermissionService permissionService,
        ISettingService settingService,
        IWorkContext workContext,
        IDataProtectionProvider dataProtectionProvider
    )
    {
        _microsoftAuthenticatorService = MicrosoftAuthenticatorService;
        _microsoftAuthenticatorSettings = MicrosoftAuthenticatorSettings;
        _customerService = customerService;
        _genericAttributeService = genericAttributeService;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _permissionService = permissionService;
        _settingService = settingService;
        _workContext = workContext;
        _dataProtector = dataProtectionProvider.CreateProtector("MFA.TrustedDevice");
    }

    #endregion

    #region Methods

    [CheckPermission(StandardPermission.Configuration.MANAGE_MULTIFACTOR_AUTHENTICATION_METHODS)]
    public async Task<IActionResult> Configure()
    {
        //prepare model
        var model = new ConfigurationModel
        {
            QRPixelsPerModule = _microsoftAuthenticatorSettings.QRPixelsPerModule,
            BusinessPrefix = _microsoftAuthenticatorSettings.BusinessPrefix,
            TrustedDeviceDays = _microsoftAuthenticatorSettings.TrustedDeviceDays,
        };
        model.MicrosoftAuthenticatorSearchModel.HideSearchBlock = await _genericAttributeService
            .GetAttributeAsync<bool>(await _workContext.GetCurrentCustomerAsync(), AuthenticatorDefaults.HideSearchBlockAttribute);

        return View("~/Plugins/SSI.MultiFactorAuth.MicrosoftAuthenticator/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_MULTIFACTOR_AUTHENTICATION_METHODS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        if (!ModelState.IsValid)
            return await Configure();

        //set new settings values
        _microsoftAuthenticatorSettings.QRPixelsPerModule = model.QRPixelsPerModule;
        _microsoftAuthenticatorSettings.BusinessPrefix = model.BusinessPrefix;
        _microsoftAuthenticatorSettings.TrustedDeviceDays = model.TrustedDeviceDays;
        await _settingService.SaveSettingAsync(_microsoftAuthenticatorSettings);

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await Configure();
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Configuration.MANAGE_MULTIFACTOR_AUTHENTICATION_METHODS)]
    public async Task<IActionResult> MicrosoftAuthenticatorList(MicrosoftAuthenticatorSearchModel searchModel)
    {
        //get MicrosoftAuthenticator configuration records
        var configurations = await _microsoftAuthenticatorService.GetPagedConfigurationsAsync(searchModel.SearchEmail,
            searchModel.Page - 1, searchModel.PageSize);
        var model = new MicrosoftAuthenticatorListModel().PrepareToGrid(searchModel, configurations, () =>
        {
            //fill in model values from the configuration
            return configurations.Select(configuration => new MicrosoftAuthenticatorModel
            {
                Id = configuration.Id,
                Customer = configuration.Customer,
                SecretKey = configuration.SecretKey
            });
        });

        return Json(model);
    }

    [HttpPost]
    public async Task<IActionResult> MicrosoftAuthenticatorDelete(MicrosoftAuthenticatorModel model)
    {
        if (!ModelState.IsValid)
            return ErrorJson(ModelState.SerializeErrors());

        //delete configuration
        var configuration = await _microsoftAuthenticatorService.GetConfigurationByIdAsync(model.Id);

        if (configuration == null)
            return new NullJsonResult();

        await _microsoftAuthenticatorService.DeleteConfigurationAsync(configuration);

        var customer = await _customerService.GetCustomerByEmailAsync(configuration.Customer) ??
            await _customerService.GetCustomerByUsernameAsync(configuration.Customer);

        if (customer != null)
            await _genericAttributeService.SaveAttributeAsync(customer, NopCustomerDefaults.SelectedMultiFactorAuthenticationProviderAttribute, string.Empty);

        return new NullJsonResult();
    }
   
    #endregion
}