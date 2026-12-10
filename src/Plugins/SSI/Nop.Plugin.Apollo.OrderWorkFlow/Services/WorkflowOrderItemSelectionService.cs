using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Shipping;
using Nop.Data;
using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Helpers;
using Nop.Services.Orders;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

/// <summary>
/// Provides one database-composed query path for all operational workflow stages.
/// </summary>
public class WorkflowOrderItemSelectionService : IWorkflowOrderItemSelectionService
{

    #region Fields

    private readonly IRepository<Order> _orderRepository;
    private readonly IRepository<OrderItem> _orderItemRepository;
    private readonly IRepository<Product> _productRepository;
    private readonly IRepository<ProductTypeExtension> _productTypeExtensionRepository;
    private readonly IRepository<Nop.Core.Domain.Common.Address> _addressRepository;
    private readonly IProductService _productService;
    private readonly IProductAttributeService _productAttributeService;
    private readonly IOrderService _orderService;
    private readonly IApolloCoreService _apolloCoreService;
    private readonly IStoreContext _storeContext;
    private readonly IWorkContext _workContext;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly ISettingService _settingService;
    protected readonly IGenericAttributeService _genericAttributeService;

    #endregion

    #region Ctor

    public WorkflowOrderItemSelectionService(
        IRepository<Order> orderRepository,
        IRepository<OrderItem> orderItemRepository,
        IRepository<Product> productRepository,
        IRepository<ProductTypeExtension> productTypeExtensionRepository,
        IRepository<Nop.Core.Domain.Common.Address> addressRepository,
        IProductService productService,
        IProductAttributeService productAttributeService,
        IOrderService orderService,
        IApolloCoreService apolloCoreService,
        IStoreContext storeContext,
        IWorkContext workContext,
        IDateTimeHelper dateTimeHelper,
        ISettingService settingService,
        IGenericAttributeService genericAttributeService)
    {
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _productRepository = productRepository;
        _productTypeExtensionRepository = productTypeExtensionRepository;
        _addressRepository = addressRepository;
        _productService = productService;
        _productAttributeService = productAttributeService;
        _orderService = orderService;
        _apolloCoreService = apolloCoreService;
        _storeContext = storeContext;
        _workContext = workContext;
        _dateTimeHelper = dateTimeHelper;
        _settingService = settingService;
        _genericAttributeService = genericAttributeService;
    }

    #endregion

    #region Methods

    /// <inheritdoc />
    public async Task<IPagedList<WorkflowOrderItemSelection>> SearchAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria)
    {
        var query = await BuildFilteredQueryAsync(stage, criteria);
        query = criteria.OrderByCustomerName
            ? query.OrderBy(item => item.BillingAddress.FirstName)
                .ThenBy(item => item.BillingAddress.LastName)
                .ThenBy(item => item.Order.Id)
                .ThenBy(item => item.OrderItem.Id)
            : query.OrderBy(item => item.Order.Id)
                .ThenBy(item => item.OrderItem.Id);

        return await query.ToPagedListAsync(criteria.PageIndex, criteria.PageSize);
    }

    /// <inheritdoc />
    public async Task<IList<WorkflowOrderItemSelection>> GetSelectedAsync(OrderWorkflowStage stage,
        IEnumerable<int> orderItemIds)
    {
        var ids = orderItemIds?
            .Where(orderItemId => orderItemId > 0)
            .Distinct()
            .ToArray() ?? Array.Empty<int>();

        if (!ids.Any())
            return new List<WorkflowOrderItemSelection>();

        var query = await BuildFilteredQueryAsync(stage, new WorkflowOrderItemSearchCriteria());
        return await query
            .Where(item => ids.Contains(item.OrderItem.Id))
            .OrderBy(item => item.Order.Id)
            .ThenBy(item => item.OrderItem.Id)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<IList<Order>> GetOrdersAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria)
    {
        var query = await BuildFilteredQueryAsync(stage, criteria);
        return await query
            .Select(item => item.Order)
            .Distinct()
            .OrderBy(order => order.Id)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<IList<OrderItem>> GetOrderItemsAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria)
    {
        var query = await BuildFilteredQueryAsync(stage, criteria);
        return await query
            .Select(item => item.OrderItem)
            .Distinct()
            .OrderBy(orderItem => orderItem.Id)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<IList<Order>> GetMailingLabelOrdersAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria,
        MailingLabelOrderSet orderSet)
    {
        var orders = await GetOrdersAsync(stage, criteria);
        var result = new List<Order>();
        foreach (var order in orders)
        {
            if (await MatchesMailingLabelOrderSetAsync(order, orderSet))
                result.Add(order);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<IPagedList<WorkflowOrderItemSelection>> SearchMailingLabelAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria,
        MailingLabelOrderSet orderSet)
    {
        criteria ??= new WorkflowOrderItemSearchCriteria();
        var pageIndex = criteria.PageIndex;
        var pageSize = criteria.PageSize;

        // Load full matching set then page in memory (Process queues are operationally sized).
        var fullCriteria = new WorkflowOrderItemSearchCriteria
        {
            PaymentMethod = criteria.PaymentMethod,
            FromDate = criteria.FromDate,
            ToDate = criteria.ToDate,
            OnlyUnpaid = criteria.OnlyUnpaid,
            OrderByCustomerName = criteria.OrderByCustomerName,
            GroupProductId = criteria.GroupProductId,
            AssociatedProductId = criteria.AssociatedProductId,
            SearchProductName = criteria.SearchProductName,
            PageIndex = 0,
            PageSize = int.MaxValue
        };

        var all = await SearchAsync(stage, fullCriteria);
        var filtered = new List<WorkflowOrderItemSelection>();
        foreach (var selection in all)
        {
            if (await MatchesMailingLabelOrderSetAsync(selection.Order, orderSet))
                filtered.Add(selection);
        }

        var pageItems = filtered
            .Skip(pageIndex * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedList<WorkflowOrderItemSelection>(pageItems, pageIndex, pageSize, filtered.Count);
    }

    private async Task<bool> MatchesMailingLabelOrderSetAsync(Order order, MailingLabelOrderSet orderSet)
    {
        if (order == null)
            return false;

        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
        foreach (var orderItem in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);
            if (product == null || product.Deleted)
                continue;

            var allowsOutOfStock = await ProductAllowsOutOfStockOrdersAsync(product);
            var isEVoucher = await _apolloCoreService.IsEVoucherAsync(product.Id);

            // Legacy: type 1 = !AllowOutOfStock || IsEVoucher; type 2 = AllowOutOfStock
            if (orderSet == MailingLabelOrderSet.Main && (!allowsOutOfStock || isEVoucher))
                return true;

            if (orderSet == MailingLabelOrderSet.OrderIn && allowsOutOfStock)
                return true;
        }

        return false;
    }

    private async Task<bool> ProductAllowsOutOfStockOrdersAsync(Product product)
    {
        if (product.BackorderMode != BackorderMode.NoBackorders)
            return true;

        var combinations = await _productAttributeService.GetAllProductAttributeCombinationsAsync(product.Id);
        return combinations.Any(combination => combination.AllowOutOfStockOrders);
    }

    private async Task<IQueryable<WorkflowOrderItemSelection>> BuildFilteredQueryAsync(OrderWorkflowStage stage,
        WorkflowOrderItemSearchCriteria criteria)
    {
        
        criteria ??= new WorkflowOrderItemSearchCriteria();
        var vendor = await _workContext.GetCurrentVendorAsync();
        var configuredProductExtensionTypes = await GetConfiguredProductExtensionTypesAsync(stage);
        var query = BuildStageQuery(stage, configuredProductExtensionTypes);

        if (vendor != null)
            query = query.Where(item => item.Product.VendorId == vendor.Id);

        if (!string.IsNullOrWhiteSpace(criteria.PaymentMethod) &&
            !string.Equals(criteria.PaymentMethod, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(item => item.Order.PaymentMethodSystemName == criteria.PaymentMethod);
        }

        if (stage == OrderWorkflowStage.Sales)
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            criteria.OnlyUnpaid = await _genericAttributeService.GetAttributeAsync<bool>(customer, SystemHelper.OrderWorkflowSalesIsPaid);
            query = criteria.OnlyUnpaid
                ? query.Where(item => item.Order.PaymentStatusId != (int)PaymentStatus.Paid)
                : query.Where(item => item.Order.PaymentStatusId == (int)PaymentStatus.Paid);
        }
        else if (criteria.OnlyUnpaid)
        {
            query = query.Where(item => item.Order.PaymentStatusId != (int)PaymentStatus.Paid);
        }

        if (criteria.FromDate.HasValue || criteria.ToDate.HasValue)
        {
            var timeZone = await _dateTimeHelper.GetCurrentTimeZoneAsync();
            var fromDateUtc = criteria.FromDate.HasValue
                ? _dateTimeHelper.ConvertToUtcTime(criteria.FromDate.Value, timeZone)
                : (DateTime?)null;
            var toDateUtc = criteria.ToDate.HasValue
                ? _dateTimeHelper.ConvertToUtcTime(criteria.ToDate.Value, timeZone)
                : (DateTime?)null;

            query = query.Where(item =>
                (!fromDateUtc.HasValue || item.Order.CreatedOnUtc >= fromDateUtc.Value) &&
                (!toDateUtc.HasValue || item.Order.CreatedOnUtc <= toDateUtc.Value));
        }

        if (criteria.GroupProductId > 0)
        {
            var store = await _storeContext.GetCurrentStoreAsync();
            var associatedProductIds = (await _productService.GetAssociatedProductsAsync(criteria.GroupProductId, store.Id))
                .Select(product => product.Id)
                .ToArray();

            query = query.Where(item => associatedProductIds.Contains(item.OrderItem.ProductId));
        }
        else if (criteria.AssociatedProductId > 0)
        {
            IQueryable<int> workflowAssociatedProductIds;

            if (configuredProductExtensionTypes.Contains(CoreSystemHelper.SystemMode.AccessAll))
            {
                workflowAssociatedProductIds = from product in _productRepository.Table
                                               where product.ProductTypeId == (int)ProductType.SimpleProduct &&
                                                     product.Published && !product.Deleted
                                               select product.Id;
            }
            else
            {
                workflowAssociatedProductIds = from product in _productRepository.Table
                                               join extension in _productTypeExtensionRepository.Table
                                                   on product.Id equals extension.ProductId
                                               where product.ProductTypeId == (int)ProductType.SimpleProduct &&
                                                     configuredProductExtensionTypes.Contains(extension.ProductTypeId) &&
                                                     extension.RecordTypeId == CoreSystemHelper.RecordType.Configuration &&
                                                     product.Published && !product.Deleted
                                               select product.Id;
            }

            query = query.Where(item => workflowAssociatedProductIds.Contains(item.OrderItem.ProductId));
        }

        if (criteria.AssociatedProductId > 0)
            query = query.Where(item => item.OrderItem.ProductId == criteria.AssociatedProductId);

        if (!string.IsNullOrWhiteSpace(criteria.SearchProductName) &&
            criteria.GroupProductId <= 0 &&
            criteria.AssociatedProductId <= 0)
        {
            query = query.Where(item =>
                item.Product.Published &&
                !item.Product.Deleted &&
                item.Product.Name.Contains(criteria.SearchProductName));
        }

        return query;
    }

    private async Task<CoreSystemHelper.SystemMode[]> GetConfiguredProductExtensionTypesAsync(OrderWorkflowStage stage)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var orderWorkflowSettings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>(store.Id);
        var productExtensionTypeIds = stage switch
        {
            OrderWorkflowStage.Sales => orderWorkflowSettings.SalesProductExtensionTypeIds,
            OrderWorkflowStage.Processing => orderWorkflowSettings.ProcessingProductExtensionTypeIds,
            OrderWorkflowStage.Delivery => orderWorkflowSettings.DeliveryProductExtensionTypeIds,
            OrderWorkflowStage.FamilyEventsSales => orderWorkflowSettings.FamilyEventsSalesProductExtensionTypeIds,
            OrderWorkflowStage.ReservationSales => orderWorkflowSettings.ReservationSalesProductExtensionTypeIds,
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "The workflow stage is not supported.")
        };

        return (productExtensionTypeIds ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => int.TryParse(value, out var productExtensionTypeId) ? productExtensionTypeId : 0)
            .Where(productExtensionTypeId => productExtensionTypeId > 0 &&
                Enum.IsDefined(typeof(CoreSystemHelper.SystemMode), productExtensionTypeId))
            .Distinct()
            .Select(productExtensionTypeId => (CoreSystemHelper.SystemMode)productExtensionTypeId)
            .ToArray();
    }

    private IQueryable<WorkflowOrderItemSelection> BuildStageQuery(OrderWorkflowStage stage,
        IReadOnlyCollection<CoreSystemHelper.SystemMode> configuredProductExtensionTypes)
    {
        var configurationRecordType = CoreSystemHelper.RecordType.Configuration;
        var accessAllProductTypes = configuredProductExtensionTypes.Contains(CoreSystemHelper.SystemMode.AccessAll);

        var query = from orderItem in _orderItemRepository.Table
                    join order in _orderRepository.Table on orderItem.OrderId equals order.Id
                    join product in _productRepository.Table on orderItem.ProductId equals product.Id
                    join parentProduct in _productRepository.Table on product.ParentGroupedProductId equals parentProduct.Id into parentProducts
                    from parentProduct in parentProducts.DefaultIfEmpty()
                    join billingAddress in _addressRepository.Table on order.BillingAddressId equals billingAddress.Id into billingAddresses
                    from billingAddress in billingAddresses.DefaultIfEmpty()
                    select new WorkflowOrderItemSelection
                    {
                        OrderItem = orderItem,
                        Order = order,
                        Product = product,
                        ParentProduct = parentProduct,
                        BillingAddress = billingAddress,
                        HasConfiguredProductExtensionType = accessAllProductTypes ||
                            _productTypeExtensionRepository.Table.Any(extension =>
                                extension.ProductId == product.Id &&
                                configuredProductExtensionTypes.Contains(extension.ProductTypeId) &&
                                extension.RecordTypeId == configurationRecordType)
                    };

        if (!configuredProductExtensionTypes.Any())
            return query.Where(item => false);

        return stage switch
        {
            OrderWorkflowStage.Sales => query.Where(item =>
                !item.Order.Deleted &&
                item.HasConfiguredProductExtensionType &&
                item.Order.OrderStatusId == (int)OrderStatus.Pending),

            OrderWorkflowStage.FamilyEventsSales => query.Where(item =>
                !item.Order.Deleted &&
                item.HasConfiguredProductExtensionType &&
                item.Order.OrderStatusId == (int)OrderStatus.Pending),

            OrderWorkflowStage.ReservationSales => query.Where(item =>
                !item.Order.Deleted &&
                item.HasConfiguredProductExtensionType &&
                item.Order.OrderStatusId == (int)OrderStatus.Pending),

            OrderWorkflowStage.Processing => query.Where(item =>
                !item.Order.Deleted &&
                item.HasConfiguredProductExtensionType &&
                item.Order.OrderStatusId == (int)OrderStatus.Processing &&
                (item.Order.PaymentStatusId == (int)PaymentStatus.Paid ||
                 item.Order.PaymentStatusId == (int)PaymentStatus.Authorized) &&
                item.Order.ShippingStatusId == (int)ShippingStatus.NotYetShipped),

            OrderWorkflowStage.Delivery => query.Where(item =>
                !item.Order.Deleted &&
                item.HasConfiguredProductExtensionType &&
                item.Order.OrderStatusId == (int)OrderStatus.Processing &&
                (item.Order.PaymentStatusId == (int)PaymentStatus.Paid ||
                 item.Order.PaymentStatusId == (int)PaymentStatus.Authorized) &&
                item.Order.ShippingStatusId == (int)ShippingStatus.PartiallyShipped),

            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, "The workflow stage is not supported.")
        };
    }

    #endregion

}
