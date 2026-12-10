using Nop.Data.Mapping.Builders;

using FluentMigrator.Builders.Create.Table;

using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Data;

public class ProductAvailabilityRecordBuilder : NopEntityBuilder<ProductAvailability>
{
    public override void MapEntity(CreateTableExpressionBuilder table)
    {
        table
            .WithColumn(nameof(ProductAvailability.RelatedDate)).AsDateTime2()
            .WithColumn(nameof(ProductAvailability.EndDate)).AsDateTime2()
            .WithColumn(nameof(ProductAvailability.ProductCost)).AsDecimal(18, 4)
            .WithColumn(nameof(ProductAvailability.OrderItemId)).AsInt32().Nullable()
            .WithColumn(nameof(ProductAvailability.Description)).AsString(256).Nullable()
            .WithColumn(nameof(ProductAvailability.Note)).AsString(256).Nullable()
            .WithColumn(nameof(ProductAvailability.WaitingList)).AsString(256).Nullable();
    }
}