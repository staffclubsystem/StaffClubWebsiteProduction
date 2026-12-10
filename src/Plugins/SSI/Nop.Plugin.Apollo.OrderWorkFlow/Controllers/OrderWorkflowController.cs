using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Mvc;
using Nop.Web.Framework.Models.Extensions;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Seo;
using Nop.Core.Domain.Shipping;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Services.Stores;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;
using IProductModelFactory = Nop.Web.Factories.IProductModelFactory;

using Nop.Web.Areas.Admin.Models.Payments;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.OrderWorkflow.ExportImport;
using Nop.Plugin.Apollo.OrderWorkflow.Factories;
using Nop.Plugin.Apollo.OrderWorkflow.Models;
using Nop.Plugin.Apollo.OrderWorkflow.Services;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;

namespace Nop.Plugin.Apollo.OrderWorkflow.Controllers;

public partial class OrderWorkflowController : BasePluginController
{

    #region Fields

    protected readonly IWorkContext _workContext;
    protected readonly IStoreService _storeService;
    protected readonly ICustomerService _customerService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IPermissionService _permissionService;
    protected readonly ISettingService _settingService;
    protected readonly IStoreContext _storeContext;
    protected readonly IOrderWorkflowModelFactory _orderWorkflowModelFactory;
    protected readonly IOrderWorkflowService _orderWorkflowService;
    protected readonly IWorkflowOrderItemSelectionService _workflowOrderItemSelectionService;
    protected readonly IProductService _productService;
    protected readonly IProductModelFactory _productModelFactory;
    protected readonly HttpContext _context;
    protected readonly IHttpContextAccessor _httpContextAccessor;
    protected readonly IPriceFormatter _priceFormatter;
    protected readonly ICurrencyService _currencyService;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly INopDataProvider _dataProvider;
    protected readonly IOrderService _orderService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IPaymentService _paymentService;
    protected readonly IPaymentModelFactory _paymentModelFactory;
    protected readonly ILogger _logger;
    protected readonly IExportImportManager _exportImportManager;
    protected readonly ICustomerActivityService _customerActivityService;
    protected readonly IOrderProcessingService _orderProcessingService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IOrderItemPdfService _orderItemPdfService;
    protected readonly OrderSettings _orderSettings;
    protected readonly IOrderModelFactory _orderModelFactory;
    protected readonly ShoppingCartSettings _shoppingCartSettings;
    protected readonly IUrlRecordService _urlRecordService;
    protected readonly IProductTemplateService _productTemplateService;
    protected readonly INotificationService _notificationService;
    protected readonly IPluginService _pluginService;
    protected readonly IPaymentPluginManager _paymentPluginManager;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly ICategoryService _categoryService;
    protected readonly IOrderWorkflowInstallService _apolloInstallService;
    protected readonly IStaticCacheManager _cacheManager;
    protected readonly IRecentlyViewedProductsService _recentlyViewedProductsService;
    protected readonly IRepository<UrlRecord> _urlRecordRepository;
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly OrderWorkflowAccessSettings _orderWorkflowAccessSettings;
    protected readonly INopFileProvider _fileProvider;
    protected readonly IShippingPluginManager _shippingPluginManager;
    protected readonly OrderWorkflowSettings _orderWorkflowSettings;
    protected readonly IWebHelper _webHelper;
    protected readonly IShipmentService _shipmentService;
    protected readonly IRepository<ProductWarehouseInventory> _productWarehouseInventoryRepository;
    protected readonly IMailingLabelPdfService _mailingLabelPdfService;

    #endregion

    #region Ctor

    public OrderWorkflowController(IWorkContext workContext,
        IStoreService storeService,
        ICustomerService customerService,
        ILocalizationService localizationService,
        IPermissionService permissionService,
        ISettingService settingService,
        IStoreContext storeContext,
        IOrderWorkflowModelFactory orderWorkflowModelFactory,
        IOrderWorkflowService orderWorkflowService,
        IWorkflowOrderItemSelectionService workflowOrderItemSelectionService,
        IProductService productService,
        IProductModelFactory productModelFactory,
        IHttpContextAccessor httpContextAccessor,
        IPriceFormatter priceFormatter,
        ICurrencyService currencyService,
        IProductAttributeService productAttributeService,
        INopDataProvider dataProvider,
        IDateTimeHelper dateTimeHelper,
        ILogger logger,
        IExportImportManager exportImportManager,
        ICustomerActivityService customerActivityService,
        IOrderProcessingService orderProcessingService,
        IOrderService orderService,
        IGenericAttributeService genericAttributeService,
        IPaymentService paymentService,
        IPaymentModelFactory paymentModelFactory,
        IOrderItemPdfService orderItemPdfService,
        OrderSettings orderSettings,
        IOrderModelFactory orderModelFactory,
        ShoppingCartSettings shoppingCartSettings,
        IUrlRecordService urlRecordService,
        IProductTemplateService productTemplateService,
        INotificationService notificationService,
        IPluginService pluginService,
        IPaymentPluginManager paymentPluginManager,
        IShoppingCartService shoppingCartService,
        ICategoryService categoryService,
        IOrderWorkflowInstallService apolloInstallService,
        IStaticCacheManager cacheManager,
        IRecentlyViewedProductsService recentlyViewedProductsService,
        IRepository<UrlRecord> urlRecordRepository,
        IProductTypeExtensionsService productTypeExtensionsService,
        OrderWorkflowAccessSettings orderWorkflowAccessSettings,
        INopFileProvider fileProvider,
        IShippingPluginManager shippingPluginManager,
        OrderWorkflowSettings orderWorkflowSettings,
        IWebHelper webHelper,
        IShipmentService shipmentService,
        IRepository<ProductWarehouseInventory> productWarehouseInventoryRepository,
        IMailingLabelPdfService mailingLabelPdfService)
    {
        _workContext = workContext;
        _storeService = storeService;
        _customerService = customerService;
        _localizationService = localizationService;
        _permissionService = permissionService;
        _settingService = settingService;
        _storeContext = storeContext;
        _orderWorkflowModelFactory = orderWorkflowModelFactory;
        _orderWorkflowService = orderWorkflowService;
        _workflowOrderItemSelectionService = workflowOrderItemSelectionService;
        _productService = productService;
        _productModelFactory = productModelFactory;
        _httpContextAccessor = httpContextAccessor;
        _context = this._httpContextAccessor.HttpContext;
        _priceFormatter = priceFormatter;
        _currencyService = currencyService;
        _productAttributeService = productAttributeService;
        _dataProvider = dataProvider;
        _orderService = orderService;
        _paymentService = paymentService;
        _paymentModelFactory = paymentModelFactory;
        _dateTimeHelper = dateTimeHelper;
        _logger = logger;
        _exportImportManager = exportImportManager;
        _customerActivityService = customerActivityService;
        _orderProcessingService = orderProcessingService;
        _genericAttributeService = genericAttributeService;
        _orderItemPdfService = orderItemPdfService;
        _orderSettings = orderSettings;
        _orderModelFactory = orderModelFactory;
        _shoppingCartSettings = shoppingCartSettings;
        _urlRecordService = urlRecordService;
        _productTemplateService = productTemplateService;
        _notificationService = notificationService;
        _pluginService = pluginService;
        _paymentPluginManager = paymentPluginManager;
        _shoppingCartService = shoppingCartService;
        _categoryService = categoryService;
        _apolloInstallService = apolloInstallService;
        _cacheManager = cacheManager;
        _recentlyViewedProductsService = recentlyViewedProductsService;
        _urlRecordRepository = urlRecordRepository;
        _productTypeExtensionsService = productTypeExtensionsService;
        _orderWorkflowAccessSettings = orderWorkflowAccessSettings;
        _fileProvider = fileProvider;
        _shippingPluginManager = shippingPluginManager;
        _orderWorkflowSettings = orderWorkflowSettings;
        _webHelper = webHelper;
        _shipmentService = shipmentService;
        _productWarehouseInventoryRepository = productWarehouseInventoryRepository;
        _mailingLabelPdfService = mailingLabelPdfService;
    }

    #endregion

    #region Utilities

    protected virtual async Task<bool> HasAccessToOrder(Order order)
    {
        return order != null && await HasAccessToOrderAsync(order.Id);
    }

    protected virtual async Task<bool> HasAccessToShipmentAsync(Shipment shipment)
    {
        if (shipment == null)
            throw new ArgumentNullException(nameof(shipment));

        if (await _workContext.GetCurrentVendorAsync() == null)
            //not a vendor; has access
            return true;

        return await HasAccessToOrderAsync(shipment.OrderId);
    }

    protected virtual async ValueTask<bool> HasAccessToOrderAsync(Order order)
    {
        return order != null && await HasAccessToOrderAsync(order.Id);
    }

    protected virtual async Task<bool> HasAccessToOrderAsync(int orderId)
    {
        if (orderId == 0)
            return false;

        if (await _workContext.GetCurrentVendorAsync() == null)
            //not a vendor; has access
            return true;

        var vendorId = (await _workContext.GetCurrentVendorAsync()).Id;
        var hasVendorProducts = (await _orderService.GetOrderItemsAsync(orderId, vendorId: vendorId)).Any();

        return hasVendorProducts;
    }

    protected virtual async ValueTask<bool> HasAccessToProductAsync(OrderItem orderItem)
    {
        if (orderItem == null || orderItem.ProductId == 0)
            return false;

        if (await _workContext.GetCurrentVendorAsync() == null)
            //not a vendor; has access
            return true;

        var vendorId = (await _workContext.GetCurrentVendorAsync()).Id;

        return (await _productService.GetProductByIdAsync(orderItem.ProductId))?.VendorId == vendorId;
    }

    protected async Task LogEditOrderAsync(int orderId)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId);

        await _customerActivityService.InsertActivityAsync("EditOrder",
            string.Format(await _localizationService.GetResourceAsync("ActivityLog.EditOrder"), order.CustomOrderNumber), order);
    }

    protected virtual string GetCustomerEmailDetails(Address billingAddress)
    {
        return billingAddress == null
            ? string.Empty
            : $"{billingAddress.FirstName} {billingAddress.LastName} ({billingAddress.Email})";
    }

    protected virtual string GetCustomerFullNameDetails(Address billingAddress)
    {
        return billingAddress == null
            ? string.Empty
            : $"{billingAddress.FirstName} {billingAddress.LastName}";
    }

    /// <summary>
    /// Resolves a selection from a workflow screen into distinct orders after validating the submitted IDs,
    /// current workflow stage, and the active user's vendor access.
    /// </summary>
    protected virtual async Task<IList<Order>> GetSelectedWorkflowOrdersAsync(
        string selectedIds,
        OrderWorkflowStage stage)
    {
        if (string.IsNullOrWhiteSpace(selectedIds))
            return new List<Order>();

        var selectedItemIds = selectedIds
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => int.TryParse(value, out var itemId) ? itemId : 0)
            .Where(itemId => itemId > 0)
            .Distinct()
            .ToArray();

        if (!selectedItemIds.Any())
            return new List<Order>();

        var selections = await _workflowOrderItemSelectionService.GetSelectedAsync(stage, selectedItemIds);
        var vendor = await _workContext.GetCurrentVendorAsync();
        var orders = new Dictionary<int, Order>();

        foreach (var selection in selections)
        {
            if (vendor != null && selection.Product.VendorId != vendor.Id)
                continue;

            orders.TryAdd(selection.Order.Id, selection.Order);
        }

        return orders.Values.ToList();
    }

    protected virtual async Task<IList<OrderItem>> GetSelectedWorkflowOrderItemsAsync(
        string selectedIds,
        OrderWorkflowStage stage)
    {
        if (string.IsNullOrWhiteSpace(selectedIds))
            return new List<OrderItem>();

        var selectedItemIds = selectedIds
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => int.TryParse(value, out var itemId) ? itemId : 0)
            .Where(itemId => itemId > 0)
            .Distinct()
            .ToArray();

        if (!selectedItemIds.Any())
            return new List<OrderItem>();

        var selections = await _workflowOrderItemSelectionService.GetSelectedAsync(stage, selectedItemIds);
        var vendor = await _workContext.GetCurrentVendorAsync();
        var orderItems = new List<OrderItem>();

        foreach (var selection in selections)
        {
            if (vendor == null || selection.Product.VendorId == vendor.Id)
                orderItems.Add(selection.OrderItem);
        }

        return orderItems;
    }

    protected virtual WorkflowOrderItemSearchCriteria CreateWorkflowOrderItemSearchCriteria(
        string paymentMethod,
        DateTime? fromDate,
        DateTime? toDate,
        bool onlyUnpaid,
        bool orderByCustomerName,
        int groupProductId,
        int associatedProductId,
        string searchProductName = "",
        int pageIndex = 0,
        int pageSize = int.MaxValue)
    {
        return new WorkflowOrderItemSearchCriteria
        {
            PaymentMethod = paymentMethod,
            FromDate = fromDate,
            ToDate = toDate,
            OnlyUnpaid = onlyUnpaid,
            OrderByCustomerName = orderByCustomerName,
            GroupProductId = groupProductId,
            AssociatedProductId = associatedProductId,
            SearchProductName = searchProductName,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    protected virtual async Task<bool> CanOperateWorkflowAsync()
    {
        return await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW) &&
            await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Operate);
    }

    protected virtual async ValueTask<bool> HasAccessToOrderItemAsync(OrderItem orderItem)
    {
        if (orderItem == null)
            throw new ArgumentNullException(nameof(orderItem));

        var vendor = await _workContext.GetCurrentVendorAsync();
        if (vendor == null)
            //not a vendor; has access
            return true;

        var vendorId = vendor.Id;
        var product = await _productService.GetProductByIdAsync(orderItem.ProductId);

        return product.VendorId == vendorId;
    }

    /// <summary>
    /// Balance the given quantity in the warehouses.
    /// </summary>
    /// <param name="product">Product</param>
    /// <param name="warehouseId">Warehouse identifier</param>
    /// <param name="quantity">Quantity</param>
    public virtual async Task BalanceInventoryAsync(Product product, int warehouseId, int quantity)
    {
        if (product == null)
            throw new ArgumentNullException(nameof(product));

        //Warehouse to which reserve is being transferred
        var productInventory = _productWarehouseInventoryRepository.Table
            .Where(pwi => pwi.ProductId == product.Id && pwi.WarehouseId == warehouseId)
            .ToList()
            .FirstOrDefault();

        if (productInventory == null)
            return;

        var selectQty = Math.Min(productInventory.StockQuantity - productInventory.ReservedQuantity, quantity);
        productInventory.ReservedQuantity += selectQty;

        //remove from reserve in other warehouses what has just been reserved in the current warehouse to equalize the total
        var productAnotherInventories = _productWarehouseInventoryRepository.Table
            .Where(pwi => pwi.ProductId == product.Id && pwi.WarehouseId != warehouseId)
            .OrderByDescending(ob => ob.ReservedQuantity)
            .ToList();

        var qty = selectQty;
        //We need to make a balance in all warehouses, as resources of one warehouse may not be enough
        foreach (var productAnotherInventory in productAnotherInventories)
        {
            if (qty > 0)
            {
                if (productAnotherInventory.ReservedQuantity >= qty)
                {
                    productAnotherInventory.ReservedQuantity -= qty;
                }
                else
                {
                    //Here we can transfer only a part of the reserve, the rest will be sought in other warehouses.
                    qty = selectQty - productAnotherInventory.ReservedQuantity;
                    productAnotherInventory.ReservedQuantity = 0;
                }
            }
        }

        await _productService.UpdateProductAsync(product);
    }

    private static string SerializeProductExtensionTypeIds(IEnumerable<int> productExtensionTypeIds)
    {
        return string.Join(",", (productExtensionTypeIds ?? Array.Empty<int>())
            .Where(productExtensionTypeId => productExtensionTypeId > 0 &&
                Enum.IsDefined(typeof(CoreSystemHelper.SystemMode), productExtensionTypeId))
            .Distinct());
    }

    #endregion

    #region Configure Methods

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual async Task<ActionResult> Configure()
    {
        var model = new ConfigureModel();

        model = await _orderWorkflowModelFactory.PrepareConfigurationModelAsync(model);

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/Configure.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual async Task<ActionResult> Configure(ConfigureModel model)
    {
        if (!ModelState.IsValid)
            return await Configure();

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var apolloConfigSettings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>(storeScope);

        var orderWorkflowAccessSettings = await _settingService.LoadSettingAsync<OrderWorkflowAccessSettings>();

        bool install = apolloConfigSettings.Enabled;
        bool enabled = model.Enabled;
        if (!enabled)
        {
            bool access = await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Configure, model.PublicKey, model.PrivateKey);
            if (!access)
                model.Enabled = enabled = false;
        }

        bool modelEnabled = apolloConfigSettings.Enabled;
        bool modelOrderWorkflowEnabled = apolloConfigSettings.OrderWorkflowEnabled;

        apolloConfigSettings.PublicKey = model.PublicKey;

        apolloConfigSettings.Enabled = model.Enabled;
        apolloConfigSettings.OrderWorkflowEnabled = model.OrderWorkflowEnabled;
        apolloConfigSettings.MaximumNumofNights = model.MaximumNumofNights;
        apolloConfigSettings.DeleteTablesOnUninstall = model.DeleteTablesOnUninstall;
        apolloConfigSettings.DeleteConfigurationDataOnUninstall = model.DeleteConfigurationDataOnUninstall;
        apolloConfigSettings.AttachFileLocation = model.AttachFileLocation;
        apolloConfigSettings.OrderWorkflowURLPattern = model.OrderWorkflowURLPattern;
        apolloConfigSettings.SalesProductExtensionTypeIds = SerializeProductExtensionTypeIds(model.SalesProductExtensionTypeIds);
        apolloConfigSettings.ProcessingProductExtensionTypeIds = SerializeProductExtensionTypeIds(model.ProcessingProductExtensionTypeIds);
        apolloConfigSettings.DeliveryProductExtensionTypeIds = SerializeProductExtensionTypeIds(model.DeliveryProductExtensionTypeIds);
        apolloConfigSettings.FamilyEventsSalesProductExtensionTypeIds = SerializeProductExtensionTypeIds(model.FamilyEventsSalesProductExtensionTypeIds);
        apolloConfigSettings.ReservationSalesProductExtensionTypeIds = SerializeProductExtensionTypeIds(model.ReservationSalesProductExtensionTypeIds);
        apolloConfigSettings.DaysUntilFirstPaymentReminder = model.DaysUntilFirstPaymentReminder;
        apolloConfigSettings.DaysBetweenPaymentReminders = model.DaysBetweenPaymentReminders;

        string str = string.Empty;
        if (model.ProductAttributeIds != null)
        {
            str = string.Join(",", model.ProductAttributeIds);
        }
        apolloConfigSettings.ProductAttributeIds = str;

        str = string.Empty;
        if (model.CheckoutAttributeIds != null)
        {
            str = string.Join(",", model.CheckoutAttributeIds);
        }
        apolloConfigSettings.CheckoutAttributeIds = str;

        str = string.Empty;
        if (model.ZeroValueCheckoutAttributeIds != null)
        {
            str = string.Join(",", model.ZeroValueCheckoutAttributeIds);
        }
        apolloConfigSettings.ZeroValueCheckoutAttributeIds = str;

        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.PublicKey, 0, false);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.DeleteTablesOnUninstall);
        await _settingService.SaveSettingAsync(apolloConfigSettings, x => x.DeleteConfigurationDataOnUninstall);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.Enabled, model.Enabled_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.OrderWorkflowEnabled, model.OrderWorkflowEnabled_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.MaximumNumofNights, model.MaximumNumofNights_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.ProductAttributeIds, model.ProductAttributeId_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.CheckoutAttributeIds, model.CheckoutAttributeId_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.ZeroValueCheckoutAttributeIds, model.ZeroValueCheckoutAttributeId_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.AttachFileLocation, model.AttachFileLocation_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.OrderWorkflowURLPattern, model.OrderWorkflowEnabled_OverrideForStore, storeScope, true);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.SalesProductExtensionTypeIds, model.SalesProductExtensionTypeIds_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.ProcessingProductExtensionTypeIds, model.ProcessingProductExtensionTypeIds_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DeliveryProductExtensionTypeIds, model.DeliveryProductExtensionTypeIds_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.FamilyEventsSalesProductExtensionTypeIds, model.FamilyEventsSalesProductExtensionTypeIds_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.ReservationSalesProductExtensionTypeIds, model.ReservationSalesProductExtensionTypeIds_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DaysUntilFirstPaymentReminder, model.DaysUntilFirstPaymentReminder_OverrideForStore, storeScope, false);
        await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.DaysBetweenPaymentReminders, model.DaysBetweenPaymentReminders_OverrideForStore, storeScope, false);

        //Only install sample data for All Stores

        if (storeScope == 0)
        {
            if (modelEnabled && !apolloConfigSettings.Enabled)
                await _apolloInstallService.InstallLocalisationAsync(false);
            else if (!modelEnabled && apolloConfigSettings.Enabled)
                await _apolloInstallService.InstallLocalisationAsync(true);

            if (modelOrderWorkflowEnabled && !apolloConfigSettings.OrderWorkflowEnabled)
                await _apolloInstallService.InstallOrderWorkflowProducts(false);
            else if (!modelOrderWorkflowEnabled && apolloConfigSettings.OrderWorkflowEnabled)
                await _apolloInstallService.InstallOrderWorkflowProducts(true);

        }

        await _orderWorkflowService.LoadSystemAccessAsync();

        //now clear settings cache
        await _cacheManager.ClearAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return await Configure();
    }

    #endregion

    #region Manage Methods

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Manage()
    {
        ManagementModel model = new ManagementModel();

        //var localResources = _apolloCorePlugin.GetPluginResources();
        //await _localizationService.AddOrUpdateLocaleResourceAsync(localResources);

        model = await _orderWorkflowModelFactory.PrepareManagementModelAsync(model);

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/Manage/Manage.cshtml", model);
    }

    [HttpPost]
    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public async Task<IActionResult> Manage(ConfigureModel model)
    {

        if (await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
        {
            if (!ModelState.IsValid)
                return await Manage();

            var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
            var apolloConfigSettings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>(storeScope);

        }

        return await Manage();
    }

    #endregion

    #region Order Workflow

    public virtual IActionResult Index()
    {
        return RedirectToAction("Display");
    }

    #endregion

    #region Product Functions

    #endregion

    #region Order Manage

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    public virtual async Task<IActionResult> OrderWorkflowManage()
    {
        if (!await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Manage))
            return AccessDeniedView();

        var model = new ManagementModel();

        model = await _orderWorkflowModelFactory.PrepareManagementModelAsync(model);

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/Manage/Manage.cshtml", model);
    }

    #endregion

    #region Order Shipments

    public async Task<IActionResult> AddShipment(int id, string btnId)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        //try to get an order with the specified id
        var order = await _orderService.GetOrderByIdAsync(id);
        if (order == null)
            return RedirectToAction("List");

        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null && !await HasAccessToOrder(order))
            return RedirectToAction("List");

        //prepare model
        var model = await _orderWorkflowModelFactory.PrepareOrderShipmentModelAsync(new OrderShipmentModel(), null, order);

        model.BtnId = btnId;

        if (model.Items.Count == 0)
        {
            ViewBag.RefreshPage = true;
            ViewBag.Message = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Sales.NoOrderItemsToShip");
            ViewBag.btnId = btnId;
        }
        else
        {
            var itemsFromMultipleWarehouses = model.Items.Where(x => x.AllowToChooseWarehouse && x.AvailableWarehouses.Count > 1).ToList();
            if (itemsFromMultipleWarehouses.Count() == 0)
            {
                bool added = false;
                var itemsHaveWarehouses = model.Items.All(x => x.AvailableWarehouses.Count == 1);
                var itemsSomeHaveWarehouses = model.Items.Any(x => x.AvailableWarehouses.Count == 1);

                if (itemsHaveWarehouses)
                {
                    model.AdminComment = "Automatcally created shipment";
                    model.TrackingNumber = order.Id.ToString();

                    added = await InsertShipmentAsync(model);
                }

                if (added)
                {
                    ViewBag.RefreshPage = true;
                    ViewBag.Message = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Sales.ShipmentAdded");
                    ViewBag.btnId = btnId;
                }

                if (!itemsSomeHaveWarehouses)
                {
                    ViewBag.RefreshPage = true;
                    ViewBag.Message = await _localizationService.GetResourceAsync("Plugin.Apollo.OrderWorkflow.Sales.NoWarehousesAvailable");
                    ViewBag.btnId = btnId;
                }

            }
        }

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/AddShipment.cshtml", model);
    }

    [HttpPost]
    public virtual async Task<IActionResult> AddShipment(string btnId, OrderShipmentModel model, IFormCollection form)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        //try to get an order with the specified id
        var order = await _orderService.GetOrderByIdAsync(model.OrderId);
        if (order == null)
            return RedirectToAction("List");

        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null && !await HasAccessToOrderAsync(order))
            return RedirectToAction("List");

        var orderItems = await _orderService.GetOrderItemsAsync(order.Id, isShipEnabled: true);
        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null)
        {
            orderItems = await orderItems.WhereAwait(HasAccessToProductAsync).ToListAsync();
        }

        var shipment = new Shipment
        {
            OrderId = order.Id,
            TrackingNumber = model.TrackingNumber,
            TotalWeight = null,
            AdminComment = model.AdminComment,
            CreatedOnUtc = DateTime.UtcNow
        };

        var shipmentItems = new List<ShipmentItem>();

        decimal? totalWeight = null;

        foreach (var orderItem in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);

            //ensure that this product can be shipped (have at least one item to ship)
            var maxQtyToAdd = await _orderService.GetTotalNumberOfItemsCanBeAddedToShipmentAsync(orderItem);
            if (maxQtyToAdd <= 0)
                continue;

            var qtyToAdd = 0; //parse quantity
            foreach (var formKey in form.Keys)
                if (formKey.Equals($"qtyToAdd{orderItem.Id}", StringComparison.InvariantCultureIgnoreCase))
                {
                    int.TryParse(form[formKey], out qtyToAdd);
                    break;
                }

            var warehouseId = 0;
            if (product.ManageInventoryMethod == ManageInventoryMethod.ManageStock &&
                product.UseMultipleWarehouses)
            {
                //multiple warehouses supported
                //warehouse is chosen by a store owner
                foreach (var formKey in form.Keys)
                    if (formKey.Equals($"warehouse_{orderItem.Id}", StringComparison.InvariantCultureIgnoreCase))
                    {
                        int.TryParse(form[formKey], out warehouseId);
                        break;
                    }
            }
            else
            {
                //multiple warehouses are not supported
                warehouseId = product.WarehouseId;
            }

            //validate quantity
            if (qtyToAdd <= 0)
                continue;
            if (qtyToAdd > maxQtyToAdd)
                qtyToAdd = maxQtyToAdd;

            //ok. we have at least one item. let's create a shipment (if it does not exist)

            var orderItemTotalWeight = orderItem.ItemWeight * qtyToAdd;
            if (orderItemTotalWeight.HasValue)
            {
                if (!totalWeight.HasValue)
                    totalWeight = 0;
                totalWeight += orderItemTotalWeight.Value;
            }

            //create a shipment item
            shipmentItems.Add(new ShipmentItem
            {
                OrderItemId = orderItem.Id,
                Quantity = qtyToAdd,
                WarehouseId = warehouseId
            });

            var quantityWithReserved = await _productService.GetTotalStockQuantityAsync(product, true, warehouseId);
            var quantityTotal = await _productService.GetTotalStockQuantityAsync(product, false, warehouseId);

            //currently reserved in current stock
            var quantityReserved = quantityTotal - quantityWithReserved;

            //If the quantity of the reserve product in the warehouse does not coincide with the total quantity of goods in the basket, 
            //it is necessary to redistribute the reserve to the warehouse
            if (!(quantityReserved == qtyToAdd && quantityReserved == maxQtyToAdd))
                await BalanceInventoryAsync(product, warehouseId, qtyToAdd);
        }

        //if we have at least one item in the shipment, then save it
        if (shipmentItems.Any())
        {
            shipment.TotalWeight = totalWeight;
            await _shipmentService.InsertShipmentAsync(shipment);

            foreach (var shipmentItem in shipmentItems)
            {
                shipmentItem.ShipmentId = shipment.Id;
                await _shipmentService.InsertShipmentItemAsync(shipmentItem);
            }

            //add a note
            await _orderService.InsertOrderNoteAsync(new OrderNote
            {
                OrderId = order.Id,
                Note = "A shipment has been added",
                DisplayToCustomer = false,
                CreatedOnUtc = DateTime.UtcNow
            });

            if (model.CanShip)
                await _orderProcessingService.ShipAsync(shipment, true);

            if (model.CanShip && model.CanDeliver)
                await _orderProcessingService.DeliverAsync(shipment, true);

            await LogEditOrderAsync(order.Id);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Orders.Shipments.Added"));

            return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id, btnId = model.BtnId});
        }

        _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Admin.Orders.Shipments.NoProductsSelected"));

        return RedirectToAction("AddShipment", model);
    }

    public async Task<bool> InsertShipmentAsync(OrderShipmentModel model)
    {

        var orderItems = await _orderService.GetOrderItemsAsync(model.OrderId, isShipEnabled: true);
        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null)
        {
            orderItems = await orderItems.WhereAwait(HasAccessToProductAsync).ToListAsync();
        }

        var shipment = new Shipment
        {
            OrderId = model.OrderId,
            TrackingNumber = model.TrackingNumber,
            TotalWeight = null,
            AdminComment = model.AdminComment,
            CreatedOnUtc = DateTime.UtcNow
        };

        var shipmentItems = new List<ShipmentItem>();

        decimal? totalWeight = null;

        foreach (var orderItem in orderItems)
        {
            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);

            //ensure that this product can be shipped (have at least one item to ship)
            var maxQtyToAdd = await _orderService.GetTotalNumberOfItemsCanBeAddedToShipmentAsync(orderItem);
            if (maxQtyToAdd <= 0)
                continue;

            var qtyToAdd = orderItem.Quantity;

            //multiple warehouses are not supported
            var warehouseId = product.WarehouseId;

            var item = model.Items.Where(x => x.OrderItemId == orderItem.Id).FirstOrDefault();
            if (item != null)
                warehouseId = item.AvailableWarehouses.FirstOrDefault().WarehouseId;

            if (warehouseId != 0)
            {

                //validate quantity
                if (qtyToAdd <= 0)
                    continue;
                if (qtyToAdd > maxQtyToAdd)
                    qtyToAdd = maxQtyToAdd;

                //ok. we have at least one item. let's create a shipment (if it does not exist)

                var orderItemTotalWeight = orderItem.ItemWeight * qtyToAdd;
                if (orderItemTotalWeight.HasValue)
                {
                    if (!totalWeight.HasValue)
                        totalWeight = 0;
                    totalWeight += orderItemTotalWeight.Value;
                }

                //create a shipment item
                shipmentItems.Add(new ShipmentItem
                {
                    OrderItemId = orderItem.Id,
                    Quantity = qtyToAdd,
                    WarehouseId = warehouseId
                });

                var quantityWithReserved = await _productService.GetTotalStockQuantityAsync(product, true, warehouseId);
                var quantityTotal = await _productService.GetTotalStockQuantityAsync(product, false, warehouseId);

                //currently reserved in current stock
                var quantityReserved = quantityTotal - quantityWithReserved;

                //If the quantity of the reserve product in the warehouse does not coincide with the total quantity of goods in the basket, 
                //it is necessary to redistribute the reserve to the warehouse
                if (!(quantityReserved == qtyToAdd && quantityReserved == maxQtyToAdd))
                    await BalanceInventoryAsync(product, warehouseId, qtyToAdd);
            }
        }

        //if we have at least one item in the shipment, then save it
        if (shipmentItems.Any())
        {
            shipment.TotalWeight = totalWeight;
            await _shipmentService.InsertShipmentAsync(shipment);

            foreach (var shipmentItem in shipmentItems)
            {
                shipmentItem.ShipmentId = shipment.Id;
                await _shipmentService.InsertShipmentItemAsync(shipmentItem);
            }

            //add a note
            await  _orderService.InsertOrderNoteAsync(new OrderNote
            {
                OrderId = model.OrderId,
                Note = "An automatic shipment has been added",
                DisplayToCustomer = false,
                CreatedOnUtc = DateTime.UtcNow
            });

            if (model.CanShip)
                await  _orderProcessingService.ShipAsync(shipment, true);

            if (model.CanShip && model.CanDeliver)
                await _orderProcessingService.DeliverAsync(shipment, true);

            await LogEditOrderAsync(model.OrderId);

            return true;

        }

        return false;
    }

    public virtual async Task<IActionResult> OrderShipmentDetails(int id, string btnId)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        //try to get a shipment with the specified id
        var shipment = await _shipmentService.GetShipmentByIdAsync(id);
        if (shipment == null)
            return RedirectToAction("List");

        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null && !await HasAccessToShipmentAsync(shipment))
            return RedirectToAction("List");

        //prepare model
        var model = await _orderWorkflowModelFactory.PrepareOrderShipmentModelAsync(null, shipment, null);

        ViewBag.RefreshPage = true;
        ViewBag.btnId = btnId;

        return View("~/Plugins/SSI.Apollo.OrderWorkflow/Views/AddShipment.cshtml", model);
    }

    [HttpPost]
    public virtual async Task<IActionResult> DeleteShipment(int id)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        //try to get a shipment with the specified id
        var shipment = await _shipmentService.GetShipmentByIdAsync(id);
        if (shipment == null)
            return RedirectToAction("List");

        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null && !await HasAccessToShipmentAsync(shipment))
            return RedirectToAction("List");

        foreach (var shipmentItem in await _shipmentService.GetShipmentItemsByShipmentIdAsync(shipment.Id))
        {
            var orderItem = await _orderService.GetOrderItemByIdAsync(shipmentItem.OrderItemId);
            if (orderItem == null)
                continue;

            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);

            await _productService.ReverseBookedInventoryAsync(product, shipmentItem,
                string.Format(await _localizationService.GetResourceAsync("Admin.StockQuantityHistory.Messages.DeleteShipment"), shipment.OrderId));
        }

        var orderId = shipment.OrderId;
        await _shipmentService.DeleteShipmentAsync(shipment);

        var order = await _orderService.GetOrderByIdAsync(orderId);
        //add a note
        await _orderService.InsertOrderNoteAsync(new OrderNote
        {
            OrderId = order.Id,
            Note = "A shipment has been deleted",
            DisplayToCustomer = false,
            CreatedOnUtc = DateTime.UtcNow
        });

        await LogEditOrderAsync(order.Id);

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Orders.Shipments.Deleted"));
        return RedirectToAction("Edit", new { id = orderId });
    }

    [HttpPost, ActionName("OrderShipmentDetails")]
    [FormValueRequired("settrackingnumber")]
    public virtual async Task<IActionResult> SetTrackingNumber(OrderShipmentModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        //try to get a shipment with the specified id
        var shipment = await _shipmentService.GetShipmentByIdAsync(model.Id);
        if (shipment == null)
            return RedirectToAction("List");

        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null && !await HasAccessToShipmentAsync(shipment))
            return RedirectToAction("List");

        shipment.TrackingNumber = model.TrackingNumber;
        await _shipmentService.UpdateShipmentAsync(shipment);

        return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id });
    }

    [HttpPost, ActionName("OrderShipmentDetails")]
    [FormValueRequired("setadmincomment")]
    public virtual async Task<IActionResult> SetShipmentAdminComment(OrderShipmentModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        //try to get a shipment with the specified id
        var shipment = await _shipmentService.GetShipmentByIdAsync(model.Id);
        if (shipment == null)
            return RedirectToAction("List");

        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null && !await HasAccessToShipmentAsync(shipment))
            return RedirectToAction("List");

        shipment.AdminComment = model.AdminComment;
        await _shipmentService.UpdateShipmentAsync(shipment);

        return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id });
    }

    [HttpPost, ActionName("OrderShipmentDetails")]
    [FormValueRequired("setasshipped")]
    public virtual async Task<IActionResult> SetAsShipped(int id)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        //try to get a shipment with the specified id
        var shipment = await _shipmentService.GetShipmentByIdAsync(id);
        if (shipment == null)
            return RedirectToAction("List");

        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null && !await HasAccessToShipmentAsync(shipment))
            return RedirectToAction("List");

        try
        {
            await _orderProcessingService.ShipAsync(shipment, true);
            await LogEditOrderAsync(shipment.OrderId);
            return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id });
        }
        catch (Exception exc)
        {
            //error
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id });
        }
    }

    [HttpPost, ActionName("OrderShipmentDetails")]
    [FormValueRequired("saveshippeddate")]
    public virtual async Task<IActionResult> EditShippedDate(OrderShipmentModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        //try to get a shipment with the specified id
        var shipment = await _shipmentService.GetShipmentByIdAsync(model.Id);
        if (shipment == null)
            return RedirectToAction("List");

        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null && !await HasAccessToShipmentAsync(shipment))
            return RedirectToAction("List");

        try
        {
            if (!model.ShippedDateUtc.HasValue)
            {
                throw new Exception("Enter shipped date");
            }

            shipment.ShippedDateUtc = model.ShippedDateUtc;
            await _shipmentService.UpdateShipmentAsync(shipment);
            return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id });
        }
        catch (Exception exc)
        {
            //error
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id });
        }
    }

    [HttpPost, ActionName("OrderShipmentDetails")]
    [FormValueRequired("setasdelivered")]
    public virtual async Task< IActionResult> SetAsDelivered(int id)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        //try to get a shipment with the specified id
        var shipment = await _shipmentService.GetShipmentByIdAsync(id);
        if (shipment == null)
            return RedirectToAction("List");

        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null && !await HasAccessToShipmentAsync(shipment))
            return RedirectToAction("List");

        try
        {
            await _orderProcessingService.DeliverAsync(shipment, true);
            await LogEditOrderAsync(shipment.OrderId);
            return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id });
        }
        catch (Exception exc)
        {
            //error
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id });
        }
    }

    [HttpPost, ActionName("OrderShipmentDetails")]
    [FormValueRequired("savedeliverydate")]
    public virtual async Task<IActionResult> EditDeliveryDate(OrderShipmentModel model)
    {
        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return AccessDeniedView();

        //try to get a shipment with the specified id
        var shipment = await _shipmentService.GetShipmentByIdAsync(model.Id);
        if (shipment == null)
            return RedirectToAction("List");

        //a vendor should have access only to his products
        if (await _workContext.GetCurrentVendorAsync() != null && !await HasAccessToShipmentAsync(shipment))
            return RedirectToAction("List");

        try
        {
            if (!model.DeliveryDateUtc.HasValue)
            {
                throw new Exception("Enter delivery date");
            }

            shipment.DeliveryDateUtc = model.DeliveryDateUtc;
            await _shipmentService.UpdateShipmentAsync(shipment);
            return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id });
        }
        catch (Exception exc)
        {
            //error
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("OrderShipmentDetails", new { id = shipment.Id });
        }
    }

    #endregion

    #region Mark Order As 

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> MarkOrderAsPaid(string selectedIds)
    {
        if (!await CanOperateWorkflowAsync())
            return AccessDeniedView();

        var orders = await GetSelectedWorkflowOrdersAsync(
            selectedIds,
            OrderWorkflowStage.Sales);

        foreach (var order in orders)
        {
            try
            {
                if (order.PaymentStatus != PaymentStatus.Paid)
                {
                    await _orderProcessingService.MarkOrderAsPaidAsync(order);
                    await LogEditOrderAsync(order.Id);
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc, false);
                return RedirectToAction("OrderWorkflowSales");
            }
        }

        return RedirectToAction("OrderWorkflowSales");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> MarkOrderAsApproved(string selectedIds)
    {
        if (!await CanOperateWorkflowAsync())
            return AccessDeniedView();

        var orders = await GetSelectedWorkflowOrdersAsync(
            selectedIds,
            OrderWorkflowStage.Sales);

        foreach (var order in orders)
        {
            try
            {
                if (await _orderWorkflowService.CanMarkOrderAsApprovedAsync(order))
                {
                    await _orderWorkflowService.MarkOrderAsApprovedAsync(order);
                    await LogEditOrderAsync(order.Id);
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc, false);
                return RedirectToAction("OrderWorkflowSales");
            }
        }

        return RedirectToAction("OrderWorkflowSales");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> MarkOrderReturnedToBeChecked(string selectedIds)
    {
        if (!await CanOperateWorkflowAsync())
            return AccessDeniedView();

        var orders = await GetSelectedWorkflowOrdersAsync(
            selectedIds,
            OrderWorkflowStage.Processing);

        foreach (var order in orders)
        {
            try
            {
                if (_orderWorkflowService.CanMarkOrderReturnedToBeChecked(order))
                {
                    await _orderWorkflowService.MarkOrderReturnedToBeChecked(order);
                    await LogEditOrderAsync(order.Id);
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc, false);
                return RedirectToAction("OrderWorkflowProcess");
            }
        }

        return RedirectToAction("OrderWorkflowProcess");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> MarkOrderAsProcessed(string selectedIds)
    {
        if (!await CanOperateWorkflowAsync())
            return AccessDeniedView();

        var orders = await GetSelectedWorkflowOrdersAsync(
            selectedIds,
            OrderWorkflowStage.Processing);

        foreach (var order in orders)
        {
            try
            {
                if (_orderWorkflowService.CanMarkOrderAsProcessedAsync(order))
                {
                    await _orderWorkflowService.MarkOrderAsProcessedAsync(order);
                    await LogEditOrderAsync(order.Id);
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc, false);
                return RedirectToAction("OrderWorkflowProcess");
            }
        }

        return RedirectToAction("OrderWorkflowProcess");
    }

    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> MarkOrderReturnedToBeProcessed(string selectedIds)
    {
        if (!await CanOperateWorkflowAsync())
            return AccessDeniedView();

        var orders = await GetSelectedWorkflowOrdersAsync(
            selectedIds,
            OrderWorkflowStage.Delivery);

        foreach (var order in orders)
        {
            try
            {
                if (_orderWorkflowService.CanMarkOrderReturnedToBeProcessedAsync(order))
                {
                    await _orderWorkflowService.MarkOrderReturnedToBeProcessedAsync(order);
                    await LogEditOrderAsync(order.Id);
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc, false);
                return RedirectToAction("OrderWorkflowDelivery");
            }
        }

        return RedirectToAction("OrderWorkflowDelivery");
    }


    [AuthorizeAdmin]
    [Area(AreaNames.ADMIN)]
    [HttpPost]
    public virtual async Task<IActionResult> MarkOrderAsInTransit(string selectedIds)
    {
        if (!await CanOperateWorkflowAsync())
            return AccessDeniedView();

        var orders = await GetSelectedWorkflowOrdersAsync(
            selectedIds,
            OrderWorkflowStage.Delivery);

        foreach (var order in orders)
        {
            try
            {
                if (_orderWorkflowService.CanMarkOrderAsInTransitAsync(order))
                {
                    await _orderWorkflowService.MarkOrderAsInTransitAsync(order);
                    await LogEditOrderAsync(order.Id);
                }
            }
            catch (Exception exc)
            {
                await _notificationService.ErrorNotificationAsync(exc, false);
                return RedirectToAction("OrderWorkflowDelivery");
            }
        }

        return RedirectToAction("OrderWorkflowDelivery");
    }

    #endregion

    #region Export

    #endregion

}