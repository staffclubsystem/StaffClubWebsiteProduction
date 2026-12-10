using Nop.Core;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Core.Domain.Catalog;
using Nop.Services.Catalog;
using Nop.Services.Plugins;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Represents service for the reward points on specific date settings
/// </summary>
public partial class ProductTypeExtensionsService : IProductTypeExtensionsService
{
    #region Fields

    protected readonly IRepository<ProductTypeExtension> _productTypeExtensionRepository;
    protected readonly IRepository<Product> _productRepository;
    protected readonly IProductService _productService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;

    #endregion

    #region Ctor

    public ProductTypeExtensionsService(IRepository<ProductTypeExtension> productTypeExtensionRepository,
        IRepository<Product> productRepository,
        IProductService productService,
        IStoreContext storeContext,
        IWorkContext workContext)
    {
        _productTypeExtensionRepository = productTypeExtensionRepository;
        _productRepository = productRepository;
        _productService = productService;
        _storeContext = storeContext;
        _workContext = workContext;
    }
    #endregion

    #region Methods

    /// <summary>
    /// Gets all reward points on specific dates settings
    /// </summary>
    /// <param name="productId">The product identifier; pass 0 to load all records</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <returns>Reward points on specific dates settings</returns>
    public async Task<IPagedList<ProductTypeExtension>> GetAllProductTypeExtensions(int productId = 0, CoreSystemHelper.SystemMode productTypeId = 0, 
        CoreSystemHelper.RecordType recordTypeId = 0, string? searchProductName = null, int pageIndex = 0, int pageSize = int.MaxValue)
    {
        int vendorId = 0;
        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor != null)
            vendorId = vendor.Id;

        var store = await _storeContext.GetCurrentStoreAsync();

        var query = (from pte in _productTypeExtensionRepository.Table
                     join p in _productRepository.Table on pte.ProductId equals p.Id
                     where (vendorId == 0 || vendorId == p.VendorId) &&
                           (recordTypeId == CoreSystemHelper.RecordType.AllTypes || pte.RecordTypeId == recordTypeId) &&
                           (productTypeId == CoreSystemHelper.SystemMode.System || pte.ProductTypeId == productTypeId) &&
                           !p.Deleted
                     select pte);

        //filter by product
        if (productId > 0)
            query = query.Where(x => x.ProductId == 0);

        if (!string.IsNullOrEmpty(searchProductName))
        {
            //get products
            var products = await _productService.SearchProductsAsync(showHidden: false,
                storeId: store.Id,
                vendorId: vendorId,
                keywords: searchProductName,
                pageIndex: pageIndex, pageSize: pageSize);

            var newQuery = (from p in products
                            join pte in query on p.Id equals pte.ProductId
                            select pte).ToList();

            return new PagedList<ProductTypeExtension>(newQuery, pageIndex, pageSize);
        }

        return new PagedList<ProductTypeExtension>(query.ToList(), pageIndex, pageSize);
    }

    /// <summary>
    /// Gets reward points on specific date settings by identifier
    /// </summary>
    /// <param name="settingsId">Settings identifier</param>
    /// <returns>Reward points on specific date settings</returns>
    public async Task<ProductTypeExtension?> GetProductTypeExtensionById(int settingsId)
    {
        if (settingsId == 0)
            return null;

        return await _productTypeExtensionRepository.GetByIdAsync(settingsId);
    }

    /// <summary>
    /// Gets Product Type Extension by identifier
    /// </summary>
    /// <param name="productId">productId identifier</param>
    /// <param name="recordTypeId">recordTypeId identifier</param>
    /// <returns>ProductTypeExtension</returns>
    public virtual ProductTypeExtension? GetProductTypeExtensionByProductId(int productId = 0, CoreSystemHelper.RecordType recordTypeId = 0)
    {
        var query = (from pte in _productTypeExtensionRepository.Table
                     join p in _productRepository.Table on pte.ProductId equals p.Id
                     where (productId == 0 || pte.ProductId == productId) &&
                           (recordTypeId == 0 || pte.RecordTypeId == recordTypeId) &&
                            !p.Deleted
                     orderby pte.AvailabilityStartDate
                     select pte);

        return query.FirstOrDefault();
    }

    /// <summary>
    /// Gets Product Type Extension by identifier
    /// </summary>
    /// <param name="productId">productId identifier</param>
    /// <param name="recordTypeId">recordTypeId identifier</param>
    /// <returns>ProductTypeExtension</returns>
    public virtual ProductTypeExtension? GetProductTypeExtensionByProductId(int productId = 0, CoreSystemHelper.RecordType recordTypeId = 0,
        CoreSystemHelper.SystemMode productTypeId = 0)
    {
        var query = from pte in _productTypeExtensionRepository.Table
                    where (productId == 0 || pte.ProductId == productId) &&
                            (recordTypeId == 0 || pte.RecordTypeId == recordTypeId) &&
                            (productTypeId == 0 || pte.ProductTypeId == productTypeId)
                    select pte;

        return query.FirstOrDefault();
    }

    /// <summary>
    /// Gets Product Type Extension by identifier
    /// </summary>
    /// <param name="productId">productId identifier</param>
    /// <param name="recordTypeId">recordTypeId identifier</param>
    /// <returns>ProductTypeExtension</returns>
    public virtual List<ProductTypeExtension?> GetProductTypeExtensionListByProductId(int productId = 0, CoreSystemHelper.RecordType recordTypeId = 0)
    {
        var query = (from pte in _productTypeExtensionRepository.Table
                     join p in _productRepository.Table on pte.ProductId equals p.Id
                     where (productId == 0 || pte.ProductId == productId) &&
                           (recordTypeId == 0 || pte.RecordTypeId == recordTypeId) &&
                            !p.Deleted
                     orderby pte.AvailabilityStartDate
                     select pte);

        return query.ToList();
    }

    /// <summary>
    /// Inserts reward points on specific date settings
    /// </summary>
    /// <param name="settings">Reward points on specific date settings</param>
    public async Task InsertProductTypeExtension(ProductTypeExtension productTypeExtension)
    {
        ArgumentNullException.ThrowIfNull(productTypeExtension);

        await _productTypeExtensionRepository.InsertAsync(productTypeExtension);
    }

    /// <summary>
    /// Updates reward points on specific date settings
    /// </summary>
    /// <param name="settings">Reward points on specific date settings</param>
    public async Task UpdateProductTypeExtension(ProductTypeExtension productTypeExtension)
    {
        ArgumentNullException.ThrowIfNull(productTypeExtension);

        await _productTypeExtensionRepository.UpdateAsync(productTypeExtension);
    }

    /// <summary>
    /// Deletes reward points on specific date settings
    /// </summary>
    /// <param name="settings">Reward points on specific date settings</param>
    public async Task DeleteProductTypeExtension(ProductTypeExtension productTypeExtension)
    {
        ArgumentNullException.ThrowIfNull(productTypeExtension);

        await _productTypeExtensionRepository.DeleteAsync(productTypeExtension);
    }

    /// <summary>
    /// Checks if other Plugins are using the ProductTypeExtension Table
    /// </summary>
    public bool CheckTableAccess()
    {
        var pluginService = EngineContext.Current.Resolve<IPluginService>();

        var plugin = pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Apollo.Reservation", LoadPluginsMode.InstalledOnly).GetAwaiter().GetResult();
        if (plugin != null)
            return true;

        plugin = pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Apollo.OrderWorkflow", LoadPluginsMode.InstalledOnly).GetAwaiter().GetResult();
        if (plugin != null)
            return true;

        plugin = pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Apollo.EventTickets", LoadPluginsMode.InstalledOnly).GetAwaiter().GetResult();
        if (plugin != null)
            return true;

        return false;
    }

    #endregion
}
