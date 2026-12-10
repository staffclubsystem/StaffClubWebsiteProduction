using Nop.Core;
using Nop.Core.Events;
using Nop.Data;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Services.Catalog;
using Nop.Services.Orders;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Shopping cart service
/// </summary>
public partial class ProductOrderMappingService : IProductOrderMappingService
{

    #region Fields

    protected readonly IEventPublisher _eventPublisher;
    protected readonly IRepository<ProductOrderMapping> _productOrderMappingRepository;
    protected readonly IRepository<ProductAvailability> _productAvailabilityRepository;
    protected readonly IRepository<ShoppingCartItem> _shoppingCartItemRepository;
    protected readonly IRepository<Order> _orderRepository;
    protected readonly IRepository<OrderItem> _orderItemRepository;
    protected readonly IProductService _productService;
    protected readonly IStoreContext _storeContext;
    protected readonly IOrderService _orderService;
    protected readonly ApolloStatusColorSettings _apolloStatusColorSettings;

    #endregion

    #region Ctor

    public ProductOrderMappingService(
        IEventPublisher eventPublisher,
        IRepository<ProductOrderMapping> productOrderMappingRepository,
        IRepository<ProductAvailability> productAvailabilityRepository,
        IRepository<ShoppingCartItem> shoppingCartItemRepository,
        IRepository<Order> orderRepository,
        IRepository<OrderItem> orderItemRepository,
        IProductService productService,
        IStoreContext storeContext,
        IOrderService orderService,
        ApolloStatusColorSettings apolloStatusColorSettings)
    {
        _eventPublisher = eventPublisher;
        _productAvailabilityRepository = productAvailabilityRepository;
        _productOrderMappingRepository = productOrderMappingRepository;
        _shoppingCartItemRepository = shoppingCartItemRepository;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _productService = productService;
        _storeContext = storeContext;
        _orderService = orderService;
        _apolloStatusColorSettings = apolloStatusColorSettings;
    }

    #endregion

    #region Methods

    public async Task<ProductOrderMapping> InsertProductOrderMappingAsync(ProductOrderMapping productOrderMapping)
    {
        ArgumentNullException.ThrowIfNull(productOrderMapping);

        await _productOrderMappingRepository.InsertAsync(productOrderMapping);

        return productOrderMapping;
    }

    public async Task UpdateProductOrderMappingAsync(ProductOrderMapping productOrderMapping)
    {
        ArgumentNullException.ThrowIfNull(productOrderMapping);

        await _productOrderMappingRepository.UpdateAsync(productOrderMapping);
    }

    public async Task DeleteProductOrderMappingAsync(ProductOrderMapping productOrderMapping)
    {
        ArgumentNullException.ThrowIfNull(productOrderMapping);

        await _productOrderMappingRepository.DeleteAsync(productOrderMapping);
    }

    public async Task DeleteProductOrderMappingsAsync(int shoppingCartItemId)
    {
        // Delete any Accommodation Order Mappings 
        var productOrderMappings = GetProductOrderMappingsByShoppingCartItemId(shoppingCartItemId);
        if (productOrderMappings != null && productOrderMappings.Count != 0)
        {
            foreach (var aom in productOrderMappings)
            {
                if (aom.OrderItemId == 0)
                    await DeleteProductOrderMappingAsync(aom);
            }
        }
    }

    public IList<ProductOrderMapping> GetProductOrderMappingsByShoppingCartItemId(int shoppingCartItemId)
    {
        var query = from aom in _productOrderMappingRepository.Table
                    where aom.ShoppingCartItemId == shoppingCartItemId &&
                          aom.OrderItemId == 0
                    select aom;

        return query.ToList();
    }

    public IList<ProductOrderMapping> GetProductOrderMappingsByShoppingCartItemIds(int[] shoppingCartItemIds)
    {
        if (shoppingCartItemIds == null || shoppingCartItemIds.Length == 0)
            return new List<ProductOrderMapping>();

        var query = from aom in _productOrderMappingRepository.Table
                    where shoppingCartItemIds.Contains(aom.ShoppingCartItemId) &&
                          aom.OrderItemId == 0
                    select aom;

        return query.ToList();
    }

    public IList<ProductOrderMapping> GetProductOrderMappingsByProductAvailabilityId(int productAvailabilityId)
    {
        var query = (from aom in _productOrderMappingRepository.Table
                     where aom.ProductAvailabilityId == productAvailabilityId && 
                           aom.OrderItemId == 0
                     select aom).ToList();

        return query;
    }

    public IList<ProductOrderMapping> GetProductOrderMappingsByOrderItemId(int orderItemId)
    {
        var query = (from x in _productOrderMappingRepository.Table
                     where x.OrderItemId == orderItemId
                     select x).ToList();

        return query;
    }

    public virtual IList<ProductAvailabilityOrderMapping> GetProductAvailabilityOrderMappingsByShoppingCartItemId(int shoppingCartItemId)
    {
        if (shoppingCartItemId == 0)
            return new List<ProductAvailabilityOrderMapping>();

        var query = (from aom in _productOrderMappingRepository.Table
                     where aom.ShoppingCartItemId == shoppingCartItemId &&
                           aom.OrderItemId == 0
                     select aom).OrderBy(x => x.Id).ToList();

        var records = new List<ProductAvailabilityOrderMapping>();

        foreach (var aom in query)
        {
            var productAvailability = _productAvailabilityRepository.Table.Where(x => x.Id == aom.ProductAvailabilityId).FirstOrDefault();
            if (productAvailability != null)
            {
                var aaom = new ProductAvailabilityOrderMapping();
                aaom.Aa = productAvailability;
                aaom.Aom = aom;
                records.Add(aaom);
            }
        }

        return records;
    }

    public IList<ProductOrderMapping> GetAllProductOrderMapping()
    {
        var query = (from om in _productOrderMappingRepository.Table
                     join oi in _orderItemRepository.Table on om.OrderItemId equals oi.Id
                     join o in _orderRepository.Table on oi.OrderId equals o.Id
                     where om.IsDeleted == false &&
                           o.Deleted == false
                     select om);
        return query.ToList();
    }

    public int GetTotalRemainingForProductAvailabilityId(int productAvailabilityId, int totalNumberOfNightSpan = 1, int shoppingCartItemId = 0)
    {
        // Get all other active shopping cart items sharing this availability
        var shoppingCartItemIds = _productOrderMappingRepository.Table
            .Where(x => x.ProductAvailabilityId == productAvailabilityId &&
                        x.OrderItemId == 0 &&
                        !x.IsDeleted &&
                        x.ShoppingCartItemId > 0 &&
                        x.ShoppingCartItemId != shoppingCartItemId)
            .Select(x => x.ShoppingCartItemId)
            .Distinct();

        // Calculate the quantity allocated to other shopping cart items
        var totalQuantity = _shoppingCartItemRepository.Table
            .Where(x => shoppingCartItemIds.Contains(x.Id))
            .Sum(x => (int?)x.Quantity) ?? 0;

        // Retrieve the remaining availability
        var totalRemaining = _productAvailabilityRepository.Table
            .Where(x => x.Id == productAvailabilityId)
            .Select(x => (int?)x.Remaining)
            .FirstOrDefault() ?? 0;

        return Math.Max(0, totalRemaining - totalQuantity);
    }

    public (int, int) GetTotalsForProductAvailabilityId(IList<ShoppingCartItem> cart, int productAvailabilityId, int shoppingCartItemId = 0)
    {
        var shoppingCartItemIds = _productOrderMappingRepository.Table
            .Where(x => x.ProductAvailabilityId == productAvailabilityId &&
                        x.OrderItemId == 0 &&
                        !x.IsDeleted &&
                        x.ShoppingCartItemId > 0 &&
                        x.ShoppingCartItemId != shoppingCartItemId)
            .Select(x => x.ShoppingCartItemId)
            .Distinct()
            .ToList();

        var totalRemaining = _productAvailabilityRepository.Table
            .Where(x => x.Id == productAvailabilityId)
            .Select(x => (int?)x.Remaining)
            .FirstOrDefault() ?? 0;

        var totalQuantity = cart
            .Where(x => shoppingCartItemIds.Contains(x.Id))
            .Sum(x => x.Quantity);

        return (totalQuantity, totalRemaining);
    }

    public async Task<(int, int)> GetTotalsForProductAvailabilityIdAsync(IList<ShoppingCartItem> cart, int productAvailabilityId)
    {
        var aa = await _productAvailabilityRepository
            .GetByIdAsync(productAvailabilityId);

        if (aa == null)
            return (0, 0);

        var shoppingCartItemIds = _productOrderMappingRepository.Table
            .Where(x => x.ProductAvailabilityId == productAvailabilityId &&
                        x.OrderItemId == 0 &&
                        !x.IsDeleted &&
                        x.ShoppingCartItemId > 0)
            .Select(x => x.ShoppingCartItemId)
            .Distinct()
            .ToList();

        var totalQuantity = cart
            .Where(x => shoppingCartItemIds.Contains(x.Id))
            .Sum(x => x.Quantity);

        return (totalQuantity, aa.Remaining);
    }

    //public int GetTotalRemainingForProductAvailabilityId(int productAvailabilityId, int totalNumberOfNightSpan = 1)
    //{
    //    int totalRemaining = 0;

    //    var query = from aom in _productOrderMappingRepository.Table
    //                where aom.ProductAvailabilityId == productAvailabilityId &&
    //                      aom.OrderItemId == 0
    //                select aom;

    //    if (query.Count() > 0)
    //    {
    //        foreach (var item in query)
    //        {
    //            var aaList = from aom in _productOrderMappingRepository.Table
    //                         join aa in _productAvailabilityRepository.Table on aom.ProductAvailabilityId equals aa.Id
    //                         where item.ShoppingCartItemId == aom.ShoppingCartItemId
    //                         select aa;

    //            totalRemaining += aaList.Sum(x => x.Remaining);
    //        }
    //    }

    //    return totalRemaining / totalNumberOfNightSpan;
    //}

    //public int GetTotalRemainingForProductAvailabilityId(int productAvailabilityId, int totalNumberOfNightSpan = 1)
    //{
    //    int totalRemaining = 0;

    //    var query = from aom in _productOrderMappingRepository.Table
    //                where aom.ProductAvailabilityId == productAvailabilityId &&
    //                      aom.OrderItemId == 0
    //                select aom;

    //    if (query.Count() > 0)
    //    {
    //        foreach (var item in query)
    //        {
    //            var aaList = from aom in _productOrderMappingRepository.Table
    //                         join aa in _productAvailabilityRepository.Table on aom.ProductAvailabilityId equals aa.Id
    //                         where item.ShoppingCartItemId == aom.ShoppingCartItemId
    //                         select aa;

    //            totalRemaining += aaList.Sum(x => x.Remaining);
    //        }
    //    }

    //    return totalRemaining / totalNumberOfNightSpan;
    //}

    //public (int,int) GetTotalsForProductAvailabilityId(IList<ShoppingCartItem> cart, int productAvailabilityId)
    //{
    //    int totalQuantity = 0;
    //    int totalRemaining = 0;

    //    var query = from aom in _productOrderMappingRepository.Table
    //                where aom.ProductAvailabilityId == productAvailabilityId &&
    //                      aom.OrderItemId == 0
    //                select aom;

    //    if (query.Count() > 0)
    //    {
    //        foreach (var item in query)
    //        {
    //            var aaList = from aom in _productOrderMappingRepository.Table
    //                         join aa in _productAvailabilityRepository.Table on aom.ProductAvailabilityId equals aa.Id
    //                         where item.ShoppingCartItemId == aom.ShoppingCartItemId &&
    //                               aom.OrderItemId == 0
    //                         select aa;

    //            totalRemaining += aaList.Sum(x => x.Remaining);

    //            totalQuantity += cart.Where(x => x.Id == item.ShoppingCartItemId).Select(x => x.Quantity).FirstOrDefault();
    //        }

    //        totalRemaining = totalRemaining / query.Count();
    //    }

    //    return (totalQuantity, totalRemaining);
    //}

    //public async Task<(int, int)> GetTotalsForProductAvailabilityIdAsync(IList<ShoppingCartItem> cart, int productAvailabilityId)
    //{
    //    int totalQuantity = 0;
    //    int totalRemaining = 0;

    //    var query = from aom in _productOrderMappingRepository.Table
    //                where aom.ProductAvailabilityId == productAvailabilityId
    //                select aom;

    //    if (query.Count() > 0)
    //    {
    //        foreach (var item in query)
    //        {
    //            var aa = await _productAvailabilityRepository.GetByIdAsync(item.ProductAvailabilityId);
    //            if (aa != null)
    //            {
    //                totalRemaining += aa.Remaining;
    //                totalQuantity += cart.Where(x => x.Id == item.ShoppingCartItemId).Select(x => x.Quantity).FirstOrDefault();
    //            }
    //        }

    //        totalRemaining = totalRemaining / query.Count();
    //    }

    //    return (totalQuantity, totalRemaining);
    //}

    public async Task IsDeleteProductOrderMappingAsync(int orderItemId)
    {          
        var query = _productOrderMappingRepository.Table.Where(m => m.OrderItemId == orderItemId).ToList();
        foreach (var item in query)
        {
            item.IsDeleted = true;
            await _productOrderMappingRepository.UpdateAsync(item);         
        }
    }

    public int? GetProductOrderMappingByProductAvailabilityOrderItemId(int productAvailabilityId)
    {
        if (productAvailabilityId != 0)
        {
            var query = (from om in _productOrderMappingRepository.Table
                         where om.ProductAvailabilityId == productAvailabilityId &&
                         !om.IsDeleted & om.ShoppingCartItemId != 0 && om.OrderItemId != 0
                         select om).FirstOrDefault();

            if (query != null)
                return query.OrderItemId;
        }

        return null;
    }

    public ProductOrderMapping? GetProductOrderMapping(int productAvailabilityId, int orderItemId)
    {
        if (productAvailabilityId == 0)
            return null;

        var query = (from om in _productOrderMappingRepository.Table
                    where om.ProductAvailabilityId == productAvailabilityId &&
                    om.OrderItemId == orderItemId && 
                    !om.IsDeleted
                    select om).FirstOrDefault();

        return query;
    }

    public int GetProductOrderMappingStatus(int productAvailabilityId, int? orderItemId)
    {
        int status = 0;
        if (orderItemId != null)
        {
            var om = GetProductOrderMapping(productAvailabilityId, orderItemId.Value);
            if (om != null)
                status = om.Status;
        }

        return (status);
    }

    /// <summary>
    ///     Gets the status color
    /// </summary>
    public async Task<string> GetProductOrderMappingStatusColorAsync(ProductAvailability aa)
    {
        var product = await _productService.GetProductByIdAsync(aa.ProductId);
        if (product == null)
        {
            return _apolloStatusColorSettings.ApolloAvailabilityStatusClosed;
        }
        else
        {
            string result = await ProductAvailabilityExtensions.AvailabilityStatusColor(aa, product.NotifyAdminForQuantityBelow);
            if (aa.OrderItemId != null)
            {
                int status = GetProductOrderMappingStatus(aa.Id, aa.OrderItemId.Value);

                switch (status)
                {
                    case 20:
                        result = _apolloStatusColorSettings.ApolloAvailabilityStatusProcessing;
                        break;
                    case 30:
                        result = _apolloStatusColorSettings.ApolloAvailabilityStatusReturned;
                        break;
                }
            }

            return result;
        }
    }

    #endregion

}
