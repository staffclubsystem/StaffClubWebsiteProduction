using System.Diagnostics;
using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Localization;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Models;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Web.Areas.Admin.Controllers;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Infrastructure.Mapper.Extensions;
using Nop.Web.Areas.Admin.Models.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.Core.Controllers;

public class ApolloCoreController : BasePluginController
{

    #region Fields

    protected readonly IWorkContext _workContext;
    protected readonly ICurrencyService _currencyService;
    protected readonly ICustomerService _customerService;
    protected readonly ICustomerActivityService _customerActivityService;
    protected readonly ILocalizationService _localizationService;
    protected readonly INotificationService _notificationService;
    protected readonly IOrderService _orderService;
    protected readonly IPermissionService _permissionService;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;
    protected readonly IStaticCacheManager _cacheManager;
    protected readonly IBaseAdminModelFactory _baseAdminModelFactory;
    protected readonly INopFileProvider _fileProvider; 
    protected readonly IApolloCorePlugin _apolloCorePlugin;
    protected readonly IApolloCorePluginManager _apolloCorePluginManager;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly ICoreModelFactory _coreModelFactory;
    protected readonly ApolloCoreSettings _apolloCoreSettings;

    #endregion

    #region Ctor

    public ApolloCoreController(IWorkContext workContext,
        ICurrencyService currencyService,
        ICustomerService customerService,
        ICustomerActivityService customerActivityService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        IOrderService orderService,
        IPermissionService permissionService,
        IPriceFormatter priceFormatter,
        ISettingService settingService,
        IStoreContext storeContext,
        IStaticCacheManager cacheManager,
        IBaseAdminModelFactory baseAdminModelFactory,  
        INopFileProvider fileProvider,
        IApolloCorePlugin apolloCorePlugin,
        IApolloCorePluginManager apolloCorePluginManager, 
        IApolloCoreService apolloCoreService,
        ICoreModelFactory coreModelFactory,
        ApolloCoreSettings apolloCoreSettings)
    {
        _workContext = workContext;
        _currencyService = currencyService;
        _customerService = customerService;
        _customerActivityService = customerActivityService;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _orderService = orderService;
        _priceFormatter = priceFormatter;
        _permissionService = permissionService;
        _settingService = settingService;
        _storeContext = storeContext;
        _cacheManager = cacheManager;
        _baseAdminModelFactory = baseAdminModelFactory;
        _fileProvider = fileProvider;
        _apolloCorePlugin = apolloCorePlugin;
        _apolloCorePluginManager = apolloCorePluginManager;
        _apolloCoreService = apolloCoreService;
        _coreModelFactory = coreModelFactory;
        _apolloCoreSettings = apolloCoreSettings;
    }

    #endregion

    #region Utility

    protected async Task LogEditOrder(int orderId)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId);

        await _customerActivityService.InsertActivityAsync("EditOrder",
            string.Format(await _localizationService.GetResourceAsync("ActivityLog.EditOrder"), order.CustomOrderNumber), order);
    }

    public async Task<IActionResult> ConvertCurrencyToCurrentStore(decimal total = 0)
    {
        var currency = await _workContext.GetWorkingCurrencyAsync();

        var totalBookingPrice = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(total, currency);
        var totalBookingPrice_wc = await _priceFormatter.FormatPriceAsync(totalBookingPrice);
        return Json(new { TotalBookingPrice = totalBookingPrice_wc });
    }

    public async Task<IActionResult> FormatCurrencyForCurrentStore(decimal total = 0)
    {
        var totalBookingPrice_wc = await _priceFormatter.FormatPriceAsync(total);
        return Json(new { TotalBookingPrice = totalBookingPrice_wc });
    }

    #endregion

    #region Configure Methods

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Configure()
    {
        var model = new ConfigureModel();

        model = await _coreModelFactory.PrepareConfigurationModel(model);

        return View("~/Plugins/SSI.Apollo.Core/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<IActionResult> Configure(ConfigureModel model)
    {

        var errors = ModelState.Values.Where(v => v.Errors.Count > 0);

        if (!ModelState.IsValid)
            return await Configure();

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(storeScope);

        bool install = apolloConfigSettings.Enabled;
        bool enabled = model.Enabled;
        if (!enabled)
        {
            bool access = await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Configure, model.PublicKey, model.PrivateKey);
            if (!access)
                model.Enabled = enabled = false;
        }

        bool modelEnabled = apolloConfigSettings.Enabled;

        apolloConfigSettings.PublicKey = model.PublicKey;

        apolloConfigSettings.Enabled = model.Enabled;
        apolloConfigSettings.DeleteTablesOnUninstall = model.DeleteTablesOnUninstall; 
        apolloConfigSettings.DeleteConfigurationDataOnUninstall = model.DeleteConfigurationDataOnUninstall;
        apolloConfigSettings.TestMode = model.TestMode;
        apolloConfigSettings.AttachFileLocation = model.AttachFileLocation;
        apolloConfigSettings.UseCustomTemplatesAjaxCart = model.UseCustomTemplatesAjaxCart;
        apolloConfigSettings.DisplayQuantityEntry = model.DisplayQuantityEntry;
        apolloConfigSettings.DisplayCustomerCalendar = model.DisplayCustomerCalendar; 
        apolloConfigSettings.OnlyBookOneProductType = model.OnlyBookOneProductType;
        apolloConfigSettings.DisplayCartAfterAddingProduct = model.DisplayCartAfterAddingProduct;
        apolloConfigSettings.SeparateProductBookings = model.SeparateProductBookings;
        apolloConfigSettings.AutomaticallyCancelOrders = model.AutomaticallyCancelOrders;
        apolloConfigSettings.SendOrderReminders = model.SendOrderReminders;
        apolloConfigSettings.BeforeEndBookings = model.BeforeEndBookings;
        apolloConfigSettings.OrderReminderDays = model.OrderReminderDays;
        apolloConfigSettings.ReminderCheckTime = model.ReminderCheckTime;
        apolloConfigSettings.GroupPriceDoNotDisplayZero = model.GroupPriceDoNotDisplayZero;
        apolloConfigSettings.ProductsAllowMultipleAttributes = model.ProductsAllowMultipleAttributes;
        apolloConfigSettings.ReportFirstNameProductAttributeId = model.ReportFirstNameProductAttributeId;
        apolloConfigSettings.ReportLastNameProductAttributeId = model.ReportLastNameProductAttributeId;
        apolloConfigSettings.UseDateSelector = model.UseDateSelector;
        apolloConfigSettings.DefaultStartLeadtime = model.DefaultStartLeadtime;
        apolloConfigSettings.DefaultEndLeadtime = model.DefaultEndLeadtime;
        apolloConfigSettings.DefaultLookaheadDays = model.DefaultLookaheadDays;
        apolloConfigSettings.AssociateMembershipProductId = model.AssociateMembershipProductId;
        apolloConfigSettings.AssociateInvoiceLeadPeriodDays = model.AssociateInvoiceLeadPeriodDays > 0
            ? model.AssociateInvoiceLeadPeriodDays
            : 14;
        apolloConfigSettings.CampaignCss = model.CampaignCss ?? string.Empty;

        string str = "";
        if (model.ProductAttributeIds != null && model.ProductAttributeIds.Count() > 0)
        {
            str = string.Join(",", model.ProductAttributeIds);
        }
        apolloConfigSettings.ProductAttributeIds = str;

        // Default Store Settings
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.PublicKey, 0, false);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.DeleteTablesOnUninstall);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.DeleteConfigurationDataOnUninstall);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.TestMode);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.UseCustomTemplatesAjaxCart);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.ReportFirstNameProductAttributeId);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.ReportLastNameProductAttributeId);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.AssociateMembershipProductId);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.AssociateInvoiceLeadPeriodDays);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.CampaignCss);

        // Multi Store Settings
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.Enabled, model.Enabled_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.ProductAttributeIds, model.ProductAttributeId_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.AttachFileLocation, model.AttachFileLocation_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.OnlyBookOneProductType, model.OnlyBookOneProductType_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.SeparateProductBookings, model.SeparateProductBookings_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DisplayQuantityEntry, model.DisplayQuantityEntry_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DisplayCartAfterAddingProduct, model.DisplayCartAfterAddingProduct_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DisplayCustomerCalendar, model.DisplayCustomerCalendar_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.AutomaticallyCancelOrders, model.AutomaticallyCancelOrders_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.SendOrderReminders, model.SendOrderReminders_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.OrderReminderDays, model.OrderReminderDays_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.BeforeEndBookings, model.BeforeEndBookings_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.ReminderCheckTime, model.ReminderCheckTime_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.GroupPriceDoNotDisplayZero, model.GroupPriceDoNotDisplayZero_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.OnlyBookOneProductType, model.OnlyBookOneProductType_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DisplayQuantityEntry, model.DisplayQuantityEntry_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.ProductsAllowMultipleAttributes, model.ProductsAllowMultipleAttributes_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.UseDateSelector, model.UseDateSelector_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DefaultStartLeadtime, model.DefaultStartLeadtime_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DefaultEndLeadtime, model.DefaultEndLeadtime_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DefaultLookaheadDays, model.DefaultLookaheadDays_OverrideForStore, storeScope, true);

        // Only install sample data for Default Store

        //now clear settings cache
        await _cacheManager.ClearAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));
        return await Configure();
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost, ActionName("Configure")]
    [FormValueRequired("Generate")]

    /// <returns>A task that represents the asynchronous operation</returns>
    public async Task<IActionResult> Generate(ConfigureModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Configuration.MANAGE_LANGUAGES))
            return AccessDeniedView();

        try
        {
            var xml = await _apolloCoreService.ExportResourcesToXmlAsync(await _workContext.GetWorkingLanguageAsync());
            return File(Encoding.UTF8.GetBytes(xml), "application/xml", "Apollo_language_pack.xml");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("Configure");
        }
    }

    #endregion

    #region Manage Methods

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Manage()
    {
        var model = new ManagementModel();

        //var localResources = _apolloCorePlugin.GetPluginResources();
        //await _localizationService.AddOrUpdateLocaleResourceAsync(localResources);

        model = await _coreModelFactory.PrepareManagementModel(model);

        return View("~/Plugins/SSI.Apollo.Core/Views/Manage/Manage.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Manage(ConfigureModel model)
    {

        if (await _apolloCoreService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
        {
            if (!ModelState.IsValid)
                return await Manage();

            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(storeScope);

        }

        return await Manage();
    }

    #endregion

    #region Resources

    //[CheckPermission(ApolloCorePermissionProvider.MANAGE_CONFIGURATION)]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> ApolloLocaleResource()
    {
        var searchModel = new ApolloLocaleResourceSearchModel();
        searchModel.SearchLanguageId = (await _workContext.GetWorkingLanguageAsync()).Id;
        await _baseAdminModelFactory.PrepareLanguagesAsync(searchModel.AvailableLanguages, false);

        var plugins = await _apolloCorePluginManager.LoadApolloCorePluginsAsync(storeId: _storeContext.GetCurrentStoreAsync().Id);
        foreach (var item in plugins)
        {
            searchModel.AvailablePlugins.Add(new SelectListItem()
            {
                Value = item.PluginDescriptor.SystemName,
                Text = item.PluginDescriptor.FriendlyName
            });
        }
        searchModel.AvailablePlugins.Insert(0, new SelectListItem()
        {
            Value = "",
            Text = _localizationService.GetResourceAsync("Plugin.Apollo.Core.Resources.List.SearchPluginSystemName.All").Result
        });

        return View("~/Plugins/SSI.Apollo.Core/Views/LocaleResource.cshtml", searchModel);
    }

    [HttpPost]
    //[CheckPermission(ApolloCorePermissionProvider.MANAGE_CONFIGURATION)]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> ApolloLocaleResource(ApolloLocaleResourceSearchModel searchModel)
    {
        var resources = await _apolloCorePluginManager.LoadPluginStringResourcesAsync(searchModel.SearchPluginSystemName,
            searchModel.SearchResourceName, searchModel.SearchLanguageId, _storeContext.GetCurrentStoreAsync().Id,
            searchModel.Page - 1, searchModel.PageSize);

        var model = new ApolloLocaleResourceListModel().PrepareToGrid(searchModel, resources, () =>
        {
            return resources.Select(resource =>
            {
                return new ApolloLocaleResourceModel()
                {
                    ResourceName = resource.Key.ToLower(),
                    ResourceValue = resource.Value,
                    ResourceNameLanguageId = $"{resource.Key}___{searchModel.SearchLanguageId}"
                };
            });
        });

        return Json(model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    //[CheckPermission(ApolloCorePermissionProvider.MANAGE_CONFIGURATION)]
    public async Task<JsonResult> ApolloResourceUpdate(ApolloLocaleResourceModel model)
    {
        if (string.IsNullOrWhiteSpace(model.ResourceNameLanguageId))
            return ErrorJson(_localizationService.GetResourceAsync("Plugin.Apollo.Core.Resources.FailedToSave"));

        var token = model.ResourceNameLanguageId.Split(new[] { "___" }, StringSplitOptions.None);
        model.ResourceName = token[0];
        model.LanguageId = int.Parse(token[1]);

        if (model.ResourceValue != null)
            model.ResourceValue = model.ResourceValue.Trim();

        var resource = _localizationService.GetLocaleStringResourceByNameAsync(model.ResourceName, model.LanguageId).Result;

        if (resource != null)
        {
            resource.ResourceValue = model.ResourceValue;
            await _localizationService.UpdateLocaleStringResourceAsync(resource);
        }
        else
        {
            var rs = model.ToEntity<LocaleStringResource>();
            rs.LanguageId = model.LanguageId;
            await _localizationService.InsertLocaleStringResourceAsync(rs);
        }

        return new NullJsonResult();
    }

    //[CheckPermission(ApolloCorePermissionProvider.MANAGE_LICENSE)]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]

    #endregion

    #region Assembly Info

    public async Task<IActionResult> ApolloAssemblyInfo()
    {
        var plugins = await _apolloCorePluginManager.LoadApolloCorePluginsAsync(storeId: _storeContext.GetCurrentStoreAsync().Id);

        var model = new List<ApolloPluginInfoModel>();
        var assemblies = AppDomain.CurrentDomain.GetAssemblies()
            .Where(x =>
                !string.IsNullOrEmpty(x.FullName) &&
                x.FullName.StartsWith("Nop.Plugin.Apollo"))
            .Where(x =>
            {
                var name = x.GetName()?.Name;
                return !string.IsNullOrEmpty(name) && !name.EndsWith(".Views", StringComparison.Ordinal);
            })
            .ToList();

        foreach (var assembly in assemblies)
        {
            var assemblyName = assembly.GetName();
            var filePath = assembly.IsDynamic ? null : assembly.Location;
            var attributes = assembly.GetCustomAttributes(false);
            var productAttribute = attributes
                .FirstOrDefault(x => x.GetType() == typeof(AssemblyProductAttribute)) as AssemblyProductAttribute;
            var descriptionAttribute = attributes
                .FirstOrDefault(x => x.GetType() == typeof(AssemblyDescriptionAttribute)) as AssemblyDescriptionAttribute;
            var buildType = "";
            if (attributes.FirstOrDefault(x => x.GetType() == typeof(DebuggableAttribute)) is DebuggableAttribute debAttr)
                buildType = debAttr.IsJITOptimizerDisabled ? "Debug" : "Release";
            FileVersionInfo? fileVersionInfo = null;
            if (!string.IsNullOrEmpty(filePath))
            {
                fileVersionInfo = FileVersionInfo.GetVersionInfo(filePath);
            }

            var mm = new ApolloPluginInfoModel()
            {
                FileName = _fileProvider.GetFileName(filePath),
                FilePath = filePath ?? string.Empty,
                AssemblyVersion = assemblyName.Version == null ? "" : assemblyName.Version.ToString(),
                AssemblyName = productAttribute?.Product ?? string.Empty,
                CreatedOn = _fileProvider.GetCreationTime(filePath),
                BuildType = buildType,
                FileVersion = fileVersionInfo?.FileVersion ?? string.Empty,
                Description = descriptionAttribute?.Description ?? string.Empty
            };
            model.Add(mm);
        }

        return View("~/Plugins/SSI.Apollo.Core/Views/AssemblyInfo.cshtml", model);
    }

    #endregion

    #region Permissions

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [CheckPermission(StandardPermission.Configuration.MANAGE_ACL)]
    public virtual async Task<IActionResult> ApolloPermissions()
    {
        var model = new PermissionConfigurationModel();

        var customerRoles = await _customerService.GetAllCustomerRolesAsync(true);
        model.AreCustomerRolesAvailable = customerRoles.Any();

        var permissionRecords = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Category == "ApolloSystem").ToList();
        model.IsPermissionsAvailable = permissionRecords.Any();

        return View("~/Plugins/SSI.Apollo.Core/Views/Permissions.cshtml", model);
    }

    public IActionResult EditAccessRedirect(string returnUrl)
    {
        _notificationService.WarningNotification(_localizationService.GetResourceAsync("Plugin.Apollo.Core.Resources.EditAccessDenied").Result);

        if (!string.IsNullOrWhiteSpace(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction(nameof(HomeController.Index), "Home", new { area = "Admin" });
    }

    #endregion

}
