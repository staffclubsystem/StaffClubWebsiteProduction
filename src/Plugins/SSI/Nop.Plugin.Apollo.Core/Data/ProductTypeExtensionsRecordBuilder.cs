using Nop.Data.Mapping.Builders;

using FluentMigrator.Builders.Create.Table;

using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Data;

public partial class ProductTypeExtensionRecordBuilder : NopEntityBuilder<ProductTypeExtension>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(ProductTypeExtension.ProductId)).AsInt32().NotNullable()
            .WithColumn(nameof(ProductTypeExtension.ProductTypeId)).AsInt32().NotNullable()
            .WithColumn(nameof(ProductTypeExtension.RecordTypeId)).AsInt32().NotNullable()
            .WithColumn(nameof(ProductTypeExtension.RecordStatusId)).AsInt32().NotNullable()
            .WithColumn(nameof(ProductTypeExtension.ProductTime)).AsString(128).Nullable();
    }
}