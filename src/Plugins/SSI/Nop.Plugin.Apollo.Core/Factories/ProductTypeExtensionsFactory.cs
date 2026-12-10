using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Web.Framework.Models.Extensions;

using Nop.Plugin.Apollo.Core.Models;
using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Core.Factories;

public partial class ProductTypeExtensionsFactory : IProductTypeExtensionsFactory
{
    #region Fields

    protected readonly IProductService _productService;
    protected readonly ISettingService _settingService;
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;

    #endregion

    #region Ctor

    public ProductTypeExtensionsFactory(IProductService productService,
        ISettingService settingService,
        IProductTypeExtensionsService productTypeExtensionsService)
    {
        _productService = productService;
        _settingService = settingService;
        _productTypeExtensionsService = productTypeExtensionsService;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    public async Task<ProductTypeExtensionSettingsListModel> PrepareProductTypeExtensionSettingsListModel(ProductTypeExtensionSettingsSearchModel searchModel)
    {
        var allProductTypeExtensions = await _productTypeExtensionsService.GetAllProductTypeExtensions(0,
            CoreSystemHelper.SystemMode.System, CoreSystemHelper.RecordType.Configuration, searchModel.SearchProductName,
            pageIndex: searchModel.Page - 1, pageSize: searchModel.PageSize);

        var model = await new ProductTypeExtensionSettingsListModel().PrepareToGridAsync(searchModel, allProductTypeExtensions, () =>
        {
            //fill in model values from the entity

            return allProductTypeExtensions.SelectAwait(async productTypeExtension =>
            {
                //prepare common settings
                return new ProductTypeExtensionModel()
                {
                    Id = productTypeExtension.Id,
                    ProductId = productTypeExtension.ProductId,
                    ProductTypeId = productTypeExtension.ProductTypeId,
                    RecordTypeId = CoreSystemHelper.RecordType.Setting,
                    ProductName = productTypeExtension.ProductId != 0 ? (await _productService.GetProductByIdAsync(productTypeExtension.ProductId)).Name : "",
                    ProductType = productTypeExtension.ProductTypeId != 0 ? Enum.GetName(productTypeExtension.ProductTypeId) ?? string.Empty : string.Empty,
                    AvailabilityStartDate = productTypeExtension.AvailabilityStartDate.ToShortTimeString(),
                    AvailabilityEndDate = productTypeExtension.AvailabilityEndDate.ToShortTimeString(),
                    AvailabilityDuration = 0,
                    Quantity = 0
                };
            });
        });

        return model;
    }


    #endregion
}
