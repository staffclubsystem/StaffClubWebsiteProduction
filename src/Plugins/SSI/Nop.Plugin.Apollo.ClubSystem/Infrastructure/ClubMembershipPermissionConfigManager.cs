using Nop.Core.Domain.Customers;
using Nop.Services.Security;

namespace Nop.Plugin.Apollo.ClubSystem.Infrastructure;

public class ClubMembershipPermissionConfigManager : IPermissionConfigManager
{
    public IList<PermissionConfig> AllConfigs => new List<PermissionConfig>
    {
        new("Admin area. Manage club membership portal",
            ClubMembershipDefaults.ManageClubMembershipPermission,
            nameof(StandardPermission.Customers),
            NopCustomerDefaults.AdministratorsRoleName)
    };
}
