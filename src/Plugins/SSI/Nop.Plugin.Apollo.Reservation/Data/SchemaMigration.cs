using Nop.Core;
using Nop.Data.Migrations;
using Nop.Services.Configuration;
using Nop.Services.Stores;

using Nop.Plugin.Apollo.Core.Services;

using Nop.Plugin.Apollo.Reservation.Settings;

namespace Nop.Plugin.Apollo.Reservation.Data;

[NopMigration("2025/11/05 00:00:00", "Apollo.Reservation base schema", MigrationProcessType.Installation)]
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

        var apolloReservationSettings = _settingService.LoadSettingAsync<ApolloReservationSettings>().GetAwaiter().GetResult();

        if (apolloReservationSettings != null && apolloReservationSettings.DeleteTablesOnUninstall)
        {

        }

        if (apolloReservationSettings != null && apolloReservationSettings.DeleteConfigurationDataOnUninstall)
            _settingService.DeleteSettingAsync<ApolloReservationSettings>().GetAwaiter().GetResult();
    }
}