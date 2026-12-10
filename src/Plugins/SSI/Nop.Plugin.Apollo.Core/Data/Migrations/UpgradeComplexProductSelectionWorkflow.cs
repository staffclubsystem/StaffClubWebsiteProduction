using FluentMigrator;
using Nop.Core;
using Nop.Data;
using Nop.Data.Extensions;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Data.Migrations;

/// <summary>
/// Adds persistent one-time handoffs for plugin-owned specialised product selection journeys.
/// </summary>
[NopMigration("2026/07/22 00:00:00", "Apollo Core - special product selection workflow", MigrationProcessType.Update)]
public class UpgradeComplexProductSelectionWorkflow : AutoReversingMigration
{
    /// <inheritdoc />
    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        if (!Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(ComplexProductSelectionHandoff))).Exists())
            Create.TableFor<ComplexProductSelectionHandoff>();
    }
}
