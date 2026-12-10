using Nop.Plugin.Apollo.Core.Areas.Admin.Models;

namespace Nop.Plugin.Apollo.Core.Areas.Admin.Factories;

public partial interface IPurchaseLimitAdminModelFactory
{
    Task<PurchaseLimitAdminModel> PreparePurchaseLimitAdminModelAsync(int productId);
}
