using FluentMigrator;

using Nop.Core;
using Nop.Data.Migrations;
using Nop.Services.Configuration;
using Nop.Services.Stores;

using Nop.Services.Localization;

namespace Nop.Plugin.Apollo.POS.Data.Migrations
{
    [NopMigration("2024/06/07 00:00:00", "AccommodationAvailability. Upgrade to v4.7.1", MigrationProcessType.Update)]
    public class UpgradeToXXXX : AutoReversingMigration
    {

        protected IMigrationManager _migrationManager;
        protected ISettingService _settingService;
        protected IStoreService _storeService;
        protected IStoreContext _storeContext;
        protected ILocalizationService _localizationService;

        public UpgradeToXXXX(IMigrationManager migrationManager,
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

        }
    }
}
