using Nop.Core;
using Nop.Data.Migrations;
using Nop.Services.Configuration;
using Nop.Services.Stores;

using Nop.Plugin.Apollo.OrderWorkflow.Settings;

namespace Nop.Plugin.Apollo.OrderWorkflow.Data;


[NopMigration("2022/09/28 08:40:55:1687541", "Apollo.OrderWorkflow base schema")]
public class SchemaMigration : FluentMigrator.Migration
{
    protected IMigrationManager _migrationManager;
    protected readonly ISettingService _settingService;
    protected readonly IStoreService _storeService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;

    public SchemaMigration(IMigrationManager migrationManager,
        ISettingService settingService,
        IStoreService storeService,
        IStoreContext storeContext,
        IWorkContext workContext)
    {
        _migrationManager = migrationManager;
        _settingService = settingService;
        _storeService = storeService;
        _storeContext = storeContext;
        _workContext = workContext;
    }

    public override void Up()
    {
        try
        {
            // Try to create database tables
        }
        catch
        {
            // The Database Files may still exist if not deleted from last uninstall 
        }
    }

    public override void Down()
    {
        var storeScope = _storeContext.GetActiveStoreScopeConfigurationAsync().GetAwaiter().GetResult();
        var orderWorkflowSettings = _settingService.LoadSettingAsync<OrderWorkflowSettings>(storeScope).GetAwaiter().GetResult();

        if (orderWorkflowSettings != null && orderWorkflowSettings.DeleteConfigurationDataOnUninstall)
            _settingService.DeleteSettingAsync<OrderWorkflowSettings>().GetAwaiter().GetResult();
    }
}