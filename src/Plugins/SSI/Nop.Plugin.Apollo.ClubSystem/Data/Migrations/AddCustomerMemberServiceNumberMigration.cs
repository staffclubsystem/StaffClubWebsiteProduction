using FluentMigrator;
using Nop.Data.Migrations;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;

namespace Nop.Plugin.Apollo.ClubSystem.Data.Migrations;

[NopSchemaMigration("2026-07-06 00:00:00", "Apollo.ClubSystem Customer.MemberServiceNumber")]
public class AddCustomerMemberServiceNumberMigration : ForwardOnlyMigration
{
    public override void Up()
    {
        if (!Schema.Table(ClubMembershipDefaults.CustomerTableName).Column(ClubMembershipDefaults.MemberServiceNumberColumnName).Exists())
        {
            Alter.Table(ClubMembershipDefaults.CustomerTableName)
                .AddColumn(ClubMembershipDefaults.MemberServiceNumberColumnName).AsString(10).Nullable();
        }
    }
}
