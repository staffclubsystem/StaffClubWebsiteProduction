using System.Text;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Seo;
using Nop.Core.Domain.Stores;
using Nop.Core.Domain.Tax;
using Nop.Core.Infrastructure;
using Nop.Core.Domain.Messages;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Security;
using Nop.Services.Seo;

namespace Nop.Plugin.Misc.ImportExportManager.Services;

public class ImportExportManagerInstallService : IImportExportManagerInstallService
{

    #region Fields

    protected readonly ILocalizationService _localizationService;
    protected readonly ISettingService _settingService;
    protected readonly INopFileProvider _fileProvider;
    protected readonly IStoreContext _storeContext;
    protected readonly IRepository<EmailAccount> _emailAccountRepository;
    protected readonly IRepository<MessageTemplate> _messageTemplateRepository;
    protected readonly IRepository<Store> _storeRepository;
    protected readonly IRepository<Picture> _pictureRepository;
    protected readonly IRepository<Product> _productRepository;
    protected readonly IRepository<ProductAttribute> _productAttributeRepository;
    protected readonly IRepository<ProductTag> _productTagRepository;
    protected readonly IRepository<ProductTemplate> _productTemplateRepository;
    protected readonly IRepository<Category> _categoryRepository;
    protected readonly IRepository<CategoryTemplate> _categoryTemplateRepository;
    protected readonly IRepository<TaxCategory> _taxCategoryRepository;
    protected readonly IRepository<UrlRecord> _urlRecordRepository;
    protected readonly IImportExportManagerService _importExportManagerService;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IPermissionService _permissionService;
    protected readonly IRepository<PermissionRecord> _permissionRecordRepository;
    protected readonly INopDataProvider _dataProvider;
    protected readonly ICustomerService _customerService;
    protected readonly IStaticCacheManager _cacheManager;
    protected readonly ICustomerActivityService _customerActivityService;
    protected readonly IRepository<ActivityLogType> _activityLogTypeRepository;

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor
    public ImportExportManagerInstallService(ILocalizationService localizationService,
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
        IRepository<ProductTemplate> productTemplateRepository,
        IRepository<Category> categoryRepository,
        IRepository<CategoryTemplate> categoryTemplateRepository,
        IRepository<TaxCategory> taxCategoryRepository,
        IRepository<UrlRecord> urlRecordRepository,
        IImportExportManagerService importExportManagerService,
        IProductAttributeService productAttributeService,
        IPermissionService permissionService,
        IRepository<PermissionRecord> permissionRecordRepository,
        INopDataProvider dataProvider,
        ICustomerService customerService,
        IStaticCacheManager cacheManager,
        ICustomerActivityService customerActivityService,
        IRepository<ActivityLogType> activityLogTypeRepository)
    {
        _localizationService = localizationService;
        _settingService = settingService;
        _fileProvider = fileProvider;
        _emailAccountRepository = emailAccountRepository;
        _messageTemplateRepository = messageTemplateRepository;
        _storeContext = storeContext;
        _storeRepository = storeRepository;
        _pictureRepository = pictureRepository;
        _productRepository = productRepository;
        _productAttributeRepository = productAttributeRepository;
        _productTagRepository = productTagRepository;
        _productTemplateRepository = productTemplateRepository;
        _categoryRepository = categoryRepository;
        _categoryTemplateRepository = categoryTemplateRepository;
        _taxCategoryRepository = taxCategoryRepository;
        _urlRecordRepository = urlRecordRepository;
        _importExportManagerService = importExportManagerService;
        _productAttributeService = productAttributeService;
        _permissionService = permissionService;
        _permissionRecordRepository = permissionRecordRepository;
        _dataProvider = dataProvider;
        _permissionRecordRepository = permissionRecordRepository;
        _customerService = customerService;
        _cacheManager = cacheManager;
        _customerActivityService = customerActivityService;
        _activityLogTypeRepository = activityLogTypeRepository;
    }

    #endregion

    #region Utility

    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task<T> InsertInstallationDataAsync<T>(T entity) where T : BaseEntity
    {
        return await _dataProvider.InsertEntityAsync(entity);
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task InsertInstallationDataAsync<T>(params T[] entities) where T : BaseEntity
    {
        await _dataProvider.BulkInsertEntitiesAsync(entities);
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task InsertInstallationDataAsync<T>(IList<T> entities) where T : BaseEntity
    {
        if (!entities.Any())
            return;

        await InsertInstallationDataAsync(entities.ToArray());
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task UpdateInstallationDataAsync<T>(T entity) where T : BaseEntity
    {
        await _dataProvider.UpdateEntityAsync(entity);
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    protected virtual async Task UpdateInstallationDataAsync<T>(IList<T> entities) where T : BaseEntity
    {
        if (!entities.Any())
            return;

        foreach (var entity in entities)
            await _dataProvider.UpdateEntityAsync(entity);
    }

    protected virtual string GetSamplesPath()
    {
        string filePath = _fileProvider.MapPath("~/Plugins/SSI.Shipping.Manager/Images/");
        return filePath;
    }

    static DateTime GetNextWeekday(DayOfWeek day)
    {
        DateTime result = DateTime.Now.AddDays(1);
        while (result.DayOfWeek != day)
            result = result.AddDays(1);
        return result;
    }

    protected virtual string ValidateSeName<T>(T entity, string name) where T : BaseEntity
    {
        //simplified and very fast (no DB calls) version of "ValidateSeName" method of UrlRecordService
        //we know that there's no same names of entities in sample data

        if (entity == null)
            throw new ArgumentNullException(nameof(entity));

        //validation
        var okChars = "abcdefghijklmnopqrstuvwxyz1234567890 _-";
        name = name.Trim().ToLowerInvariant();

        var sb = new StringBuilder();
        foreach (var c in name.ToCharArray())
        {
            var c2 = c.ToString();
            if (okChars.Contains(c2))
            {
                sb.Append(c2);
            }
        }

        name = sb.ToString();
        name = name.Replace(" ", "-");
        while (name.Contains("--"))
            name = name.Replace("--", "-");
        while (name.Contains("__"))
            name = name.Replace("__", "_");

        //max length
        name = CommonHelper.EnsureMaximumLength(name, NopSeoDefaults.SearchEngineNameLength);

        return name;
    }

    /// <returns>A task that represents the asynchronous operation</returns>
    private async Task AddProductTagAsync(Product product, string tag)
    {
        var productTag = _productTagRepository.Table.FirstOrDefault(pt => pt.Name == tag);

        if (productTag is null)
        {
            productTag = new ProductTag
            {
                Name = tag
            };

            await InsertInstallationDataAsync(productTag);

            //search engine name
            await InsertInstallationDataAsync(new UrlRecord
            {
                EntityId = productTag.Id,
                EntityName = nameof(ProductTag),
                LanguageId = 0,
                IsActive = true,
                Slug = ValidateSeName(productTag, productTag.Name)
            });
        }

        await InsertInstallationDataAsync(new ProductProductTagMapping { ProductTagId = productTag.Id, ProductId = product.Id });
    }

    private async Task DeleteProductTagAsync(string tag)
    {
        var productTag = _productTagRepository.Table.FirstOrDefault(pt => pt.Name == tag);
        if (productTag != null)
        {
            var urlRecord = _urlRecordRepository.Table.FirstOrDefault(u => u.Slug == ValidateSeName(productTag, productTag.Name));
            if (urlRecord != null)
                await _urlRecordRepository.DeleteAsync(urlRecord);

            await _productTagRepository.DeleteAsync(productTag);
        }
    }

    #endregion

    #region Methods

    public async Task InstallPermissionsAsync(bool install)
    {

        var permissions = new List<PermissionRecord>();

        if (install)
        {
            PermissionRecord manageSystem = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.Manage);
            var permissionRecord = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == manageSystem.SystemName);
            if (permissionRecord == null || permissionRecord.Count() == 0)
            {
                await _permissionRecordRepository.InsertAsync(manageSystem);
                permissions.Add(manageSystem);
            }

            PermissionRecord operateSystem = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.Operate);
            permissionRecord = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == operateSystem.SystemName);
            if (permissionRecord == null || permissionRecord.Count() == 0)
            {
                await _permissionRecordRepository.InsertAsync(operateSystem);
                permissions.Add(operateSystem);
            }

            var customerRole = (await _customerService.GetAllCustomerRolesAsync()).Where(cr => cr.Name == "Administrators").FirstOrDefault();
            if (customerRole != null)
            {
                foreach (var permission in permissions)
                {
                    var mapping = await _permissionService.GetMappingByPermissionRecordIdAsync(permission.Id);
                    if (mapping == null || mapping.Count == 0)
                    {
                        var prcrm = new PermissionRecordCustomerRoleMapping { CustomerRoleId = customerRole.Id, PermissionRecordId = permission.Id };
                        await _permissionService.InsertPermissionRecordCustomerRoleMappingAsync(prcrm);
                    }
                }

                await _cacheManager.ClearAsync();
            }
        }
        else
        {
            PermissionRecord manageSystem = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.Manage);
            var permissionRecords = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == manageSystem.SystemName);
            foreach (var record in permissionRecords)
                await _permissionRecordRepository.DeleteAsync(record);

            PermissionRecord operateSystem = _systemHelper.GetAccessPermission(SystemHelper.AccessMode.Operate);
            permissionRecords = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == operateSystem.SystemName);
            foreach (var record in permissionRecords)
                await _permissionRecordRepository.DeleteAsync(record);
        }

    }

    public virtual async Task InstallLocalisationAsync(bool install)
    {
        if (install)
        {
            //locales
            await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string>
            {

            });

            //activity types
            var activityLogTypes = new List<ActivityLogType>
            {
                //admin area activities

                new ActivityLogType
                {
                    SystemKeyword = "ImportCustomers",
                    Enabled = true,
                    Name = "Imported a list of Customers"
                },
                new ActivityLogType
                {
                    SystemKeyword = "ImportOrders",
                    Enabled = true,
                    Name = "Imported a list of Orders"
                }
            };

            await InsertInstallationDataAsync(activityLogTypes);

        }
        else
        {
            //activity types

            var activityType = (await _customerActivityService.GetAllActivityTypesAsync()).Where(a => a.SystemKeyword == "ImportCustomers").FirstOrDefault();
            if (activityType != null)
                await _activityLogTypeRepository.DeleteAsync(activityType);

            activityType = (await _customerActivityService.GetAllActivityTypesAsync()).Where(a => a.SystemKeyword == "ImportOrders").FirstOrDefault();
            if (activityType != null)
                await _activityLogTypeRepository.DeleteAsync(activityType);
        }
    }

    #endregion

}
