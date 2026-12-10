using System.Globalization;

using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Shipping;
using Nop.Core.Events;
using Nop.Data;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Plugins;
using Nop.Services.Security;
using Nop.Services.Shipping;
using Nop.Web.Models.ShoppingCart;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;

namespace Nop.Plugin.Apollo.OrderWorkflow.Services;

public partial class OrderWorkflowService : IOrderWorkflowService
{

    #region Fields

    protected readonly IEventPublisher _eventPublisher;
    protected readonly IRepository<Order> _orderRepository;
    protected readonly IRepository<OrderItem> _orderItemRepository;
    protected readonly IRepository<Product> _productRepository;
    protected readonly OrderWorkflowSettings _orderWorkflowSettings;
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
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly ISettingService _settingService;
    protected readonly OrderWorkflowAccessSettings _orderWorkflowAccessSettings;
    protected readonly IRepository<ProductTypeExtension> _productTypeExtensionRepository;
    protected readonly OrderSettings _orderSettings;
    protected readonly IPdfService _pdfService;
    protected readonly IShipmentService _shipmentService;
    protected readonly IOrderWorkflowMessageService _orderWorkflowMessageService;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IAttributeService<CheckoutAttribute, CheckoutAttributeValue> _checkoutAttributeService;
    protected readonly IWarehouseService _warehouseService;
    protected readonly IPluginService _pluginService;
    protected readonly IEncryptionService _encryptionService;
    protected readonly IApolloCoreService _apolloCoreService;
    protected readonly IOrderWorkflowPdfService _orderWorkflowPdfService;

    SystemHelper _systemHelper = new SystemHelper();

    #endregion

    #region Ctor

    public OrderWorkflowService(IEventPublisher eventPublisher,
        IRepository<Order> orderRepository,
        IRepository<OrderItem> orderItemRepository,
        IRepository<Product> productRepository,
        OrderWorkflowSettings orderWorkflowSettings,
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
        IProductTypeExtensionsService productTypeExtensionsService,
        ISettingService settingService,
        OrderWorkflowAccessSettings orderWorkflowAccessSettings,
        IRepository<ProductTypeExtension> productTypeExtensionRepository,
        OrderSettings orderSettings,
        IPdfService pdfService,
        IShipmentService shipmentService,
        IOrderWorkflowMessageService orderWorkflowMessageService,
        IShoppingCartService shoppingCartService,
        IAttributeService<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeService,
        IWarehouseService warehouseService,
        IPluginService pluginService,
        IEncryptionService encryptionService,
        IApolloCoreService apolloCoreService,
        IOrderWorkflowPdfService orderWorkflowPdfService)
    {
        _eventPublisher = eventPublisher;
        _orderRepository = orderRepository;
        _orderItemRepository = orderItemRepository;
        _productRepository = productRepository;
        _orderWorkflowSettings = orderWorkflowSettings;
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
        _productTypeExtensionsService = productTypeExtensionsService;
        _settingService = settingService;
        _orderWorkflowAccessSettings = orderWorkflowAccessSettings;
        _productTypeExtensionRepository = productTypeExtensionRepository;
        _orderSettings = orderSettings;
        _pdfService = pdfService;
        _shipmentService = shipmentService;
        _orderWorkflowMessageService = orderWorkflowMessageService;
        _shoppingCartService = shoppingCartService;
        _checkoutAttributeService = checkoutAttributeService;
        _warehouseService = warehouseService;
        _pluginService = pluginService;
        _encryptionService = encryptionService;
        _apolloCoreService = apolloCoreService;
        _orderWorkflowPdfService = orderWorkflowPdfService; 
    }

    #endregion

    #region Custom properties

    #endregion

    #region Methods

    public async Task<bool> AuthorizeAsync(CoreSystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "")
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);

        if (_orderWorkflowSettings.PublicKey.Contains("000A0000"))
        {
            try
            {
                string dateInstall = DateTime.Now.Date.ToString();
                var demoDateInstall = DateTime.Parse(dateInstall).AddDays(14);
                Guid pKeyInstall = _systemHelper.DateToGuid(demoDateInstall);
                string publicKeyInstall = pKeyInstall.ToString();
                string privateKeyInstall = _encryptionService.EncryptText(urlInstall, publicKeyInstall);
            }
            catch
            {
                string message = string.Format("Plugin {0} Error - Set Language to English to Enter License Keys",
                    SystemHelper.OrderWorkflowDefaults.SystemName);
                await _logger.InformationAsync(message);
            }
        }

        string pKey = string.Empty;
        bool hasKey = false;
        string key = !string.IsNullOrEmpty(publicKey) ? publicKey : _orderWorkflowSettings.PublicKey;
        if (key != null)
        {
            if (key.ToString() == SystemHelper.OrderWorkflowDefaults.SystemKey)
                hasKey = true;
            else if (key.ToString().Contains(SystemHelper.OrderWorkflowDefaults.LicenceSystemKey))
            {
                // Purchase Key
                string sKey = _encryptionService.EncryptText("Licence", key);
                pKey = (!string.IsNullOrEmpty(privateKey) ? privateKey : _orderWorkflowSettings.PrivateKey);
                if (sKey != pKey)
                {
                    _orderWorkflowSettings.PrivateKey = sKey;
                    await _settingService.SaveSettingAsync(_orderWorkflowSettings);
                    hasKey = true;
                }
                else if (sKey == pKey)
                {
                    hasKey = true;
                }

                //string message = string.Format("Test Plugin {0} sKey {1} with PublicKey {2} and PrivateKey {3} and Status {4}",
                //    SystemHelper.ApolloDefaults.SystemName, sKey, key, pKey, hasKey);
                //await ApolloLogAsync(LogLevel.Debug, message);

            }
            else if (key.ToString() != SystemHelper.OrderWorkflowDefaults.SystemKey)
            {
                try
                {
                    pKey = _encryptionService.EncryptText(urlInstall, key);
                    if (pKey == (!string.IsNullOrEmpty(privateKey) ? privateKey : _orderWorkflowSettings.PrivateKey))
                    {
                        Guid guid = Guid.Parse(key);
                        DateTime keyDate = _systemHelper.GuidToDate(guid);
                        if (keyDate > DateTime.Now)
                            hasKey = true;
                    }
                }
                catch (Exception exc)
                {
                    string message = string.Format("Error checking licence for Store {1} with PublicKey {2} and PrivateKey {3}",
                        SystemHelper.OrderWorkflowDefaults.SystemName, urlInstall, key, pKey);
                    await _logger.ErrorAsync(message, exc);
                }
            }
        }

        if (hasKey)
        {
            return await _apolloCoreService.AccessAuthorizeAsync(requestedAccess);
        }
        else
        {
            string message = string.Format("Plugin {0} was installed for Store {1} with PublicKey {2} and PrivateKey {3}",
                SystemHelper.OrderWorkflowDefaults.SystemName, urlInstall, key, pKey);
            await _logger.InformationAsync(message);
        }

        return false;
    }

    public async Task<OrderWorkflowAccessSettings> LoadSystemAccessAsync()
    {

        string key = _orderWorkflowSettings.PublicKey;

        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var orderWorkflowAccessSettings = await _settingService.LoadSettingAsync<OrderWorkflowAccessSettings>(storeScope);

        bool orderWorkflowFlag16 = false;
        bool systemFlag256 = false;
        string orderWorkflowStringFlag16 = "00010000";
        string systemStringFlag256 = "10000000";

        string keyString = key.Substring(28, 8);

        for (int i = 0; i < 8; i++)
        {
            if ((keyString[i] == '1') && (keyString[i] == orderWorkflowStringFlag16[i]))
                orderWorkflowFlag16 = true;

            if ((keyString[i] == '1') && (keyString[i] == systemStringFlag256[i]))
                systemFlag256 = true;
        }

        orderWorkflowAccessSettings.AccessSystem = systemFlag256;
        orderWorkflowAccessSettings.AccessOrderWorkflow = orderWorkflowFlag16;
        await _settingService.SaveSettingAsync(orderWorkflowAccessSettings);

        return orderWorkflowAccessSettings;
    }

    /// <summary>
    /// Place log in system log
    /// </summary>
    public async Task SystemLogAsync(LogLevel logLevel, string shortMessage,
        string fullMessage = "", Customer customer = null)
    {
        if (logLevel == LogLevel.Error)
            await _apolloCoreService.ApolloLogAsync(logLevel, shortMessage, fullMessage, customer);

        else if (_orderWorkflowSettings.TestMode || logLevel == LogLevel.Information)
            await _apolloCoreService.ApolloLogAsync(logLevel, shortMessage, fullMessage, customer);
    }

    /// <summary>
    /// Add order note
    /// </summary>
    /// <param name="order">Order</param>
    /// <param name="note">Note text</param>
    public async Task AddOrderNoteAsync(Order order, string note)
    {
        await _orderService.InsertOrderNoteAsync(new OrderNote
        {
            OrderId = order.Id,
            Note = note,
            DisplayToCustomer = false,
            CreatedOnUtc = DateTime.UtcNow
        });
    }

    public async Task<bool> IsOrderWorkflowAsync(IList<ShoppingCartModel.ShoppingCartItemModel> items)
    {

        if (items != null)
        {
            foreach (var item in items)
            {
                if (await _apolloCoreService.IsOrderWorkflowAsync(item.ProductId))
                    return true;
            }
        }
        return false;
    }

    public async Task<bool> IsZeroValueProductAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            if (product.Price == 0)
                return true;
        }

        return false;
    }

    public async Task<bool> IsZeroValueProduct(IList<ShoppingCartModel.ShoppingCartItemModel> items)
    {

        if (items != null)
        {
            foreach (var item in items)
            {
                if (await IsZeroValueProductAsync(item.ProductId))
                    return true;
            }
        }
        return false;
    }

    public async Task<bool> IsZeroValueProductInCart()
    {
        var cart = await _shoppingCartService.GetShoppingCartAsync(await _workContext.GetCurrentCustomerAsync(), ShoppingCartType.ShoppingCart, _storeContext.GetCurrentStoreAsync().Id);
        foreach (var item in cart)
        {
            if (await IsZeroValueProductAsync(item.ProductId))
                return true;
        }

        return false;
    }

    public async Task<bool> IsOrderWorkflowCheckoutAttribute(ShoppingCartModel.CheckoutAttributeModel attribute)
    {
        var checkoutAttributes = await _checkoutAttributeService.GetAllAttributesAsync();
        if (checkoutAttributes != null)
        {
            var checkoutAttribute = checkoutAttributes.Where(ca => ca.Id == attribute.Id).FirstOrDefault();
            if (checkoutAttribute != null)
                return IsOrderWorkflowCheckoutAttribute(checkoutAttribute);
        }

        return false;
    }

    public bool IsOrderWorkflowCheckoutAttribute(Nop.Core.Domain.Orders.CheckoutAttribute attribute)
    {
        if (!string.IsNullOrEmpty(_orderWorkflowSettings.CheckoutAttributeIds))
        {
            if (_orderWorkflowSettings.CheckoutAttributeIds.Split(',').Select(int.Parse).ToArray().Contains(attribute.Id))
                return true;
            else
                return false;
        }
        else if (_orderWorkflowSettings.CheckoutAttributeIds == string.Empty)
            return false;

        return true;
    }

    public async Task<bool> IsOrderWorkflowZeroValueCheckoutAttribute(ShoppingCartModel.CheckoutAttributeModel attribute)
    {
        var checkoutAttributes = await _checkoutAttributeService.GetAllAttributesAsync();
        if (checkoutAttributes != null)
        {
            var checkoutAttribute = checkoutAttributes.Where(ca => ca.Id == attribute.Id).FirstOrDefault();
            if (checkoutAttribute != null)
                return IsOrderWorkflowZeroValueCheckoutAttribute(checkoutAttribute);
        }

        return false;
    }

    public bool IsOrderWorkflowZeroValueCheckoutAttribute(Nop.Core.Domain.Orders.CheckoutAttribute attribute)
    {
        if (!string.IsNullOrEmpty(_orderWorkflowSettings.ZeroValueCheckoutAttributeIds))
        {
            if (_orderWorkflowSettings.ZeroValueCheckoutAttributeIds.Split(',').Select(int.Parse).ToArray().Contains(attribute.Id))
                return true;
            else
                return false;
        }
        else if (_orderWorkflowSettings.ZeroValueCheckoutAttributeIds == string.Empty)
            return false;

        return true;
    }

    public async Task<string> GetCustomerEmailDetails(OrderItem orderItem)
    {
        string formatted = string.Empty;
        var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
        if (order != null)
        {
            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
            formatted = billingAddress.FirstName + " " + billingAddress.LastName + " (" + billingAddress.Email + ")";
        }
        return formatted;
    }

    public async Task<string> GetCustomerFullNameDetails(OrderItem orderItem)
    {
        string formatted = string.Empty;
        var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
        if (order != null)
        {
            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
            formatted = billingAddress.FirstName + " " + billingAddress.LastName;
        }
        return formatted;
    }

    public async Task<string> GetProductNameAsync(int productId)
    {
        string name = string.Empty;
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            string[] stringSeparators = new string[] { "@" };
            var productName = product.Name;
            if (product.Name.Contains("@"))
                productName = product.Name.Split(stringSeparators, StringSplitOptions.None)[0];

            string[] stringSeparators1 = new string[] { "-" };
            String[] strList = productName.Split(stringSeparators1, StringSplitOptions.None);

            int count = 1;
            foreach (var str in strList)
            {
                name += str;
                if (count < strList.Count())
                    name += "\n";
                count++;
            }
        }

        return name;
    }

    #region Date Time Formats

    public async Task<string> GetLocalisedDisplayTimeFormatAsync()
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

        string toDisplayFormat = string.Empty; // Default

        if (shortTimePattern.Equals("HH:mm"))
            toDisplayFormat += " " + shortTimePattern;
        else if (shortTimePattern.Contains("h:"))
            toDisplayFormat = "h:mm tt";
        else if (shortTimePattern.Contains("H:"))
            toDisplayFormat = "H:mm tt";
        else
            toDisplayFormat = "HH:mm tt";

        return (toDisplayFormat);
    }

    public async Task<string> GetLocalisedShortDateFormatAsync()
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        string shortDatePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortDatePattern;

        string toDisplayFormat = "DD/MM/YYYY"; // Default pattern
        if (shortDatePattern.Contains("."))
            toDisplayFormat = "DD.MM.YYYY"; // Default pattern

        if (shortDatePattern.Contains("M/d/") || shortDatePattern.Contains("MM/dd/"))
            toDisplayFormat = "MM/DD/YYYY";
        else if (shortDatePattern.Contains("M.d.") || shortDatePattern.Contains("MM.dd."))
            toDisplayFormat = "MM.DD.YYYY";

        return (toDisplayFormat);
    }

    public async Task<string> GetLocalisedDisplayShortDateFormatAsync()
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        string shortDatePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortDatePattern;

        string toShortFormat = "dd/MM/yyyy"; // Default pattern
        if (shortDatePattern.Contains("."))
            toShortFormat = "dd.MM.yyyy"; // Default pattern

        if (shortDatePattern.Contains("M/d/") || shortDatePattern.Contains("MM/dd/"))
            toShortFormat = "MM/dd/yyyy";
        else if (shortDatePattern.Contains("M.d.") || shortDatePattern.Contains("MM.dd."))
            toShortFormat = "MM.dd.yyyy";

        return (toShortFormat);
    }

    public async Task<string> GetLocalisedLongDateFormatAsync()
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        string shortDatePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortDatePattern;
        string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

        CultureInfo myCI = new CultureInfo(language.LanguageCulture, false);

        string toLongFormat = await GetLocalisedShortDateFormatAsync();

        if (shortTimePattern.Equals("HH:mm"))
            toLongFormat += " " + shortTimePattern;
        else if (shortTimePattern.Contains("h:"))
            toLongFormat += " " + "h:mm A";
        else if (shortTimePattern.Contains("H:"))
            toLongFormat += " " + "H:mm A";
        else
            toLongFormat += " " + "HH:mm A";

        return (toLongFormat);
    }

    public async Task<string> GetLocalisedDisplayLongDateFormatAsync()
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        string shortDatePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortDatePattern;
        string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

        string toDisplayFormat = await GetLocalisedDisplayShortDateFormatAsync();

        if (shortTimePattern.Equals("HH:mm"))
            toDisplayFormat += " " + shortTimePattern;
        else if (shortTimePattern.Contains("h:"))
            toDisplayFormat += " " + "h:mm tt";
        else if (shortTimePattern.Contains("H:"))
            toDisplayFormat += " " + "H:mm tt";
        else
            toDisplayFormat += " " + "HH:mm tt";

        return (toDisplayFormat);
    }

    public async Task<string> GetLocalisedDateTimeAsync(DateTime datetime, Language lang, bool full = false)
    {
        if (lang == null)
            lang = await _workContext.GetWorkingLanguageAsync();

        string formatedDateTime = string.Empty;
        string dateTimeFormat = await GetLocalisedDisplayLongDateFormatAsync();

        formatedDateTime = (await _dateTimeHelper.ConvertToUserTimeAsync(datetime, DateTimeKind.Utc)).ToString(dateTimeFormat, new CultureInfo(lang.LanguageCulture));

        return formatedDateTime;
    }

    public async Task<string> GetProductCalendarLocaleAsync()
    {
        var language = await _workContext.GetWorkingLanguageAsync();
        CultureInfo cultureInfo = CultureInfo.GetCultureInfo(language.LanguageCulture);
        return cultureInfo.TwoLetterISOLanguageName;
    }

    #endregion

    /// <summary>
    /// Gets all group products for type 
    /// </summary>
    /// <returns>Products</returns>
    public virtual IList<Product> GetAllGroupProducts(CoreSystemHelper.SystemMode productTypeId, CoreSystemHelper.RecordType recordTypeId = 0, int vendorId = 0)
    {
        var query = from p in _productRepository.Table
                    join pte in _productTypeExtensionRepository.Table on p.Id equals pte.ProductId
                    orderby p.Name, p.DisplayOrder
                    where (recordTypeId == CoreSystemHelper.RecordType.AllTypes || pte.RecordTypeId == recordTypeId) &&
                            (productTypeId == CoreSystemHelper.SystemMode.System || pte.ProductTypeId == productTypeId) &&
                            p.ProductTypeId == (int)ProductType.GroupedProduct &&
                            (vendorId == 0 || p.VendorId == vendorId) &&
                            p.Published && !p.Deleted
                    select p;

        return query.ToList();
    }

    /// <summary>
    /// Gets all associated products for type 
    /// </summary>
    /// <returns>Products</returns>
    public virtual IList<Product> GetAllAssociatedProducts(CoreSystemHelper.SystemMode productTypeId, CoreSystemHelper.RecordType recordTypeId = 0, int vendorId = 0)
    {
        var query = from p in _productRepository.Table
                    join pte in _productTypeExtensionRepository.Table on p.Id equals pte.ProductId
                    orderby p.Name, p.DisplayOrder
                    where (recordTypeId == CoreSystemHelper.RecordType.AllTypes || pte.RecordTypeId == recordTypeId) &&
                            (productTypeId == CoreSystemHelper.SystemMode.System || pte.ProductTypeId == productTypeId) &&
                            p.ProductTypeId == (int)ProductType.SimpleProduct &&
                            (vendorId == 0 || p.VendorId == vendorId) &&
                            p.Published && !p.Deleted
                    select p;

        return query.ToList();
    }

    public virtual IList<Product> GetAllAssociatedOrderWorkflowProducts()
    {
        var query = from p in _productRepository.Table
                    join pte in _productTypeExtensionRepository.Table on p.Id equals pte.ProductId
                    orderby p.DisplayOrder, p.Id
                    where p.ProductTypeId == (int)ProductType.SimpleProduct &&
                            pte.ProductTypeId == CoreSystemHelper.SystemMode.OrderWorkflow &&
                            pte.RecordTypeId == CoreSystemHelper.RecordType.Configuration &&
                            p.Published && !p.Deleted
                    select p;

        return query.ToList();
    }

    /// <summary>
    /// Gets all associated products for type 
    /// </summary>
    /// <returns>Products</returns>
    public virtual IList<Product> GetAllOrderWorkflowProducts(CoreSystemHelper.SystemMode type = 0, ProductType productType = 0, int vendorId = 0)
    {
        var query = from p in _productRepository.Table
                    orderby p.Name, p.DisplayOrder
                    where (vendorId == 0 || p.VendorId == vendorId) &&
                            p.Published && !p.Deleted
                    select p;

        return query.ToList();
    }

    #endregion

    #region Workflow selection

    // Selection, filtering, paging, and current-stage validation are provided by
    // IWorkflowOrderItemSelectionService. Keeping them outside this legacy service
    // prevents each workflow stage from maintaining its own ID-array query pipeline.

    #endregion

    #region Order Update Status

    public async Task<bool> CanMarkOrderAsApprovedAsync(Order order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        if (order.OrderStatus == OrderStatus.Cancelled)
            return false;

        if (await HasOrderShipmentAsync(order))
            return false;

        if (order.OrderStatus == OrderStatus.Pending)
            return true;

        return false;
    }

    public async Task MarkOrderAsApprovedAsync(Order order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        if (await CanMarkOrderAsApprovedAsync(order))
        {
            // Send the email 

            if (order.PaymentStatusId == (int)PaymentStatus.Pending)
            {
                var orderPlacedAttachmentFilePath = _orderSettings.AttachPdfInvoiceToOrderPlacedEmail ? await _orderWorkflowPdfService.PrintOrderToPdfAsync(order) : null;
                var orderPlacedAttachmentFileName = _orderSettings.AttachPdfInvoiceToOrderPlacedEmail ? "order.pdf" : null;
                await _orderWorkflowMessageService.SendOrderApprovedCustomerNotificationAsync(order, order.CustomerLanguageId, 
                    orderPlacedAttachmentFilePath, orderPlacedAttachmentFileName);
            }

            order.OrderStatusId = (int)OrderStatus.Processing;
            order.ShippingStatusId = (int)ShippingStatus.NotYetShipped;

            var plugin = await _pluginService.GetPluginDescriptorBySystemNameAsync<IPlugin>("Payments.OrderApproval", 
                LoadPluginsMode.InstalledOnly);
            if (plugin != null)
                order.PaymentMethodSystemName = "Payments.OrderApproval";

            await _orderService.UpdateOrderAsync(order);

            //add a note
            await AddOrderNoteAsync(order, "Order has been marked as Approved");
        }
    }

    public bool CanMarkOrderReturnedToBeChecked(Order order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        if (order.OrderStatus == OrderStatus.Cancelled)
            return false;

        if (order.OrderStatus == OrderStatus.Processing &&
            order.ShippingStatus != ShippingStatus.Shipped)
            return true;

        return false;
    }

    public async Task MarkOrderReturnedToBeChecked(Order order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        if (CanMarkOrderReturnedToBeChecked(order))
        {
            order.OrderStatusId = (int)OrderStatus.Pending;
            order.ShippingStatusId = (int)ShippingStatus.NotYetShipped;

            await _orderService.UpdateOrderAsync(order);

            //add a note
            await AddOrderNoteAsync(order, "Order has been returned to be checked");
        }
    }

    public bool CanMarkOrderAsProcessedAsync(Order order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        if (order.OrderStatus == OrderStatus.Cancelled)
            return false;

        if ((order.PaymentStatus == PaymentStatus.Paid || order.PaymentStatus == PaymentStatus.Authorized) &&
            order.OrderStatus == OrderStatus.Processing)
            return true;

        return false;

    }

    public async Task MarkOrderAsProcessedAsync(Order order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        if (CanMarkOrderAsProcessedAsync(order))
        {
            order.OrderStatusId = (int)OrderStatus.Processing;
            order.ShippingStatusId = (int)ShippingStatus.PartiallyShipped;

            await _orderService.UpdateOrderAsync(order);

            //add a note
            await AddOrderNoteAsync(order, "Order has been marked as Processed");

            // Create a shipment 

            await CreateOrUpdateShippingAsync(order.Id, "Carrier TBC", "Service TBC", order.Id.ToString());
        }
    }

    public bool CanMarkOrderReturnedToBeProcessedAsync(Order order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        if (order.OrderStatus == OrderStatus.Cancelled)
            return false;

        if (order.OrderStatus == OrderStatus.Processing &&
            (order.PaymentStatus == PaymentStatus.Paid || order.PaymentStatus == PaymentStatus.Authorized) &&
            order.ShippingStatus == ShippingStatus.PartiallyShipped)
            return true;

        return false;
    }

    public async Task MarkOrderReturnedToBeProcessedAsync(Order order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        if (CanMarkOrderReturnedToBeProcessedAsync(order))
        {
            order.OrderStatusId = (int)OrderStatus.Processing;
            order.ShippingStatusId = (int)ShippingStatus.NotYetShipped;

            await _orderService.UpdateOrderAsync(order);

            //add a note
            await AddOrderNoteAsync(order, "Order has been marked as Returned to be Processed");
        }

    }

    public bool CanMarkOrderAsInTransitAsync(Order order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        if (order.OrderStatus == OrderStatus.Cancelled)
            return false;

        if ((order.PaymentStatus == PaymentStatus.Paid || order.PaymentStatus == PaymentStatus.Authorized) &&
            order.OrderStatus == OrderStatus.Processing &&
            order.ShippingStatus == ShippingStatus.PartiallyShipped)
            return true;

        return false;
    }

    public async Task MarkOrderAsInTransitAsync(Order order)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        if (CanMarkOrderAsInTransitAsync(order))
        {
            order.ShippingStatusId = (int)ShippingStatus.Shipped;

            await _orderService.UpdateOrderAsync(order);

            //add a note
            await AddOrderNoteAsync(order, "Order has been marked as In Transit");

        }
    }

    #endregion

    #region Shipping

    /// <summary>
    /// Create or update shipping
    /// </summary>
    /// <param name="orderNumber"></param>
    /// <param name="carrier"></param>
    /// <param name="service"></param>
    /// <param name="trackingNumber"></param>
    public async Task CreateOrUpdateShippingAsync(int orderNumber, string carrier, string service, string trackingNumber)
    {
        try
        {
            var order = await _orderService.GetOrderByIdAsync(orderNumber);

            if (order == null)
                return;

            var shipments = await _shipmentService.GetShipmentsByOrderIdAsync(order.Id);

            if (!shipments.Any())
            {
                var shipment = new Shipment
                {
                    CreatedOnUtc = DateTime.UtcNow,
                    ShippedDateUtc = DateTime.UtcNow,
                    OrderId = order.Id,
                    TrackingNumber = trackingNumber
                };

                await _shipmentService.InsertShipmentAsync(shipment);

                var newShipment = (await _shipmentService.GetShipmentsByOrderIdAsync(order.Id)).FirstOrDefault();

                decimal totalWeight = 0;

                foreach (var orderItem in await _orderService.GetOrderItemsAsync(order.Id))
                {
                    var product = await _productService.GetProductByIdAsync(orderItem.ProductId);

                    //is shippable
                    if (!product.IsShipEnabled)
                        continue;

                    //ensure that this product can be shipped (have at least one item to ship)
                    var maxQtyToAdd = await _orderService.GetTotalNumberOfItemsCanBeAddedToShipmentAsync(orderItem);
                    if (maxQtyToAdd <= 0)
                        continue;

                    var warehouseId = product.WarehouseId;

                    //ok. we have at least one item. let's create a shipment (if it does not exist)

                    var orderItemTotalWeight = orderItem.ItemWeight * orderItem.Quantity;
                    if (orderItemTotalWeight.HasValue)
                        totalWeight += orderItemTotalWeight.Value;

                    //create a shipment item
                    var shipmentItem = new ShipmentItem
                    {
                        OrderItemId = orderItem.Id,
                        Quantity = orderItem.Quantity,
                        WarehouseId = warehouseId,
                        ShipmentId = newShipment.Id
                    };

                    await _shipmentService.InsertShipmentItemAsync(shipmentItem);
                }

                newShipment.TotalWeight += totalWeight;

                await _shipmentService.UpdateShipmentAsync(newShipment);
            }
            else
            {
                var shipment = shipments.FirstOrDefault();

                if (shipment == null)
                    return;

                if (string.IsNullOrEmpty(shipment.TrackingNumber))
                {
                    shipment.TrackingNumber = trackingNumber;
                    await _shipmentService.UpdateShipmentAsync(shipment);
                }
            }

            //order.ShippingStatus = ShippingStatus.PartiallyShipped;
            order.ShippingMethod = string.IsNullOrEmpty(service) ? carrier : service;

            await _orderService.UpdateOrderAsync(order);
        }
        catch (Exception e)
        {
            await _logger.ErrorAsync(e.Message, e);
        }
    }

    public async Task<List<Warehouse>> GetOrderItemShippingDetailsAsync(OrderItem orderItem)
    {
        var warehouseList = new List<Warehouse>();

        var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
        if (order != null)
        {
            var shipments = await _shipmentService.GetShipmentsByOrderIdAsync(orderItem.OrderId);
            foreach (var shipment in shipments)
            {
                var shipmentItems = await _shipmentService.GetShipmentItemsByShipmentIdAsync(shipment.Id);
                if (shipmentItems != null)
                {
                    foreach (var shipmentItem in shipmentItems)
                    {
                        if (orderItem.Id == shipmentItem.OrderItemId)
                        {
                            var wareHouse = await _warehouseService.GetWarehouseByIdAsync(shipmentItem.WarehouseId);
                            if (wareHouse != null)
                                warehouseList.Add(wareHouse);
                        }
                    }
                }
            }
        }

        return warehouseList;
    }

    public async Task<bool> HasOrderShipmentAsync(Order order)
    {
        if ((await _shipmentService.GetShipmentsByOrderIdAsync(order.Id)).Count() > 0)
            return true;

        return false;
    }

    #endregion
}
