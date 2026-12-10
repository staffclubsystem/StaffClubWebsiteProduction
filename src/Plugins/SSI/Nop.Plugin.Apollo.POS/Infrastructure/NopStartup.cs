using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Nop.Core.Infrastructure;

using Nop.Plugin.Apollo.POS.Application;
using Nop.Plugin.Apollo.POS.Application.Gateways;
using Nop.Plugin.Apollo.POS.Services;
using Nop.Plugin.Apollo.POS.Factories;
using Nop.Plugin.Apollo.POS.Infrastructure.Gateways;
using Nop.Plugin.Apollo.POS.Menu;

namespace Nop.Plugin.Apollo.POS.Infrastructure;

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
        services.AddScoped<IApolloPOSService, ApolloPOSService>();
        services.AddScoped<IApolloPOSInstallService, ApolloPOSInstallService>();
        services.AddScoped<IPOSModelFactory, POSModelFactory>();
        services.AddScoped<IMemberModelFactory, MemberModelFactory>();
        services.AddScoped<IPOSAdminMenu, POSAdminMenu>();
        services.AddScoped<IPosOrderExecutionGateway, NopPosOrderExecutionGateway>();
        services.AddScoped<IPosOrderWorkflowService, PosOrderWorkflowService>();
        services.AddScoped<IPosOrderLifecycleWorkflow, PosOrderLifecycleWorkflow>();
        services.AddScoped<IPosOrderPreparationGateway, NopPosOrderPreparationGateway>();
        services.AddScoped<IPosPendingOrderGateway, NopPosPendingOrderGateway>();
        services.AddScoped<IPosPaymentProcessorGateway, NopPosPaymentProcessorGateway>();
        services.AddScoped<IPosPaymentOrderGateway, NopPosPaymentOrderGateway>();
        services.AddScoped<ICustomProductModelFactory, CustomProductModelFactory>();
        services.AddScoped<ReturnToMemberActionFilter>();
        services.Configure<MvcOptions>(options => options.Filters.Add<ReturnToMemberActionFilter>());
        services.Configure<RazorViewEngineOptions>(options =>
            options.ViewLocationExpanders.Add(new POSViewLocationExpander()));

        //services.AddScoped<IApolloService, ApolloService>();
        //services.AddScoped<IApolloCartService, ApolloCartService>();
        //services.AddScoped<IApolloMessageService, ApolloMessageService>();
        //services.AddScoped<IOrderItemPdfService, OrderItemPdfService>();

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
    public int Order => 3000;
}
