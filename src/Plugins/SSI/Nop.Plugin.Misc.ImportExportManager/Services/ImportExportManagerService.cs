using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Security;
using Nop.Data;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Services.Vendors;

using Nop.Plugin.Misc.ImportExportManager.Settings;
using Nop.Services.Configuration;

namespace Nop.Plugin.Misc.ImportExportManager.Services;

/// <summary>
/// Represents service shipping by weight service implementation
/// </summary>
public partial class ImportExportManagerService : IImportExportManagerService
{

    #region Fields

    protected readonly IStaticCacheManager _staticCacheManager;
    protected readonly IStoreContext _storeContext;
    protected readonly IEncryptionService _encryptionService;
    protected readonly ImportExportManagerSettings _importExportManagerSettings;
    protected readonly IPermissionService _permissionService;
    protected readonly ILogger _logger;
    protected readonly IWorkContext _workContext;
    protected readonly ICountryService _countryService;
    protected readonly IShippingService _shippingService;
    protected readonly IStoreService _storeService;
    protected readonly IVendorService _vendorService;
    protected readonly IStateProvinceService _stateProvinceService;
    protected readonly IPluginService _pluginService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IRepository<Shipment> _shipmentRepository;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly ISettingService _settingService;

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor

    public ImportExportManagerService(IStaticCacheManager staticCacheManager,
        IStoreContext storeContext,
        IEncryptionService encryptionService,
        ImportExportManagerSettings importExportManagerSettings,
        IPermissionService permissionService,
        ILogger logger,
        IRepository<Address> addressRepository,
        IWorkContext workContext,
        ICountryService countryService,
        IShippingService shippingService,
        IStoreService storeService,
        IVendorService vendorService,
        IStateProvinceService stateProvinceService,
        IPluginService pluginService,
        ILocalizationService localizationService,
        IRepository<Shipment> shipmentRepository,
        IShoppingCartService shoppingCartService,
        ISettingService settingService)
    {
        _staticCacheManager = staticCacheManager;
        _storeContext = storeContext;
        _encryptionService = encryptionService;
        _importExportManagerSettings = importExportManagerSettings;
        _permissionService = permissionService;
        _logger = logger;
        _workContext = workContext;
        _countryService = countryService;
        _shippingService = shippingService;
        _storeService = storeService;
        _vendorService = vendorService;
        _stateProvinceService = stateProvinceService;
        _pluginService = pluginService;
        _localizationService = localizationService;
        _shipmentRepository = shipmentRepository;
        _shoppingCartService = shoppingCartService;
        _settingService = settingService;
    }

    #endregion

    #region Utility

    #endregion

    #region Methods

    /// <summary>
    /// Gets the active store scope
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the current store scope
    /// </returns>
    public async Task<int> GetActiveStoreScopeConfiguration()
    {
        //ensure that we have 2 (or more) stores
        if ((await _storeService.GetAllStoresAsync()).Count < 2)
            return 0;
        else
            return (await _storeContext.GetCurrentStoreAsync()).Id;
    }

    /// <summary>
    /// Deturmines if access is availbale using Config Keys and ACL
    /// </summary>
    /// <param name="requestedAccess">The requested permission access</param>
    /// <param name="publicKey">The license public key</param>
    /// <param name="privateKey">The license private key</param> 
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result true if access is available of faluse otherwise
    /// </returns>
    public async Task<bool> AuthorizeAsync(SystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "")
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        string dateInstall = DateTime.Now.Date.ToString();
        var demoDateInstall = DateTime.Parse(dateInstall).AddDays(14);
        Guid pKeyInstall = _systemHelper.DateToGuid(demoDateInstall);
        string publicKeyInstall = pKeyInstall.ToString();
        string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);
        string privateKeyInstall = _encryptionService.EncryptText(urlInstall, publicKeyInstall);

        string pKey = string.Empty;
        bool hasKey = false;
        string key = publicKey != "" ? publicKey : _importExportManagerSettings.PublicKey;
        if (key != null)
        {
            if (key.ToString() == ImportExportManagerDefaults.SystemKey) // System Access
                hasKey = true;
            else if (key.ToString().Contains(ImportExportManagerDefaults.PublicKey))
            {
                // Purchase Key
                string sKey = _encryptionService.EncryptText("Licence", key);
                pKey = (privateKey != "" ? privateKey : _importExportManagerSettings.PrivateKey);
                if (sKey != pKey)
                {
                    _importExportManagerSettings.PrivateKey = sKey;
                    await _settingService.SaveSettingAsync(_importExportManagerSettings);
                    hasKey = true;
                }
                else if (sKey == pKey)
                {
                    hasKey = true;
                }
            }
            else if (key.ToString() != ImportExportManagerDefaults.PublicKey)
            {
                try
                {
                    pKey = _encryptionService.EncryptText(urlInstall, key);
                    if (pKey == (privateKey != "" ? privateKey : _importExportManagerSettings.PrivateKey))
                    {
                        Guid guid = Guid.Parse(key);
                        DateTime keyDate = _systemHelper.GuidToDate(guid);
                        if (keyDate > DateTime.Now)
                            hasKey = true;
                    }
                }
                catch (Exception exc)
                {
                    string message = string.Format("Error checking licence for Store {1} with PublicKey {2} and PrivateKey {3}",
                        "SSI.Misc.ImportExportManager", urlInstall, key, pKey);
                    await _logger.ErrorAsync(message, exc);
                }
            }
        }

        if (hasKey)
        {
            PermissionRecord acesss = _systemHelper.GetAccessPermission(requestedAccess);
            return await _permissionService.AuthorizeAsync(acesss);
        }
        else
        {
            string message = string.Format("Plugin {0} was installed for Store {1} with PublicKey {2} and PrivateKey {3}",
                "SSI.Misc.ImportExportManager", urlInstall, key, pKey);
            await _logger.InformationAsync(message);
        }

        return false;
    }

    #endregion

}
