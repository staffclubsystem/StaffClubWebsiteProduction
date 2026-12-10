using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.Core.Areas.Admin.Controllers;
using Nop.Plugin.Apollo.Core.Areas.Admin.Controllers;
using Nop.Plugin.Apollo.Core.Areas.Admin.Factories;
using Nop.Plugin.Apollo.Core.Controllers;
using Nop.Plugin.Apollo.Core.Controllers.Public;
using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Core.Filters;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Tasks;
using Nop.Plugin.Apollo.Core.ViewEngine;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Services.ScheduleTasks;
using Nop.Web.Controllers;
using Nop.Web.Factories;

namespace Nop.Plugin.Apollo.Core.Infrastructure;

/// <summary>
/// Represents object for the configuring services on application startup
/// </summary>
public class NopStartup : INopStartup
{
    private const string DAILY_SYSTEM_LOG_ANALYSIS_TASK_TYPE = "Nop.Plugin.Apollo.Core.Tasks.DailySystemLogAnalysisTask, Nop.Plugin.Apollo.Core";

    /// <summary>
    /// Add and configure any of the middleware
    /// </summary>
    /// <param name="services">Collection of service descriptors</param>
    /// <param name="configuration">Configuration of the application</param>
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IApolloCorePlugin, ApolloCorePlugin>();
        services.AddScoped<IApolloInstallService, ApolloInstallService>();
        services.AddScoped<IApolloMessageService, ApolloMessageService>();
        services.AddScoped<IApolloCoreService, ApolloCoreService>();
	    services.AddScoped<IApolloCampaignService, ApolloCampaignService>();
        services.AddScoped<ICustomerProfileAddressSyncService, CustomerProfileAddressSyncService>();
        services.AddScoped<IShippingMethodAddressFieldReader, ShippingMethodAddressFieldReader>();
        services.AddScoped<IApolloCorePluginManager, ApolloCorePluginManager>();
        services.AddScoped<IComplexProductSelectionService, ComplexProductSelectionService>();
        services.AddScoped<IOrderProcessingService, CustomOrderProcessingService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<IEVoucherWorkflowMessageService, EVoucherWorkflowMessageService>();
        services.AddScoped<IEVoucherFulfillmentGate, EVoucherFulfillmentGate>();
        services.AddScoped<IPriceCalculationService, CustomPriceCalculationService>();
        services.AddScoped<IPriceFormatter, CustomPriceFormatter>();
        services.AddScoped<IProductAttributeFormatter, CustomProductAttributeFormatter>();
        services.AddScoped<IProductAttributeParser, CustomProductAttributeParser>();
        services.AddScoped<IProductAvailabilityService, ProductAvailabilityService>();
        services.AddScoped<IProductOrderMappingService, ProductOrderMappingService>();
        services.AddScoped<IPdfService, ApolloPdfService>();
        services.AddScoped<IMailingLabelPdfService, MailingLabelPdfService>();

        services.AddScoped<IProductService, CustomProductService>();
        services.AddScoped<IShoppingCartService, CustomShoppingCartService>();
        services.AddScoped<IWorkflowMessageService, CustomWorkflowMessageService>();

        services.AddScoped<DailySystemLogAnalysisTask>();
        services.AddScoped<ShoppingCartController, CustomShoppingCartController>();

        services.AddScoped<OrderController, Controllers.Public.CustomOrderController>();

        services.AddScoped<IPurchaseLimitPersistence, PurchaseLimitPersistenceService>();
        services.AddScoped<IPurchaseLimitAdminModelFactory, PurchaseLimitAdminModelFactory>();

        services.AddScoped<IOrderProcessingService, CustomOrderProcessingService>();
        services.AddScoped<IPriceCalculationService, CustomPriceCalculationService>();
        services.AddScoped<IPriceFormatter, CustomPriceFormatter>();
        services.AddScoped<IProductAttributeFormatter, CustomProductAttributeFormatter>();
        services.AddScoped<IProductAttributeParser, CustomProductAttributeParser>();
        services.AddScoped<ICoreModelFactory, CoreModelFactory>();
        services.AddScoped<ICustomerModelFactory, CustomCustomerModelFactory>();
        services.AddScoped<ICustomProductModelFactory, CustomProductModelFactory>();
        services.AddScoped<IProductModelFactory, CustomProductModelFactory>();
        services.AddScoped<IShoppingCartModelFactory, CustomShoppingCartModelFactory>();
        services.AddScoped<IMessageTokenProvider, CustomMessageTokenProvider>();

        services.AddScoped<IProductTypeExtensionsService, ProductTypeExtensionsService>();
        services.AddScoped<IProductTypeExtensionsFactory, ProductTypeExtensionsFactory>();
        services.AddScoped<IFamilyAttendeeParser, FamilyAttendeeParser>();
        services.AddScoped<IFamilyEventProductService, FamilyEventProductService>();
        services.AddScoped<IOrderModelFactory, CustomerOrderModelFactory>();

        services.AddScoped<Web.Areas.Admin.Controllers.ProductController, CustomProductController>();
        services.AddScoped<Web.Areas.Admin.Controllers.CampaignController, CustomCampaignController>();
        services.AddScoped<Web.Areas.Admin.Factories.IRecurringPaymentModelFactory, CustomRecurringPaymentModelFactory>();
        services.AddScoped<Web.Areas.Admin.Factories.IOrderModelFactory, CustomOrderModelFactory>();

        services.Configure<MvcOptions>(options =>
            options.Filters.Add<SyncBillingFromShippingWhenDisabledFilter>());

        services.Configure<RazorViewEngineOptions>(o =>
        {
            o.ViewLocationExpanders.Add(new CustomViewEngine());
        });
    }

    /// <summary>
    /// Configure the using of added middleware
    /// </summary>
    /// <param name="application">Builder for configuring an application's request pipeline</param>
    public void Configure(IApplicationBuilder application)
    {
        using var scope = application.ApplicationServices.CreateScope();
        var scheduleTaskService = scope.ServiceProvider.GetRequiredService<IScheduleTaskService>();

        var task = scheduleTaskService.GetTaskByTypeAsync(DAILY_SYSTEM_LOG_ANALYSIS_TASK_TYPE).GetAwaiter().GetResult();
        if (task != null)
        {
            if (task.Seconds != 3600)
            {
                task.Seconds = 3600;
                scheduleTaskService.UpdateTaskAsync(task).GetAwaiter().GetResult();
            }

            return;
        }

        scheduleTaskService.InsertTaskAsync(new ScheduleTask
        {
            Enabled = true,
            Name = "Apollo Core - Daily System Log Analysis",
            Seconds = 3600,
            StopOnError = false,
            Type = DAILY_SYSTEM_LOG_ANALYSIS_TASK_TYPE
        }).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Must be higher than any other INopStartup that registers a view location expander
    /// (ThemeableViewLocationExpander is registered at Order 100 via NopCommonStartup).
    /// </summary>
    public int Order => int.MaxValue;
}
