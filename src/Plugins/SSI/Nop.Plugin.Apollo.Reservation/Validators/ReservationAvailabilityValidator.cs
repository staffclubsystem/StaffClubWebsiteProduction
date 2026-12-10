using Nop.Core.Domain.Customers;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Web.Framework.Validators;

using Nop.Plugin.Apollo.Reservation.Models;

namespace Nop.Plugin.Apollo.Reservation.Validators;

public partial class ReservationAvailabilityValidator : BaseNopValidator<AccommodationModel>
{
    public ReservationAvailabilityValidator(ILocalizationService localizationService, 
        IStateProvinceService stateProvinceService,
        CustomerSettings customerSettings)
    {

    }
}