using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Shipping;
using Nop.Core.Events;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Services.Shipping.Pickup;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;

using Nop.Plugin.Apollo.POS.Domain;
using Nop.Plugin.Apollo.POS.Settings;

namespace Nop.Plugin.Apollo.POS.Services;

public partial class ApolloPOSService : IApolloPOSService
{

    #region Fields

    protected readonly IEventPublisher _eventPublisher;
    protected readonly IRepository<Order> _orderRepository;
    protected readonly IRepository<OrderItem> _orderItemRepository;
    protected readonly IRepository<Product> _productRepository;
    protected readonly ApolloPOSSettings _apolloPOSSettings;
    protected readonly IOrderService _orderService;
    protected readonly IProductService _productService;
    protected readonly IProductAttributeService _productAttributeService;
    protected readonly IProductTemplateService _productTemplateService;
    protected readonly IStoreContext _storeContext;
    protected readonly IPermissionService _permissionService;
    protected readonly ILocalizationService _localizationService;
    protected readonly ILogger _logger;
    protected readonly IWorkContext _workContext;
    protected readonly IDateTimeHelper _dateTimeHelper;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IAddressService _addressService;
    protected readonly ISettingService _settingService;
    protected readonly ITaxService _taxService;
    protected readonly ICurrencyService _currencyService;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IAclService _aclService;
    protected readonly IVendorService _vendorService;
    protected readonly ICustomerService _customerService;
    protected readonly IEncryptionService _encryptionService;
    protected readonly IRepository<ShoppingCartItem> _sciRepository;
    protected readonly IShippingService _shippingService;
    protected readonly IShippingMethodsService _shippingMethodService;
    protected readonly IPaymentPluginManager _paymentPluginManager;
    protected readonly IPickupPluginManager _pickupPluginManager;
    protected readonly IShippingPluginManager _shippingPluginManager;
    protected readonly IRepository<ProductCategory> _productCategoryRepository;
    protected readonly IRepository<StorePickupPoint> _storePickupPointRepository;

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor

    public ApolloPOSService(IEventPublisher eventPublisher,
        IRepository<Order> orderRepository,
        IRepository<OrderItem> orderItemRepository,
        IRepository<Product> productRepository,
        ApolloPOSSettings apolloPOSSettings,
        IOrderService orderService,
        IProductService productService,
        IProductAttributeService productAttributeService,
        IProductTemplateService productTemplateService,
        IStoreContext storeContext,
        IPermissionService permissionService,
        ILocalizationService localizationService,
        ILogger logger,
        IWorkContext workContext,
        IDateTimeHelper dateTimeHelper,
        IGenericAttributeService genericAttributeService,
        IAddressService addressService,
        ISettingService settingService,
        ITaxService taxService,
        ICurrencyService currencyService,
        IStoreMappingService storeMappingService,
        IAclService aclService,
        IVendorService vendorService,
        ICustomerService customerService,
        IEncryptionService encryptionService,
        IRepository<ShoppingCartItem> sciRepository,
        IShippingService shippingService,
        IShippingMethodsService shippingMethodService,
        IPaymentPluginManager paymentPluginManager,
        IPickupPluginManager pickupPluginManager,
        IShippingPluginManager shippingPluginManager,
        IRepository<ProductCategory> productCategoryRepository,
        IRepository<StorePickupPoint> storePickupPointRepository)
    {
        _eventPublisher = eventPublisher;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _productRepository = productRepository;
        _apolloPOSSettings = apolloPOSSettings;
        _orderService = orderService;
        _productService = productService;
        _productAttributeService = productAttributeService;
        _productTemplateService = productTemplateService;
        _storeContext = storeContext;
        _permissionService = permissionService;
        _localizationService = localizationService;
        _logger = logger;
        _workContext = workContext;
        _dateTimeHelper = dateTimeHelper;
        _genericAttributeService = genericAttributeService;
        _addressService = addressService;
        _settingService = settingService;
        _taxService = taxService;
        _currencyService = currencyService;
        _storeMappingService = storeMappingService;
        _aclService = aclService;
        _vendorService = vendorService;
        _customerService = customerService;
        _encryptionService = encryptionService;
        _sciRepository = sciRepository;
        _shippingService = shippingService;
        _shippingMethodService = shippingMethodService;
        _paymentPluginManager = paymentPluginManager;
        _pickupPluginManager = pickupPluginManager;
        _shippingPluginManager = shippingPluginManager;
        _productCategoryRepository = productCategoryRepository;
        _storePickupPointRepository = storePickupPointRepository;
    }

    #endregion

    #region Utility

    #endregion

    #region Methods

    public async Task<bool> AuthorizeAsync(SystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "")
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);

        if (true)
        {
            PermissionRecord acesss = _systemHelper.GetAccessPermission(requestedAccess);
            return await _permissionService.AuthorizeAsync(acesss);
        }
        else
        {
            string message = string.Format("Plugin {0} was installed for Store {1} with PublicKey {2} and PrivateKey {3}",
                SystemHelper.ApolloDefaults.SystemName, urlInstall, publicKey, publicKey);
            await _logger.InformationAsync(message);
        }

        return false;
    }

    /// <summary>
    /// Place log in system log
    /// </summary>
    public async Task ApolloLogAsync(LogLevel logLevel, string shortMessage, string fullMessage = "", Customer? customer = null)
    {
        if (logLevel == LogLevel.Error)
            await _logger.InsertLogAsync(logLevel, shortMessage, fullMessage, customer);

        else if (_apolloPOSSettings.TestMode || logLevel == LogLevel.Information)
            await _logger.InsertLogAsync(logLevel, shortMessage, fullMessage, customer);
    }

    #endregion

    #region Members

    /// <summary>
    /// Gets all member roles
    /// </summary>
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer roles
    /// </returns>
    public virtual async Task<IList<CustomerRole>> GetAllMemberRolesAsync(bool showHidden = false)
    {
        var excludedRoleNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Administrators",
            "System Manager",
            "Guests"
        };

        return (await _customerService.GetAllCustomerRolesAsync(showHidden: true))
            .Where(customerRole => showHidden ||
                (customerRole.Active && !excludedRoleNames.Contains(customerRole.Name)))
            .OrderBy(customerRole => customerRole.Name)
            .ToList();
    }

    #endregion

    #region System Mode

    /// <summary>
    /// Gets all system modes
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="availableSystemModes">available system modes as select list</param> 
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<IList<SelectListItem>> GetAllSystemModesAsync(Customer customer,
        IList<SelectListItem>? availableSystemModes = null, bool showHidden = false)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        if (availableSystemModes == null)
            availableSystemModes = new List<SelectListItem>();

        var selectedSystemMode = await _genericAttributeService.GetAttributeAsync<string>(customer,
            ApolloPOSDefaults.POSCheckoutSystemMode, store.Id);

        int count = 0;
        availableSystemModes.Add(new SelectListItem
        {
            Value = count.ToString(),
            Text = "Default",
            Selected = "Default".Equals(selectedSystemMode)
        });
        count++;
        availableSystemModes.Add(new SelectListItem
        {
            Value = count.ToString(),
            Text = "Customer",
            Selected = "Customer".Equals(selectedSystemMode)
        });

        return availableSystemModes;
    }

    /// <summary>
    /// Gets the default system mode for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<string> GetDefaultSystemModeAsync(Customer customer)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var selectedSystemMode = await _genericAttributeService.GetAttributeAsync<string>(customer,
            ApolloPOSDefaults.POSCheckoutSystemMode, store.Id);

        if (selectedSystemMode == null)
        {
            selectedSystemMode = "Customer";
            await _genericAttributeService.SaveAttributeAsync<string>(customer, ApolloPOSDefaults.POSCheckoutSystemMode, selectedSystemMode, store.Id);
        }

        return selectedSystemMode;
    }

    #endregion

    #region Payment Methods

    /// <summary>
    /// Gets the list of all payment methods
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="availablePaymentMethods">available payment methods as select list</param> 
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list of payment methods
    /// </returns>
    public async Task<IList<SelectListItem>> GetAllPaymentMethodsAsync(Customer customer,
        IList<SelectListItem>? availablePaymentMethods = null, bool selectSaved = true, bool showHidden = false)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        if (availablePaymentMethods == null)
            availablePaymentMethods = new List<SelectListItem>();

        var selectedPaymentMethod = string.Empty;
        if (selectSaved)
        {
            selectedPaymentMethod = await _genericAttributeService.GetAttributeAsync<string>(customer,
                ApolloPOSDefaults.SelectedPaymentMethod, store.Id);
        }

        availablePaymentMethods.Add(new SelectListItem { Value = "0", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.PaymentMethod") });
        var paymentMethods = await _paymentPluginManager.LoadActivePluginsAsync(customer, store.Id);
        if (paymentMethods.Any())
        {
            foreach (var paymentMethod in paymentMethods)
            {
                availablePaymentMethods.Add(new SelectListItem
                {
                    Value = paymentMethod.PluginDescriptor.SystemName,
                    Text = paymentMethod.PluginDescriptor.FriendlyName,
                    Selected = paymentMethod.PluginDescriptor.SystemName.Equals(selectedPaymentMethod)
                });
            }
        }

        return availablePaymentMethods;
    }

    /// <summary>
    /// Gets the default payment method for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<string> GetDefaultPaymentMethodAsync(Customer customer)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var selectedPaymentMethod = await _genericAttributeService.GetAttributeAsync<string>(customer,
            ApolloPOSDefaults.SelectedPaymentMethod, store.Id);

        return selectedPaymentMethod;
    }

    /// <summary>
    /// Saves the payment method
    /// </summary>
    /// <param name="customer">Load records allowed only to a specified customer; pass null to ignore ACL permissions</param>
    /// <param name="selectedPaymentMethod">The payment method</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// </returns>
    public virtual async Task SavePaymentMethodAsync(Customer customer, string? selectedPaymentMethod = null)
    {
        string? paymentMethod = null;

        var store = await _storeContext.GetCurrentStoreAsync();

        if (selectedPaymentMethod != null)
        {
            var paymentMethods = await _paymentPluginManager.LoadActivePluginsAsync(customer, store.Id);

            var paymentMethodInst = paymentMethods.Where(x => x.PluginDescriptor.SystemName.Equals(selectedPaymentMethod)).FirstOrDefault();
            if (!_paymentPluginManager.IsPluginActive(paymentMethodInst))
                throw new Exception("Selected payment method can't be parsed");

            if (paymentMethodInst == null)
                throw new Exception("Selected payment method can't be loaded");

            paymentMethod = paymentMethodInst.PluginDescriptor.SystemName;
        }

        //save
        await _genericAttributeService.SaveAttributeAsync(customer,
            NopCustomerDefaults.SelectedPaymentMethodAttribute, paymentMethod, store.Id);

    }

    #endregion

    #region Shipping Methods

    /// <summary>
    /// Gets the list of shipping methods
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <param name="availableShippingMethods">available shipping methods as select list</param> 
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list of shipping methods
    /// </returns>
    public async Task<IList<SelectListItem>> GetAllShippingMethodsAsync(Customer customer,
        IList<SelectListItem>? availableShippingMethods = null, bool showHidden = false)
    {
        if (availableShippingMethods == null)
            availableShippingMethods = new List<SelectListItem>();

        var shippingMethodList = await GetShippingMethodsListAsync(customer.Id);

        shippingMethodList.Insert(0, new SelectListItem { Value = "", Text = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.ShippingMethod") });

        availableShippingMethods = shippingMethodList;

        return availableShippingMethods;
    }

    /// <summary>
    /// Gets the default shipping method for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<string> GetDefaultShippingMethodAsync(Customer customer)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var selectedShippingOption = await _genericAttributeService.GetAttributeAsync<string>(customer,
            ApolloPOSDefaults.SelectedShippingMethod, store.Id);

        return selectedShippingOption;
    }

    /// <summary>
    /// Gets the list of shipping delivery methods
    /// </summary>
    /// <param name="customerId">Customer identifier</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<IList<SelectListItem>> GetShippingMethodsListAsync(int customerId)
    {
        //save settings
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        var selectedShippingOption = await _genericAttributeService.GetAttributeAsync<ShippingOption>(customer, ApolloPOSDefaults.SelectedShippingMethodOption, store.Id);

        var shippingMethodList = new List<SelectListItem>();

        var pickupPointsProviders = await _pickupPluginManager.LoadActivePluginsAsync(customer, store.Id);

        if (pickupPointsProviders.Any())
        {
            shippingMethodList.Add(new SelectListItem
            {
                Value = $"Pickup___{pickupPointsProviders.FirstOrDefault()?.PluginDescriptor.SystemName}",
                Text = "Pickup",
                Selected = selectedShippingOption?.IsPickupInStore ?? false
            });
        }

        var shippingMethods = await _shippingPluginManager.LoadActivePluginsAsync(customer, store.Id);

        foreach (var shippingMethod in shippingMethods)
        {
            shippingMethodList.Add(new SelectListItem
            {
                Value = $"Delivery___{shippingMethod.PluginDescriptor.SystemName}",
                Text = shippingMethod.PluginDescriptor.FriendlyName,
                Selected = shippingMethod.PluginDescriptor.SystemName.Equals(selectedShippingOption?.ShippingRateComputationMethodSystemName) && (!selectedShippingOption?.IsPickupInStore ?? false)
            });
        }

        return shippingMethodList;
    }

    /// <summary>
    /// Gets the list of shipping delivery method options
    /// </summary>
    /// <param name="customerId">Customer identifier</param>
    /// <param name="selectedShippingMethod">Selected shipping method</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<List<string>> GetShippingMethodsOptionNamesAsync(int customerId, string selectedShippingMethod)
    {
        //save settings
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(customerId);

        var shippingMethodsOptionsList = new List<string>();

        var pickupPointsProviders = await _pickupPluginManager.LoadActivePluginsAsync(customer, store.Id);
        if (pickupPointsProviders.Any())
        {
            foreach (var pickupPointsProvider in pickupPointsProviders)
            {
                if (selectedShippingMethod.Equals(pickupPointsProviders.FirstOrDefault().PluginDescriptor.SystemName))
                {
                    var storePickupPoints = GetAllStorePickupPoints();
                    foreach (var pickupPoint in storePickupPoints)
                        shippingMethodsOptionsList.Add(pickupPoint.Name);
                }
            }
        }

        if (selectedShippingMethod.Equals("Delivery Methods")) // From Friendly name Set in Plugin 
        {
            foreach (var sm in await _shippingMethodService.GetAllShippingMethodsAsync())
                shippingMethodsOptionsList.Add(sm.Name);
        }

        return shippingMethodsOptionsList;
    }

    /// <summary>
    /// Gets the list of shipping delivery method options
    /// </summary>
    /// <param name="customerId">Customer identifier</param>
    /// <param name="selectedShippingMethod">Selected shipping method</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<GetShippingOptionResponse> GetShippingOptionResponse(IList<ShoppingCartItem> cart, Address address, Customer customer)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var getShippingOptionResponse = await _shippingService.GetShippingOptionsAsync(cart, address,
                    customer, storeId: store.Id);

        return getShippingOptionResponse;

        //if (getShippingOptionResponse.Success)
        //    shippingOptions = getShippingOptionResponse.ShippingOptions.ToList();
        //else
        //    foreach (var error in getShippingOptionResponse.Errors)
        //        errors.Add(error);
    }

    /// <summary>
    /// Gets the default shipping method option for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<ShippingOption> GetDefaultShippingMethodOptionAsync(Customer customer)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var selectedShippingOption = await _genericAttributeService.GetAttributeAsync<ShippingOption>(customer,
            ApolloPOSDefaults.SelectedShippingMethodOption, store.Id);

        return selectedShippingOption;
    }

    /// <summary>
    /// Saves the shipping option
    /// </summary>
    /// <param name="cart">Shopping cart</param>
    /// <param name="customer">Load records allowed only to a specified customer; pass null to ignore ACL permissions</param>
    /// <param name="shippingMethod">shipping method</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// </returns>
    public virtual async Task SaveShippingOptionAsync(IList<ShoppingCartItem> cart, Customer customer, string? shippingMethodName = null)
    {
        ShippingOption? shippingOption = null;

        var store = await _storeContext.GetCurrentStoreAsync();

        if (shippingMethodName != null)
        {
            string shippingRateComputationMethodSystemName = "Shipping.FixedByWeightByTotal";

            var shippingOptions = (await _shippingService.GetShippingOptionsAsync(cart, await _customerService.GetCustomerShippingAddressAsync(customer),
                customer, shippingRateComputationMethodSystemName, store.Id)).ShippingOptions.ToList();

            shippingOptions = shippingOptions.Where(so => so.ShippingRateComputationMethodSystemName.Equals(shippingRateComputationMethodSystemName, StringComparison.InvariantCultureIgnoreCase)).ToList();

            if (shippingOptions.Count() == 0)
            {
                var shippingOptionsList = await _shippingMethodService.GetAllShippingMethodsAsync();
                var shippingMethod = shippingOptionsList.Where(so => so.Name.Equals(shippingMethodName, StringComparison.InvariantCultureIgnoreCase)).FirstOrDefault();
                if (shippingMethod == null)
                    throw new Exception("Selected shipping method can't be loaded");
            }
            else
            {

                shippingOption = shippingOptions.Find(so => !string.IsNullOrEmpty(so.Name) && so.Name.Equals(shippingMethodName, StringComparison.InvariantCultureIgnoreCase))
                                         ?? throw new Exception("Selected shipping method can't be loaded");
                await _genericAttributeService.SaveAttributeAsync(customer, ApolloPOSDefaults.SelectedShippingMethodOption, shippingOption, store.Id);
            }
        }
    }

    #endregion

    #region Category

    /// <summary>
    /// Gets the default category selection for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<int> GetSelectedShoppingCartCategoryId(Customer customer)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var selectedCategoryId = await _genericAttributeService.GetAttributeAsync<int>(customer,
            ApolloPOSDefaults.SelectedShoppingCartCategoryId, store.Id, 0);

        return selectedCategoryId;
    }

    public async Task SaveSelectedShoppingCartCategoryId(Customer customer, int categoryId = 0)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        await _genericAttributeService.SaveAttributeAsync<int>(customer, ApolloPOSDefaults.SelectedShoppingCartCategoryId, categoryId, store.Id);
    }

    #endregion

    #region Product

    /// <summary>
    /// Gets all products for type, vendor and status
    /// </summary>
    /// <returns>Products</returns>
    public virtual async Task<IList<Product>> GetAllProducts(int productType = 0, int vendorId = 0, int categoryId = 0, bool showHidden = false)
    {

        var store = _storeContext.GetCurrentStoreAsync();

        //get products
        var productList = await _productService.SearchProductsAsync(showHidden: false,
                                                                    storeId: store.Id,
                                                                    categoryIds: new List<int> { categoryId },
                                                                    vendorId: vendorId,
                                                                    pageIndex: 0, pageSize: int.MaxValue);

        return productList.ToList();
    }

    /// <summary>
    /// Gets all product variants for type, vendor and status
    /// </summary>
    /// <returns>Products</returns>
    public virtual async Task<IList<Product>> GetAllProductVariants(int productTypeId = 0, int vendorId = 0, int productId = 0, bool showHidden = false)
    {
        var store = _storeContext.GetCurrentStoreAsync();

        var productType = productTypeId > 0 ? (ProductType?)productTypeId : null;

        //get products
        var query = await _productService.SearchProductsAsync(showHidden: false,
                                                                    storeId: store.Id,
                                                                    productType: productType,
                                                                    vendorId: vendorId,
                                                                    pageIndex: 0, pageSize: int.MaxValue);

        var productList = from p in query
                          orderby p.Name, p.DisplayOrder
                          where (productId == 0 || p.ParentGroupedProductId == productId)
                          select p;

        return productList.ToList();
    }

    /// <summary>
    /// Gets the default product selection for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<int> GetSelectedShoppingCartProductId(Customer customer)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var selectedProductId = await _genericAttributeService.GetAttributeAsync<int>(customer,
            ApolloPOSDefaults.SelectedShoppingCartProductId, store.Id, 0);

        return selectedProductId;
    }

    public async Task SaveSelectedShoppingCartProductId(Customer customer, int productId = 0)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        await _genericAttributeService.SaveAttributeAsync<int>(customer, ApolloPOSDefaults.SelectedShoppingCartProductId, productId, store.Id);
    }

    /// <summary>
    /// Gets the default product variant selection for a customer
    /// </summary>
    /// <param name="customer">Customer</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public async Task<int> GetSelectedShoppingCartProductVariantId(Customer customer)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var selectedProductVariantId = await _genericAttributeService.GetAttributeAsync<int>(customer,
            ApolloPOSDefaults.SelectedShoppingCartProductVariantId, store.Id, 0);

        return selectedProductVariantId;
    }

    public async Task SaveSelectedShoppingCartProductVariantId(Customer customer, int productVariantId = 0)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        await _genericAttributeService.SaveAttributeAsync<int>(customer, ApolloPOSDefaults.SelectedShoppingCartProductVariantId, productVariantId, store.Id);
    }

    #endregion

    #region Pickup Points

    /// <summary>
    /// Gets the list of pickup points for a store 
    /// </summary>
    /// <param name="storeId">Store identifier</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the select list system modes
    /// </returns>
    public List<StorePickupPoint> GetAllStorePickupPoints(int storeId = 0)
    {
        var storePickupPoints = new List<StorePickupPoint>();

        storePickupPoints = (from spp in _storePickupPointRepository.Table
                             where storeId == 0 || spp.StoreId == storeId
                             orderby spp.Name
                             select spp).ToList();

        return storePickupPoints;
    }

    /// <summary>
    /// Saves the pickup option
    /// </summary>
    /// <param name="customer">Load records allowed only to a specified customer; pass null to ignore ACL permissions</param>
    /// <param name="pickupPoint">The pickup option</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// </returns>
    public virtual async Task SavePickupOptionAsync(Customer customer, string? selectedPickupPoint = null)
    {
        ShippingOption? pickUpInStoreShippingOption = null;
        StorePickupPoint? storePickupPoint = null;

        var store = await _storeContext.GetCurrentStoreAsync();

        var pickupPoints = GetAllStorePickupPoints();
        if (pickupPoints != null && pickupPoints.Count() > 0)
        {
            storePickupPoint = pickupPoints.Where(x => x.Name == selectedPickupPoint).FirstOrDefault();
            if (storePickupPoint != null)
            {
                var name = !string.IsNullOrEmpty(storePickupPoint.Name) ?
                    string.Format(await _localizationService.GetResourceAsync("Checkout.PickupPoints.Name"), storePickupPoint.Name) :
                    await _localizationService.GetResourceAsync("Checkout.PickupPoints.NullName");

                pickUpInStoreShippingOption = new ShippingOption
                {
                    Name = name,
                    Rate = storePickupPoint.PickupFee,
                    Description = storePickupPoint.Description,
                    ShippingRateComputationMethodSystemName = "Pickup.PickupInStore",
                    IsPickupInStore = true
                };
            }
        }

        await _genericAttributeService.SaveAttributeAsync(customer, NopCustomerDefaults.SelectedShippingOptionAttribute, pickUpInStoreShippingOption, store.Id);
        await _genericAttributeService.SaveAttributeAsync(customer, NopCustomerDefaults.SelectedPickupPointAttribute, storePickupPoint, store.Id);
    }

    #endregion

}