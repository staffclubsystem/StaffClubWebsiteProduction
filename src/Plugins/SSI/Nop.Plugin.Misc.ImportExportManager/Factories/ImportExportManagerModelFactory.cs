using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Discounts;
using Nop.Services.Localization;
using Nop.Services.Seo;
using Nop.Web.Framework.Factories;

using Nop.Plugin.Misc.ImportExportManager.Models;
using Nop.Plugin.Misc.ImportExportManager.Settings;

namespace Nop.Plugin.Misc.ImportExportManager.Factories;

public partial class ImportExportManagerModelFactory : IImportExportManagerModelFactory
{

    #region Fields

    protected readonly IWorkContext _workContext;
    protected readonly CatalogSettings _catalogSettings;
    protected readonly ICategoryService _categoryService;
    protected readonly IDiscountService _discountService;
    protected readonly IDiscountSupportedModelFactory _discountSupportedModelFactory;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILocalizedModelFactory _localizedModelFactory;
    protected readonly IProductService _productService;
    protected readonly IStoreMappingSupportedModelFactory _storeMappingSupportedModelFactory;
    protected readonly IUrlRecordService _urlRecordService;
    protected readonly IStoreContext _storeContext;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly ISettingService _settingService;

    #endregion

    #region Ctor

    public ImportExportManagerModelFactory(IWorkContext workContext,
        CatalogSettings catalogSettings,
        ICategoryService categoryService,
        IDiscountService discountService,
        IDiscountSupportedModelFactory discountSupportedModelFactory,
        ILocalizationService localizationService,
        ILocalizedModelFactory localizedModelFactory,
        IProductService productService,
        IStoreMappingSupportedModelFactory storeMappingSupportedModelFactory,
        IUrlRecordService urlRecordService,
        IStoreContext storeContext,
        IProductAttributeService productAttributeService,
        ISettingService settingService)
    {
        _workContext = workContext;
        _catalogSettings = catalogSettings;
        _categoryService = categoryService;
        _discountService = discountService;
        _discountSupportedModelFactory = discountSupportedModelFactory;
        _localizationService = localizationService;
        _localizedModelFactory = localizedModelFactory;
        _productService = productService;
        _storeMappingSupportedModelFactory = storeMappingSupportedModelFactory;
        _urlRecordService = urlRecordService;
        _storeContext = storeContext;
        _productAttributeService = productAttributeService;
        _settingService = settingService;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    /// <summary>
    /// Prepare Configration model
    /// </summary>
    /// <param name="configModel">Configration model</param>
    /// <returns>Configration model</returns>
    public async Task<ConfigurationModel> PrepareConfigurationModel(ConfigurationModel model)
    {
        if (model == null)
            throw new ArgumentNullException(nameof(model));

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var configSettings = await _settingService.LoadSettingAsync<ImportExportManagerSettings>(storeScope);

        model.PublicKey = configSettings.PublicKey;
        model.PrivateKey = configSettings.PrivateKey;
        model.Enabled = configSettings.Enabled;
        model.TestMode = configSettings.TestMode;
        model.ImportExportURLPattern = configSettings.ImportExportURLPattern;

        model.ActiveStoreScopeConfiguration = storeScope;
        if (storeScope > 0)
        {

        }

        return model;
    }

    #endregion
}
