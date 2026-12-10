using Nop.Plugin.Apollo.Core.Models;

namespace Nop.Plugin.Apollo.Core.Factories;

public partial interface IProductTypeExtensionsFactory
{
    #region Methods

    Task<ProductTypeExtensionSettingsListModel> PrepareProductTypeExtensionSettingsListModel(ProductTypeExtensionSettingsSearchModel searchModel);

    #endregion

}
