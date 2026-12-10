using Nop.Core.Configuration;

namespace Nop.Plugin.Apollo.ClubSystem.Infrastructure;

public class ClubMembershipSettings : ISettings
{
    public int NextAssociateMsn { get; set; } = 100000;

    public bool HrImportUseCustomerDetailsSheet { get; set; }

    public bool HrImportCheckRoles { get; set; }

    public int HrImportMaxMembers { get; set; } = 99999;
}
