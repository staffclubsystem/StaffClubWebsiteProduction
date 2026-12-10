using Nop.Core.Domain.Customers;
using Nop.Plugin.Apollo.Core.Infrastructure;
using Nop.Services.Security;

namespace Nop.Plugin.Apollo.ClubSystem.Infrastructure;

public class EVoucherPermissionConfigManager : IPermissionConfigManager
{
    public IList<PermissionConfig> AllConfigs => new List<PermissionConfig>
    {
        new("Admin area. Manage eVouchers",
            EVoucherDefaults.ManageEVouchersPermission,
            nameof(StandardPermission.Catalog),
            NopCustomerDefaults.AdministratorsRoleName),
        new("Admin area. Manage Office Payments report",
            ClubReportDefaults.ManageOfficePaymentsPermission,
            nameof(StandardPermission.Reports),
            NopCustomerDefaults.AdministratorsRoleName),
        new("Admin area. Manage Accounts report",
            ClubReportDefaults.ManageAccountsReportPermission,
            nameof(StandardPermission.Reports),
            NopCustomerDefaults.AdministratorsRoleName)
    };
}

public static class ClubReportDefaults
{
    public const string OfficePaymentsMenuSystemName = "ClubSystem.OfficePaymentsReport";
    public const string AccountsReportMenuSystemName = "ClubSystem.AccountsReport";

    public const string ManageOfficePaymentsPermission = "Apollo.ClubSystem.ManageOfficePaymentsReport";
    public const string ManageAccountsReportPermission = "Apollo.ClubSystem.ManageAccountsReport";
}
