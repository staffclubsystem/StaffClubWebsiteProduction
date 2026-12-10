using FluentMigrator.Builders.Create.Table;
using Nop.Data.Mapping.Builders;
using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Data;

/// <summary>
/// Maps the persistent special-product selection handoff table.
/// </summary>
public class ComplexProductSelectionHandoffRecordBuilder : NopEntityBuilder<ComplexProductSelectionHandoff>
{
    /// <inheritdoc />
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(ComplexProductSelectionHandoff.Token)).AsString(128).NotNullable()
            .WithColumn(nameof(ComplexProductSelectionHandoff.ProviderSystemName)).AsString(200).NotNullable()
            .WithColumn(nameof(ComplexProductSelectionHandoff.SourceSystemName)).AsString(200).NotNullable()
            .WithColumn(nameof(ComplexProductSelectionHandoff.ReturnUrl)).AsString(2048).NotNullable()
            .WithColumn(nameof(ComplexProductSelectionHandoff.ExpiresUtc)).AsDateTime2().NotNullable()
            .WithColumn(nameof(ComplexProductSelectionHandoff.CompletedUtc)).AsDateTime2().Nullable()
            .WithColumn(nameof(ComplexProductSelectionHandoff.CancelledUtc)).AsDateTime2().Nullable();
    }
}
