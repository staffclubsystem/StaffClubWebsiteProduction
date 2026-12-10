using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Mvc;

using Nop.Core.Infrastructure;
using Nop.Services.Catalog;
using Nop.Services.Messages;
using Nop.Services.Orders;
using Nop.Web.Factories;
using Nop.Web.Controllers;

using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.Core.Factories;
using Nop.Plugin.Apollo.Core.Controllers.Public;

using Nop.Plugin.Apollo.Reservation.ActionFilter;
using Nop.Plugin.Apollo.Reservation.ViewEngine;
using Nop.Plugin.Apollo.Reservation.Factories;
using Nop.Plugin.Apollo.Reservation.ExportImport;
using Nop.Plugin.Apollo.Reservation.Services;

namespace Nop.Plugin.Apollo.Reservation.Infrastructure;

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
        services.AddScoped<IReservationCartService, ReservationCartService>();
        services.AddScoped<IReservationInstallService, ReservationInstallService>();
        services.AddScoped<IReservationPdfService, ReservationPdfService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<IReservationAvailabilityService, ReservationAvailabilityService>();
        services.AddScoped<IReservationExportImportManager, ReservationExportImportManager>();
        services.AddScoped<IReservationCoreSettingsSyncService, ReservationCoreSettingsSyncService>();
        services.AddScoped<IComplexProductSelectionProvider, ReservationComplexProductSelectionProvider>();

        services.AddScoped<IAccommodationModelFactory, AccommodationModelFactory>();
        services.AddScoped<IAccommodationSearchModelFactory, AccommodationSearchModelFactory>();

        //add object context
        services.Configure<MvcOptions>(config => {
            config.Filters.Add<ApolloActionFilter>();
        });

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
    }

    /// <summary>
    /// Gets order of this startup configuration implementation
    /// </summary>
    public int Order => 3000;
}