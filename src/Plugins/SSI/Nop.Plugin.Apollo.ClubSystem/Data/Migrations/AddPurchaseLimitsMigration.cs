using FluentMigrator;
using Nop.Core;
using Nop.Core.Infrastructure;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Web.Framework.Extensions;

using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.ClubSystem.Data.Migrations;

[NopSchemaMigration("2026-07-21 17:00:00", "Apollo.ClubSystem ProductTypeExtension purchase limit columns")]
public class AddPurchaseLimitsMigration : ForwardOnlyMigration
{

    public override void Up()
    {
        var tableName = NameCompatibilityManager.GetTableName(typeof(ProductTypeExtension));
        if (!Schema.Table(tableName).Exists())
            return;

        AddColumnIfMissing(tableName, nameof(ProductTypeExtension.Quantity));
        AddColumnIfMissing(tableName, nameof(ProductTypeExtension.DailyPurchaseLimit));
        AddColumnIfMissing(tableName, nameof(ProductTypeExtension.WeeklyPurchaseLimit));
        AddColumnIfMissing(tableName, nameof(ProductTypeExtension.MonthlyPurchaseLimit));
        AddColumnIfMissing(tableName, nameof(ProductTypeExtension.YearlyPurchaseLimit));

        //var localizationService = EngineContext.Current.Resolve<ILocalizationService>();    

        //var (languageId, _) = this.GetLanguageData();
            
        //localizationService.AddOrUpdateLocaleResource(new Dictionary<string, string>
        //{
        //    ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Quantity"] = "Quantity",
        //    ["Plugin.Apollo.ClubSystem.PurchaseLimits.Fields.Quantity.Hint"] = "Enter the quanaity available to purchase. Use 0 for no limit.",
        //}, languageId);
    }

    private void AddColumnIfMissing(string tableName, string columnName)
    {
        if (Schema.Table(tableName).Column(columnName).Exists())
            return;

        Alter.Table(tableName)
            .AddColumn(columnName).AsInt32().NotNullable().SetExistingRowsTo(0);
    }
}
