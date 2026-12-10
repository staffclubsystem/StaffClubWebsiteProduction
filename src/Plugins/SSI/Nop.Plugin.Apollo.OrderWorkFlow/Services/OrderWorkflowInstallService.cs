using System.Text;

using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Seo;
using Nop.Core.Domain.Stores;
using Nop.Core.Domain.Tax;
using Nop.Core.Infrastructure;
using Nop.Core.Domain.Messages;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.Seo;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Services.Security;
using Nop.Services.Customers;
using Nop.Services.ScheduleTasks;
using Nop.Plugin.Apollo.OrderWorkflow.Settings;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;


namespace Nop.Plugin.Apollo.OrderWorkflow.Services
{
    public class OrderWorkflowInstallService : IOrderWorkflowInstallService
    {

        int _maximumOrderQuantity = 28;

        #region Fields

        protected readonly ILocalizationService _localizationService;
        protected readonly ISettingService _settingService;
        protected readonly INopFileProvider _fileProvider;
        protected readonly IStoreContext _storeContext;
        protected readonly IRepository<EmailAccount> _emailAccountRepository;
        protected readonly IRepository<MessageTemplate> _messageTemplateRepository;
        protected readonly IRepository<Store> _storeRepository;
        protected readonly IRepository<Picture> _pictureRepository;
        protected readonly IRepository<Product> _productRepository;
        protected readonly IRepository<ProductAttribute> _productAttributeRepository;
        protected readonly IRepository<ProductTag> _productTagRepository;
        protected readonly IRepository<ProductProductTagMapping> _productProductTagMappingRepository;
        protected readonly IRepository<ProductTemplate> _productTemplateRepository;
        protected readonly IRepository<Category> _categoryRepository;
        protected readonly IRepository<CategoryTemplate> _categoryTemplateRepository;
        protected readonly IRepository<TaxCategory> _taxCategoryRepository;
        protected readonly IRepository<UrlRecord> _urlRecordRepository;
        protected readonly IOrderWorkflowService _orderWorkflowService;
        protected readonly IProductAttributeService _productAttributeService;
        protected readonly INopDataProvider _dataProvider;
        protected readonly IPermissionService _permissionService;
        protected readonly IRepository<PermissionRecord> _permissionRecordRepository;
        protected readonly ICustomerService _customerService;
        protected readonly IStaticCacheManager _cacheManager;
        protected readonly IProductTypeExtensionsService _productTypeExtensionsService;
        protected readonly IScheduleTaskService _scheduleTaskService;

        CoreSystemHelper _coreSystemHelper = new CoreSystemHelper();

        private const string PaymentNotificationTaskType =
            "Nop.Plugin.Apollo.OrderWorkflow.Tasks.PaymentNotificationTask, Nop.Plugin.Apollo.OrderWorkflow";

        private const string PaymentNotificationTemplateName = "OrderPlaced.PaymentNotification";

        #endregion

        #region Ctor
        public OrderWorkflowInstallService(ILocalizationService localizationService,
            ISettingService settingService,
            INopFileProvider fileProvider,
            IStoreContext storeContext,
            IRepository<EmailAccount> emailAccountRepository,
            IRepository<MessageTemplate> messageTemplateRepository,
            IRepository<Store> storeRepository,
            IRepository<Picture> pictureRepository,
            IRepository<Product> productRepository,
            IRepository<ProductAttribute> productAttributeRepository,
            IRepository<ProductTag> productTagRepository,
            IRepository<ProductProductTagMapping> productProductTagMappingRepository,
            IRepository<ProductTemplate> productTemplateRepository,
            IRepository<Category> categoryRepository,
            IRepository<CategoryTemplate> categoryTemplateRepository,
            IRepository<TaxCategory> taxCategoryRepository,
            IRepository<UrlRecord> urlRecordRepository,
            IOrderWorkflowService orderWorkflowService,
            IProductAttributeService productAttributeService,
            INopDataProvider dataProvider,
            IPermissionService permissionService,
            IRepository<PermissionRecord> permissionRecordRepository,
            ICustomerService customerService,
            IStaticCacheManager cacheManager,
            IProductTypeExtensionsService productTypeExtensionsService,
            IScheduleTaskService scheduleTaskService)
        {
            _localizationService = localizationService;
            _settingService = settingService;
            _fileProvider = fileProvider;
            _emailAccountRepository = emailAccountRepository;
            _messageTemplateRepository = messageTemplateRepository;
            _storeContext = storeContext;
            _storeRepository = storeRepository;
            _pictureRepository = pictureRepository;
            _productRepository = productRepository;
            _productAttributeRepository = productAttributeRepository;
            _productTagRepository = productTagRepository;
            _productProductTagMappingRepository = productProductTagMappingRepository;
            _productTemplateRepository = productTemplateRepository;
            _categoryRepository = categoryRepository;
            _categoryTemplateRepository = categoryTemplateRepository;
            _taxCategoryRepository = taxCategoryRepository;
            _urlRecordRepository = urlRecordRepository;
            _orderWorkflowService = orderWorkflowService;
            _productAttributeService = productAttributeService;
            _dataProvider = dataProvider;
            _permissionService = permissionService;
            _permissionRecordRepository = permissionRecordRepository;
            _customerService = customerService;
            _cacheManager = cacheManager;
            _productTypeExtensionsService = productTypeExtensionsService;
            _scheduleTaskService = scheduleTaskService;
        }

        #endregion

        #region Utility

        protected virtual string GetSamplesPath()
        {
            string filePath = _fileProvider.MapPath("~/Plugins/SSI.Apollo.OrderWorkflow/Content/Images/");
            return filePath;
        }

        static DateTime GetNextWeekday(DayOfWeek day)
        {
            DateTime result = DateTime.Now.AddDays(1);
            while (result.DayOfWeek != day)
                result = result.AddDays(1);
            return result;
        }

        protected virtual string ValidateSeName<T>(T entity, string name) where T : BaseEntity
        {
            //simplified and very fast (no DB calls) version of "ValidateSeName" method of UrlRecordService
            //we know that there's no same names of entities in sample data

            if (entity == null)
                throw new ArgumentNullException(nameof(entity));

            //validation
            var okChars = "abcdefghijklmnopqrstuvwxyz1234567890 _-";
            name = name.Trim().ToLowerInvariant();

            var sb = new StringBuilder();
            foreach (var c in name.ToCharArray())
            {
                var c2 = c.ToString();
                if (okChars.Contains(c2))
                {
                    sb.Append(c2);
                }
            }

            name = sb.ToString();
            name = name.Replace(" ", "-");
            while (name.Contains("--"))
                name = name.Replace("--", "-");
            while (name.Contains("__"))
                name = name.Replace("__", "_");

            //max length
            name = CommonHelper.EnsureMaximumLength(name, NopSeoDefaults.SearchEngineNameLength);

            return name;
        }

        private async Task AddProductTag(Product product, string tag)
        {
            var productTag = _productTagRepository.Table.FirstOrDefault(pt => pt.Name == tag);

            if (productTag is null)
            {
                productTag = new ProductTag
                {
                    Name = tag
                };
                await _productTagRepository.InsertAsync(productTag);

                //search engine name
                await _urlRecordRepository.InsertAsync(new UrlRecord
                {
                    EntityId = productTag.Id,
                    EntityName = nameof(ProductTag),
                    LanguageId = 0,
                    IsActive = true,
                    Slug = ValidateSeName(productTag, productTag.Name)
                });
            }

            await _productProductTagMappingRepository.InsertAsync(new ProductProductTagMapping { ProductTagId = productTag.Id, ProductId = product.Id });
        }

        private async Task DeleteProductTag(string tag)
        {
            var productTag = _productTagRepository.Table.FirstOrDefault(pt => pt.Name == tag);
            if (productTag != null)
            {
                var urlRecord = _urlRecordRepository.Table.FirstOrDefault(u => u.Slug == ValidateSeName(productTag, productTag.Name));
                if (urlRecord != null)
                    await _urlRecordRepository.DeleteAsync(urlRecord);

                await _productTagRepository.DeleteAsync(productTag);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="product"></param>
        /// <param name="fileName"></param>
        /// <param name="displayOrder"></param>
        /// <returns>Identifier of inserted picture</returns>
        protected virtual async Task<int> InsertProductPictureAsync(Product product, string fileName, int displayOrder = 1)
        {
            var pictureService = EngineContext.Current.Resolve<IPictureService>();
            var sampleImagesPath = GetSamplesPath();

            var pic = await pictureService.InsertPictureAsync(await _fileProvider.ReadAllBytesAsync(_fileProvider.Combine(sampleImagesPath, fileName)), MimeTypes.ImageJpeg, await pictureService.GetPictureSeNameAsync(product.Name));

            InsertInstallationData(
                new ProductPicture
                {
                    ProductId = product.Id,
                    PictureId = pic.Id,
                    DisplayOrder = displayOrder
                });

            return pic.Id;
        }

        public virtual async Task InstallPermissionsAsync(bool install)
        {

            if (install)
            {
                var permissions = new List<PermissionRecord>();

                PermissionRecord operateShipping = _coreSystemHelper.GetAccessPermission(CoreSystemHelper.AccessMode.Operate);
                var permissionRecord = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == operateShipping.Name);
                if (permissionRecord == null || permissionRecord.Count() == 0)
                {
                    await _permissionRecordRepository.InsertAsync(operateShipping);
                    permissions.Add(operateShipping);
                }

                PermissionRecord manageShipping = _coreSystemHelper.GetAccessPermission(CoreSystemHelper.AccessMode.Manage);
                permissionRecord = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == manageShipping.Name);
                if (permissionRecord == null || permissionRecord.Count() == 0)
                {
                    await _permissionRecordRepository.InsertAsync(manageShipping);
                    permissions.Add(manageShipping);
                }

                var customerRole = (await _customerService.GetAllCustomerRolesAsync()).Where(cr => cr.Name == "Administrators").FirstOrDefault();
                if (customerRole != null)
                {
                    foreach (var permission in permissions)
                    {
                        var mapping = await _permissionService.GetMappingByPermissionRecordIdAsync(permission.Id);
                        if (mapping != null && mapping.Count() == 0)
                        {
                            var prcrm = new PermissionRecordCustomerRoleMapping { CustomerRoleId = customerRole.Id, PermissionRecordId = permission.Id };
                            await _permissionService.InsertPermissionRecordCustomerRoleMappingAsync(prcrm);
                        }
                    }

                    await _cacheManager.ClearAsync();
                }
            }
            else
            {
                PermissionRecord manageShipping = _coreSystemHelper.GetAccessPermission(CoreSystemHelper.AccessMode.Manage);
                var permissionRecords = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == manageShipping.Name);
                foreach (var record in permissionRecords)
                    await _permissionRecordRepository.DeleteAsync(record);

                PermissionRecord operateShipping = _coreSystemHelper.GetAccessPermission(CoreSystemHelper.AccessMode.Operate);
                permissionRecords = (await _permissionService.GetAllPermissionRecordsAsync()).Where(x => x.Name == operateShipping.Name);
                foreach (var record in permissionRecords)
                    await _permissionRecordRepository.DeleteAsync(record);
            }
        }

        public virtual async Task InstallLocalisationAsync(bool install)
        {

            var resourcesList = new Dictionary<string, string>
            {
                ["Plugin.Apollo.OrderWorkflow.Sales"] = "Order Sales",
                ["Plugin.Apollo.OrderWorkflow.Process"] = "Process Order",
                ["Plugin.Apollo.OrderWorkflow.Delivery"] = "Order Delivery",

                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.Name"] = "Name",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.AttributeDescription"] = "Product Details",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.CustomerEmail"] = "Customer",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.OrderId"] = "Order",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.PaymentStatus"] = "Status",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.PaymentDate"] = "Payment Date",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.Price"] = "Price",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.Quantity"] = "Quantity",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.TotalPrice"] = "Total",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.PaymentMethod"] = "Payment Method",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.ShippingMethod"] = "Shipping Method",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.fields.Action"] = "Edit",

                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport"] = "PDF Report",
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport.All"] = "PDF Report All",
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Selected"] = "PDF Report Selected",
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport.NoOrders"] = "No Orders Found",
                
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport"] = "Orders Report",
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Category"] = "Category",
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Customer"] = "Customer",
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport.OrderDetails"] = "Order Details",
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport.PaidDate"] = "Paid Date",
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Order"] = "Order",
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Payment"] = "Payment",
                ["Plugin.Apollo.OrderWorkflow.Admin.PdfReport.Method"] = "Method",

                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.SearchProductName"] = "Search Product Name",
                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.FromDate"] = "Order Created Start Date",
                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.FromDate.Hint"] = "Select Start Date of Search",
                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.ToDate"] = "Order Created End Date",
                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.ToDate.Hint"] = "Select the End Date of Search",
                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.IsPaid"] = "Order Not Paid",
                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.IsPaid.Hint"] = "Select to display Orders Not Paid",
                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.OrderbyName"] = "Order by Name",
                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.OrderbyName.Hint"] = "Select Order by Name",
                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.PaymentMethod"] = "Payment Method",
                ["Plugin.Apollo.OrderWorkflow.Sales.Fields.PaymentMethod.Hint"] = "Select Payment Method",

                ["Plugin.Apollo.OrderWorkflow.Fields.GroupProductId"] = "Order Product",
                ["Plugin.Apollo.OrderWorkflow.Fields.GroupProductId.Hint"] = "Select the Group Product for the search",
                ["Plugin.Apollo.OrderWorkflow.Fields.AssociatedProductId"] = "Selected Product",
                ["Plugin.Apollo.OrderWorkflow.Fields.AssociatedProductId.Hint"] = "Select Product for the search",

                ["Plugin.Apollo.OrderWorkflow.Admin.SelectGroupProduct"] = "Please select the product",
                ["Plugin.Apollo.OrderWorkflow.Admin.SelectAssociatedProduct"] = "Please select the product",

                ["Plugin.Apollo.OrderWorkflow.Fields.AppointmentAvailabilityStartDate"] = "Start Time",
                ["Plugin.Apollo.OrderWorkflow.Fields.AppointmentAvailabilityEndDate"] = "End Time",
                ["Plugin.Apollo.OrderWorkflow.Fields.AppointmentSlotDuration"] = "Duration",
                ["Plugin.Apollo.OrderWorkflow.Fields.Quantity"] = "Quantity",
                ["Plugin.Apollo.OrderWorkflow.Fields.ProductName"] = "Product Name",
                ["Plugin.Apollo.OrderWorkflow.ProductTypeExtensionSettings.Fields.ProductId"] = "Product Name",
                ["Plugin.Apollo.OrderWorkflow.ProductTypeExtensionSettings.Fields.ProductTypeId"] = "Product Type",

                ["Plugin.Apollo.OrderWorkflow.ProductTypeExtensionSettings.SelectProduct"] = "Select the Product",
                ["Plugin.Apollo.OrderWorkflow.ProductTypeExtensionSettings.SelectProductType"] = "Select the Product Type",
                ["Plugin.Apollo.OrderWorkflow.ProductTypeExtensionSettings.SelectRecordType"] = "Select the Record Type",
                ["Plugin.Apollo.OrderWorkflow.ProductTypeExtensionSettings.Note"] = "Product Configuration Settings define the Product Type for a Product",
                ["Plugin.Apollo.OrderWorkflow.ProductTypeExtensionSettings.AddNew"] = "Add New Product Type Settings",
                ["Plugin.Apollo.OrderWorkflow.ProductTypeExtensionSettings.Edit"] = "Edit Product Type Settings",
                ["Plugin.Apollo.OrderWorkflow.Fields.ProductTypeId"] = "Select Apollo Product Type",
                ["Plugin.Apollo.OrderWorkflow.Fields.RecordTypeId"] = "Select Apollo Record Type",
                ["Plugin.Apollo.OrderWorkflow.Fields.ProductId"] = "Select Apollo Product",

                ["Plugin.Apollo.OrderWorkflow.Sales.SetOrdersAsPaid"] = "Set All Orders as Paid",
                ["Plugin.Apollo.OrderWorkflow.Sales.SetOrdersAsApproved"] = "Set All Orders as Approved",
                ["Plugin.Apollo.OrderWorkflow.Process.ReturnOrdersToCheck"] = "Return Orders to Check",
                ["Plugin.Apollo.OrderWorkflow.Process.SetOrdersAsProcessed"] = "Set Orders as Processed",
                ["Plugin.Apollo.OrderWorkflow.Delivery.ReturnOrdersToProcess"] = "Return Orders to Process",
                ["Plugin.Apollo.OrderWorkflow.Delivery.SetOrdersInTransit"] = "Set Orders in Transit",

                ["Plugin.Apollo.OrderWorkflow.Sales.AddShipment"] = "Add",
                ["Plugin.Apollo.OrderWorkflow.Delivery.Order"] = "Order",
                ["Plugin.Apollo.OrderWorkflow.Delivery.Shipment"] = "Shipment",
                ["Plugin.Apollo.OrderWorkflow.Sales.Values.Fields.Warehouse"] = "Warehouse",

                ["Plugin.Apollo.OrderWorkflow.Sales.NoOrderItemsToShip"] = "There are no order items that can be shipped",
                ["Plugin.Apollo.OrderWorkflow.Sales.NoWarehousesAvailable"] = "There are no warehouses availale for the order product items",
                ["Plugin.Apollo.OrderWorkflow.Sales.ShipmentAdded"] = "An automatic shipment was added",

            };

            if (install)
            {
                //add or update locales

                await _localizationService.AddOrUpdateLocaleResourceAsync(resourcesList);

            }
            else
            {
                foreach (var item in resourcesList)
                    await _localizationService.DeleteLocaleResourceAsync(item.Key);
            }
        }

        protected virtual T InsertInstallationData<T>(T entity) where T : BaseEntity
        {
            return _dataProvider.InsertEntity(entity);
        }

        protected virtual void InsertInstallationData<T>(params T[] entities) where T : BaseEntity
        {
            foreach (var entity in entities)
            {
                InsertInstallationData(entity);
            }
        }

        #endregion

        #region Methods

        public async Task InstallOrderWorkflowProducts(bool install)
        {

            var eaGeneral = _emailAccountRepository.Table.FirstOrDefault();
            if (eaGeneral == null)
                throw new Exception("Default email account cannot be loaded");

            var messageTemplates = new List<MessageTemplate>
            {
                new MessageTemplate
                {
                    Name = "OrderApproved.CustomerNotification.OrderWorkflow",
                    Subject = "%Store.Name%. Your Prescription Order has been approved for Payment",
                    Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Thanks for buying from <a href=\"%Store.URL%\">%Store.Name%</a>. Below is the summary of the order.{Environment.NewLine}Your order has ben approved for payment - To make payment click this link <a href=\"%Store.URL%plugins/multisafepay/deferredpayment/%Order.OrderNumber%\">Make Payment</a>{ Environment.NewLine }<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                    IsActive = true,
                    EmailAccountId = eaGeneral.Id
                },
                new MessageTemplate
                {
                    Name = "OrderFinalised.CustomerNotification.OrderWorkflow",
                    Subject = "%Store.Name%. Your order completed",
                    Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Your order has been completed. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                    IsActive = true,
                    EmailAccountId = eaGeneral.Id
                },
            };

            if (install)
                await _messageTemplateRepository.InsertAsync(messageTemplates);
            else
            {
                var template = _messageTemplateRepository.Table.FirstOrDefault(pt => pt.Name == "OrderApproved.CustomerNotification.OrderWorkflow");
                if (template != null)
                    await _messageTemplateRepository.DeleteAsync(template);
                template = _messageTemplateRepository.Table.FirstOrDefault(pt => pt.Name == "OrderFinalised.CustomerNotification.OrderWorkflow");
                if (template != null)
                    await _messageTemplateRepository.DeleteAsync(template);
            }

            var taxCategories = new List<TaxCategory>
            {
                new TaxCategory
                {
                    Name = "Order Workflow",
                    DisplayOrder = 100
                }
            };

            if (install)
                await _taxCategoryRepository.InsertAsync(taxCategories);
            else
            {
                foreach (var taxCategory in taxCategories)
                {
                    var tCategory = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == taxCategory.Name);
                    if (tCategory != null)
                        await _taxCategoryRepository.DeleteAsync(tCategory);
                }
            }

            var productAttributes = new List<ProductAttribute>
            {
                new ProductAttribute
                {
                    Name = "Document Link"
                }
            };

            if (install)
            {
                foreach (var productAttribute in productAttributes)
                {
                    var pAttributes = _productAttributeRepository.Table.FirstOrDefault(pa => pa.Name == productAttribute.Name);
                    if (pAttributes == null)
                        await _productAttributeRepository.InsertAsync(productAttribute);
                }

                // Install sample data for All Stores
                var orderWorkflowSettings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>();

            }
            else
            {
                // Uninstall sample data for All Stores
                var orderWorkflowSettings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>();

                if (!string.IsNullOrEmpty(orderWorkflowSettings.ProductAttributeIds))
                {
                    string doNotDisplay = string.Empty;
                    var pAttribute = _productAttributeRepository.Table.FirstOrDefault(pa => pa.Name == "Order Workflow");
                    if (pAttribute != null)
                    {
                        doNotDisplay = pAttribute.Id.ToString();
                        orderWorkflowSettings.ProductAttributeIds = orderWorkflowSettings.ProductAttributeIds.Replace(doNotDisplay + ",", "");
                        orderWorkflowSettings.ProductAttributeIds = orderWorkflowSettings.ProductAttributeIds.Replace(doNotDisplay, "");
                    }

                    int length = orderWorkflowSettings.ProductAttributeIds.Length;
                    if (orderWorkflowSettings.ProductAttributeIds.Length > 0)
                    {
                        if (length == 1 && orderWorkflowSettings.ProductAttributeIds[0] == ',')
                            orderWorkflowSettings.ProductAttributeIds = string.Empty;
                        else if (length > 1)
                        {
                            if (orderWorkflowSettings.ProductAttributeIds[0] == ',')
                                orderWorkflowSettings.ProductAttributeIds = orderWorkflowSettings.ProductAttributeIds.Substring(1, length - 1);
                            else if (orderWorkflowSettings.ProductAttributeIds[length - 1] == ',')
                                orderWorkflowSettings.ProductAttributeIds = orderWorkflowSettings.ProductAttributeIds.Substring(0, length - 1);
                        }
                    }

                await _settingService.SaveSettingAsync(orderWorkflowSettings, x => x.ProductAttributeIds);

                }

                foreach (var productAttribute in productAttributes)
                {
                    var pAttributes = _productAttributeRepository.Table.FirstOrDefault(pa => pa.Name == productAttribute.Name);
                    if (pAttributes != null)
                        await _productAttributeRepository.DeleteAsync(pAttributes);
                }

            }

            //pictures
            var pictureService = EngineContext.Current.Resolve<IPictureService>();
            var sampleImagesPath = GetSamplesPath();

            var categoryTemplateInGridAndLines = _categoryTemplateRepository
                .Table.FirstOrDefault(pt => pt.Name == "Products in Grid or Lines");
            if (categoryTemplateInGridAndLines == null)
                throw new Exception("Category template cannot be loaded");

            //categories
            var allCategories = new List<Category>();

            if (install)
            {
                var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Order Workflow");
                if (category == null)
                {
                    category = new Category
                    {
                        Name = "Order Workflow",
                        CategoryTemplateId = categoryTemplateInGridAndLines.Id,
                        AllowCustomersToSelectPageSize = false,
                        PageSize = 6,
                        PictureId = (await pictureService.InsertPictureAsync(await _fileProvider.ReadAllBytesAsync(sampleImagesPath + "category_orderworkflow.jpeg"),
                                    MimeTypes.ImageJpeg, (await pictureService.GetPictureSeNameAsync("Order Workflow")))).Id,
                        Published = true,
                        DisplayOrder = 1,
                        CreatedOnUtc = DateTime.UtcNow,
                        UpdatedOnUtc = DateTime.UtcNow
                    };

                    await _categoryRepository.InsertAsync(category);

                    category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Order Workflow");

                    allCategories.Add(category);

                    await _urlRecordRepository.InsertAsync(new UrlRecord
                    {
                        EntityId = category.Id,
                        EntityName = typeof(Category).Name,
                        LanguageId = 0,
                        IsActive = true,
                        Slug = ValidateSeName(category, category.Name)
                    });
                }
            }
            else
            {
                var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Order Workflow");
                if (category != null)
                {
                    string name = await pictureService.GetPictureSeNameAsync(category.Name);
                    var picture = _pictureRepository.Table.FirstOrDefault(p => p.SeoFilename == name);
                    if (picture != null)
                        await _pictureRepository.DeleteAsync(picture);

                    var urlRecord = _urlRecordRepository.Table.FirstOrDefault(u => u.Slug == ValidateSeName(category, category.Name));
                    if (urlRecord != null)
                        await _urlRecordRepository.DeleteAsync(urlRecord);

                    await _dataProvider.DeleteEntityAsync(category);
                }
            }

            //default store
            var defaultStore = _storeRepository.Table.FirstOrDefault();
            if (defaultStore == null)
                throw new Exception("No default store could be loaded");

            //products
            var allProducts = new List<Product>();

            //related products
            var relatedProducts = new List<RelatedProduct>();

            //Install Order Workflow Products
            await InstallOrderWorkflows(install, allProducts, sampleImagesPath, pictureService, relatedProducts);

            //search engine names
            foreach (var product in allProducts)
            {
                if (install)
                {
                    await _urlRecordRepository.InsertAsync(new UrlRecord
                    {
                        EntityId = product.Id,
                        EntityName = typeof(Product).Name,
                        LanguageId = 0,
                        IsActive = true,
                        Slug = ValidateSeName(product, product.Name)
                    });

                    var pte = new ProductTypeExtension();
                    pte.ProductId = product.Id;
                    pte.ProductTypeId = CoreSystemHelper.SystemMode.OrderWorkflow;
                    pte.RecordTypeId = CoreSystemHelper.RecordType.Configuration;
                    pte.AvailabilityEndDate = DateTime.Now;
                    pte.AvailabilityStartDate = DateTime.Now;

                    await _productTypeExtensionsService.InsertProductTypeExtension(pte);

                }
                else
                {
                    var urlRecord = _urlRecordRepository.Table.FirstOrDefault(u => u.Slug == ValidateSeName(product, product.Name));
                    if (urlRecord != null)
                        await _urlRecordRepository.DeleteAsync(urlRecord);

                    var pte = _productTypeExtensionsService.GetProductTypeExtensionByProductId(product.Id, CoreSystemHelper.RecordType.Configuration);
                    if (pte != null)
                        await _productTypeExtensionsService.DeleteProductTypeExtension(pte);
                }
            }
        }

        protected virtual async Task InstallOrderWorkflows(bool install, List<Product> allProducts, string sampleImagesPath,
            IPictureService pictureService, List<RelatedProduct> relatedProducts)
        {
            if (install)
            {
                var productTemplateGroupedProduct = _productTemplateRepository.Table.FirstOrDefault(pt => pt.Name == "Grouped product (with variants)");
                if (productTemplateGroupedProduct == null)
                    throw new Exception("Grouped product template could not be loaded");

                var productBookingType = new Product
                {
                    ProductType = ProductType.GroupedProduct,
                    VisibleIndividually = true,
                    Name = "Order Workflow Product",
                    Sku = "OW-1",
                    ShortDescription = "Order Workflow Products",
                    FullDescription = "<p>Order Workflow</p>",
                    ProductTemplateId = productTemplateGroupedProduct.Id,
                    AllowCustomerReviews = false,
                    Price = 0M,
                    OldPrice = 0M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 0,
                    Length = 0,
                    Width = 0,
                    Height = 0,
                    TaxCategoryId = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == "Order Workflow").Id,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumOrderQuantity,
                    Published = true,
                    DisplayOrder = 1,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                };

                await _productRepository.InsertAsync(productBookingType);

                InsertInstallationData(new ProductCategory
                {
                    ProductId = productBookingType.Id,
                    CategoryId = _categoryRepository.Table.Single(c => c.Name == "Order Workflow").Id,
                    DisplayOrder = 1
                });

                allProducts.Add(productBookingType);

                await InsertProductPictureAsync(productBookingType, sampleImagesPath + "product_orderworkflow.jpg");

                await AddProductTag(productBookingType, "orderworkflow");

                var productTemplateSimpleProduct = _productTemplateRepository.Table.FirstOrDefault(pt => pt.Name == "Simple product");
                if (productTemplateSimpleProduct == null)
                    throw new Exception("Grouped product template could not be loaded");

                var productOrderWorkflowType_1 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = true,
                    ParentGroupedProductId = productBookingType.Id,
                    Name = "Prescription Product",
                    Sku = "OW-PP-1",
                    ShortDescription = "Prescription Product",
                    FullDescription = "<p>Order Workflow Prescription Product</p>",
                    ProductTemplateId = productTemplateSimpleProduct.Id,
                    AllowCustomerReviews = false,
                    Price = 20M,
                    OldPrice = 20M,
                    IsShipEnabled = true,
                    IsFreeShipping = false,
                    Weight = 0,
                    Length = 0,
                    Width = 0,
                    Height = 0,
                    TaxCategoryId = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == "Order Workflow").Id,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 8,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumOrderQuantity,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 1,
                };

                await _productRepository.InsertAsync(productOrderWorkflowType_1);

                allProducts.Add(productOrderWorkflowType_1);

                await InsertProductPictureAsync(productOrderWorkflowType_1, sampleImagesPath + "product_prescriptionproduct.jpg");

            }
            else
            {
                await DeleteProductTag("Order Workflow");

                var product = _productRepository.Table.FirstOrDefault(p => p.Name == "Order Workflow Product");
                if (product != null)
                {
                    string name = await pictureService.GetPictureSeNameAsync(product.Name);
                    var picture = _pictureRepository.Table.FirstOrDefault(p => p.SeoFilename == name);
                    if (picture != null)
                        await _pictureRepository.DeleteAsync(picture);

                    await _productRepository.DeleteAsync(product);
                }

                product = _productRepository.Table.FirstOrDefault(p => p.Name == "Prescription Product");
                if (product != null)
                {
                    string name = await pictureService.GetPictureSeNameAsync(product.Name);
                    var picture = _pictureRepository.Table.FirstOrDefault(p => p.SeoFilename == name);
                    if (picture != null)
                        await _pictureRepository.DeleteAsync(picture);

                    await _productRepository.DeleteAsync(product);
                }
            }
        }

        #endregion

        #region Payment notification

        /// <summary>
        /// Ensures payment reminder schedule task, message template, and default day settings exist.
        /// </summary>
        public virtual async Task EnsurePaymentNotificationArtifactsAsync()
        {
            var settings = await _settingService.LoadSettingAsync<OrderWorkflowSettings>();

            if (!await _settingService.SettingExistsAsync(settings, x => x.DaysUntilFirstPaymentReminder, 0))
            {
                settings.DaysUntilFirstPaymentReminder = 4;
                await _settingService.SaveSettingAsync(settings, x => x.DaysUntilFirstPaymentReminder);
            }

            if (!await _settingService.SettingExistsAsync(settings, x => x.DaysBetweenPaymentReminders, 0))
            {
                settings.DaysBetweenPaymentReminders = 3;
                await _settingService.SaveSettingAsync(settings, x => x.DaysBetweenPaymentReminders);
            }

            var existingTask = await _scheduleTaskService.GetTaskByTypeAsync(PaymentNotificationTaskType);
            if (existingTask == null)
            {
                await _scheduleTaskService.InsertTaskAsync(new ScheduleTask
                {
                    Enabled = true,
                    Name = "Apollo OrderWorkFlow - Payment Notification",
                    Seconds = 3600,
                    StopOnError = false,
                    Type = PaymentNotificationTaskType
                });
            }
            else if (existingTask.Seconds != 3600)
            {
                existingTask.Seconds = 3600;
                await _scheduleTaskService.UpdateTaskAsync(existingTask);
            }

            var existingTemplate = _messageTemplateRepository.Table
                .FirstOrDefault(mt => mt.Name == PaymentNotificationTemplateName);
            if (existingTemplate == null)
            {
                var eaGeneral = _emailAccountRepository.Table.FirstOrDefault();
                if (eaGeneral != null)
                {
                    await _messageTemplateRepository.InsertAsync(new MessageTemplate
                    {
                        Name = PaymentNotificationTemplateName,
                        Subject = "%Store.Name%. Payment reminder for order %Order.OrderNumber%",
                        Body = "<p>Hello %Order.CustomerFullName%,</p>"
                            + "<p>This is a reminder that payment is still outstanding for order %Order.OrderNumber%.</p>"
                            + "<p>Order details: <a href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a></p>"
                            + "<p>To pay, use <a href=\"%Order.MakePaymentURL%\">Make payment</a>.</p>"
                            + "<p>%Order.Product(s)%</p>",
                        IsActive = true,
                        EmailAccountId = eaGeneral.Id
                    });
                }
            }
        }

        #endregion

    }
}
