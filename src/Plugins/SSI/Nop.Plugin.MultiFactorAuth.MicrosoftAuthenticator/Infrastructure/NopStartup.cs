using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Nop.Core.Infrastructure;
using Nop.Services.Customers;

using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Factories;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Services;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.ActionFilter;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Infrastructure;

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
        //register custom services
        services.AddScoped<MicrosoftAuthenticatorService>();

        //register custom factories
        services.AddScoped<AuthenticationModelFactory>();
        services.AddScoped<ICustomerRegistrationService, TokenVerifiyLoginServcie>();

        //add object context
        services.Configure<MvcOptions>(congig => {
            congig.Filters.Add<SystemActionFilter>();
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