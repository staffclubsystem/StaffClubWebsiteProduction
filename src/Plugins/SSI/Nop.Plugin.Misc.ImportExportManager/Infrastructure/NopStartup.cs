using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Nop.Core.Infrastructure;
using Nop.Services.ExportImport;

using Nop.Plugin.Misc.ImportExportManager.Factories;
using Nop.Plugin.Misc.ImportExportManager.ImportExport;
using Nop.Plugin.Misc.ImportExportManager.Services;

namespace Nop.Plugin.Misc.ImportExportManager.Infrastructure;

public class NopStartup : INopStartup
{
    /// <summary>
    /// Add and configure any of the middleware
    /// </summary>
    /// <param name="services">Collection of service descriptors</param>
    /// <param name="configuration">Configuration of the application</param>
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IImportExportManagerModelFactory, ImportExportManagerModelFactory>();
        services.AddScoped<IImportExportManagerService, ImportExportManagerService>();
        services.AddScoped<IImportExportManagerInstallService, ImportExportManagerInstallService>();
        services.AddScoped<OrderImportManager, OrderImportManager>();
        services.AddScoped<CustomerImportManager, CustomerImportManager>();
        services.AddScoped<IImportManager, ImportExportManager>();
        services.AddScoped<IExportManager, ProductExportManager>();
    }

    /// <summary>
    /// Configure the using of added middleware
    /// </summary>
    /// <param name="application">Builder for configuring an application's request pipeline</param>
    public void Configure(IApplicationBuilder application)
    {
    }

    public int Order => 3040;
}