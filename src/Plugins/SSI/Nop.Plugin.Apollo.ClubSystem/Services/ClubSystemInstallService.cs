using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Media;
using Nop.Core.Domain.Messages;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Seo;
using Nop.Core.Domain.Stores;
using Nop.Core.Domain.Tax;
using Nop.Core.Infrastructure;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Media;
using Nop.Services.ScheduleTasks;
using Nop.Services.Security;
using Nop.Services.Seo;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Plugin.Apollo.ClubSystem.Settings;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Services.Stores;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class ClubSystemInstallService : ApolloInstallService, IClubSystemInstallService
{

    int _maximumNumberOfNights = 28;

    private const string APOLLO_TASK_TYPE = "Nop.Plugin.Apollo.Core.Tasks.ApolloTask, Nop.Plugin.Apollo.Core";

    #region Fields

    CoreSystemHelper _systemHelper = new CoreSystemHelper();

    protected readonly IProductAvailabilityService _productAvailabilityService;
    protected readonly ApolloClubSystemSettings _apolloClubSystemSettings;
    protected readonly IStoreMappingService _storeMappingService;

    #endregion

    #region Ctor
    public ClubSystemInstallService(ILocalizationService localizationService,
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
        IProductAttributeService productAttributeService,
        INopDataProvider dataProvider,
        IProductTypeExtensionsService productTypeExtensionsService,
        ICustomerService customerService,
        IStaticCacheManager cacheManager,
        IPermissionService permissionService,
        IRepository<PermissionRecord> permissionRecordRepository,
        IScheduleTaskService scheduleTaskService,
        IUrlRecordService urlRecordService,
        IApolloCoreService apolloCoreService,
        IProductAvailabilityService productAvailabilityService,
        ApolloCoreSettings apolloCoreSettings,
        ApolloClubSystemSettings apolloClubSystemSettings,
        IStoreMappingService storeMappingService) : base (localizationService,
            settingService,
            fileProvider,
            storeContext,
            emailAccountRepository,
            messageTemplateRepository,
            storeRepository,
            pictureRepository,
            productRepository,
            productAttributeRepository,
            productTagRepository,
            productProductTagMappingRepository,
            productTemplateRepository,
            categoryRepository,
            categoryTemplateRepository,
            taxCategoryRepository,
            urlRecordRepository,
            productAttributeService,
            dataProvider,
            productTypeExtensionsService,
            customerService,
            cacheManager,
            permissionService,
            permissionRecordRepository,
            scheduleTaskService,
            urlRecordService,
            apolloCoreService,
            apolloCoreSettings)
    {
        _productAvailabilityService = productAvailabilityService;
        _apolloClubSystemSettings = apolloClubSystemSettings;
        _storeMappingService = storeMappingService;
    }

    #endregion

    #region Utilities

    protected new async Task DeleteProductAsync(Product product)
    {
        await _productAvailabilityService.DeleteAllProductAvailabilityByProductIdAsync(product.Id);
        await base.DeleteProductAsync(product);
    }

    protected virtual string GetSamplesPath()
    {
        string filePath = _fileProvider.MapPath("~/Plugins/SSI.Apollo.ClubSystem/Content/Images/");
        return filePath;
    }

    #endregion

    #region Methods

    public async Task InstallLocalisationAsync(bool install)
    {
        var resourcesList = new Dictionary<string, string>
        {

        };

        if (install)
        {
            //add or update locales

            await _localizationService.AddOrUpdateLocaleResourceAsync(resourcesList);

        }
        else
        {
            foreach(var item in resourcesList)
                await _localizationService.DeleteLocaleResourceAsync(item.Key);
        }
    }

    public async Task InstallCommonAsync(bool install)
    {

        var productAttributes = new List<ProductAttribute>
        {
            // Group Products

            new ProductAttribute
            {
                Name = "Staff Club Attribute"   // Rename to use
            },
            new ProductAttribute
            {
                Name = FamilyRegistrationDefaults.FamilyBookingAttributeName
            },
        };

        if (install)
        {
            foreach (var productAttribute in productAttributes)
            {
                var pAttributes = _productAttributeRepository.Table.FirstOrDefault(pa => pa.Name == productAttribute.Name);
                if (pAttributes == null)
                    await _productAttributeRepository.InsertAsync(productAttribute);
            }
        }
        else
        {
            foreach (var productAttribute in productAttributes)
            {
                var pAttributes = _productAttributeRepository.Table.FirstOrDefault(pa => pa.Name == productAttribute.Name);
                if (pAttributes != null)
                    await _productAttributeRepository.DeleteAsync(pAttributes);
            }
        }
    }

    #endregion

    #region Product Methods

    public async Task InstallProductsAsync(bool install)
    {
        //default store
        var defaultStore = _storeRepository.Table.FirstOrDefault();
        if (defaultStore == null)
            throw new Exception("No default store could be loaded");

        //products
        var allProducts = new List<Product>();

        //related products
        var relatedProducts = new List<RelatedProduct>();

        //pictures
        var pictureService = EngineContext.Current.Resolve<IPictureService>();
        var sampleImagesPath = GetSamplesPath();

        var productTemplates = new List<ProductTemplate>
        {
            new ProductTemplate
            {
                Name = "Template",
                ViewPath = "ProductTemplate.ClubSystem",
                DisplayOrder = 200,
                IgnoredProductTypes = ""
            }
        };

        if (install)
        {
            await _productTemplateRepository.InsertAsync(productTemplates);

            if (!_productTemplateRepository.Table.Any(pt => pt.ViewPath == "ProductTemplate.VariantsInGridOrMultiTicket"))
            {
                await _productTemplateRepository.InsertAsync(new ProductTemplate
                {
                    Name = "Variants in Grid Or MultiTicket",
                    ViewPath = "ProductTemplate.VariantsInGridOrMultiTicket",
                    DisplayOrder = 1,
                    //only offered for grouped products, mirroring the nopCommerce "Grouped product" template
                    IgnoredProductTypes = ((int)ProductType.SimpleProduct).ToString()
                });
            }

            if (!_productTemplateRepository.Table.Any(pt => pt.ViewPath == FamilyRegistrationDefaults.FamilyEventViewPath))
            {
                await _productTemplateRepository.InsertAsync(new ProductTemplate
                {
                    Name = FamilyRegistrationDefaults.FamilyEventTemplateName,
                    ViewPath = FamilyRegistrationDefaults.FamilyEventViewPath,
                    DisplayOrder = 50,
                    IgnoredProductTypes = ((int)ProductType.GroupedProduct).ToString()
                });
            }
        }
        else
        {
            var template = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.ClubSystem");
            if (template != null)
                await _productTemplateRepository.DeleteAsync(template);
        }

        var eaGeneral = _emailAccountRepository.Table.FirstOrDefault();
        if (eaGeneral == null)
            throw new Exception("Default email account cannot be loaded");

        var messageTemplates = new List<MessageTemplate>
        {
            new MessageTemplate
            {
                Name = "OrderPlaced.CustomerNotification.ClubSystem",
                Subject = "Staff Club Order receipt from %Store.Name%.",
                Body = $"<p>{Environment.NewLine}<a href=\"%Store.URL%\">%Store.Name%</a>{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Hello %Order.CustomerFullName%,{Environment.NewLine}<br />{Environment.NewLine}Thanks for buying from <a href=\"%Store.URL%\">%Store.Name%</a>. Below is the summary of the order.{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Order Number: %Order.OrderNumber%{Environment.NewLine}<br />{Environment.NewLine}Order Details: <a target=\"_blank\" href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a>{Environment.NewLine}<br />{Environment.NewLine}Date Ordered: %Order.CreatedOn%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Billing Address{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingFirstName% %Order.BillingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingCity% %Order.BillingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.BillingStateProvince% %Order.BillingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}%if (%Order.Shippable%) Shipping Address{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingFirstName% %Order.ShippingLastName%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingAddress1%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingCity% %Order.ShippingZipPostalCode%{Environment.NewLine}<br />{Environment.NewLine}%Order.ShippingStateProvince% %Order.ShippingCountry%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine}Shipping Method: %Order.ShippingMethod%{Environment.NewLine}<br />{Environment.NewLine}<br />{Environment.NewLine} endif% %Order.Product(s)%{Environment.NewLine}</p>{Environment.NewLine}",
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            },
        };

        if (install)
        {
            await _messageTemplateRepository.InsertAsync(messageTemplates);
        }
        else
        {
            var template = _messageTemplateRepository.Table.FirstOrDefault(mt => mt.Name == "OrderPlaced.CustomerNotification.ClubSystem");
            if (template != null)
                await _messageTemplateRepository.DeleteAsync(template);
        }

        var categoryTemplateInGridAndLines = _categoryTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "CategoryTemplate.ProductsInGridOrLines");
        if (categoryTemplateInGridAndLines == null)
            throw new Exception("Category template cannot be loaded");

        //categories
        var allCategories = new List<Category>();

        if (install)
        {
            var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Temp");
            if (category == null || category.Deleted)
            {
                if (category == null)
                {
                    category = new Category
                    {
                        Name = "Temp",
                        CategoryTemplateId = categoryTemplateInGridAndLines.Id,
                        AllowCustomersToSelectPageSize = false,
                        PageSize = 6,
                        PictureId = await InsertPictureAsync(sampleImagesPath + "Temp.jpeg", "Staff Club"),
                        Published = true,
                        DisplayOrder = 1,
                        CreatedOnUtc = DateTime.UtcNow,
                        UpdatedOnUtc = DateTime.UtcNow,
                        ShowOnHomepage = true
                    };

                    await _categoryRepository.InsertAsync(category);
                }

                category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Temp");

                if (category != null)
                {
                    if (category.Deleted)
                    {
                        category.Deleted = false;
                        await _categoryRepository.UpdateAsync(category);
                    }

                    allCategories.Add(category);

                    await _urlRecordRepository.InsertAsync(new UrlRecord
                    {
                        EntityId = category.Id,
                        EntityName = typeof(Category).Name,
                        LanguageId = 0,
                        IsActive = true,
                        Slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true)
                    });
                }
            }
        }
        else
        {
            var category = _categoryRepository.Table.FirstOrDefault(c => c.Name == "Temp");
            if (category != null)
            {
                var slug = await _urlRecordService.ValidateSeNameAsync(category, string.Empty, category.Name, true);
                var urlRecord = _urlRecordRepository.Table.FirstOrDefault(u => u.Slug == slug);
                if (urlRecord != null)
                    await _urlRecordRepository.DeleteAsync(urlRecord);

                await _categoryRepository.DeleteAsync(category);
            }
        }

        // Template Product
        await InstallProductsAsync(install, allProducts, sampleImagesPath, pictureService, relatedProducts);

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
                    Slug = await _urlRecordService.ValidateSeNameAsync(product, string.Empty, product.Name, true)
                });


                // Setup Apollo Product Type 

                var pte = new ProductTypeExtension();

                pte.ProductId = product.Id;
                pte.ProductTypeId = CoreSystemHelper.SystemMode.NoAccess;
                pte.RecordTypeId = CoreSystemHelper.RecordType.Configuration;
                pte.AvailabilityEndDate = DateTime.Now;
                pte.AvailabilityStartDate = DateTime.Now;
                await _productTypeExtensionsService.InsertProductTypeExtension(pte);

            }
        }
    }

    protected async Task InstallProductsAsync(bool install, List<Product> allProducts, string sampleImagesPath,
        IPictureService pictureService, List<RelatedProduct> relatedProducts)
    {

        var date = GetNextWeekday(System.DayOfWeek.Monday).Date;

        if (install)
        {

            #region Apollo Temp

            var productTemplateGroupedProduct = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Grouped");
            if (productTemplateGroupedProduct == null)
                throw new Exception("Grouped Product template could not be loaded");

            var productTemplateSimpleProduct = _productTemplateRepository.Table.FirstOrDefault(pt => pt.ViewPath == "ProductTemplate.Simple");
            if (productTemplateSimpleProduct == null)
                throw new Exception("Simple Product template could not be loaded");

            int taxCategory = 0;
            var tc = _taxCategoryRepository.Table.FirstOrDefault(tc => tc.Name == "Temp");
            if (tc != null)
                taxCategory = tc.Id;

            var productApolloTemp = new Product
            {
                ProductType = ProductType.GroupedProduct,
                VisibleIndividually = true,
                Name = "Template - Apollo Temp",
                Sku = "AT-T",
                ShortDescription = "Apollo Group Template",
                FullDescription = "<p>Apollo Group Template - a useful template</p>",
                ProductTemplateId = productTemplateGroupedProduct.Id,
                AllowCustomerReviews = false,
                Price = 0,
                OldPrice = 0,
                IsShipEnabled = false,
                IsFreeShipping = false,
                Weight = 1,
                Length = 1,
                Width = 1,
                Height = 1,
                TaxCategoryId = taxCategory,
                ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                StockQuantity = 1,
                NotifyAdminForQuantityBelow = 1,
                AllowBackInStockSubscriptions = false,
                DisplayStockAvailability = false,
                LowStockActivity = LowStockActivity.DisableBuyButton,
                BackorderMode = BackorderMode.NoBackorders,
                OrderMinimumQuantity = 1,
                OrderMaximumQuantity = 1,
                Published = true,
                CreatedOnUtc = DateTime.UtcNow,
                UpdatedOnUtc = DateTime.UtcNow,
            };

            await _productRepository.InsertAsync(productApolloTemp);

            await InsertProductPictureAsync(productApolloTemp, sampleImagesPath, "temp.jfif");

            var category = _categoryRepository.Table.Where(p => p.Name == "Temp").FirstOrDefault();
            if (category != null && productApolloTemp != null)
            {
                InsertInstallationData(new ProductCategory
                {
                    ProductId = productApolloTemp.Id,
                    CategoryId = category.Id,
                    DisplayOrder = 1
                });
            }

            if (productApolloTemp != null)
            {
                allProducts.Add(productApolloTemp);

                await AddProductTagAsync(productApolloTemp, "template");

                var productApolloTemp_1 = new Product
                {
                    ProductType = ProductType.SimpleProduct,
                    VisibleIndividually = false,
                    ParentGroupedProductId = productApolloTemp.Id,
                    Name = "Template - Apollo Simple",
                    Sku = "AT-T-1",
                    ShortDescription = "Apollo Simple Template",
                    FullDescription = "<p>Apollo Simple Template - a useful template</p>",
                    ProductTemplateId = productTemplateSimpleProduct.Id,
                    AllowCustomerReviews = false,
                    Price = 110M,
                    OldPrice = 140M,
                    IsShipEnabled = false,
                    IsFreeShipping = false,
                    Weight = 1,
                    Length = 1,
                    Width = 1,
                    Height = 1,
                    TaxCategoryId = taxCategory,
                    ManageInventoryMethod = ManageInventoryMethod.DontManageStock,
                    StockQuantity = 1,
                    NotifyAdminForQuantityBelow = 1,
                    AllowBackInStockSubscriptions = false,
                    DisplayStockAvailability = false,
                    LowStockActivity = LowStockActivity.DisableBuyButton,
                    BackorderMode = BackorderMode.NoBackorders,
                    OrderMinimumQuantity = 1,
                    OrderMaximumQuantity = _maximumNumberOfNights,
                    Published = true,
                    CreatedOnUtc = DateTime.UtcNow,
                    UpdatedOnUtc = DateTime.UtcNow,
                    DisplayOrder = 1,
                };

                await _productRepository.InsertAsync(productApolloTemp_1);

                await InsertProductPictureAsync(productApolloTemp_1, sampleImagesPath, "product_apollo.jpeg");

                allProducts.Add(productApolloTemp_1);

                #region ProductAttributes_unit_1

                var productApolloTemp_1_CustomText = InsertInstallationData(new ProductAttributeMapping
                {
                    ProductId = productApolloTemp_1.Id,
                    ProductAttributeId = _productAttributeRepository.Table.Single(x => x.Name == "Custom Text").Id,
                    AttributeControlType = AttributeControlType.TextBox,
                    TextPrompt = "Please enter the Custom Text",
                    DisplayOrder = 1,
                    IsRequired = true
                });

                #endregion

            }

            #endregion

        }
        else
        {
            await DeleteProductTagAsync("hotel");

            var product = _productRepository.Table.Where(p => p.Name == "Unit 1");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            product = _productRepository.Table.Where(p => p.Name == "Template - Apollo Temp");
            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

            foreach (var p in product)
            {
                if (p.Deleted)
                    continue;
                await DeleteProductAsync(p);
            }

        }
    }

    #endregion

    #region Membership sync

    public async Task SyncMembershipPluginDataAsync()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(GetMembershipLocaleResources());
        await _localizationService.AddOrUpdateLocaleResourceAsync(GetEVoucherLocaleResources());
        await _permissionService.InsertPermissionsAsync();

        await EnsureCustomerRoleAsync(ClubMembershipDefaults.MemberRoleSystemName);
        await EnsureCustomerRoleAsync(ClubMembershipDefaults.AssociateMemberRoleSystemName);

        var membershipSettings = await _settingService.LoadSettingAsync<ClubMembershipSettings>();
        if (membershipSettings.NextAssociateMsn < 100000)
        {
            membershipSettings.NextAssociateMsn = 100000;
            await _settingService.SaveSettingAsync(membershipSettings);
        }

        await EnsureMessageTemplateAsync(
            ClubMembershipDefaults.AccountRequestTemplateName,
            "Staff Club membership request",
            $"<p>A new membership request has been received from %Customer.FullName%.</p>{Environment.NewLine}" +
            $"<p>Email: %Customer.Email%<br />MSN: %Customer.MemberServiceNumber%</p>");

        await EnsureMessageTemplateAsync(
            ClubMembershipDefaults.WelcomeMessageTemplateName,
            "Welcome to %Store.Name%",
            $"We welcome you to <a href=\"%Store.URL%\">%Store.Name%</a>.{Environment.NewLine}<br />{Environment.NewLine}" +
            $"Your member service number is %Customer.MemberServiceNumber%.{Environment.NewLine}<br />{Environment.NewLine}" +
            $"Your password is %Customer.Password%.{Environment.NewLine}<br />{Environment.NewLine}" +
            $"Date of birth: %Customer.DateofBirth%{Environment.NewLine}");

        await EnsureMessageTemplateAsync(
            EVoucherDefaults.CompletedCustomerNotificationTemplateName,
            "%Store.Name%. Order eVoucher completed",
            $"<p>Your eVoucher order %Order.OrderNumber% is complete.</p>{Environment.NewLine}" +
            $"<p>%EVoucher.BarcodeList%</p>{Environment.NewLine}" +
            $"<p>%Order.Product(s)%</p>");

        await EnsureAssociateMembershipInvoiceArtifactsAsync();

        var eVoucherSettings = await _settingService.LoadSettingAsync<EVoucherSettings>();
        if (eVoucherSettings.SkuList == null)
            eVoucherSettings.SkuList = string.Empty;
        await _settingService.SaveSettingAsync(eVoucherSettings);

        await EnsureFamilyRegistrationDataAsync();

        await ConfigureCustomerRegistrationSettingsAsync();

        if (_apolloClubSystemSettings.Enabled)
            await ConfigureMemberOnlyAccessAsync();
    }

    public async Task EnsureFamilyRegistrationDataAsync()
    {
        var familySettings = await _settingService.LoadSettingAsync<FamilyRegistrationSettings>();
        if (familySettings.ChildCutoffYears <= 0)
            familySettings.ChildCutoffYears = 11;
        if (familySettings.PartyCutOffDateUtc == default)
            familySettings.PartyCutOffDateUtc = new DateTime(2026, 11, 13, 9, 0, 0, DateTimeKind.Utc);
        await _settingService.SaveSettingAsync(familySettings);

        var familyBooking = _productAttributeRepository.Table
            .FirstOrDefault(pa => pa.Name == FamilyRegistrationDefaults.FamilyBookingAttributeName);
        if (familyBooking == null)
        {
            await _productAttributeRepository.InsertAsync(new ProductAttribute
            {
                Name = FamilyRegistrationDefaults.FamilyBookingAttributeName
            });
        }

        if (!_productTemplateRepository.Table.Any(pt => pt.ViewPath == FamilyRegistrationDefaults.FamilyEventViewPath))
        {
            await _productTemplateRepository.InsertAsync(new ProductTemplate
            {
                Name = FamilyRegistrationDefaults.FamilyEventTemplateName,
                ViewPath = FamilyRegistrationDefaults.FamilyEventViewPath,
                DisplayOrder = 50,
                IgnoredProductTypes = ((int)ProductType.GroupedProduct).ToString()
            });
        }

        await _localizationService.AddOrUpdateLocaleResourceAsync(GetFamilyRegistrationLocaleResources());
    }

    public async Task ConfigureCustomerRegistrationSettingsAsync()
    {
        var customerSettings = await _settingService.LoadSettingAsync<CustomerSettings>();
        customerSettings.UserRegistrationType = UserRegistrationType.AdminApproval;
        await _settingService.SaveSettingAsync(customerSettings);
        await _cacheManager.ClearAsync();
    }

    public async Task ConfigureMemberOnlyAccessAsync()
    {
        var guestRole = await _customerService.GetCustomerRoleBySystemNameAsync(NopCustomerDefaults.GuestsRoleName);
        var permission = (await _permissionService.GetAllPermissionRecordsAsync())
            .FirstOrDefault(p => p.SystemName == StandardPermission.PublicStore.PUBLIC_STORE_ALLOW_NAVIGATION);

        if (guestRole == null || permission == null)
            return;

        var mappings = await _permissionService.GetMappingByPermissionRecordIdAsync(permission.Id);
        if (mappings.Any(m => m.CustomerRoleId == guestRole.Id))
            await _permissionService.DeletePermissionRecordCustomerRoleMappingAsync(permission.Id, guestRole.Id);

        await _cacheManager.ClearAsync();
    }

    protected virtual IDictionary<string, string> GetMembershipLocaleResources()
    {
        return new Dictionary<string, string>
        {
            ["Admin.ClubMembership.Menu"] = "Membership portal",
            ["Admin.ClubMembership.Title"] = "Membership portal",
            ["Admin.ClubMembership.Requests"] = "Membership requests",
            ["Admin.ClubMembership.Inactive"] = "Inactive members",
            ["Admin.ClubMembership.Active"] = "Active members",
            ["Admin.ClubMembership.MSN"] = "MSN",
            ["Admin.ClubMembership.MakeMember"] = "Make member",
            ["Admin.ClubMembership.MakeAssociate"] = "Make associate",
            ["Admin.ClubMembership.MakeMember.Success"] = "Member activated successfully.",
            ["Admin.ClubMembership.MakeAssociate.Success"] = "Associate member created successfully.",
            ["Admin.ClubMembership.DeleteRequest.Success"] = "Membership request deleted.",
            ["Admin.ClubMembership.CustomerNotFound"] = "Customer not found.",
            ["Admin.ClubMembership.ResolveMember"] = "Resolve (make member)",
            ["Admin.ClubMembership.ResolveAssociate"] = "Make associate (pair)",
            ["Admin.ClubMembership.ResolveMember.Success"] = "Member resolved and activated successfully.",
            ["Admin.ClubMembership.ResolveAssociate.Success"] = "Associate member created from pairing successfully.",
            ["Admin.ClubMembership.InvalidRequest"] = "Selected membership request is not valid.",
            ["Admin.ClubMembership.InvalidTarget"] = "Selected customer is not valid for this action.",
            ["Admin.ClubMembership.Pairing.Title"] = "Pair membership request with existing member",
            ["Admin.ClubMembership.Pairing.Hint"] = "Select one row in the target grid (and optionally one request), then use the pairing action. Resolve pairs with an active member; Make associate pairs with an inactive member.",
            ["Admin.ClubMembership.Pairing.SelectActive"] = "Select one active member row.",
            ["Admin.ClubMembership.Pairing.SelectInactive"] = "Select one inactive member row.",
            ["Admin.ClubMembership.Pairing.EmailOverride"] = "Enter the email address for this member (leave blank to keep current):",
            ["Account.MemberServiceNumber"] = "Member service number",
            ["Account.PasswordRecovery.MemberServiceNumber.Required"] = "Member service number is required.",
            ["Account.PasswordRecovery.MemberServiceNumber.Mismatch"] = "The email address and member service number do not match our records.",
            ["Account.AccountActivation.Verify"] = "Verify",
            ["Account.AccountActivation.VerificationFailed"] = "Verification failed. Please check your member service number and date of birth.",
            ["Account.AccountActivation.VerificationSuccess"] = "Your account has been activated. You can now log in.",
            ["Account.Fields.DateOfBirth.Required"] = "Date of birth is required.",
            ["Account.MembershipRequest.FullName"] = "Full name",
            ["Account.MembershipRequest.Title"] = "Request membership",
            ["Account.MembershipRequest.IntroText"] = "Check with the information below and if you are a recently joined member or making application to join then your can request a new website account. Enter the details below and click Request.",
            ["Account.MembershipRequest.Submit"] = "Submit request",
            ["Account.MembershipRequest.MemberServiceNumber"] = "Member service number",
            ["Account.MembershipRequest.FullName.Required"] = "Full name is required.",
            ["Account.MembershipRequest.MSN.Required"] = "Member service number is required.",
            ["Account.MembershipRequest.MSN.Range"] = "Member service number must be between 10000 and 99999.",
            ["Account.MembershipRequest.Success"] = "Your membership request has been submitted. The club will contact you.",
            ["Account.MembershipRequest.AlreadyPending"] = "A membership request for this email is already pending.",
            ["Plugin.Apollo.ClubSystem.HrImport.Title"] = "HR member import",
            ["Plugin.Apollo.ClubSystem.HrImport.File"] = "Excel file",
            ["Plugin.Apollo.ClubSystem.HrImport.Submit"] = "Import from Excel",
            ["Plugin.Apollo.ClubSystem.HrImport.UseDetailsSheet"] = "Import employee address details (GMCLUBLB 1 sheet)",
            ["Plugin.Apollo.ClubSystem.HrImport.Success"] = "HR member import completed successfully.",
            ["Plugin.Apollo.ClubSystem.HrImport.ColumnsHint"] = "Activity sheet: CLUBWEB 1 — Staff Member, First Name, Surname, Birth Date, Start Date, Code, End Date, Arrears Amount, Pay Location, Division, Resp Centr, Last Day of Duty. Details sheet: GMCLUBLB 1 — Emp, Employee, Address, Suburb, Post, State."
        };
    }

    protected virtual IDictionary<string, string> GetFamilyRegistrationLocaleResources()
    {
        return new Dictionary<string, string>
        {
            ["FamilyMember.Adult"] = "Adult",
            ["FamilyMember.Child"] = "Child",
            ["FamilyMember.AdultFormat"] = "Adult: {0}",
            ["FamilyMember.ChildFormat"] = "Child: {0} ({1}) Age: {2}",
            ["FamilyMember.GenderMale"] = "Boy",
            ["FamilyMember.GenderFemale"] = "Girl",
            ["FamilyMember.Name"] = "Full Name:",
            ["FamilyMember.DOB"] = "Date of Birth:",
            ["FamilyMember.Add"] = "Add Name",
            ["FamilyMember.AddMe"] = "Add Me",
            ["FamilyMember.Reset"] = "Reset List",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.Title"] = "Family Products",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.Subheading"] = "Family registration",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.ChildCutoffYears"] = "Child age cutoff (years)",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.ChildCutoffYears.Hint"] = "Maximum age stored as Child (sex + age). Ages above this use Adult format (name only).",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.PartyCutOffDate"] = "Kids Christmas Party date",
            ["Plugin.Apollo.ClubSystem.FamilyRegistration.PartyCutOffDate.Hint"] = "As-of date used when calculating child age for presents (not today's date)."
        };
    }

    protected virtual IDictionary<string, string> GetEVoucherLocaleResources()
    {
        return new Dictionary<string, string>
        {
            ["Admin.EVoucher.Menu"] = "eVouchers",
            ["Admin.EVoucher.Title"] = "eVouchers",
            ["Admin.EVoucher.NeedsLink.Banner"] = "Some imported tickets are missing redeem Links. Fill Links and Update selected before assigning Order IDs.",
            ["Admin.EVoucher.UpdateSelected"] = "Update selected",
            ["Admin.EVoucher.Totals"] = "Available totals",
            ["Admin.EVoucher.Import.Title"] = "Import tickets from Excel",
            ["Admin.EVoucher.Import.Submit"] = "Import XLS",
            ["Admin.EVoucher.Import.Completed"] = "Ticket import completed.",
            ["Admin.EVoucher.Import.NoFile"] = "Please upload an Excel file.",
            ["Admin.EVoucher.Update.NothingSelected"] = "No ticket rows to update.",
            ["Admin.EVoucher.Update.DuplicateLink"] = "Duplicate Link for barcode {0}. Update cancelled.",
            ["Admin.EVoucher.Fields.SupplierOrder"] = "Supplier order",
            ["Admin.EVoucher.Fields.Status"] = "Status",
            ["Admin.EVoucher.Fields.Sku"] = "SKU",
            ["Admin.EVoucher.Fields.BarCode"] = "Barcode",
            ["Admin.EVoucher.Fields.Link"] = "Link",
            ["Admin.EVoucher.Fields.OrderId"] = "Order ID",
            ["Admin.EVoucher.Search.Sku"] = "SKU",
            ["Admin.EVoucher.Search.BarCode"] = "Barcode",
            ["Admin.EVoucher.Search.OrderId"] = "Order ID",
            ["Admin.EVoucher.Search.Status"] = "Status",
            ["Enums.Nop.Plugin.Apollo.Core.Infrastructure.CoreSystemHelper+SystemMode.EVoucher"] = "eVoucher",

            ["Admin.ClubSystem.Reports.OfficePayments.Menu"] = "Office Payments Report",
            ["Admin.ClubSystem.Reports.OfficePayments.Title"] = "Office Payments Report",
            ["Admin.ClubSystem.Reports.OfficePayments.Recalculate"] = "Recalculate",
            ["Admin.ClubSystem.Reports.OfficePayments.Total"] = "Total",
            ["Admin.ClubSystem.Reports.OfficePayments.Search.FromDate"] = "Paid from",
            ["Admin.ClubSystem.Reports.OfficePayments.Search.ToDate"] = "Paid to",
            ["Admin.ClubSystem.Reports.OfficePayments.Search.Store"] = "Store",
            ["Admin.ClubSystem.Reports.OfficePayments.Search.PaymentFilter"] = "Payment family",
            ["Admin.ClubSystem.Reports.OfficePayments.Search.PaymentFilter.Office"] = "Office payment methods",
            ["Admin.ClubSystem.Reports.OfficePayments.Fields.PaymentMethod"] = "Payment method",
            ["Admin.ClubSystem.Reports.OfficePayments.Fields.PaidDate"] = "Paid date",
            ["Admin.ClubSystem.Reports.OfficePayments.Fields.OrderTotal"] = "Order total",

            ["Admin.ClubSystem.Reports.Accounts.Menu"] = "Accounts Report",
            ["Admin.ClubSystem.Reports.Accounts.Title"] = "Accounts Report",
            ["Admin.ClubSystem.Reports.Accounts.Search.FromDate"] = "From date",
            ["Admin.ClubSystem.Reports.Accounts.Search.ToDate"] = "To date",
            ["Admin.ClubSystem.Reports.Accounts.Search.Store"] = "Store",
            ["Admin.ClubSystem.Reports.Accounts.Search.Products"] = "Products",
            ["Admin.ClubSystem.Reports.Accounts.Fields.ProductId"] = "Product ID",
            ["Admin.ClubSystem.Reports.Accounts.Fields.ProductName"] = "Product",
            ["Admin.ClubSystem.Reports.Accounts.Fields.Orders"] = "Orders",
            ["Admin.ClubSystem.Reports.Accounts.Fields.Quantity"] = "Quantity",
            ["Admin.ClubSystem.Reports.Accounts.Fields.TotalAmount"] = "Total amount",
            ["Admin.ClubSystem.Reports.Accounts.Fields.AvgUnitAmount"] = "Avg unit amount"
        };
    }

    protected virtual async Task EnsureCustomerRoleAsync(string roleName)
    {
        var role = await _customerService.GetCustomerRoleBySystemNameAsync(roleName);
        if (role != null)
            return;

        var roles = await _customerService.GetAllCustomerRolesAsync(true);
        if (roles.Any(r => r.Name.Equals(roleName, StringComparison.InvariantCultureIgnoreCase)))
            return;

        await _customerService.InsertCustomerRoleAsync(new CustomerRole
        {
            Name = roleName,
            SystemName = roleName,
            Active = true
        });
    }

    protected virtual async Task EnsureMessageTemplateAsync(string name, string subject, string body)
    {
        var eaGeneral = await _emailAccountRepository.Table.FirstOrDefaultAsync();
        if (eaGeneral == null)
            return;

        var template = await _messageTemplateRepository.Table
            .FirstOrDefaultAsync(mt => mt.Name == name);

        if (template == null)
        {
            template = new MessageTemplate
            {
                Name = name,
                Subject = subject,
                Body = body,
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            };
            await _messageTemplateRepository.InsertAsync(template);
        }
        else
        {
            template.Subject = subject;
            template.Body = body;
            template.IsActive = true;
            await _messageTemplateRepository.UpdateAsync(template);
        }

        var stores = await _storeRepository.Table.ToListAsync();
        await _storeMappingService.SaveStoreMappingsAsync(template, stores.Select(s => s.Id));
    }

    /// <summary>
    /// Seeds associate membership invoice templates (names only if missing) and schedule task / lead-day defaults.
    /// </summary>
    protected virtual async Task EnsureAssociateMembershipInvoiceArtifactsAsync()
    {
        const string associateInvoiceTaskType =
            "Nop.Plugin.Apollo.ClubSystem.Tasks.AssociateMembershipInvoiceTask, Nop.Plugin.Apollo.ClubSystem";

        var coreSettings = await _settingService.LoadSettingAsync<ApolloCoreSettings>();
        if (coreSettings.AssociateInvoiceLeadPeriodDays <= 0)
        {
            coreSettings.AssociateInvoiceLeadPeriodDays = 14;
            await _settingService.SaveSettingAsync(coreSettings);
        }

        await EnsureAssociateInvoiceMessageTemplateAsync(
            "OrderCompleted.CustomerNotification.Membership.Associate",
            "%Store.Name%. Associate membership invoice",
            AssociateInvoiceEmailBody(
                "Your associate membership invoice for order %Order.OrderNumber% is ready."),
            new[]
            {
                "<p>Your associate membership invoice for order %Order.OrderNumber% is ready.</p>",
                "<p>Your associate membership invoice for order %Order.OrderNumber% is ready.</p><p>%Order.Product(s)%</p>"
            });

        await EnsureAssociateInvoiceMessageTemplateAsync(
            "OrderPlaced.CustomerNotification.Membership.Associate",
            "%Store.Name%. Associate membership order placed",
            AssociateInvoiceEmailBody(
                "Your associate membership order %Order.OrderNumber% has been placed."),
            new[]
            {
                "<p>Your associate membership order %Order.OrderNumber% has been placed.</p>",
                "<p>Your associate membership order %Order.OrderNumber% has been placed.</p><p>%Order.Product(s)%</p>"
            });

        var existingTask = await _scheduleTaskService.GetTaskByTypeAsync(associateInvoiceTaskType);
        if (existingTask == null)
        {
            await _scheduleTaskService.InsertTaskAsync(new ScheduleTask
            {
                Enabled = true,
                Name = "Apollo ClubSystem - Associate Membership Invoices",
                Seconds = 86400,
                StopOnError = false,
                Type = associateInvoiceTaskType
            });
        }
        else if (existingTask.Seconds != 86400)
        {
            existingTask.Seconds = 86400;
            await _scheduleTaskService.UpdateTaskAsync(existingTask);
        }
    }

    /// <summary>
    /// Public order details plus Make Payment links (legacy %Order.OrderURLForCustomer% and %Order.MakePaymentURL%).
    /// </summary>
    protected static string AssociateInvoiceEmailBody(string intro)
    {
        return "<p>" + intro + "</p>"
            + "<p>Order details: <a href=\"%Order.OrderURLForCustomer%\">%Order.OrderURLForCustomer%</a></p>"
            + "<p>To pay this invoice, use <a href=\"%Order.MakePaymentURL%\">Make payment</a>.</p>"
            + "<p>%Order.Product(s)%</p>";
    }

    /// <summary>
    /// Inserts the associate invoice template, or upgrades the original placeholder body so existing installs get the links.
    /// Customised template bodies are left unchanged.
    /// </summary>
    protected virtual async Task EnsureAssociateInvoiceMessageTemplateAsync(
        string name, string subject, string body, IEnumerable<string> placeholderBodies)
    {
        var eaGeneral = await _emailAccountRepository.Table.FirstOrDefaultAsync();
        if (eaGeneral == null)
            return;

        var template = await _messageTemplateRepository.Table
            .FirstOrDefaultAsync(mt => mt.Name == name);

        if (template == null)
        {
            template = new MessageTemplate
            {
                Name = name,
                Subject = subject,
                Body = body,
                IsActive = true,
                EmailAccountId = eaGeneral.Id
            };
            await _messageTemplateRepository.InsertAsync(template);

            var stores = await _storeRepository.Table.ToListAsync();
            await _storeMappingService.SaveStoreMappingsAsync(template, stores.Select(s => s.Id));
            return;
        }

        if (template.Body != null &&
            (template.Body.Contains("%Order.OrderURLForCustomer%", StringComparison.OrdinalIgnoreCase)
             || template.Body.Contains("%Order.MakePaymentURL%", StringComparison.OrdinalIgnoreCase)))
            return;

        if (!placeholderBodies.Any(placeholder =>
                string.Equals(template.Body?.Trim(), placeholder, StringComparison.Ordinal)))
            return;

        template.Body = body;
        await _messageTemplateRepository.UpdateAsync(template);
    }

    protected virtual async Task EnsureMessageTemplateIfMissingAsync(string name, string subject, string body)
    {
        var eaGeneral = await _emailAccountRepository.Table.FirstOrDefaultAsync();
        if (eaGeneral == null)
            return;

        var template = await _messageTemplateRepository.Table
            .FirstOrDefaultAsync(mt => mt.Name == name);

        if (template != null)
            return;

        template = new MessageTemplate
        {
            Name = name,
            Subject = subject,
            Body = body,
            IsActive = true,
            EmailAccountId = eaGeneral.Id
        };
        await _messageTemplateRepository.InsertAsync(template);

        var stores = await _storeRepository.Table.ToListAsync();
        await _storeMappingService.SaveStoreMappingsAsync(template, stores.Select(s => s.Id));
    }

    #endregion

}
