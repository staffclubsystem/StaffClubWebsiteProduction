using FluentMigrator;
using Nop.Data.Mapping;
using Nop.Data.Extensions;
using Nop.Data.Migrations;

using Nop.Plugin.Misc.MyRewardsPointsProgram.Domain;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Data
{
    [NopMigration("2020/08/12 17:20:00:1687541", "RewardPointsOnDateSettings base schema")]
    public class SchemaMigration : AutoReversingMigration
    {
        protected IMigrationManager _migrationManager;

        public SchemaMigration(IMigrationManager migrationManager)
        {
            _migrationManager = migrationManager;
        }

        public override void Up()
        {

            // Try to create database tables
            if (!Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(RewardPointsOnDateSettings))).Exists())
                Create.TableFor<RewardPointsOnDateSettings>();
            else
            {

            }
        }
    }
}