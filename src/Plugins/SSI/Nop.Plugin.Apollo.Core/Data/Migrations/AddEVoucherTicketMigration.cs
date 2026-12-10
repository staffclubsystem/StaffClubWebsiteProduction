using FluentMigrator;
using Nop.Data.Extensions;
using Nop.Data.Mapping;
using Nop.Data.Migrations;
using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Data.Migrations;

/// <summary>
/// Creates ApolloTicket when missing. Safe if ClubSystem already created the table.
/// </summary>
[NopSchemaMigration("2026-08-10 12:00:00", "Apollo.Core ApolloTicket eVoucher inventory")]
public class AddEVoucherTicketMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        var tableName = NameCompatibilityManager.GetTableName(typeof(Ticket));
        if (Schema.Table(tableName).Exists())
            return;

        Create.TableFor<Ticket>();
    }
}
