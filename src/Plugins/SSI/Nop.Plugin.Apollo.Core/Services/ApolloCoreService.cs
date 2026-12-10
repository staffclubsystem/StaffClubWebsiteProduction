using System.Globalization;
using System.Text;
using System.Xml;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Shipping;
using Nop.Core.Domain.Vendors;
using Nop.Core.Events;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Services.Attributes;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.ExportImport;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Services.Tax;
using Nop.Services.Vendors;
using Nop.Web.Models.ShoppingCart;

using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Settings;

namespace Nop.Plugin.Apollo.Core.Services;

public partial class ApolloCoreService : IApolloCoreService
{

    #region Fields

    CoreSystemHelper _systemHelper = new CoreSystemHelper();

    protected readonly IAttributeService<VendorAttribute, VendorAttributeValue> _vendorAttributeService;
    protected readonly IAttributeParser<VendorAttribute, VendorAttributeValue> _vendorAttributeParser;
    protected readonly IAttributeService<CheckoutAttribute, CheckoutAttributeValue> _checkoutAttributeService;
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
    protected readonly IRepository<LocaleStringResource> _lsrRepository;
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
    protected readonly IRepository<ProductCategory> _productCategoryRepository;
    protected readonly IStaticCacheManager _staticCacheManager;
    protected readonly ApolloCoreSettings _apolloCoreSettings;
    protected readonly IRepository<ProductAvailability> _productAvailabilityRepository;
    protected readonly IRepository<ProductOrderMapping> _productOrderMappingRepository;
    protected readonly IRepository<ProductTypeExtension> _productTypeExtensionRepository;
    protected readonly IProductOrderMappingService _productOrderMappingService;
    protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
    protected readonly Lazy<IOrderProcessingService> _orderProcessingServiceLazy;

    #endregion

    #region Ctor
    public ApolloCoreService(IAttributeService<VendorAttribute, VendorAttributeValue> vendorAttributeService,
        IAttributeParser<VendorAttribute, VendorAttributeValue> vendorAttributeParser,
        IAttributeService<CheckoutAttribute, CheckoutAttributeValue> checkoutAttributeService,
        IEventPublisher eventPublisher,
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
        IRepository<LocaleStringResource> lsrRepository,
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
        IRepository<ProductCategory> productCategoryRepository,
        IAttributeService<CustomerAttribute, CustomerAttributeValue> customerAttributeService,
        IStaticCacheManager staticCacheManager,
        ApolloCoreSettings apolloCoreSettings,
        IRepository<ProductAvailability> productAvailabilityRepository,
        IRepository<ProductOrderMapping> productOrderMappingRepository,
        IRepository<ProductTypeExtension> productTypeExtensionRepository,
        IProductOrderMappingService productOrderMappingService,
        IProductTypeExtensionsService productTypeExtensionsService,
        Lazy<IOrderProcessingService> orderProcessingServiceLazy)
    {
        _vendorAttributeService = vendorAttributeService;
        _vendorAttributeParser = vendorAttributeParser;
        _checkoutAttributeService = checkoutAttributeService;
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
        _lsrRepository = lsrRepository;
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
        _productCategoryRepository = productCategoryRepository;
        _staticCacheManager = staticCacheManager;
        _apolloCoreSettings = apolloCoreSettings;
        _productAvailabilityRepository = productAvailabilityRepository;
        _productOrderMappingRepository = productOrderMappingRepository;
        _productTypeExtensionRepository = productTypeExtensionRepository;
        _productOrderMappingService = productOrderMappingService;
        _productTypeExtensionsService = productTypeExtensionsService;
        _orderProcessingServiceLazy = orderProcessingServiceLazy;
    }

    #endregion

    #region Utility

    public async Task<bool> IsStoreTheme(string theme, string defaultValue = "DefaultClean")
    {
        var storeTheme = await GetStoreTheme(defaultValue);
        return storeTheme == theme;
    }

    public async Task<string> GetStoreTheme(string defaultValue = "DefaultClean")
    {
        return await _settingService.GetSettingByKeyAsync("storeinformationsettings.defaultstoretheme",
            defaultValue, _storeContext.GetCurrentStore().Id, true);
    }

    public async Task<string> GetSupportedStoreTheme(string defaultValue = "DefaultClean")
    {
        var storeTheme = await GetStoreTheme();

        if (!_apolloCoreSettings.SupportedStoreThemes.Contains(storeTheme))
            return defaultValue;

        return storeTheme;
    }

    public async Task<string> GetRentalDescriptionAsync(OrderItem orderItem)
    {
        string formated = string.Empty;

        if (await IsRentalAsync(orderItem.ProductId))
        {
            if (orderItem.RentalStartDateUtc != null && orderItem.RentalEndDateUtc != null)
                formated = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.Order.Rental.FormattedDate"),
                    orderItem.RentalStartDateUtc.Value.ToShortDateString(), orderItem.RentalEndDateUtc.Value.ToShortDateString());

            if (!string.IsNullOrEmpty(orderItem.AttributeDescription))
                formated = "<br/>" + formated;
        }
        return formated;
    }

    public async Task<string> GetCustomerFullNameAsync()
    {
        string formated = string.Empty;

        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer != null)
            formated = await _customerService.GetCustomerFullNameAsync(customer);

        return formated;
    }

    public async Task<string> GetCustomerFirstNameAsync()
    {
        string formated = string.Empty;

        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer != null)
            formated = customer.FirstName;

        return formated;
    }

    public async Task<string> GetCustomerLastNameAsync()
    {
        string formated = string.Empty;
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer != null)
            formated = customer.LastName;

        return formated;
    }

    public async Task<string> GetCustomerEmailDetailsAsync(OrderItem orderItem)
    {
        string formated = string.Empty;
        var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
        if (order != null)
        {
            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
            formated = billingAddress.FirstName + " " + billingAddress.LastName + " (" + billingAddress.Email + ")";
        }
        return formated;
    }

    public async Task<string> GetCustomerFullNameDetailsAsync(OrderItem orderItem)
    {
        string formated = string.Empty;
        var order = await _orderService.GetOrderByIdAsync(orderItem.OrderId);
        if (order != null)
        {
            var billingAddress = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
            formated = billingAddress.FirstName + " " + billingAddress.LastName;
        }
        return formated;
    }

    /// <summary>
    /// Get full name
    /// </summary>
    /// <param name="order">Order</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the customer full name
    /// </returns>
    public virtual async Task<string> GetCustomerFullNameAsync(Order order)
    {
        string fullName = string.Empty;
        string firstName = string.Empty;
        string lastName = string.Empty;

        ArgumentNullException.ThrowIfNull(order);

        var address = await _addressService.GetAddressByIdAsync(order.BillingAddressId);
        if (address != null)
        {
            firstName = address.FirstName;
            lastName = address.LastName;
        }
        else
        {
            var customer = await _workContext.GetCurrentCustomerAsync();
            firstName = customer.FirstName;
            lastName = customer.LastName;
        }

        if (!string.IsNullOrWhiteSpace(firstName) && !string.IsNullOrWhiteSpace(lastName))
            fullName = $"{firstName} {lastName}";
        else
        {
            if (!string.IsNullOrWhiteSpace(firstName))
                fullName = firstName;

            if (!string.IsNullOrWhiteSpace(lastName))
                fullName = lastName;
        }

        return fullName;
    }

    /// <summary>
    /// Check if multiple booking attributes are required
    /// </summary>
    /// <returns>
    /// bool true if they are used
    /// </returns>
    public bool UseBookingAttributesCheck()
    {
        if (!_apolloCoreSettings.ProductsAllowMultipleAttributes)
            return true;
        else
            return false;
    }

    /// <summary>
    /// Prepare default item
    /// </summary>
    /// <param name="items">Available items</param>
    /// <param name="withSpecialDefaultItem">Whether to insert the first special item for the default value</param>
    /// <param name="defaultItemText">Default item text; pass null to use "All" text</param>
    /// <returns>A task that represents the asynchronous operation</returns> 
    public virtual async Task PrepareDefaultItemAsync(IList<SelectListItem> items, bool withSpecialDefaultItem, string? defaultItemText = null)
    {
        ArgumentNullException.ThrowIfNull(items);

        //whether to insert the first special item for the default value
        if (!withSpecialDefaultItem)
            return;

        //at now we use "0" as the default value
        const string value = "0";

        string text = await _localizationService.GetResourceAsync("Admin.Common.All");

        //prepare item text
        text = defaultItemText != null ? await _localizationService.GetResourceAsync(defaultItemText) : text;

        //insert this default item at first
        items.Insert(0, new SelectListItem { Text = text, Value = value });

    }

    /// <summary>
    /// Prepare file name with date extension 
    /// </summary>
    /// <param name="fileDownloadName">File name</param>
    /// <param name="contentType">Mime contentType</param> 
    /// <returns>Report name</returns> 
    public virtual string SaveFileDateExtension(string fileDownloadName, string contentType)
    {
        string extension1 = DateTime.Now.Month.ToString();
        if (extension1.Length == 1)
            extension1 = "0" + extension1;
        extension1 = DateTime.Now.Day.ToString() + extension1;
        if (extension1.Length == 3)
            extension1 = "0" + extension1;
        extension1 = extension1 + DateTime.Now.Year.ToString();

        string extension2 = DateTime.Now.Hour.ToString();
        extension2 += DateTime.Now.Minute.ToString();
        extension2 += DateTime.Now.Second.ToString();

        fileDownloadName = fileDownloadName + "_" + extension1  + "_" + extension2;

        if (contentType == MimeTypes.ApplicationPdf)
            fileDownloadName += ".pdf";
        else if (contentType == MimeTypes.TextXlsx)
            fileDownloadName += ".xlsx";

        return fileDownloadName;
    }

    /// <summary>
    /// Gets the hidden product attribute id list 
    /// </summary>
    /// <returns>List of ids</returns> 
    public virtual async Task<string> GetHiddenProductAttributeIds()
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();

        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(storeScope);

        return (_apolloCoreSettings.ProductAttributeIds);
    }

    /// <summary>
    /// Sets the hidden product attribute id list 
    /// </summary>
    /// <param name="productAttributeIds">Product attribute ids</param>
    /// <param name="overrideForStore">override flag</param>
    /// <returns>List of ids</returns> 
    public virtual async Task SetHiddenProductAttributeIds(string productAttributeIds)
    {
        var storeScope = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var apolloConfigSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>(storeScope);

        _apolloCoreSettings.ProductAttributeIds = productAttributeIds;

        if (storeScope > 0)
            await _settingService.SaveSettingOverridablePerStoreAsync(apolloConfigSettings, x => x.ProductAttributeIds, true, storeScope, false);
    }

    public async Task<decimal> ConvertCostToCurrentStoreCurrency(decimal total = 0)
    {
        var currency = await _workContext.GetWorkingCurrencyAsync();

        var totalBookingPrice = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(total, currency);
        return totalBookingPrice;
    }



    #endregion

    #region Language

    /// <summary>
    /// Export language resources to XML
    /// </summary>
    /// <param name="language">Language</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the result in XML format
    /// </returns>
    public virtual async Task<string> ExportResourcesToXmlAsync(Language language, string resourceNamePrefix = "Plugin.Apollo.Core")
    {
        ArgumentNullException.ThrowIfNull(language);

        var settings = new XmlWriterSettings
        {
            Async = true,
            Encoding = Encoding.UTF8,
            ConformanceLevel = ConformanceLevel.Auto
        };

        await using var stream = new MemoryStream();
        await using var xmlWriter = XmlWriter.Create(stream, settings);

        await xmlWriter.WriteStartDocumentAsync();
        await xmlWriter.WriteStartElementAsync("Language");
        await xmlWriter.WriteAttributeStringAsync("Name", language.Name);
        await xmlWriter.WriteAttributeStringAsync("SupportedVersion", NopVersion.CURRENT_VERSION);

        var resources = await GetAllResourcesAsync(language.Id, resourceNamePrefix);
        foreach (var resource in resources)
        {
            await xmlWriter.WriteStartElementAsync("LocaleResource");
            await xmlWriter.WriteAttributeStringAsync("Name", resource.ResourceName);
            await xmlWriter.WriteElementStringAsync("Value", null, resource.ResourceValue);
            await xmlWriter.WriteEndElementAsync();
        }

        await xmlWriter.WriteEndElementAsync();
        await xmlWriter.WriteEndDocumentAsync();
        await xmlWriter.FlushAsync();

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    protected virtual async Task<IList<LocaleStringResource>> GetAllResourcesAsync(int languageId, string resourceNamePrefix = "Plugin.Apollo.Core")
    {
        var locales = await _lsrRepository.GetAllAsync(query =>
        {
            return from l in query
                   orderby l.ResourceName
                   where l.LanguageId == languageId &&
                         l.ResourceName.Contains(resourceNamePrefix)
                   select l;
        });

        return locales;
    }

    #endregion

    #region Date Time Functions

    public async Task<string> GetLocalisedDisplayTimeFormatAsync()
    {
        var language = await _workContext.GetWorkingLanguageAsync();

        string shortTimePattern = CultureInfo.GetCultureInfo(language.LanguageCulture).DateTimeFormat.ShortTimePattern;

        string toDisplayFormat = ""; // Default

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

    public async Task<string> GetProductLanguageLocaleAsync()
    {
        var language = await _workContext.GetWorkingLanguageAsync();
        CultureInfo cultureInfo = CultureInfo.GetCultureInfo(language.LanguageCulture);
        return cultureInfo.TwoLetterISOLanguageName;
    }

    public async Task<string> GetLocalisedTimeAsync(DateTime datetime, Language lang, bool full = false)
    {
        if (lang == null)
            lang = await _workContext.GetWorkingLanguageAsync();

        string formatedDateTime = string.Empty;
        string timeFormat = await GetLocalisedDisplayTimeFormatAsync();

        formatedDateTime = (await _dateTimeHelper.ConvertToUserTimeAsync(datetime, DateTimeKind.Utc)).ToString(timeFormat, new CultureInfo(lang.LanguageCulture));

        return formatedDateTime;
    }

    public async Task<string> GetLocalisedDateAsync(DateTime datetime, Language lang)
    {
        if (lang == null)
            lang = await _workContext.GetWorkingLanguageAsync();

        string formatedDateTime = string.Empty;
        string dateTimeFormat = await GetLocalisedDisplayShortDateFormatAsync();

        formatedDateTime = datetime.ToString(dateTimeFormat, new CultureInfo(lang.LanguageCulture));

        return formatedDateTime;
    }

    public async Task<string> GetTimeAsync(DateTime datetime, Language lang)
    {
        if (lang == null)
            lang = await _workContext.GetWorkingLanguageAsync();

        string formatedDateTime = string.Empty;
        string timeFormat = await GetLocalisedDisplayTimeFormatAsync();

        formatedDateTime = datetime.ToString(timeFormat, new CultureInfo(lang.LanguageCulture));

        return formatedDateTime;
    }

    public virtual async Task<(DateTime? startDate, DateTime? endDate, int productType, int optionType)> ParseSearchDates(IFormCollection form)
    {
        DateTime? startDate = null;
        DateTime? endDate = null;

        var startControlId = $"search_start_date";
        var endControlId = $"search_end_date";
        var optionTypeControlId = $"search_option_type";
        var productTypeControlId = $"search_product_type";

        var optionType = form[optionTypeControlId];
        var productType = form[productTypeControlId];

        int productTypeValue = int.TryParse(productType, out int pt) ? pt : 0;
        int optionTypeValue = int.TryParse(optionType, out int ot) ? ot : 0;

        var ctrlStartDate = form[startControlId];
        var ctrlEndDate = form[endControlId];
        try
        {
            string datePickerFormat = await GetLocalisedDisplayShortDateFormatAsync();
            if (DateTime.TryParseExact(ctrlStartDate, datePickerFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedStartDate))
            {
                startDate = parsedStartDate;
            }
            if (DateTime.TryParseExact(ctrlEndDate, datePickerFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedEndDate))
            {
                endDate = parsedEndDate;
            }
        }
        catch
        {
        }

        return (startDate, endDate, productTypeValue, optionTypeValue);
    }

    #endregion

    #region Methods

    public async Task<bool> AccessAuthorizeAsync(CoreSystemHelper.AccessMode requestedAccess, bool hasKey = true)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);

        if (hasKey)
        {
            PermissionRecord access = _systemHelper.GetAccessPermission(requestedAccess);
            return await _permissionService.AuthorizeAsync(access);
        }
        else
        {
            string message = string.Format("Plugin {0} was installed for Store {1}",
                CoreSystemHelper.ApolloDefaults.SystemName, urlInstall);
            await _logger.InformationAsync(message);
        }

        return false;
    }

    public async Task<bool> AuthorizeAsync(CoreSystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "")
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        string urlInstall = _systemHelper.GetDomainNameFromHost(store.Url);

        if (_apolloCoreSettings.PublicKey.Contains("000A0000"))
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
                    CoreSystemHelper.ApolloDefaults.SystemName);
                await _logger.InformationAsync(message);
            }
        }

        string pKey = string.Empty;
        bool hasKey = false;
        string key = !string.IsNullOrEmpty(publicKey) ? publicKey : _apolloCoreSettings.PublicKey;
        if (key != null)
        {
            if (key.ToString() == ApolloDefaults.SystemKey)
                hasKey = true;
            else if (key.ToString().Contains(ApolloDefaults.LicenceSystemKey))
            {
                // Purchase Key
                string sKey = _encryptionService.EncryptText("Licence", key);
                pKey = (!string.IsNullOrEmpty(privateKey) ? privateKey : _apolloCoreSettings.PrivateKey);
                if (sKey != pKey)
                {
                    _apolloCoreSettings.PrivateKey = sKey;
                    await _settingService.SaveSettingAsync(_apolloCoreSettings);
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
            else if (key.ToString() != ApolloDefaults.SystemKey)
            {
                try
                {
                    pKey = _encryptionService.EncryptText(urlInstall, key);
                    if (pKey == (!string.IsNullOrEmpty(privateKey) ? privateKey : _apolloCoreSettings.PrivateKey))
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
                        CoreSystemHelper.ApolloDefaults.SystemName, urlInstall, key, pKey);
                    await _logger.ErrorAsync(message, exc);
                }
            }
        }

        if (hasKey)
        {
            return await AccessAuthorizeAsync(requestedAccess);
        }
        else
        {
            string message = string.Format("Plugin {0} was installed for Store {1} with PublicKey {2} and PrivateKey {3}",
                CoreSystemHelper.ApolloDefaults.SystemName, urlInstall, key, pKey);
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

        else if (_apolloCoreSettings.TestMode || logLevel == LogLevel.Information)
            await _logger.InsertLogAsync(logLevel, shortMessage, fullMessage, customer);
    }

    public async Task<string> CheckIfProductBookedAsync(IList<ShoppingCartItem> cart, int bookedProductId)
    {
        var product1 = await _productService.GetProductByIdAsync(bookedProductId);
        if (product1 != null)
        {
            var parentProduct1 = await _productService.GetProductByIdAsync(product1.ParentGroupedProductId);
            if (parentProduct1 != null)
            {
                foreach (var item in cart)
                {
                    var product2 = await _productService.GetProductByIdAsync(item.ProductId);
                    if (product2 != null)
                    {
                        var parentProduct2 = await _productService.GetProductByIdAsync(product2.ParentGroupedProductId);
                        if (parentProduct2 != null)
                        {
                            if (parentProduct2.Id == parentProduct1.Id)
                            {
                                var warning = string.Format(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AlreadyInShoppingCart"), parentProduct2.Name);
                                return warning;
                            }
                        }
                    }
                }
            }
        }

        return string.Empty;
    }

    public async Task<int> GetApolloSystemProductAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            if (pte != null)
            {
                if (product.ParentGroupedProductId != 0)
                    return product.ParentGroupedProductId;
            }
        }

        return productId;
    }

    public async Task<int> GetApolloGetOptionBookingProductAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            if (IsOptionBooking(product))
            {
                var relatedProducts = (await _productService.GetRelatedProductsByProductId1Async(product.Id)).OrderBy(x => x.DisplayOrder);
                if (relatedProducts != null && relatedProducts.Count() > 0)
                {
                    foreach (var rp in relatedProducts)
                        return rp.ProductId2;
                }
            }
        }

        return 0;
    }

    public async Task<bool> IsApolloEditableProductAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            if (IsAccommodation(product) ||
                IsCalendarRental(product) ||
                IsAccommodationOptions(product) ||
                IsReservationSite(product) ||
                    (_apolloCoreSettings.SeparateProductBookings &&
                     IsAppointment(product) ||
                     IsAppointmentEvent(product) ||
                     IsOptionBooking(product)))
                return false;
            else if (IsBooking(product) ||
                     IsRental(product))
                return true;
        }

        return true;
    }

    public async Task<bool> IsApolloSystemProductAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null);
        }

        return false;
    }

    public async Task<bool> IsApolloProductAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            if (await IsAccommodationAsync(productId) ||
                await IsAccommodationOptionsAsync(productId) ||
                await IsReservationSiteAsync(productId) ||
                await IsBookingAsync(productId) ||
                await IsRentalAsync(productId) ||
                await IsAppointmentAsync(productId) ||
                await IsAppointmentEventAsync(productId) ||
                await IsOptionBookingAsync(productId) ||
                await IsCalendarRentalAsync(productId) ||
                await IsInformationAsync(productId) ||
                await IsEventTicketAsync(productId) ||
                await IsGeneralEventAsync(productId))
                return true;
        }

        return false;
    }

    public bool IsApolloProduct(Product product)
    {
        if (IsAccommodation(product) ||
            IsAccommodationOptions(product) ||          
            IsReservationSite(product) ||
            IsBooking(product) ||
            IsRental(product) ||
            IsAppointment(product) ||
            IsAppointmentEvent(product) ||
            IsOptionBooking(product) ||
            IsCalendarRental(product) ||
            IsInformation(product))
            return true;

        return false;
    }

    public bool IsAccommodation(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.Calendar);
    }

    public async Task<bool> IsAccommodationAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.Calendar);
        }

        return false;
    }

    public bool IsReservationSite(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.SiteReservation);
    }

    public async Task<bool> IsReservationSiteAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.SiteReservation);
        }

        return false;
    }

    public bool IsAccommodationOptions(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.AccommodationOption);
    }

    public async Task<bool> IsAccommodationOptionsAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.AccommodationOption);
        }

        return false;
    }

    public async Task<bool> DisplayAccommodationOptionsAsync(int groupProductId, int variantProductId)
    {
        if (await IsAccommodationOptionsAsync(groupProductId) && await IsAccommodationOptionsAsync(variantProductId))
            return true;
        else if (!await IsAccommodationOptionsAsync(groupProductId))
            return true;
        else
            return false;
    }

    public bool IsAppointment(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.Appointment);
    }

    public async Task<bool> IsAppointmentAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.Appointment);
        }

        return false;
    }

    public bool IsAppointmentEvent(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.AppointmentEvent);
    }

    public async Task<bool> IsAppointmentEventAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.AppointmentEvent);
        }

        return false;
    }

    public bool IsOptionBooking(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.OptionBooking);
    }

    public async Task<bool> IsOptionBookingAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.OptionBooking);
        }

        return false;
    }

    public bool IsBooking(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.CalendarBooking);
    }

    public async Task<bool> IsBookingAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.CalendarBooking);
        }

        return false;
    }

    public bool IsRental(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.Rental);
    }

    public async Task<bool> IsRentalAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.Rental);
        }

        return false;
    }

    public bool IsCalendarRental(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.CalendarRental);
    }

    public async Task<bool> IsCalendarRentalAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.CalendarRental);
        }

        return false;
    }

    public bool IsInformation(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.Information);
    }

    public async Task<bool> IsInformationAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.Information);
        }

        return false;
    }

    public bool IsEventTicket(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.EventTickets);
    }

    public async Task<bool> IsEventTicketAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.EventTickets);
        }

        return false;
    }

    public async Task<bool> IsEventTicketOrderAsync(IList<Order> orders)
    {
        bool isTicket = false;

        if (orders != null)
        {
            foreach (var o in orders)
                isTicket = await IsEventTicketOrderAsync(o);
        }

        return isTicket;
    }

    public async Task<bool> IsEventTicketOrderAsync(Order order)
    {
        bool isTicket = false;

        if (order != null)
        {
            var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
            if (orderItems != null)
            {
                foreach (var oi in orderItems)
                {
                    if (await IsEventTicketAsync(oi.ProductId))
                    {
                        isTicket = true;
                    }
                }
            }
        }

        return isTicket;
    }

    public bool IsGeneralEvent(Product product)
    {
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
        return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.GeneralEvent);
    }

    public async Task<bool> IsGeneralEventAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.GeneralEvent);
        }

        return false;
    }

    public bool IsEVoucher(Product product)
    {
        // Look up eVoucher type explicitly — a product may also have a System/other Configuration PTE
        // with an earlier AvailabilityStartDate, which would make the generic lookup return the wrong row.
        var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(
            product.Id,
            CoreSystemHelper.RecordType.Configuration,
            CoreSystemHelper.SystemMode.EVoucher);
        return pte != null;
    }

    public async Task<bool> IsEVoucherAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(
                product.Id,
                CoreSystemHelper.RecordType.Configuration,
                CoreSystemHelper.SystemMode.EVoucher);
            return pte != null;
        }

        return false;
    }

    public async Task<bool> IsEVoucherOrderAsync(IList<Order> orders)
    {
        if (orders == null)
            return false;

        foreach (var order in orders)
        {
            if (await IsEVoucherOrderAsync(order))
                return true;
        }

        return false;
    }

    public async Task<bool> IsEVoucherOrderAsync(Order order)
    {
        if (order == null)
            return false;

        var orderItems = await _orderService.GetOrderItemsAsync(order.Id);
        return await IsEVoucherOrderItemsAsync(orderItems);
    }

    public async Task<bool> IsEVoucherOrderItemsAsync(IList<OrderItem> orderItems)
    {
        if (orderItems == null || orderItems.Count == 0)
            return false;

        foreach (var orderItem in orderItems)
        {
            if (await IsEVoucherAsync(orderItem.ProductId))
                return true;
        }

        return false;
    }

    public bool IsRelatedProduct(int eventId)
    {
        return true;
    }

    #endregion

    #region Orders

    /// <summary>
    /// Add order note
    /// </summary>
    /// <param name="order">Order</param>
    /// <param name="note">Note text</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task AddOrderNoteAsync(Order order, string note)
    {
        await _orderService.InsertOrderNoteAsync(new OrderNote
        {
            OrderId = order.Id,
            Note = note,
            DisplayToCustomer = false,
            CreatedOnUtc = DateTime.UtcNow
        });
    }

    public async Task<List<Order>> GetAllRecentOrders(int numberOfDays = 0)
    {

        var store = await _storeContext.GetCurrentStoreAsync();

        var records = from o in _orderRepository.Table
                      join oi in _orderItemRepository.Table on o.Id equals oi.OrderId
                      join pte in _productTypeExtensionRepository.Table on oi.ProductId equals pte.ProductId
                      where o.OrderStatusId != 40 && // Cancelled
                            o.PaymentStatusId != 30 && // Paid
                            o.CreatedOnUtc > DateTime.UtcNow.AddDays(-numberOfDays) &&
                            o.CreatedOnUtc < DateTime.UtcNow.AddDays(-1) &&
                            !o.Deleted
                      select o;

        return records.ToList();
    }

    /// <inheritdoc />
    public async Task<bool> HasOutstandingUnpaidOrdersAsync(Customer customer, int withinDays = 1)
    {
        ArgumentNullException.ThrowIfNull(customer);

        var sinceUtc = DateTime.UtcNow.AddDays(-withinDays);
        return await _orderRepository.Table.AnyAsync(o =>
            o.CustomerId == customer.Id &&
            !o.Deleted &&
            o.OrderStatusId != (int)OrderStatus.Cancelled &&
            o.PaymentStatusId != (int)PaymentStatus.Paid &&
            o.CreatedOnUtc > sinceUtc);
    }

    /// <inheritdoc />
    public async Task<IList<Order>> GetCustomerRecentOrdersAsync(Customer customer, int withinDays = 1)
    {
        ArgumentNullException.ThrowIfNull(customer);

        var sinceUtc = DateTime.UtcNow.AddDays(-withinDays);
        return await _orderRepository.Table
            .Where(o => o.CustomerId == customer.Id && !o.Deleted && o.CreatedOnUtc > sinceUtc)
            .OrderByDescending(o => o.CreatedOnUtc)
            .ToListAsync();
    }

    /// <inheritdoc />
    public async Task<bool> IsOrderMyobSyncedAsync(Order order)
    {
        if (order == null)
            return false;

        return await _genericAttributeService.GetAttributeAsync<bool>(order, IApolloCoreService.OrderMyobSyncedAttribute);
    }

    /// <inheritdoc />
    public async Task<bool> CanCustomerCancelOrderAsync(Order order)
    {
        if (order == null)
            return false;

        if (order.OrderStatus == OrderStatus.Cancelled)
            return false;

        if (order.PaymentStatus == PaymentStatus.Paid)
            return false;

        if (await IsOrderMyobSyncedAsync(order))
            return false;

        return true;
    }

    public async Task<bool> IsOrderApprovedAsync(Order order)
    {
        if (order == null)
            return false;

        // IsApproved: GA missing = approved
        var isApproved = await _genericAttributeService.GetAttributeAsync<bool?>(order, IApolloCoreService.OrderIsApprovedAttribute);
        if (isApproved.HasValue && !isApproved.Value)
            return false;

        return true;
    }

    public async Task<bool> IsOrderApprovedAsync(int orderId)
    {
        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (order == null)
            return false;

        // IsApproved: GA missing = approved
        var isApproved = await _genericAttributeService.GetAttributeAsync<bool?>(order, IApolloCoreService.OrderIsApprovedAttribute);
        if (isApproved.HasValue && !isApproved.Value)
            return false;

        return true;
    }

    public async Task<bool> CanCustomerMakePaymentAsync(Order order)
    {
        if (order == null)
            return false;

        if (!_orderProcessingServiceLazy.Value.CanMarkOrderAsPaid(order))
            return false;

        // IsApproved: GA missing = approved (writers arrive with F-ORD-007)
        var isApproved = await _genericAttributeService.GetAttributeAsync<bool?>(order, IApolloCoreService.OrderIsApprovedAttribute);
        if (isApproved.HasValue && !isApproved.Value)
            return false;

        if (await IsOrderMyobSyncedAsync(order))
            return false;

        return true;
    }

    /// <inheritdoc />
    public async Task<string> MakeDeferredPaymentAsync(Order order, ProcessPaymentRequest processPaymentRequest)
    {
        ArgumentNullException.ThrowIfNull(order);
        ArgumentNullException.ThrowIfNull(processPaymentRequest);

        try
        {
            if (order.Deleted)
                return "Order not found.";

            // Validate gate
            if (!await CanCustomerMakePaymentAsync(order))
                return "This order cannot be paid at this time.";

            // Set order total to match existing order (cannot change total on deferred pay)
            processPaymentRequest.OrderTotal = order.OrderTotal;
            processPaymentRequest.CustomerId = order.CustomerId;
            processPaymentRequest.StoreId = order.StoreId;

            var paymentService = EngineContext.Current.Resolve<IPaymentService>();
            var result = await paymentService.ProcessPaymentAsync(processPaymentRequest);

            if (result.Errors.Any())
                return string.Join("; ", result.Errors);

            // Update order with new payment method and transaction results
            order.PaymentMethodSystemName = processPaymentRequest.PaymentMethodSystemName;
            order.AuthorizationTransactionId = result.AuthorizationTransactionId;
            order.AuthorizationTransactionCode = result.AuthorizationTransactionCode;
            order.AuthorizationTransactionResult = result.AuthorizationTransactionResult;
            order.CaptureTransactionId = result.CaptureTransactionId;
            order.CaptureTransactionResult = result.CaptureTransactionResult;
            order.SubscriptionTransactionId = result.SubscriptionTransactionId;
            order.PaymentStatusId = (int)result.NewPaymentStatus;
            await _orderService.UpdateOrderAsync(order);

            // Trigger paid side-effects (accommodation mappings + base paid workflow)
            if (_orderProcessingServiceLazy.Value.CanMarkOrderAsPaid(order))
                await _orderProcessingServiceLazy.Value.MarkOrderAsPaidAsync(order);

            return string.Empty;
        }
        catch (Exception exc)
        {
            await _logger.ErrorAsync($"MakeDeferredPaymentAsync error for order {order.Id}: {exc.Message}", exc);
            return exc.Message;
        }
    }

    #endregion

    #region Order Status

    /// <summary>
    /// Get custom order status
    /// </summary>
    /// <param name="order">Order</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task<string> GetCustomOrderStatusAsync(int status)
    {
        string statusText = string.Empty;

        switch (status)
        {
            case (int)CustomOrderStatus.Pending:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.Pending);
                break;
            case (int)CustomOrderStatus.Processing:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.Processing);
                break;
            case (int)CustomOrderStatus.Complete:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.Complete);
                break;
            case (int)CustomOrderStatus.Cancelled:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.Cancelled);
                break;
            case (int)CustomOrderStatus.Quote:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.Quote);
                break;
            case (int)CustomOrderStatus.Pick:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.Pick);
                break;
            case (int)CustomOrderStatus.Pack:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.Pack);
                break;
            case (int)CustomOrderStatus.Dispatch:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.Dispatch);
                break;
            case (int)CustomOrderStatus.PendingPickup:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.PendingPickup);
                break;
            case (int)CustomOrderStatus.PendingDispatch:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.PendingDispatch);
                break;
            case (int)CustomOrderStatus.OnHold:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.OnHold);
                break;
            case (int)CustomOrderStatus.NewBackorder:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.NewBackorder);
                break;
            case (int)CustomOrderStatus.Backorder:
                statusText = await _localizationService.GetLocalizedEnumAsync(CustomOrderStatus.Backorder);
                break;
        }

        return statusText;
    }

    /// <summary>
    /// Checks order status
    /// </summary>
    /// <param name="order">Order</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task CheckOrderStatusAsync(Order order, bool direction)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        switch (order.OrderStatusId)
        {
            case (int)CustomOrderStatus.Quote:
                if (direction)
                    await SetOrderStatusAsync(order, CustomOrderStatus.Pending, false);
                break;

            case (int)CustomOrderStatus.Pending:
                if (!direction)
                    await SetOrderStatusAsync(order, CustomOrderStatus.Quote, false);
                else
                    await SetOrderStatusAsync(order, CustomOrderStatus.Pick, false);
                break;

            case (int)CustomOrderStatus.Pick:
            case (int)CustomOrderStatus.Pack:
            case (int)CustomOrderStatus.Dispatch:
            case (int)CustomOrderStatus.PendingPickup:
            case (int)CustomOrderStatus.PendingDispatch:

                if (order.ShippingStatus != ShippingStatus.ShippingNotRequired)
                {
                    switch (order.OrderStatusId)
                    {
                        case (int)CustomOrderStatus.Pick:
                            if (!direction)
                                await SetOrderStatusAsync(order, CustomOrderStatus.Pending, false);
                            else
                                await SetOrderStatusAsync(order, CustomOrderStatus.Pack, false);
                            break;

                        case (int)CustomOrderStatus.Pack:
                            if (!direction)
                                await SetOrderStatusAsync(order, CustomOrderStatus.Pick, false);
                            else if (order.PaymentStatus == PaymentStatus.Paid ||
                                     order.PaymentStatus == PaymentStatus.Authorized)
                            {
                                if (order.ShippingRateComputationMethodSystemName.Contains("Pickup"))
                                    await SetOrderStatusAsync(order, CustomOrderStatus.PendingPickup, false);
                                else
                                    await SetOrderStatusAsync(order, CustomOrderStatus.Dispatch, false);
                            }
                            else
                            {
                                if (!order.ShippingRateComputationMethodSystemName.Contains("Pickup"))
                                    await SetOrderStatusAsync(order, CustomOrderStatus.PendingDispatch, false);
                            }
                            break;

                        case (int)CustomOrderStatus.Dispatch:
                            if (!direction)
                                await SetOrderStatusAsync(order, CustomOrderStatus.Pack, false);
                            else if (order.PaymentStatus == PaymentStatus.Paid ||
                                     order.PaymentStatus == PaymentStatus.Authorized)
                                await SetOrderStatusAsync(order, CustomOrderStatus.Processing, false);
                            break;

                        case (int)CustomOrderStatus.PendingPickup:
                            if (!direction)
                                await SetOrderStatusAsync(order, CustomOrderStatus.Pack, false);
                            else if (order.PaymentStatus == PaymentStatus.Paid ||
                                     order.PaymentStatus == PaymentStatus.Authorized)
                                await SetOrderStatusAsync(order, CustomOrderStatus.Processing, false);
                            break;

                        case (int)CustomOrderStatus.PendingDispatch:
                            if (!direction)
                                await SetOrderStatusAsync(order, CustomOrderStatus.Pack, false);
                            else if (order.PaymentStatus == PaymentStatus.Paid ||
                                     order.PaymentStatus == PaymentStatus.Authorized)
                                await SetOrderStatusAsync(order, CustomOrderStatus.Dispatch, false);
                            break;
                    }

                }
                break;

            case (int)CustomOrderStatus.NewBackorder:
                if (!direction)
                    await SetOrderStatusAsync(order, CustomOrderStatus.Pending, false);
                else
                    await SetOrderStatusAsync(order, CustomOrderStatus.Backorder, false);
                break;
            case (int)CustomOrderStatus.Backorder:
                if (!direction)
                    await SetOrderStatusAsync(order, CustomOrderStatus.NewBackorder, false);
                else
                    await SetOrderStatusAsync(order, CustomOrderStatus.Pick, false);
                break;
        }
    }

    /// <summary>
    /// Sets an order status
    /// </summary>
    /// <param name="order">Order</param>
    /// <param name="os">New order status</param>
    /// <param name="notifyCustomer">True to notify customer</param>
    /// <returns>A task that represents the asynchronous operation</returns>
    public virtual async Task SetOrderStatusAsync(Order order, CustomOrderStatus os, bool notifyCustomer)
    {
        if (order == null)
            throw new ArgumentNullException(nameof(order));

        var prevOrderStatus = order.OrderStatusId;
        if (prevOrderStatus == (int)os)
            return;

        //set and save new order status
        order.OrderStatusId = (int)os;
        await _orderService.UpdateOrderAsync(order);

        //order notes, notifications
        await AddOrderNoteAsync(order, $"Order status has been changed to {await _localizationService.GetLocalizedEnumAsync(os)}");

        if (prevOrderStatus != (int)CustomOrderStatus.Complete &&
            os == CustomOrderStatus.Complete
            && notifyCustomer)
        {

        }

    }

    #endregion

    #region Order Workflow

    public async Task<bool> IsOrderWorkflowAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.OrderWorkflow);
        }

        return false;
    }

    public bool IsOrderWorkflow(Product product)
    {
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.OrderWorkflow);
        }

        return false;
    }

    public async Task<bool> IsFamilyEventAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.FamilyEvents);
        }

        return false;
    }

    public bool IsFamilyEvent(Product product)
    {
        if (product != null)
        {
            var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
            return (pte != null && pte.ProductTypeId == CoreSystemHelper.SystemMode.FamilyEvents);
        }

        return false;
    }

    public async Task<bool> IsOrderWorkflowAsync(IList<ShoppingCartModel.ShoppingCartItemModel> items)
    {

        if (items != null)
        {
            foreach (var item in items)
            {
                if (await IsOrderWorkflowAsync(item.ProductId))
                    return true;
            }
        }
        return false;
    }

    public async Task<bool> IsOrderWorkflowCheckoutAttributeAsync(Nop.Core.Domain.Orders.CheckoutAttribute attribute)
    {
        var store = await _storeContext.GetCurrentStoreAsync();

        var checkoutAttributeIds = await _settingService.GetSettingByKeyAsync("orderworkflowsettings.checkoutattributeids", string.Empty, store.Id, true);

        if (attribute != null && !string.IsNullOrEmpty(checkoutAttributeIds))
        {
            if (checkoutAttributeIds.Split(',').Select(int.Parse).ToArray().Contains(attribute.Id))
                return true;
            else
                return false;
        }
        else if (checkoutAttributeIds == string.Empty)
            return false;

        return true;
    }

    public async Task<List<Order>> GetAllAccommodationReminderOrders(int numberOfDays = 0)
    {
        var orderList = new List<Order>();

        var store = await _storeContext.GetCurrentStoreAsync();

        var startDate = DateTime.Now.AddDays(numberOfDays - 1).Date;
        var endDate = DateTime.Now.AddDays(numberOfDays + 1).Date;

        var query = from o in _orderRepository.Table
                    join oi in _orderItemRepository.Table on o.Id equals oi.OrderId
                    join aom in _productOrderMappingRepository.Table on oi.Id equals aom.OrderItemId
                    join aa in _productAvailabilityRepository.Table on aom.ProductAvailabilityId equals aa.Id
                    join pte in _productTypeExtensionRepository.Table on oi.ProductId equals pte.ProductId
                    where o.OrderStatusId != 40 && // Cancelled
                          o.PaymentStatusId == 30 && // Paid
                          !o.Deleted
                    orderby aa.RelatedDate
                    select new ProductAvailabilityOrderList
                    {
                        Id = aa.Id,
                        OrderId = o.Id,
                        RelatedDate = aa.RelatedDate
                    };

        if (_apolloCoreSettings.TestMode)
        {
            string message = "Apollo Reminder Task - Order Query Count: " + query.Count().ToString() +
                " for Reminder Days: " + numberOfDays.ToString() +
                " Checking between Start:" + startDate.ToString() + " and End: " + endDate.ToString();
            await ApolloLogAsync(LogLevel.Debug, message);
        }

        var tmpCollection = query.GroupBy(x => x.OrderId).Select(x => new
        {
            Id = x.First().Id,
            OrderId = x.First().OrderId,
            RelatedDate = x.First().RelatedDate,
        });


        foreach (var item in tmpCollection)
        {
            if (_apolloCoreSettings.TestMode)
            {
                string message = "Apollo Reminder Task - RelatedDate: " + item.RelatedDate.Date.ToString();
                await ApolloLogAsync(LogLevel.Debug, message);
            }

            if (item.RelatedDate.Date > startDate &&
                item.RelatedDate.Date < endDate)
            {
                var order = await _orderService.GetOrderByIdAsync(item.OrderId);
                // Send an email 
                orderList.Add(order);
            }

        }

        return orderList;
    }

    #endregion

    #region Product Routines

    /// <summary>
    /// Gets the short description of a product
    /// </summary>
    /// <param name="productId">Product identifier</param>
    /// <returns>Short description</returns>
    public async Task<string> GetProductShortDescriptionAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            return product.ShortDescription;
        }

        return string.Empty;
    }

    /// <summary>
    /// Gets all products for type, vendor and status
    /// </summary>
    /// <returns>Products</returns>
    public virtual IList<Product> GetAllProducts(int productType = 0, int vendorId = 0, int categoryId = 0, bool showHidden = false)
    {
        var productList = from p in _productRepository.Table
                          join pc in _productCategoryRepository.Table on p.Id equals pc.ProductId
                          orderby p.Name, p.DisplayOrder
                          where (productType == 0 || p.ProductTypeId == productType) &&
                                (vendorId == 0 || p.VendorId == vendorId) &&
                                (categoryId == 0 || pc.CategoryId == categoryId) &&
                                (showHidden || p.Published) &&
                                !p.Deleted
                          select p;

        return productList.ToList();
    }

    /// <summary>
    /// Gets all products for type, vendor and status
    /// </summary>
    /// <returns>Products</returns>
    public virtual IList<Product> GetAllProductVariants(int productType = 0, int vendorId = 0, int productId = 0, bool showHidden = false)
    {
        var productList = from p in _productRepository.Table
                          orderby p.Name, p.DisplayOrder
                          where (productType == 0 || p.ProductTypeId == productType) &&
                                (vendorId == 0 || p.VendorId == vendorId) &&
                                (productId == 0 || p.ParentGroupedProductId == productId) &&
                                (showHidden || p.Published) &&
                                !p.Deleted
                          select p;

        return productList.ToList();
    }

    /// <summary>
    /// Gets all group products for type 
    /// </summary>
    /// <returns>Products</returns>
    public virtual IList<Product> GetAllGroupProducts(CoreSystemHelper.SystemMode productTypeId, 
        CoreSystemHelper.RecordType recordTypeId = 0, int vendorId = 0)
    {

        var groupProductList = new List<Product>();

        var query = from p in _productRepository.Table
                    join pte in _productTypeExtensionRepository.Table on p.Id equals pte.ProductId
                    orderby p.Name, p.DisplayOrder
                    where (recordTypeId == CoreSystemHelper.RecordType.AllTypes || pte.RecordTypeId == recordTypeId) &&
                          (productTypeId == CoreSystemHelper.SystemMode.System || pte.ProductTypeId == productTypeId) &&
                           p.ProductTypeId == (int)ProductType.GroupedProduct &&
                          (vendorId == 0 || p.VendorId == vendorId) &&
                           p.Published && !p.Deleted
                    select p;

        foreach (var product in query)
        {
            var associatedProducts = _productRepository.Table.Where(x => x.ParentGroupedProductId == product.Id);
            if (associatedProducts.Any())
                groupProductList.Add(product);
        }

        return groupProductList.ToList();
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

    /// <summary>
    /// Gets all associated products for type 
    /// </summary>
    /// <returns>Products</returns>
    public virtual IList<Product> GetAllApolloProducts(CoreSystemHelper.SystemMode type = 0, int vendorId = 0, ProductType productType = 0)
    {
        var query = from p in _productRepository.Table
                    orderby p.Name, p.DisplayOrder
                    where (vendorId == 0 || p.VendorId == vendorId) &&
                           !p.Deleted
                    select p;

        return query.ToList();
    }

    public async Task<string> GetProductNameAsync(int productId)
    {
        string name = "";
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

            if (IsBooking(product))
                name += "\n";
            else
                name += " ";

        }

        return name;
    }

    public async Task<string> GetProductBookingTypeAsync(int productTypeId, bool addDescription = false)
    {
        string bookingType = "No Booking type";
        if (productTypeId != 0)
        {
            var productAttribute = await _productAttributeService.GetProductAttributeByIdAsync(productTypeId);
            if (productAttribute != null)
            {
                bookingType = productAttribute.Name;

                if (addDescription)
                    bookingType = bookingType + " : " + productAttribute.Description;
            }
        }

        return bookingType;
    }

    public async Task<int> GetProductBookingTypeByIdAsync(string bookingType)
    {

        int productTypeId = 0;
        var productAttribute = (await _productAttributeService.GetAllProductAttributesAsync()).Where(name => name.Name == bookingType).FirstOrDefault();
        if (productAttribute != null)
        {
            productTypeId = productAttribute.Id;
        }

        return productTypeId;
    }

    public async Task<List<ProductAttribute>> GetAllProductBookingTypesAsync()
    {
        var productAttributes = (await _productAttributeService.GetAllProductAttributesAsync()); // .Where(name => name.Name.Contains("Booking Type : "));
        return productAttributes.ToList();
    }

    /// <summary>
    /// Gets associated apollo products
    /// </summary>
    /// <param name="parentGroupedProductId">Parent product identifier (used with grouped products)</param>
    /// <param name="storeId">Store identifier; 0 to load all records</param>
    /// <param name="vendorId">Vendor identifier; 0 to load all records</param>
    /// <param name="showHidden">A value indicating whether to show hidden records</param>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the products
    /// </returns>
    public async Task<IList<Product>> GetAssociatedApolloProductsAsync(int parentGroupedProductId,
        int storeId = 0, int vendorId = 0, bool showHidden = false)
    {

        var apolloProductsList = new List<Product>();

        var associatedProducts = await _productService.GetAssociatedProductsAsync(parentGroupedProductId, storeId, vendorId, showHidden);

        foreach (var ap in associatedProducts)
        {
            if (await IsApolloSystemProductAsync(ap.Id))
                apolloProductsList.Add(ap);
        }

        return apolloProductsList;
    }


    #endregion

    #region Product Attributes

    public async Task<bool> GetProductBookingSelectedAsync(int productId)
    {
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            if (product.ParentGroupedProductId != 0)
                product = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);

            if (product != null)
            {
                var calendarMultiselect = (await _productAttributeService.GetAllProductAttributesAsync()).Where(name => name.Name.Equals("Booking Selected")).FirstOrDefault();
                if (calendarMultiselect != null)
                {
                    var productAttributeMapping = (await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id))
                        .Where(attr => attr.ProductAttributeId == calendarMultiselect.Id).FirstOrDefault();
                    if (productAttributeMapping != null)
                        if (productAttributeMapping.DefaultValue.ToLower() == "true")
                            return true;
                }
            }
        }

        return false;

    }

    public async Task<(decimal, int)> GetProductNumberOfDaysPriceAsync(Product product)
    {
        int selected = 0;
        decimal variantPrice = decimal.Zero;

        var productAttribute = (await _productAttributeService.GetAllProductAttributesAsync()).Where(name => name.Name == "Number of Days").FirstOrDefault();
        if (product != null && productAttribute != null)
        {
            var productAttributeMapping = (await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id))
                .Where(attr => attr.ProductAttributeId == productAttribute.Id).FirstOrDefault();
            if (productAttributeMapping != null)
            {
                int count = 1;
                var paValues = await _productAttributeService.GetProductAttributeValuesAsync(productAttributeMapping.Id);
                foreach (var pav in paValues)
                {
                    if (pav.IsPreSelected)
                    {
                        selected = count;
                        if (pav.PriceAdjustmentUsePercentage)
                            variantPrice = pav.Cost + (pav.PriceAdjustment / 100 * product.Price);
                        else
                            variantPrice = pav.Cost + pav.PriceAdjustment;
                        break;
                    }

                    count++;
                }

                if (selected == 0)
                {
                    var value = paValues.FirstOrDefault();
                    if (value != null)
                    {
                        selected = value.DisplayOrder;
                        if (value.PriceAdjustmentUsePercentage)
                            variantPrice = value.Cost + (value.PriceAdjustment / 100 * product.Price);
                        else
                            variantPrice = value.Cost + value.PriceAdjustment;
                    }
                }
            }
        }

        return (variantPrice, selected);
    }

    public async Task<int> GetProductNumberOfDaysCountAsync(int productId)
    {
        int number = 0;

        var productAttribute = (await _productAttributeService.GetAllProductAttributesAsync()).Where(name => name.Name == "Number of Days").FirstOrDefault();
        if (productAttribute != null)
        {
            var productAttributeMapping = (await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(productId))
                .Where(attr => attr.ProductAttributeId == productAttribute.Id).FirstOrDefault();
            if (productAttributeMapping != null)
            {
                var list = (await _productAttributeService.GetProductAttributeValuesAsync(productAttributeMapping.Id));
                if (list != null)
                    number = list.Count();
            }
        }

        return number;
    }

    #endregion

    #region Email Routines

    public async Task<string> GetProductEmailAttachmentAsync(int productId)
    {
        string file = string.Empty;
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var documentLink = (await _productAttributeService.GetAllProductAttributesAsync()).Where(name => name.Name.Equals("Document Link")).FirstOrDefault();
            var parentProduct = await _productService.GetProductByIdAsync(product.ParentGroupedProductId);
            if (parentProduct != null && documentLink != null)
            {
                var productAttributeMapping = ((await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(parentProduct.Id))
                    .Where(attr => attr.ProductAttributeId == documentLink.Id)).FirstOrDefault();
                if (productAttributeMapping != null)
                    file = productAttributeMapping.DefaultValue;
            }
        }

        return file;
    }

    public async Task<List<string>> GetProductEmailDistributionListAsync(int productId)
    {
        string file = string.Empty;
        List<string> distributionList = new List<string>();
        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var emailList = (await _productAttributeService.GetAllProductAttributesAsync()).Where(name => name.Name.Equals("Email List")).FirstOrDefault();
            if (emailList != null)
            {
                var productAttributeMapping = ((await _productAttributeService.GetProductAttributeMappingsByProductIdAsync(product.Id))
                    .Where(attr => attr.ProductAttributeId == emailList.Id)).FirstOrDefault();
                if (productAttributeMapping != null)
                {
                    string list = productAttributeMapping.DefaultValue;
                    var splitList = list.Split(";");
                    foreach (var item in splitList)
                    {
                        if (item.Contains("@"))
                            distributionList.Add(item);
                    }
                }
            }
        }

        return distributionList;
    }

    #endregion

    #region Shopping Cart

    #endregion

    #region Settings

    public T GetApolloSystemSetting<T>(string key)
    {
        var setting = _settingService.GetSetting(key);
        if (setting is null)
            return CommonHelper.To<T>(0);
        else
            return CommonHelper.To<T>(setting.Value);
    }

    public async Task<ProductDefaultSettings> GetProductDefaultSettings(Vendor? vendor = null, int storeScope = 0)
    {

        var settings = await _settingService.LoadSettingAsync<ProductDefaultSettings>(storeScope);

        if (vendor != null)
        {
            var appointmentAvailabilityStartDate = await _genericAttributeService.GetAttributeAsync<string>(vendor, "AvailabilityStartDate");
            if (appointmentAvailabilityStartDate != null)
                settings.AvailabilityStartDate = DateTime.Parse(appointmentAvailabilityStartDate);

            var appointmentAvailabilityEndDate = await _genericAttributeService.GetAttributeAsync<string>(vendor, "AvailabilityEndDate");
            if (appointmentAvailabilityEndDate != null)
                settings.AvailabilityEndDate = DateTime.Parse(appointmentAvailabilityEndDate);

            int appointmentSlotDuration = await _genericAttributeService.GetAttributeAsync<int>(vendor, "AvailabilityDuration");
            if (appointmentSlotDuration != 0)
                settings.AvailabilityDuration = appointmentSlotDuration;

            int quantity = await _genericAttributeService.GetAttributeAsync<int>(vendor, "Quantity");
            if (quantity != 0)
                settings.Quantity = quantity;
        }

        return settings;
    }

    public async Task SetProductDefaultSettings(ProductDefaultSettings updatedSettings, int storeScope = 0, Vendor? vendor = null)
    {

        if (vendor == null)
        {
            var settings = await _settingService.LoadSettingAsync<ProductDefaultSettings>(storeScope);

            settings.AvailabilityStartDate = updatedSettings.AvailabilityStartDate;
            settings.AvailabilityEndDate = updatedSettings.AvailabilityEndDate;
            settings.AvailabilityDuration = updatedSettings.AvailabilityDuration;
            settings.Quantity = updatedSettings.Quantity;

            //overridable per store settings
            if (storeScope > 0)
            {
                await _settingService.SettingExistsAsync(settings, x => x.AvailabilityStartDate, storeScope);
                await _settingService.SettingExistsAsync(settings, x => x.AvailabilityEndDate, storeScope);
                await _settingService.SettingExistsAsync(settings, x => x.AvailabilityDuration, storeScope);
                await _settingService.SettingExistsAsync(settings, x => x.Quantity, storeScope);
            }
            else
                await _settingService.SaveSettingAsync(settings);
        }
        else
        {
            await _genericAttributeService.SaveAttributeAsync(vendor, "AvailabilityStartDate", updatedSettings.AvailabilityStartDate.ToShortTimeString());
            await _genericAttributeService.SaveAttributeAsync(vendor, "AvailabilityEndDate", updatedSettings.AvailabilityEndDate.ToShortTimeString());
            await _genericAttributeService.SaveAttributeAsync(vendor, "AvailabilityDuration", updatedSettings.AvailabilityDuration);
            await _genericAttributeService.SaveAttributeAsync(vendor, "Quantity", updatedSettings.Quantity);
        }
    }

    public ProductSystemModeDefaultSettings GetProductDefaultSettings(CoreSystemHelper.SystemMode systemMode)
    {

        var productSystemModeDefaultSettings = new ProductSystemModeDefaultSettings();

        var productTypeExtension = _productTypeExtensionsService.GetProductTypeExtensionByProductId(0, CoreSystemHelper.RecordType.Setting, systemMode);
        if (productTypeExtension != null)
        {
            productSystemModeDefaultSettings.AvailabilityStartDate = productTypeExtension.AvailabilityStartDate;
            productSystemModeDefaultSettings.AvailabilityEndDate = productTypeExtension.AvailabilityEndDate;
            productSystemModeDefaultSettings.AvailabilityDuration = productTypeExtension.AvailabilityDuration;
            productSystemModeDefaultSettings.Quantity = productTypeExtension.Quantity;
        }

        return productSystemModeDefaultSettings;
    }

    public async Task<ProductTypeExtension> SetProductDefaultSettings(CoreSystemHelper.SystemMode systemMode, 
        ProductSystemModeDefaultSettings productSystemModeDefaultSettings)
    {

        var productTypeExtension = _productTypeExtensionsService.GetProductTypeExtensionByProductId(0, CoreSystemHelper.RecordType.Setting, systemMode);
        if (productTypeExtension != null)
        {
            productTypeExtension.ProductId = 0;
            productTypeExtension.ProductTypeId = systemMode;
            productTypeExtension.RecordTypeId = CoreSystemHelper.RecordType.Setting;
            productTypeExtension.AvailabilityStartDate = productSystemModeDefaultSettings.AvailabilityStartDate;
            productTypeExtension.AvailabilityEndDate = productSystemModeDefaultSettings.AvailabilityEndDate;
            productTypeExtension.AvailabilityDuration = productSystemModeDefaultSettings.AvailabilityDuration;
            productTypeExtension.Quantity = productSystemModeDefaultSettings.Quantity;

            await _productTypeExtensionsService.UpdateProductTypeExtension(productTypeExtension);
        }
        else
        {
            productTypeExtension = new ProductTypeExtension();

            productTypeExtension.ProductId = 0;
            productTypeExtension.ProductTypeId = systemMode;
            productTypeExtension.RecordTypeId = CoreSystemHelper.RecordType.Setting;
            productTypeExtension.AvailabilityStartDate = productSystemModeDefaultSettings.AvailabilityStartDate;
            productTypeExtension.AvailabilityEndDate = productSystemModeDefaultSettings.AvailabilityEndDate;
            productTypeExtension.AvailabilityDuration = productSystemModeDefaultSettings.AvailabilityDuration;
            productTypeExtension.Quantity = productSystemModeDefaultSettings.Quantity;

            await _productTypeExtensionsService.InsertProductTypeExtension(productTypeExtension);
        }

        return productTypeExtension;
    }

    public async Task<IList<string>> GetAllAppointmentDaysAsync()
    {
        IList<string> days = new List<string>();

        days.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AppointmentProductConfiguration.Sunday"));
        days.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AppointmentProductConfiguration.Monday"));
        days.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AppointmentProductConfiguration.Tuesday"));
        days.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AppointmentProductConfiguration.Wednesday"));
        days.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AppointmentProductConfiguration.Thursday"));
        days.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AppointmentProductConfiguration.Friday"));
        days.Add(await _localizationService.GetResourceAsync("Plugin.Apollo.Core.AppointmentProductConfiguration.Saturday"));

        return (days);
    }

    public IList<DateTime> GetAllAppointmentSettingDate()
    {
        IList<DateTime> settingDate = new List<DateTime>();

        settingDate.Add(new DateTime(2000, 1, 2)); // Sunday = 0
        settingDate.Add(new DateTime(2000, 1, 3)); // Monday = 1
        settingDate.Add(new DateTime(2000, 1, 4)); // Tuesday = 2
        settingDate.Add(new DateTime(2000, 1, 5)); // Wednesday = 3
        settingDate.Add(new DateTime(2000, 1, 6)); // Thursday = 4
        settingDate.Add(new DateTime(2000, 1, 7)); // Friday = 5
        settingDate.Add(new DateTime(2000, 1, 8)); // Saturday = 6

        return (settingDate);
    }

    public DateTime GetAppointmentSettingDate(int day)
    {
        IList<DateTime> settingDate = new List<DateTime>();
        return new DateTime(2000, 1, day + 2);
    }

    public int GetAppointmentDay(DateTime date)
    {
        IList<DateTime> dates = GetAllAppointmentSettingDate();
        for (var count = 0; count < 7; count++)
        {
            if (date.Date == dates[count].Date)
                return count;
        }

        return 0;
    }

    public async Task<string> GetAppointmentDayNameAsync(DateTime date)
    {
        IList<string> days = await GetAllAppointmentDaysAsync();
        return days[(int)date.DayOfWeek];
    }

    #endregion

    #region Price Methods

    public async Task<decimal> GetProductPriceAsync(Product product)
    {
        decimal finalPrice = 0;
        decimal discountAmount = 0;
        decimal finalPriceWithDiscount = 0;
        decimal finalPriceWithDiscountBase = 0;
        List<Discount> appliedDiscounts;

        var customer = await _workContext.GetCurrentCustomerAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();
        var store = await _storeContext.GetCurrentStoreAsync();

        var priceCalculationService = EngineContext.Current.Resolve<IPriceCalculationService>();

        (finalPriceWithDiscount, finalPrice, discountAmount, appliedDiscounts) = await priceCalculationService.GetFinalPriceAsync(product, customer, store, 0, true, 1);
        (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, finalPriceWithDiscount);
        finalPrice = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, currency);

        return finalPrice;
    }

    public async Task<decimal> GetProductPriceAsync(int productId, decimal productPrice)
    {
        decimal finalPrice = 0;
        decimal discountAmount = 0;
        decimal finalPriceWithDiscount = 0;
        decimal finalPriceWithDiscountBase = 0;
        List<Discount> appliedDiscounts;

        var customer = await _workContext.GetCurrentCustomerAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();
        var currentStore = await _storeContext.GetCurrentStoreAsync();

        var priceCalculationService = EngineContext.Current.Resolve<IPriceCalculationService>();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            //tier prices
            var tierPrice = await _productService.GetPreferredTierPriceAsync(product, customer, currentStore, 1);
            if (tierPrice != null)
            {
                finalPrice = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(tierPrice.Price, currency);
            }
            else
            {
                (finalPriceWithDiscount, finalPrice, discountAmount, appliedDiscounts) = await priceCalculationService.GetFinalPriceAsync(product, customer, currentStore, 0, true, 1);
                (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, finalPriceWithDiscount);

                var discount = finalPriceWithDiscountBase - finalPriceWithDiscount;

                finalPriceWithDiscountBase = productPrice - discount;

                finalPrice = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, currency);
            }
        }

        return finalPrice;
    }

    public async Task<decimal> GetProductPrimaryStoreCurrencyPriceAsync(Product product)
    {
        decimal finalPrice = 0;
        decimal finalPriceWithDiscountBase = 0;

        var currency = await _workContext.GetWorkingCurrencyAsync();

        (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, product.Price);
        finalPrice = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, currency);

        return finalPrice;
    }

    public async Task<decimal> GetProductPrimaryStoreCurrencyPriceAsync(int productId, decimal productPrice)
    {
        decimal finalPrice = 0;
        decimal finalPriceWithDiscountBase = 0;

        var currency = await _workContext.GetWorkingCurrencyAsync();

        var priceCalculationService = EngineContext.Current.Resolve<IPriceCalculationService>();

        var product = await _productService.GetProductByIdAsync(productId);
        if (product != null)
        {
            var price = product.Price;
            if (price == 0)
                finalPriceWithDiscountBase = productPrice;
            else
                (finalPriceWithDiscountBase, _) = await _taxService.GetProductPriceAsync(product, price);
            finalPrice = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(finalPriceWithDiscountBase, currency);
        }

        return finalPrice;
    }

    #endregion

    #region Vendor Methods

    public async Task<string> GetVendorABNAsync(Vendor vendor)
    {
        string abn = string.Empty;

        //get available vendor attributes
        var vendorAttributes = await _vendorAttributeService.GetAllAttributesAsync();
        foreach (var vendorAttribute in vendorAttributes)
        {
            if (vendorAttribute.Name == "ABN")
            {
                var abnAttribute = await _vendorAttributeService.GetAttributeValueByIdAsync(vendorAttribute.Id);
                var attributesXml = await _genericAttributeService.GetAttributeAsync<string>(vendor, NopVendorDefaults.VendorAttributes);
                var attributes = _vendorAttributeParser.ParseValues(attributesXml, vendorAttribute.Id);
                if (attributes.Count == 1)
                    abn = attributes[0];
            }
        }

        return abn;
    }

    #endregion

    #region Checkout Attributes

    public async Task<bool> IsEventTicketsAsync(IList<ShoppingCartModel.ShoppingCartItemModel> items)
    {

        if (items != null)
        {
            foreach (var item in items)
            {
                if (await IsEventTicketAsync(item.ProductId))
                    return true;
            }
        }
        return false;
    }

    public async Task<bool> IsEventTicketsInCartAsync()
    {
        var shoppingCartService = EngineContext.Current.Resolve<IShoppingCartService>();

        var cart = await shoppingCartService.GetShoppingCartAsync(await _workContext.GetCurrentCustomerAsync(),
            ShoppingCartType.ShoppingCart, (await _storeContext.GetCurrentStoreAsync()).Id);
        foreach (var item in cart)
        {
            if (await IsEventTicketAsync(item.ProductId))
                return true;
        }

        return false;
    }

    public async Task<bool> IsEventTicketsCheckoutAttributeAsync(ShoppingCartModel.CheckoutAttributeModel attribute)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();

        var shoppingCartService = EngineContext.Current.Resolve<IShoppingCartService>();

        var cart = await shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        var excludeShippableAttributes = !await shoppingCartService.ShoppingCartRequiresShippingAsync(cart);

        var checkoutAttributes = await _checkoutAttributeService.GetAllAttributesAsync(_staticCacheManager, _storeMappingService, store.Id, excludeShippableAttributes);
        if (checkoutAttributes != null)
        {
            var checkoutAttribute = checkoutAttributes.Where(ca => ca.Id == attribute.Id).FirstOrDefault();
            if (checkoutAttribute != null)
                return IsEventTicketsCheckoutAttribute(checkoutAttribute);
        }

        return false;
    }

    public bool IsEventTicketsCheckoutAttribute(Nop.Core.Domain.Orders.CheckoutAttribute attribute)
    {
        if (!string.IsNullOrEmpty(_apolloCoreSettings.CheckoutAttributeIds))
        {
            if (_apolloCoreSettings.CheckoutAttributeIds.Split(',').Select(int.Parse).ToArray().Contains(attribute.Id))
                return true;
            else
                return false;
        }
        else if (_apolloCoreSettings.CheckoutAttributeIds == string.Empty)
            return false;

        return true;
    }

    #endregion

}
