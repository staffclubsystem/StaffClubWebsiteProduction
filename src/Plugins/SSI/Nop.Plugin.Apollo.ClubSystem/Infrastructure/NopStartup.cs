using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core.Domain.ScheduleTasks;
using Nop.Core.Infrastructure;
using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Factories;
using Nop.Plugin.Apollo.ClubSystem.Controllers;
using Nop.Plugin.Apollo.ClubSystem.Factories;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Plugin.Apollo.ClubSystem.Tasks;
using Nop.Plugin.Apollo.ClubSystem.ViewEngine;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.ScheduleTasks;
using Nop.Web.Controllers;

namespace Nop.Plugin.Apollo.ClubSystem.Infrastructure;

/// <summary>
/// Represents object for the configuring services on application startup
/// </summary>
public class NopStartup : INopStartup
{
    private const string ASSOCIATE_MEMBERSHIP_INVOICE_TASK_TYPE =
        "Nop.Plugin.Apollo.ClubSystem.Tasks.AssociateMembershipInvoiceTask, Nop.Plugin.Apollo.ClubSystem";

    /// <summary>
    /// Add and configure any of the middleware
    /// </summary>
    /// <param name="services">Collection of service descriptors</param>
    /// <param name="configuration">Configuration of the application</param>
    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IClubSystemService, ClubSystemService>();
        services.AddScoped<IClubSystemModelFactory, ClubSystemModelFactory>();
        services.AddScoped<IClubSystemInstallService, ClubSystemInstallService>();
        services.AddScoped<IPurchaseLimitValidator, PurchaseLimitService>();

        services.AddScoped<IClubMembershipService, ClubMembershipService>();
        services.AddScoped<ICustomerRoleMailingLabelService, CustomerRoleMailingLabelService>();
        services.AddScoped<ClubWorkflowMessageService>();
        services.AddScoped<ClubCustomerRegistrationService>();
        services.AddScoped<IClubMembershipModelFactory, ClubMembershipModelFactory>();
        services.AddScoped<IClubMembershipHrImportService, ClubMembershipHrImportService>();

        services.AddScoped<IEVoucherImportService, EVoucherImportService>();
        services.AddScoped<EVoucherOrderEventConsumer>();
        services.AddScoped<IEVoucherModelFactory, EVoucherModelFactory>();
        services.AddScoped<IFamilyRegistrationService, FamilyRegistrationService>();
        services.AddScoped<IReportParityService, ReportParityService>();

        services.AddScoped<AssociateMembershipInvoiceTask>();

        services.AddScoped<CustomerController, ClubCustomerController>();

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

        var task = scheduleTaskService.GetTaskByTypeAsync(ASSOCIATE_MEMBERSHIP_INVOICE_TASK_TYPE).GetAwaiter().GetResult();
        if (task != null)
        {
            if (task.Seconds != 86400)
            {
                task.Seconds = 86400;
                scheduleTaskService.UpdateTaskAsync(task).GetAwaiter().GetResult();
            }

            return;
        }

        scheduleTaskService.InsertTaskAsync(new ScheduleTask
        {
            Enabled = true,
            Name = "Apollo ClubSystem - Associate Membership Invoices",
            Seconds = 86400,
            StopOnError = false,
            Type = ASSOCIATE_MEMBERSHIP_INVOICE_TASK_TYPE
        }).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Gets order of this startup configuration implementation
    /// </summary>
    public int Order => 3020;
}
