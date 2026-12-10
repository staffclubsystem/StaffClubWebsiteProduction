using Nop.Core;

using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Represents service interface for the reward points on specific date settings
/// </summary>
public interface IProductTypeExtensionsService
{
    /// <summary>
    /// Gets all reward points on specific dates settings
    /// </summary>
    /// <param name="productId">The product identifier; pass 0 to load all records</param>
    /// <param name="pageIndex">Page index</param>
    /// <param name="pageSize">Page size</param>
    /// <returns>Reward points on specific dates settings</returns>
    public Task<IPagedList<ProductTypeExtension>> GetAllProductTypeExtensions(int productId = 0, CoreSystemHelper.SystemMode productTypeId = 0,
        CoreSystemHelper.RecordType recordTypeId = 0, string? searchProductName = null, int pageIndex = 0, int pageSize = int.MaxValue);

    /// <summary>
    /// Gets product extension data by identifier
    /// </summary>
    /// <param name="Id">Settings identifier</param>
    /// <returns>Product extension data</returns>
    public Task<ProductTypeExtension?> GetProductTypeExtensionById(int id);

    /// <summary>
    /// Gets product extension data by product identifier
    /// </summary>
    /// <param name="productId">Settings identifier</param>
    /// <returns>A list of Product extension data</returns>

    public ProductTypeExtension? GetProductTypeExtensionByProductId(int productId = 0, CoreSystemHelper.RecordType recordTypeId = 0);


    /// <summary>
    /// Gets Product Type Extension by identifier
    /// </summary>
    /// <param name="productId">productId identifier</param>
    /// <param name="recordTypeId">recordTypeId identifier</param>
    /// <returns>ProductTypeExtension</returns>
    public ProductTypeExtension? GetProductTypeExtensionByProductId(int productId = 0, CoreSystemHelper.RecordType recordTypeId = 0,
        CoreSystemHelper.SystemMode productTypeId = 0);

    /// <summary>
    /// Gets product extension data by product identifier
    /// </summary>
    /// <param name="productId">Settings identifier</param>
    /// <returns>A list of Product extension data</returns>
    public List<ProductTypeExtension?> GetProductTypeExtensionListByProductId(int productId = 0, CoreSystemHelper.RecordType recordTypeId = 0);

    /// <summary>
    /// Inserts reward points on specific date settings
    /// </summary>
    /// <param name="settings">Reward points on specific date settings</param>
    public Task InsertProductTypeExtension(ProductTypeExtension productTypeExtensions);

    /// <summary>
    /// Updates reward points on specific date settings
    /// </summary>
    /// <param name="settings">Reward points on specific date settings</param>
    public Task UpdateProductTypeExtension(ProductTypeExtension productTypeExtensions);

    /// <summary>
    /// Deletes reward points on specific date settings
    /// </summary>
    /// <param name="settings">Reward points on specific date settings</param>
    public Task DeleteProductTypeExtension(ProductTypeExtension productTypeExtensions);

    /// <summary>
    /// Checks if other Plugins are using the ProductTypeExtension Table
    /// </summary>
    public bool CheckTableAccess();
}
