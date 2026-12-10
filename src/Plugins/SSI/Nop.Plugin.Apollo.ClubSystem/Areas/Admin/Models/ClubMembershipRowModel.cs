using Nop.Web.Framework.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models;

public partial record ClubMembershipSearchModel : BaseSearchModel
{
    public string SearchFirstName { get; set; }
    public string SearchLastName { get; set; }
    public string SearchMemberServiceNumber { get; set; }
    public string SearchEmail { get; set; }
}

public partial record ClubMembershipRowModel : BaseNopEntityModel
{
    public string Email { get; set; }
    public string FullName { get; set; }
    public string MemberServiceNumber { get; set; }
    public bool Active { get; set; }
    public DateTime CreatedOn { get; set; }
}

public partial record ClubMembershipListModel : BaseNopModel
{
    public ClubMembershipSearchModel SearchModel { get; set; } = new();
}

public partial record ClubMembershipRowListModel : BasePagedListModel<ClubMembershipRowModel>
{
}
