using DocumentFormat.OpenXml.Wordprocessing;
using FluentMigrator;
using Nop.Core;
using Nop.Data;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Stores;
using Nop.Web.Framework.Extensions;

namespace Nop.Plugin.Apollo.Core.Data.Migrations;

[NopMigration("2025/11/05 00:00:00", "Apollo Appointments - Add Quantity To PTE", MigrationProcessType.Update)]
public class AddQuantityToPTE : AutoReversingMigration
{

    protected IMigrationManager _migrationManager;
    protected ISettingService _settingService;
    protected IStoreService _storeService;
    protected IStoreContext _storeContext;
    protected ILocalizationService _localizationService;

    public AddQuantityToPTE(IMigrationManager migrationManager,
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

        var (languageId, _) = this.GetLanguageData();

        _localizationService.AddOrUpdateLocaleResource(new Dictionary<string, string>
        {
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Quantity"] = "Quantity",
            ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Quantity.Hint"] = "Enter the quanaity available to purchase. Use 0 for no limit.",
        }, languageId);

        //add column
        var quantityColumnName = "Quantity";

        var productTypeExtensionTableName = NameCompatibilityManager.GetTableName(typeof(ProductTypeExtension));

        if (!Schema.Table(productTypeExtensionTableName).Column(quantityColumnName).Exists())
        {
            Alter.Table(productTypeExtensionTableName)
                .AddColumn(quantityColumnName).AsInt32().NotNullable().SetExistingRowsTo(0);
        }

    }
}
