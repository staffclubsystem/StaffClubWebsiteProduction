using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.POS.Domain;

namespace Nop.Plugin.Apollo.POS.Data.Migrations;

[NopMigration("2026/08/09 00:00:00", "Apollo POS deposit orders and transaction ledger", MigrationProcessType.Update)]
public sealed class DepositPaymentMigration : Migration
{
    public override void Up()
    {

        if (!Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(DepositOrder))).Exists())
        {
            Create.Table("ApolloPOS_DepositOrder")
               .WithColumn("Id").AsInt32().PrimaryKey().Identity()
               .WithColumn("OrderId").AsInt32().NotNullable().Unique()
               .WithColumn("OrderTotal").AsDecimal(18, 4).NotNullable()
               .WithColumn("RequiredDeposit").AsDecimal(18, 4).NotNullable()
               .WithColumn("AmountPaid").AsDecimal(18, 4).NotNullable()
               .WithColumn("BalanceDue").AsDecimal(18, 4).NotNullable()
               .WithColumn("Status").AsString(32).NotNullable()
               .WithColumn("CreatedOnUtc").AsDateTime2().NotNullable()
               .WithColumn("UpdatedOnUtc").AsDateTime2().NotNullable();
        }
        else
        {

        }

        if (!Schema.Schema("dbo").Table(NameCompatibilityManager.GetTableName(typeof(DepositTransaction))).Exists())
        {
            Create.Table("ApolloPOS_DepositTransaction")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("OrderId").AsInt32().NotNullable()
                .WithColumn("TransactionGuid").AsGuid().NotNullable().Unique()
                .WithColumn("PaymentKind").AsString(16).NotNullable()
                .WithColumn("Amount").AsDecimal(18, 4).NotNullable()
                .WithColumn("Status").AsString(16).NotNullable()
                .WithColumn("PaymentMethodSystemName").AsString(400).NotNullable()
                .WithColumn("ProviderTransactionId").AsString(400).NotNullable()
                .WithColumn("ProviderTransactionResult").AsString(int.MaxValue).Nullable()
                .WithColumn("CreatedOnUtc").AsDateTime2().NotNullable();

            Create.Index("IX_ApolloPOS_DepositTransaction_OrderId")
                .OnTable("ApolloPOS_DepositTransaction")
                .OnColumn("OrderId").Ascending();
        }
        else
        {

        }
    }

    public override void Down()
    {
        var tableName = NameCompatibilityManager.GetTableName(typeof(DepositTransaction));
        if (Schema.Schema("dbo").Table(tableName).Exists())
            Delete.Table(tableName);

        tableName = NameCompatibilityManager.GetTableName(typeof(DepositOrder));
        if (Schema.Schema("dbo").Table(tableName).Exists())
            Delete.Table(tableName);
    }
}
