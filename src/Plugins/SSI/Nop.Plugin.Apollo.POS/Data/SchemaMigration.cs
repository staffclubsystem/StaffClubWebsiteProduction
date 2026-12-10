using Nop.Data.Migrations;
using Nop.Services.Configuration;

using Nop.Plugin.Apollo.POS.Settings;

namespace Nop.Plugin.Apollo.POS.Data;

[NopMigration("2024/06/11 00:00:01:1687541", "Apollo.POS base schema", MigrationProcessType.Installation)]
public class SchemaMigration : FluentMigrator.Migration
{
    private readonly ISettingService _settingService;

    public SchemaMigration(ISettingService settingService)
    {
        _settingService = settingService;
    }

    public override void Up()
    {
        // The current POS plugin has no plugin-owned database objects to create.
    }

    public override void Down()
    {
        // FluentMigrator exposes synchronous migration hooks, so bridge the asynchronous settings API at this boundary.
        var apolloPOSSettings = _settingService.LoadSettingAsync<ApolloPOSSettings>()
            .ConfigureAwait(false)
            .GetAwaiter()
            .GetResult();

        if (apolloPOSSettings?.DeleteConfigurationDataOnUninstall == true)
        {
            _settingService.DeleteSettingAsync<ApolloPOSSettings>()
                .ConfigureAwait(false)
                .GetAwaiter()
                .GetResult();
        }
    }
}