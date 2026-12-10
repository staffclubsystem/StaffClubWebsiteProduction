namespace Nop.Plugin.Apollo.ClubSystem.Infrastructure;

public static class ClubMembershipDefaults
{
    public const string CustomerTableName = "Customer";
    public const string MemberServiceNumberColumnName = "MemberServiceNumber";
    public const string ClearTextPasswordAttribute = "ClearTextPassword";
    public const string EmailCustomerIdAttribute = "ClubMembership.EmailCustomerId";

    public const string MemberRoleSystemName = "Member";
    public const string AssociateMemberRoleSystemName = "Associate Member";

    public const string ManageClubMembershipPermission = "Apollo.ClubSystem.ManageClubMembership";

    public const string AccountRequestTemplateName = "Customer.AccountRequest";
    public const string WelcomeMessageTemplateName = "Customer.WelcomeMessage";

    public const string MakeMemberActionName = "MakeMember";
    public const string MakeAssociateActionName = "MakeAssociate";
    public const string DeleteRequestActionName = "DeleteRequest";

    public const string MembershipRequestRouteName = "ClubMembership.MembershipRequest";

    public const string HrActivityWorksheetName = "CLUBWEB 1";
    public const string HrDetailsWorksheetName = "GMCLUBLB 1";

    public const string HrImportActivityLogKeyword = "MembershipUpdate";
}
