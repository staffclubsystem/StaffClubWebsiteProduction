using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Factories;

public interface IEVoucherModelFactory
{
    Task<EVoucherPageModel> PreparePageModelAsync(EVoucherSearchModel searchModel);

    Task<EVoucherListModel> PrepareListModelAsync(EVoucherSearchModel searchModel);
}
