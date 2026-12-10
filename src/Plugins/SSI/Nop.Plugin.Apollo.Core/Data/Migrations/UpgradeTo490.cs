using Nop.Core;
using Nop.Data;
using Nop.Data.Migrations;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Stores;

using FluentMigrator;

namespace Nop.Plugin.Apollo.Core.Data.Migrations;

[NopMigration("2025/11/05 00:00:00", "Apollo Appointments - Upgrade to v4.9", MigrationProcessType.Update)]
public class UpgradeTo490 : AutoReversingMigration
{

    protected IMigrationManager _migrationManager;
    protected ISettingService _settingService;
    protected IStoreService _storeService;
    protected IStoreContext _storeContext;
    protected ILocalizationService _localizationService;

    public UpgradeTo490(IMigrationManager migrationManager,
        ISettingService settingService,
        IStoreService storeService,
        IStoreContext storeContext,
        ILocalizationService localizationService)
    {
        _migrationManager = migrationManager;
        _settingService = settingService;
        _storeService = storeService;
        _storeContext = storeContext;
        _localizationService = localizationService;
    }

    /// <summary>
    /// Collect the UP migration expressions
    /// </summary>
    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        var localeResources = new Dictionary<string, string>
        {

        };

        _localizationService.AddOrUpdateLocaleResource(localeResources);
    }
}
