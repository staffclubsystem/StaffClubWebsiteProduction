using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Seo;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Stores;
using Nop.Core.Domain.Tax;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.POS.Settings;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Plugins;
using Nop.Services.ScheduleTasks;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Shipping;

namespace Nop.Plugin.Apollo.POS.Services;

public class ApolloPOSInstallService : ApolloInstallService, IApolloPOSInstallService
{

    private const string APOLLO_TASK_TYPE = "Nop.Plugin.Apollo.POS.Tasks.ApolloPOSTask, Nop.Plugin.Apollo.POS";

    #region Fields

    protected readonly IRepository<CustomerRole> _customerRoleRepository;
    protected readonly IPluginService _pluginService;
    protected readonly IShippingMethodsService _shippingMethodsService;
    protected readonly ApolloPOSSettings _apolloPOSSettings;

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor

    public ApolloPOSInstallService(ILocalizationService localizationService,
        ISettingService settingService,
        INopFileProvider fileProvider,
        IStoreContext storeContext,
        IRepository<EmailAccount> emailAccountRepository,
        IRepository<MessageTemplate> messageTemplateRepository,
        IRepository<Store> storeRepository,
        IRepository<Picture> pictureRepository,
        IRepository<Product> productRepository,
        IRepository<ProductAttribute> productAttributeRepository,
        IRepository<ProductTag> productTagRepository,
        IRepository<ProductProductTagMapping> productProductTagMappingRepository,
        IRepository<ProductTemplate> productTemplateRepository,
        IRepository<Category> categoryRepository,
        IRepository<CategoryTemplate> categoryTemplateRepository,
        IRepository<TaxCategory> taxCategoryRepository,
        IRepository<UrlRecord> urlRecordRepository,
        IProductAttributeService productAttributeService,
        INopDataProvider dataProvider,
        IProductTypeExtensionsService productTypeExtensionsService,
        ICustomerService customerService,
        IStaticCacheManager cacheManager,
        IPermissionService permissionService,
        IRepository<PermissionRecord> permissionRecordRepository,
        IScheduleTaskService scheduleTaskService,
        IRepository<CustomerRole> customerRoleRepository,
        IPluginService pluginService,
        IShippingMethodsService shippingMethodsService,
        IUrlRecordService urlRecordService,
        IApolloCoreService apolloCoreService,
        ApolloPOSSettings apolloPOSSettings,
        ApolloCoreSettings apolloCoreSettings) : base(localizationService,
            settingService,
            fileProvider,
            storeContext,
            emailAccountRepository,
            messageTemplateRepository,
            storeRepository,
            pictureRepository,
            productRepository,
            productAttributeRepository,
            productTagRepository,
            productProductTagMappingRepository,
            productTemplateRepository,
            categoryRepository,
            categoryTemplateRepository,
            taxCategoryRepository,
            urlRecordRepository,
            productAttributeService,
            dataProvider,
            productTypeExtensionsService,
            customerService,
            cacheManager,
            permissionService,
            permissionRecordRepository,
            scheduleTaskService,
            urlRecordService,
            apolloCoreService,
            apolloCoreSettings)
    {
        _customerRoleRepository = customerRoleRepository;
        _pluginService = pluginService;
        _shippingMethodsService = shippingMethodsService;
        _apolloPOSSettings = apolloPOSSettings;
    }

    #endregion

    #region Utility
    protected virtual string GetSamplesPath()
    {
        string filePath = _fileProvider.MapPath("~/Plugins/SSI.Apollo.POS/Content/Images/");
        return filePath;
    }

    #endregion

    #region Methods

    public async Task InstallLocalisationAsync(bool install)
    {
        var resourcesList = new Dictionary<string, string>
        {
            ["Plugin.Apollo.POS.Checkout"] = "POS Checkout",
            ["Plugin.Apollo.POS.Desktop"] = "POS Desktop",
            ["Plugin.Apollo.POS.Edit.Member"] = "Member Details",
            ["Plugin.Apollo.POS.Fields.Select.Category"] = "Select Category",
            ["Plugin.Apollo.POS.Fields.Select.PaymentMethod"] = "Select Payment Method",
            ["Plugin.Apollo.POS.Fields.Select.PaymentMethod.Hint"] = "Select the Payment Method for new Orders",
            ["Plugin.Apollo.POS.Fields.Select.Price"] = "Price",
            ["Plugin.Apollo.POS.Fields.Select.Product"] = "Select Product",
            ["Plugin.Apollo.POS.Fields.Select.ProductVariant"] = "Select Product Option",
            ["Plugin.Apollo.POS.Fields.Select.Quantity"] = "Enter the Quantity",
            ["Plugin.Apollo.POS.Fields.Select.ShippingMethod"] = "Select Shipping Method",
            ["Plugin.Apollo.POS.Fields.Select.ShippingMethod.Hint"] = "Select the Shipping Method for new Orders",
            ["Plugin.Apollo.POS.Fields.Select.ShippingMethodOptions"] = "Select Shipping Option",
            ["Plugin.Apollo.POS.Fields.Select.ShippingMethodOptions.Hint"] = "Select the Shipping Option for the selected Shipping Method",
            ["Plugin.Apollo.POS.Fields.Select.SystemMode"] = "Select Checkout Mode",
            ["Plugin.Apollo.POS.Fields.Select.SystemMode.Hint"] = "Select the Checkout Mode",
            ["Plugin.Apollo.POS.Generate.LanguagePack"] = "Export Local Resources",
            ["Plugin.Apollo.POS.Member.BackToList"] = "back to member list",
            ["Plugin.Apollo.POS.Members"] = "Members List",
            ["Plugin.Apollo.POS.Members.Info"] = "Members Information",
            ["Plugin.Apollo.POS.Select.Category"] = "Select Category for Product",
            ["Plugin.Apollo.POS.Select.Category"] = "Select Category for Product",
            ["Plugin.Apollo.POS.Select.NoProduct"] = "No Product to Select",
            ["Plugin.Apollo.POS.Select.NoProductVariant"] = "No option to Select",
            ["Plugin.Apollo.POS.Select.PaymentMethod"] = "Select the Payment Method",
            ["Plugin.Apollo.POS.Select.Product"] = "Select Product",
            ["Plugin.Apollo.POS.Select.ProductVariant"] = "Select Product Option",
            ["Plugin.Apollo.POS.Select.ShippingMethod"] = "Select the Shipping Method",
            ["Plugin.Apollo.POS.Select.ShippingMethodOption"] = "Select Shipping Option",
            ["Plugin.Apollo.POS.ShoppingCart"] = "POS Shopping Cart",

            ["Plugin.Apollo.POS.Checkout.Function"] = "Function",
            ["Plugin.Apollo.POS.Checkout.Checkout"] = "Checkout",
            ["Plugin.Apollo.POS.Checkout.AddtoCart"] = "Add to Cart",
            ["Plugin.Apollo.POS.Checkout.Restart"] = "Restart",

            ["Plugin.Apollo.POS.Checkout.ProcessPayment"] = "Process Payment",
            ["Plugin.Apollo.POS.Checkout.MakePayment"] = "Make Payment",

        };

        if (install)
        {
            //add or update locales

            await _localizationService.AddOrUpdateLocaleResourceAsync(resourcesList);

        }
        else
        {
            foreach (var item in resourcesList)
                await _localizationService.DeleteLocaleResourceAsync(item.Key);
        }
    }

    public virtual async Task InstallPermissionsAsync(bool install)
    {

        if (install)
        {
            var permissions = new List<PermissionRecord>();

            PermissionRecord operateSystem = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.Operate);
            var permissionRecord = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == operateSystem.Name);
            if (permissionRecord == null || permissionRecord.Count() == 0)
            {
                await _permissionRecordRepository.InsertAsync(operateSystem);
                permissions.Add(operateSystem);
            }

            PermissionRecord manageSystem = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.Manage);
            permissionRecord = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == manageSystem.Name);
            if (permissionRecord == null || permissionRecord.Count() == 0)
            {
                await _permissionRecordRepository.InsertAsync(manageSystem);
                permissions.Add(manageSystem);
            }

            PermissionRecord superviseSystem = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.Supervisor);
            permissionRecord = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == superviseSystem.Name);
            if (permissionRecord == null || permissionRecord.Count() == 0)
            {
                await _permissionRecordRepository.InsertAsync(superviseSystem);
                permissions.Add(superviseSystem);
            }

            var customerRole = _customerRoleRepository.Table.FirstOrDefault(pt => pt.SystemName == "Administrators");
            if (customerRole != null)
            {
                foreach (var permission in permissions)
                {
                    var mapping = await _permissionService.GetMappingByPermissionRecordIdAsync(permission.Id);
                    if (mapping != null && mapping.Count() == 0)
                    {
                        var roleMapping = new PermissionRecordCustomerRoleMapping { CustomerRoleId = customerRole.Id, PermissionRecordId = permission.Id };
                        await _permissionService.InsertPermissionRecordCustomerRoleMappingAsync(roleMapping);
                    }
                }


            }

            var memberRoleName = await _customerService.GetCustomerRoleBySystemNameAsync(ApolloPOSDefaults.MemberRoleName);
            if (memberRoleName == null)
            {
                memberRoleName = new CustomerRole
                {
                    Name = ApolloPOSDefaults.MemberRoleName,
                    Active = true,
                    IsSystemRole = true,
                    SystemName = ApolloPOSDefaults.MemberRoleName
                };
                _customerRoleRepository.Insert(memberRoleName);
            }

            var associateMemberRoleName = await _customerService.GetCustomerRoleBySystemNameAsync(ApolloPOSDefaults.AssociateMemberRoleName);
            if (associateMemberRoleName == null)
            {
                associateMemberRoleName = new CustomerRole
                {
                    Name = ApolloPOSDefaults.AssociateMemberRoleName,
                    Active = true,
                    IsSystemRole = true,
                    SystemName = ApolloPOSDefaults.AssociateMemberRoleName
                };
                _customerRoleRepository.Insert(associateMemberRoleName);
            }

            await _cacheManager.ClearAsync();
        }
        else
        {
            PermissionRecord superviseShipping = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.Supervisor);
            var permissionRecords = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == superviseShipping.Name);
            foreach (var record in permissionRecords)
                await _permissionRecordRepository.DeleteAsync(record);

            PermissionRecord manageShipping = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.Manage);
            permissionRecords = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.SystemName == manageShipping.SystemName);
            foreach (var record in permissionRecords)
                await _permissionRecordRepository.DeleteAsync(record);

            PermissionRecord operateShipping = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.Operate);
            permissionRecords = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.SystemName == operateShipping.SystemName);
            foreach (var record in permissionRecords)
                await _permissionRecordRepository.DeleteAsync(record);
        }
    }

    public async Task InstallCommonAsync(bool install)
    {

        if (install)
        {

            //try to get a plugin with the specified system name
            var pluginDescriptor = await _pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Shipping.FixedByWeightByTotal", LoadPluginsMode.All);
            if (pluginDescriptor != null)
            {
                //we allow editing of 'friendly name'
                pluginDescriptor.FriendlyName = "Delivery Methods";

                //update the description file
                pluginDescriptor.Save();

                var shippingMethods = await _shippingMethodsService.GetAllShippingMethodsAsync();

                var allowedMethodNames = new[]
                {
                    "Delivery via Internal Mail",
                    "Delivery via Australia Post"
                };

                var depotDeliveryMethod = shippingMethods.FirstOrDefault(sm => sm.Name == "Depot Delivery");
                if (depotDeliveryMethod != null)
                {
                    depotDeliveryMethod.Name = "Delivery via Internal Mail";
                    depotDeliveryMethod.Description = "Delivery via Internal Mail";
                    await _shippingMethodsService.UpdateShippingMethodAsync(depotDeliveryMethod);
                }

                var internalMailMethod = shippingMethods.FirstOrDefault(sm =>
                    sm.Name == "Delivery via Internal Mail" || sm.Name == "Depot Delivery");
                if (internalMailMethod == null)
                {
                    internalMailMethod = new ShippingMethod
                    {
                        Name = "Delivery via Internal Mail",
                        Description = "Delivery via Internal Mail",
                        DisplayOrder = 1
                    };
                    await _shippingMethodsService.InsertShippingMethodAsync(internalMailMethod);
                }

                var deliveryViaAustraliaPost = shippingMethods.FirstOrDefault(sm => sm.Name == "Delivery via Australia Post");
                if (deliveryViaAustraliaPost == null)
                {
                    deliveryViaAustraliaPost = new ShippingMethod()
                    {
                        Name = "Delivery via Australia Post",
                        Description = "Mailed via Australia Post",
                        DisplayOrder = 2
                    };

                    await _shippingMethodsService.InsertShippingMethodAsync(deliveryViaAustraliaPost);
                }

                shippingMethods = await _shippingMethodsService.GetAllShippingMethodsAsync();
                foreach (var extraMethod in shippingMethods.Where(sm => !allowedMethodNames.Contains(sm.Name)).ToList())
                    await _shippingMethodsService.DeleteShippingMethodAsync(extraMethod);
            }
        }
        else
        {
            //try to get a plugin with the specified system name
            var pluginDescriptor = await _pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Shipping.FixedByWeightByTotal", LoadPluginsMode.All);
            if (pluginDescriptor != null)
            {
                //we allow editing of 'friendly name'
                pluginDescriptor.FriendlyName = "Manual (Fixed or By Weight and By Total)";

                //update the description file
                pluginDescriptor.Save();

                var shippingMethods = await _shippingMethodsService.GetAllShippingMethodsAsync();
                var depotDeliveryMethod = shippingMethods.FirstOrDefault(sm => sm.Name == "Depot Delivery");
                if (depotDeliveryMethod != null)
                    await _shippingMethodsService.DeleteShippingMethodAsync(depotDeliveryMethod);

                var deliveryViaAustraliaPost = shippingMethods.FirstOrDefault(sm => sm.Name == "Delivery via Australia Post");
                if (deliveryViaAustraliaPost != null)
                    await _shippingMethodsService.DeleteShippingMethodAsync(deliveryViaAustraliaPost);
            }
        }
    }

    #endregion

}