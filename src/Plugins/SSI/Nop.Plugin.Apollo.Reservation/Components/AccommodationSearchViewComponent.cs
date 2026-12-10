using Microsoft.AspNetCore.Mvc;

using Nop.Web.Framework.Components;

using Nop.Plugin.Apollo.Reservation.Factories;

namespace Nop.Plugin.Apollo.Reservation.Components;

[ViewComponent(Name = "AccommodationSearch")]
public class AccommodationSearchViewComponent : NopViewComponent
{
    protected readonly IAccommodationSearchModelFactory _accommodationSearchModelFactory;

    public AccommodationSearchViewComponent(IAccommodationSearchModelFactory accommodationSearchModelFactory)
    {
        _accommodationSearchModelFactory = accommodationSearchModelFactory;
    }
    public async Task<IViewComponentResult> InvokeAsync(int productId, DateTime? startDate, DateTime? endDate, int roomTypeId)
    { 
        var model = await _accommodationSearchModelFactory.PrepareAccommodationSearchModel(productId, startDate, endDate, roomTypeId);
        return View("~/Plugins/SSI.Apollo.Reservation/Views/FrontView/Shared/Components/AccommodationSearch/Default.cshtml", model);
    }
}
