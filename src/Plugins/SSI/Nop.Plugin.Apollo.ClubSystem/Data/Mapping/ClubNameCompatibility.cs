using Nop.Data.Mapping;
using Nop.Plugin.Apollo.ClubSystem.Domain;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;

namespace Nop.Plugin.Apollo.ClubSystem.Data.Mapping;

public class ClubNameCompatibility : INameCompatibility
{
    public Dictionary<Type, string> TableNames => new()
    {
        { typeof(CustomerMemberServiceNumber), ClubMembershipDefaults.CustomerTableName }
    };

    public Dictionary<(Type, string), string> ColumnName => new()
    {
        { (typeof(CustomerMemberServiceNumber), nameof(CustomerMemberServiceNumber.MemberServiceNumber)), ClubMembershipDefaults.MemberServiceNumberColumnName }
    };
}
