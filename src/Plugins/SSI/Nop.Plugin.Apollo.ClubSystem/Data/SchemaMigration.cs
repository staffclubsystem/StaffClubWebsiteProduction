using Nop.Core;
using Nop.Data.Migrations;
using Nop.Services.Configuration;
using Nop.Services.Stores;

using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.ClubSystem.Settings;

namespace Nop.Plugin.Apollo.ClubSystem.Data;

[NopMigration("2026/06/08 00:00:00", "Apollo.ClubSystem base schema", MigrationProcessType.Installation)]
public class SchemaMigration : FluentMigrator.Migration
{
    protected IMigrationManager _migrationManager;
    protected ISettingService _settingService;
    protected IStoreService _storeService;
    protected IStoreContext _storeContext;
    protected IProductTypeExtensionsService _productTypeExtensionsService;

    public SchemaMigration(IMigrationManager migrationManager,
        ISettingService settingService,
        IStoreService storeService,
        IStoreContext storeContext,
        IProductTypeExtensionsService productTypeExtensionsService)
    {
        _migrationManager = migrationManager;
        _settingService = settingService;
        _storeService = storeService;
        _storeContext = storeContext;
        _productTypeExtensionsService = productTypeExtensionsService;
    }

    public override void Up()
    {
        try
        {

        }
        catch
        {
            // The Database Files may still exist if not deleted from last uninstall 
        }
    }

    public override void Down()
    {

        var apolloClubSystemSettings = _settingService.LoadSettingAsync<ApolloClubSystemSettings>().GetAwaiter().GetResult();

        if (apolloClubSystemSettings != null && apolloClubSystemSettings.DeleteTablesOnUninstall)
        {

        }

        if (apolloClubSystemSettings != null && apolloClubSystemSettings.DeleteConfigurationDataOnUninstall)
            _settingService.DeleteSettingAsync<ApolloClubSystemSettings>().GetAwaiter().GetResult();
    }
}