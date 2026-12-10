using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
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
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;

using Nop.Plugin.Apollo.ClubSystem.Settings;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public partial class ClubSystemService : IClubSystemService
{

    #region Fields

    protected readonly IEventPublisher _eventPublisher;
    protected readonly IRepository<Order> _orderRepository;
    protected readonly IRepository<OrderItem> _orderItemRepository;
    protected readonly IRepository<Product> _productRepository;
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
    protected readonly ProductDefaultSettings _productDefaultSettings;
    protected readonly ISettingService _settingService;
    protected readonly ITaxService _taxService;
    protected readonly ICurrencyService _currencyService;
    protected readonly IStoreMappingService _storeMappingService;
    protected readonly IAclService _aclService;
    protected readonly IVendorService _vendorService;
    protected readonly ICustomerService _customerService;
    protected readonly IEncryptionService _encryptionService;
    protected readonly IRepository<ShoppingCartItem> _sciRepository;
    protected readonly IRepository<ProductCategory> _productCategoryRepository;
    protected readonly ApolloClubSystemSettings _apolloClubSystemSettings;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly IRepository<ProductOrderMapping> _productOrderMappingRepository;
    protected readonly IRepository<ProductAvailability> _productAvailabilityRepository;
    protected readonly IRepository<ProductTypeExtension> _productTypeExtensionRepository;

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor

    public ClubSystemService(IEventPublisher eventPublisher,
        IRepository<Order> orderRepository,
        IRepository<OrderItem> orderItemRepository,
        IRepository<Product> productRepository,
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
        ProductDefaultSettings productDefaultSettings,
        ISettingService settingService,
        ITaxService taxService,
        ICurrencyService currencyService,
        IStoreMappingService storeMappingService,
        IAclService aclService,
        IVendorService vendorService,
        ICustomerService customerService,
        IEncryptionService encryptionService,
        IRepository<ShoppingCartItem> sciRepository,
        IRepository<ProductCategory> productCategoryRepository,
        ApolloClubSystemSettings apolloClubSystemSettings,
        IApolloCoreService apolloCoreService,
        IProductOrderMappingService productOrderMappingService,
        IProductTypeExtensionsService productTypeExtensionsService,
        IRepository<ProductOrderMapping> productOrderMappingRepository,
        IRepository<ProductAvailability> productAvailabilityRepository,    
        IRepository<ProductTypeExtension> productTypeExtensionRepository)    
    {
        _eventPublisher = eventPublisher;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _productRepository = productRepository;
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
        _productDefaultSettings = productDefaultSettings;
        _settingService = settingService;
        _taxService = taxService;
        _currencyService = currencyService;
        _storeMappingService = storeMappingService;
        _aclService = aclService;
        _vendorService = vendorService;
        _customerService = customerService;
        _encryptionService = encryptionService;
        _sciRepository = sciRepository;
        _productCategoryRepository = productCategoryRepository;
        _apolloClubSystemSettings = apolloClubSystemSettings;
        _apolloCoreService = apolloCoreService;
        _productOrderMappingService = productOrderMappingService;
        _productTypeExtensionsService = productTypeExtensionsService;
        _productOrderMappingRepository = productOrderMappingRepository;
        _productAvailabilityRepository = productAvailabilityRepository;    
        _productTypeExtensionRepository = productTypeExtensionRepository;
    }

    #endregion

    #region Utility

    /// <summary>
    /// Place log in system log
    /// </summary>
    public async Task ApolloLogAsync(LogLevel logLevel, string shortMessage, string fullMessage = "", Customer? customer = null)
    {
        await _apolloCoreService.ApolloLogAsync(logLevel, shortMessage, fullMessage, customer);
    }

    #endregion

}