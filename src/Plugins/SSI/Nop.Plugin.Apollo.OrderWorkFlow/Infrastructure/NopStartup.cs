using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Nop.Core.Infrastructure;
using Nop.Services.Orders;

using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.OrderWorkflow.Services;
using Nop.Plugin.Apollo.OrderWorkflow.Factories;
using Nop.Plugin.Apollo.OrderWorkflow.ExportImport;

namespace Nop.Plugin.Apollo.OrderWorkflow.Infrastructure;

/// <summary>
/// Represents object for the configuring services on application startup
/// </summary>
public class NopStartup : INopStartup
{
    /// <summary>
    /// Add and configure any of the middleware
    /// </summary>
    /// <param name="services">Collection of service descriptors</param>
    /// <param name="configuration">Configuration of the application</param>
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IOrderWorkflowInstallService, OrderWorkflowInstallService>();
        services.AddScoped<IOrderWorkflowService, OrderWorkflowService>();
        services.AddScoped<IWorkflowOrderItemSelectionService, WorkflowOrderItemSelectionService>();
        services.AddScoped<IOrderWorkflowMessageService, OrderWorkflowMessageService>();
        services.AddScoped<IOrderWorkflowModelFactory, OrderWorkflowModelFactory>();
        services.AddScoped<IOrderItemPdfService, OrderItemPdfService>();
        services.AddScoped<IExportImportManager, ExportImportManager>();
        services.AddScoped<ICheckoutAttributeFormatter, CustomCheckoutAttributeFormatter>();
        services.AddScoped<IOrderWorkflowPdfService, OrderWorkflowPdfService>();
        services.AddScoped<IComplexProductSelectionProvider, OrderWorkflowComplexProductSelectionProvider>();
        services.AddScoped<OrderWorkflowComplexProductSelectionFilter>();
        services.Configure<MvcOptions>(options =>
            options.Filters.Add<OrderWorkflowComplexProductSelectionFilter>());
    }

    /// <summary>
    /// Configure the using of added middleware
    /// </summary>
    /// <param name="application">Builder for configuring an application's request pipeline</param>
    public void Configure(IApplicationBuilder application)
    {
    }

    /// <summary>
    /// Gets order of this startup configuration implementation
    /// </summary>
    public int Order => 3010;
}
