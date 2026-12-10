using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.Seo;
using Nop.Services.Shipping;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Models.Orders;
using Nop.Web.Framework.Factories;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.OrderWorkflow.Models;
using Nop.Plugin.Apollo.OrderWorkflow.Services;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;

namespace Nop.Plugin.Apollo.OrderWorkflow.Factories;

public partial class OrderWorkflowModelFactory : IOrderWorkflowModelFactory
{

    #region Fields

    protected readonly IWorkContext _workContext;
    protected readonly CatalogSettings _catalogSettings;
    protected readonly IAclSupportedModelFactory _aclSupportedModelFactory;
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
    protected readonly IOrderWorkflowService _orderWorkflowService;
    protected readonly INotificationService _notificationService;
    protected readonly IAttributeService<CheckoutAttribute, CheckoutAttributeValue> _checkoutAttributeService;
    protected readonly IOrderService _orderService;
    protected readonly IShipmentService _shipmentService;
    protected readonly IShippingService _shippingService;
    protected readonly ShippingSettings _shippingSettings;
    protected readonly ICountryService _countryService;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IWarehouseService _warehouseService;

    #endregion

    #region Ctor

    public OrderWorkflowModelFactory(IWorkContext workContext,
        CatalogSettings catalogSettings,
        IAclSupportedModelFactory aclSupportedModelFactory,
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
        ISettingService settingService,
        IOrderWorkflowService orderWorkflowService,
        INotificationService notificationService,
        IAttributeService<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeService,
        IOrderService orderService,
        IShipmentService shipmentService,
        IShippingService shippingService,
        ShippingSettings shippingSettings,
        ICountryService countryService,
        IDateTimeHelper dateTimeHelper,
        IWarehouseService warehouseService)
    {
        _workContext = workContext;
        _catalogSettings = catalogSettings;
        _aclSupportedModelFactory = aclSupportedModelFactory;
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
        _orderWorkflowService = orderWorkflowService;
        _notificationService = notificationService;
        _checkoutAttributeService = checkoutAttributeService;
        _orderService = orderService;
        _shipmentService = shipmentService;
        _shippingService = shippingService;
        _shippingSettings = shippingSettings;
        _countryService = countryService;
        _dateTimeHelper = dateTimeHelper;
        _warehouseService = warehouseService;
    }

    #endregion

    #region Utilities

    private static IList<int> ParseProductExtensionTypeIds(string productExtensionTypeIds)
    {
        return (productExtensionTypeIds ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(value => int.TryParse(value, out var productExtensionTypeId) ? productExtensionTypeId : 0)
            .Where(productExtensionTypeId => productExtensionTypeId > 0 &&
                Enum.IsDefined(typeof(CoreSystemHelper.SystemMode), productExtensionTypeId))
            .Distinct()
            .ToList();
    }

    #endregion

    #region Methods

    /// <summary>
    /// Prepare Configuration model
    /// </summary>
    /// <param name="configModel">Configure model</param>
    /// <returns>Configure model</returns>
    public virtual async Task<ConfigureModel> PrepareConfigurationModelAsync(ConfigureModel model)
    {
        if (model == null)
            throw new ArgumentNullException(nameof(model));

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var apolloConfigSettings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>(storeScope);

        var orderWorkflowAccessSettings = await _settingService.LoadSettingAsync<OrderWorkflowAccessSettings>(storeScope);

        bool access = await _orderWorkflowService.AuthorizeAsync(CoreSystemHelper.AccessMode.Configure, apolloConfigSettings.PublicKey, apolloConfigSettings.PrivateKey);

        model.Enabled = apolloConfigSettings.Enabled;
        if (model.Enabled)
        {
            if (!access)
                model.Enabled = false;
        }

        model.PublicKey = apolloConfigSettings.PublicKey;
        model.PrivateKey = apolloConfigSettings.PrivateKey;

        model.OrderWorkflowEnabled = apolloConfigSettings.OrderWorkflowEnabled;
        model.OrderWorkflowAccessEnabled = orderWorkflowAccessSettings.AccessOrderWorkflow ? "" : "none";
        model.ActiveStoreScopeConfiguration = storeScope;

        if (!String.IsNullOrEmpty(apolloConfigSettings.ProductAttributeIds))
        {
            model.ProductAttributeIds = apolloConfigSettings.ProductAttributeIds.Split(',').Select(int.Parse).ToList();
        }

        if (!String.IsNullOrEmpty(apolloConfigSettings.CheckoutAttributeIds))
            model.CheckoutAttributeIds = apolloConfigSettings.CheckoutAttributeIds.Split(',').Select(int.Parse).ToList();

        if (!String.IsNullOrEmpty(apolloConfigSettings.ZeroValueCheckoutAttributeIds))
            model.ZeroValueCheckoutAttributeIds = apolloConfigSettings.ZeroValueCheckoutAttributeIds.Split(',').Select(int.Parse).ToList();

        model.MaximumNumofNights = apolloConfigSettings.MaximumNumofNights;
        model.DeleteTablesOnUninstall = apolloConfigSettings.DeleteTablesOnUninstall;
        model.DeleteConfigurationDataOnUninstall = apolloConfigSettings.DeleteConfigurationDataOnUninstall;
        model.AttachFileLocation = apolloConfigSettings.AttachFileLocation;
        model.OrderWorkflowURLPattern = apolloConfigSettings.OrderWorkflowURLPattern;
        model.SalesProductExtensionTypeIds = ParseProductExtensionTypeIds(apolloConfigSettings.SalesProductExtensionTypeIds);
        model.ProcessingProductExtensionTypeIds = ParseProductExtensionTypeIds(apolloConfigSettings.ProcessingProductExtensionTypeIds);
        model.DeliveryProductExtensionTypeIds = ParseProductExtensionTypeIds(apolloConfigSettings.DeliveryProductExtensionTypeIds);
        model.FamilyEventsSalesProductExtensionTypeIds = ParseProductExtensionTypeIds(apolloConfigSettings.FamilyEventsSalesProductExtensionTypeIds);
        model.ReservationSalesProductExtensionTypeIds = ParseProductExtensionTypeIds(apolloConfigSettings.ReservationSalesProductExtensionTypeIds);
        model.DaysUntilFirstPaymentReminder = apolloConfigSettings.DaysUntilFirstPaymentReminder > 0
            ? apolloConfigSettings.DaysUntilFirstPaymentReminder
            : 4;
        model.DaysBetweenPaymentReminders = apolloConfigSettings.DaysBetweenPaymentReminders > 0
            ? apolloConfigSettings.DaysBetweenPaymentReminders
            : 3;

        model.AvailableProductExtensionTypes = Enum.GetValues(typeof(CoreSystemHelper.SystemMode))
            .OfType<CoreSystemHelper.SystemMode>()
            .Where(productExtensionType => productExtensionType != CoreSystemHelper.SystemMode.NoAccess)
            .Select(productExtensionType => new SelectListItem
            {
                Text = productExtensionType.ToString(),
                Value = ((int)productExtensionType).ToString()
            })
            .ToList();

        // Prepare room type product attributes
        model.AvailableProductAttributes = (await _productAttributeService.GetAllProductAttributesAsync()).Select(productAttribute => new SelectListItem
        {
            Text = productAttribute.Name,
            Value = productAttribute.Id.ToString()

        }).ToList();

        //prepare available checkout attributes
        model.AvailableCheckoutAttributes = (await _checkoutAttributeService.GetAllAttributesAsync()).Select(checkoutAttribute => new SelectListItem
        {
            Text = checkoutAttribute.Name,
            Value = checkoutAttribute.Id.ToString()
        }).ToList();

        model.ActiveStoreScopeConfiguration = storeScope;
        if (storeScope > 0)
        {
            model.Enabled_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.Enabled, storeScope);
            model.OrderWorkflowEnabled_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.OrderWorkflowEnabled, storeScope);
            model.MaximumNumofNights_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.MaximumNumofNights, storeScope);
            model.ProductAttributeId_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.ProductAttributeIds, storeScope);
            model.CheckoutAttributeId_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.CheckoutAttributeIds, storeScope);
            model.ZeroValueCheckoutAttributeId_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.ZeroValueCheckoutAttributeIds, storeScope);
            model.AttachFileLocation_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.AttachFileLocation, storeScope);
            model.SalesProductExtensionTypeIds_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.SalesProductExtensionTypeIds, storeScope);
            model.ProcessingProductExtensionTypeIds_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.ProcessingProductExtensionTypeIds, storeScope);
            model.DeliveryProductExtensionTypeIds_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DeliveryProductExtensionTypeIds, storeScope);
            model.FamilyEventsSalesProductExtensionTypeIds_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.FamilyEventsSalesProductExtensionTypeIds, storeScope);
            model.ReservationSalesProductExtensionTypeIds_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.ReservationSalesProductExtensionTypeIds, storeScope);
            model.DaysUntilFirstPaymentReminder_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DaysUntilFirstPaymentReminder, storeScope);
            model.DaysBetweenPaymentReminders_OverrideForStore = await _settingService.SettingExistsAsync(apolloConfigSettings, x => x.DaysBetweenPaymentReminders, storeScope);
        }

        if (!access)
            _notificationService.ErrorNotification("Demo Version has Expired - Please enter the Public and Private Keys");

        return model;
    }

    /// <summary>
    /// Prepare Management model
    /// </summary>
    /// <param name="Management">Management model</param>
    /// <returns>Management model</returns>
    public virtual async Task<ManagementModel> PrepareManagementModelAsync(ManagementModel model)
    {
        if (model == null)
            throw new ArgumentNullException(nameof(model));

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var apolloConfigSettings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>(storeScope);

        return model;
    }

    /// <summary>
    /// Prepare shipment model
    /// </summary>
    /// <param name="model">Shipment model</param>
    /// <param name="shipment">Shipment</param>
    /// <param name="order">Order</param>
    /// <param name="excludeProperties">Whether to exclude populating of some properties of model</param>
    /// <returns>Shipment model</returns>
    public virtual async Task<OrderShipmentModel> PrepareOrderShipmentModelAsync(OrderShipmentModel model, Shipment shipment, Order order, bool excludeProperties = false)
    {
        if (shipment != null)
        {
            //fill in model values from the entity

            model = new OrderShipmentModel();

            model.Id = shipment.Id;
            model.OrderId = shipment.OrderId;               
            model.TotalWeight = shipment.TotalWeight.ToString();
            model.TrackingNumber = shipment.TrackingNumber;
            model.ShippedDate = shipment.ShippedDateUtc.ToString();
            model.ShippedDateUtc = shipment.ShippedDateUtc;
            model.DeliveryDate = shipment.DeliveryDateUtc.ToString();
            model.DeliveryDateUtc = shipment.DeliveryDateUtc;
            model.AdminComment = shipment.AdminComment;

            model.CanShip = !shipment.ShippedDateUtc.HasValue;
            model.CanDeliver = shipment.ShippedDateUtc.HasValue && !shipment.DeliveryDateUtc.HasValue;

            var shipmentOrder = await _orderService.GetOrderByIdAsync(shipment.OrderId);

            model.CustomOrderNumber = shipmentOrder.CustomOrderNumber;

            model.ShippedDate = shipment.ShippedDateUtc.HasValue
                ? (await _dateTimeHelper.ConvertToUserTimeAsync(shipment.ShippedDateUtc.Value, DateTimeKind.Utc)).ToString()
                : await _localizationService.GetResourceAsync("Admin.Orders.Shipments.ShippedDate.NotYet");
            model.DeliveryDate = shipment.DeliveryDateUtc.HasValue
                ? (await _dateTimeHelper.ConvertToUserTimeAsync(shipment.DeliveryDateUtc.Value, DateTimeKind.Utc)).ToString()
                : await _localizationService.GetResourceAsync("Admin.Orders.Shipments.DeliveryDate.NotYet");

            model.TotalWeight = string.Empty;

            //prepare shipment items
            foreach (var item in await _shipmentService.GetShipmentItemsByShipmentIdAsync(shipment.Id))
            {
                var orderItem = await _orderService.GetOrderItemByIdAsync(item.OrderItemId);
                if (orderItem == null)
                    continue;

                var product = await _productService.GetProductByIdAsync(orderItem.ProductId);

                //fill in model values from the entity
                var shipmentItemModel = new ShipmentItemModel
                {
                    Id = item.Id,
                    QuantityInThisShipment = item.Quantity,
                    ShippedFromWarehouse = (await _warehouseService.GetWarehouseByIdAsync(item.WarehouseId))?.Name
                };

                await PrepareShipmentItemModel(shipmentItemModel, orderItem, product);

                model.Items.Add(shipmentItemModel);
            }

            //prepare shipment events
            if (!string.IsNullOrEmpty(shipment.TrackingNumber))
            {
                var shipmentTracker = await _shipmentService.GetShipmentTrackerAsync(shipment);
                if (shipmentTracker != null)
                {
                    model.TrackingNumberUrl = await shipmentTracker.GetUrlAsync(shipment.TrackingNumber, shipment);
                    if (_shippingSettings.DisplayShipmentEventsToStoreOwner)
                        await PrepareShipmentStatusEventModelsAsync(model.ShipmentStatusEvents, shipment);
                }
            }
        }

        if (shipment != null)
            return model;

        model.OrderId = order.Id;
        model.CustomOrderNumber = order.CustomOrderNumber;

        var orderItems = (await _orderService.GetOrderItemsAsync(order.Id, isShipEnabled: true, 
            vendorId: (await _workContext.GetCurrentVendorAsync())?.Id ?? 0)).ToList();

        foreach (var orderItem in orderItems)
        {
            var shipmentItemModel = new ShipmentItemModel();

            var product = await _productService.GetProductByIdAsync(orderItem.ProductId);

            await PrepareShipmentItemModel(shipmentItemModel, orderItem, product);

            if (product.ManageInventoryMethod == ManageInventoryMethod.ManageStock &&
                product.UseMultipleWarehouses)
            {
                //multiple warehouses supported
                shipmentItemModel.AllowToChooseWarehouse = true;
                foreach (var pwi in (await _productService.GetAllProductWarehouseInventoryRecordsAsync(orderItem.ProductId)).OrderBy(w => w.WarehouseId).ToList())
                {
                    if (await _warehouseService.GetWarehouseByIdAsync(pwi.WarehouseId) is Warehouse warehouse)
                    {
                        shipmentItemModel.AvailableWarehouses.Add(new ShipmentItemModel.WarehouseInfo
                        {
                            WarehouseId = warehouse.Id,
                            WarehouseName = warehouse.Name,
                            StockQuantity = pwi.StockQuantity,
                            ReservedQuantity = pwi.ReservedQuantity,
                            PlannedQuantity =
                                await _shipmentService.GetQuantityInShipmentsAsync(product, warehouse.Id, true, true)
                        });
                    }
                }
            }
            else
            {
                //multiple warehouses are not supported
                var warehouse = await _warehouseService.GetWarehouseByIdAsync(product.WarehouseId);
                if (warehouse != null)
                {
                    shipmentItemModel.AvailableWarehouses.Add(new ShipmentItemModel.WarehouseInfo
                    {
                        WarehouseId = warehouse.Id,
                        WarehouseName = warehouse.Name,
                        StockQuantity = product.StockQuantity
                    });
                }
            }

            model.Items.Add(shipmentItemModel);
        }

        return model;
    }

    /// <summary>
    /// Prepare shipment item model
    /// </summary>
    /// <param name="model">Shipment item model</param>
    /// <param name="orderItem">Order item</param>
    /// <param name="product">Product item</param>
    protected virtual async Task PrepareShipmentItemModel(ShipmentItemModel model, OrderItem orderItem, Product product)
    {
        if (model == null)
            throw new ArgumentNullException(nameof(model));

        if (orderItem is null)
            throw new ArgumentNullException(nameof(orderItem));

        if (product is null)
            throw new ArgumentNullException(nameof(product));

        if (orderItem.ProductId != product.Id)
            throw new ArgumentException($"{nameof(orderItem.ProductId)} != {nameof(product.Id)}");

        //fill in additional values (not existing in the entity)
        model.OrderItemId = orderItem.Id;
        model.ProductId = orderItem.ProductId;
        model.ProductName = product.Name;
        model.Sku = await _productService.FormatSkuAsync(product, orderItem.AttributesXml);
        model.AttributeInfo = orderItem.AttributeDescription;
        model.ShipSeparately = product.ShipSeparately;
        model.QuantityOrdered = orderItem.Quantity;
        model.QuantityInAllShipments = await _orderService.GetTotalNumberOfItemsInAllShipmentsAsync(orderItem);
        model.QuantityToAdd = await _orderService.GetTotalNumberOfItemsCanBeAddedToShipmentAsync(orderItem);

        var baseWeight = string.Empty;
        var baseDimension = string.Empty;
        if (orderItem.ItemWeight.HasValue)
            model.ItemWeight = $"{orderItem.ItemWeight:F2} [{baseWeight}]";
        model.ItemDimensions =
            $"{product.Length:F2} x {product.Width:F2} x {product.Height:F2} [{baseDimension}]";

        if (!product.IsRental)
            return;

        var rentalStartDate = orderItem.RentalStartDateUtc.HasValue
            ? _productService.FormatRentalDate(product, orderItem.RentalStartDateUtc.Value) : string.Empty;
        var rentalEndDate = orderItem.RentalEndDateUtc.HasValue
            ? _productService.FormatRentalDate(product, orderItem.RentalEndDateUtc.Value) : string.Empty;
        model.RentalInfo = string.Format(await _localizationService.GetResourceAsync("Order.Rental.FormattedDate"), 
            rentalStartDate, rentalEndDate);
    }

    /// <summary>
    /// Prepare shipment status event models
    /// </summary>
    /// <param name="models">List of shipment status event models</param>
    /// <param name="shipment">Shipment</param>
    /// <returns>A task that represents the asynchronous operation</returns> 
    public virtual async Task PrepareShipmentStatusEventModelsAsync(IList<ShipmentStatusEventModel> models, Shipment shipment)
    {
        if (models == null)
            throw new ArgumentNullException(nameof(models));

        var shipmentTracker = await _shipmentService.GetShipmentTrackerAsync(shipment);
        var shipmentEvents = await shipmentTracker.GetShipmentEventsAsync(shipment.TrackingNumber);
        if (shipmentEvents == null)
            return;

        foreach (var shipmentEvent in shipmentEvents)
        {
            var shipmentStatusEventModel = new ShipmentStatusEventModel
            {
                Date = shipmentEvent.Date,
                EventName = shipmentEvent.EventName,
                Location = shipmentEvent.Location
            };
            var shipmentEventCountry = await _countryService.GetCountryByTwoLetterIsoCodeAsync(shipmentEvent.CountryCode);
            shipmentStatusEventModel.Country = shipmentEventCountry != null
                ? await _localizationService.GetLocalizedAsync(shipmentEventCountry, x => x.Name) : shipmentEvent.CountryCode;
            models.Add(shipmentStatusEventModel);
        }
    }

    #endregion
}
