using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Factories;

public interface IClubMembershipModelFactory
{
    Task<ClubMembershipListModel> PrepareListModelAsync(ClubMembershipSearchModel searchModel);

    Task<ClubMembershipRowListModel> PrepareRequestListModelAsync(ClubMembershipSearchModel searchModel);

    Task<ClubMembershipRowListModel> PrepareInactiveListModelAsync(ClubMembershipSearchModel searchModel);

    Task<ClubMembershipRowListModel> PrepareActiveListModelAsync(ClubMembershipSearchModel searchModel);
}
