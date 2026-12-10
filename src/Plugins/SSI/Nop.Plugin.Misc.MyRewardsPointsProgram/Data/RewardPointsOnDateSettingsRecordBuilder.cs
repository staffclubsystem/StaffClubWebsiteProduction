using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using Nop.Plugin.Misc.MyRewardsPointsProgram.Domain;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Data
{
    /// <summary>
    /// Represents map configuration for RewardPointsOnDateSettings class 
    /// </summary>
    public class RewardPointsOnDateSettingsRecordBuilder : NopEntityBuilder<RewardPointsOnDateSettings>
    {
        public override void MapEntity(CreateTableExpressionBuilder table)
        {
            table
                .WithColumn(nameof(RewardPointsOnDateSettings.AwardingDateUtc))
                .AsDateTime2()
                .WithColumn(nameof(RewardPointsOnDateSettings.Message))
                .AsString(256)
                .Nullable();
        }
    }
}