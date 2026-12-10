using Nop.Core;
using Nop.Data;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Orders;
using Nop.Services.Catalog;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Orders;
using Nop.Services.Stores;

using Nop.Plugin.Apollo.Core.Services;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Order report service
/// </summary>
/// 
public partial class CustomOrderReportService : OrderReportService
{

    #region Fields

    protected readonly ApolloCoreService _apolloCoreService;

    #endregion

    #region Ctor

    public CustomOrderReportService(
        CurrencySettings currencySettings,
        ICurrencyService currencyService,
        IDateTimeHelper dateTimeHelper,
        IPriceFormatter priceFormatter,
        IRepository<Address> addressRepository,
        IRepository<Order> orderRepository,
        IRepository<OrderItem> orderItemRepository,
        IRepository<OrderNote> orderNoteRepository,
        IRepository<Product> productRepository,
        IRepository<ProductCategory> productCategoryRepository,
        IRepository<ProductManufacturer> productManufacturerRepository,
        IRepository<ProductWarehouseInventory> productWarehouseInventoryRepository,
        IStoreMappingService storeMappingService,
        IWorkContext workContext,
        ApolloCoreService apolloCoreService) : base(currencySettings,
            currencyService,
            dateTimeHelper,
            priceFormatter,
            addressRepository,
            orderRepository,
            orderItemRepository,
            orderNoteRepository,
            productRepository,
            productCategoryRepository,
            productManufacturerRepository,
            productWarehouseInventoryRepository,
            storeMappingService,
            workContext)
    {
        _apolloCoreService = apolloCoreService;
    }

    #endregion

    #region Utilities

    #endregion

    #region Methods

    #endregion

}