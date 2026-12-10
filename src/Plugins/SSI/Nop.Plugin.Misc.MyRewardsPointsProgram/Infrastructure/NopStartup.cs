using System;
using System.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Nop.Core.Infrastructure;
using Nop.Services.Configuration;

using Nop.Plugin.Misc.MyRewardsPointsProgram.Services;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Infrastructure
{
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

            services.AddScoped<ISettingService, MyRewardsPointsProgramSettingService>();

            services.AddScoped<IRewardPointsOnDateSettingsService, RewardPointsOnDateSettingsService>();

            services.AddScoped<IMyRewardsPointsProgramService, MyRewardsPointsProgramService>();

        }

        /// <summary>
        /// Configure the using of added middleware
        /// </summary>
        /// <param name="application">Builder for configuring an application's request pipeline</param>
        public void Configure(IApplicationBuilder application)
        {
        }

        /// <summary>
        /// Order of this dependency registrar implementation
        /// </summary>
        public int Order
        {
            get { return 3000; }
        }
    }
}
