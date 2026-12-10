using Nop.Web.Framework.Models;

using Nop.Plugin.Apollo.Core.Models;

namespace Nop.Plugin.Apollo.Reservation.Models;

public record ManagementModel : BaseNopModel
{
    public ManagementModel()
    {
        AppointmentProductDefaultSettingsModel = new AppointmentProductDefaultSettingsModel();
        AppointmentProductSettingsSearchModel = new AppointmentProductSettingsSearchModel();
        AppointmentProductConfigurationSearchModel = new AppointmentProductConfigurationSearchModel();

        GeneralEventProductDefaultSettingsModel = new GeneralEventProductDefaultSettingsModel();
        GeneralEventProductSettingsSearchModel = new GeneralEventProductSettingsSearchModel();

        ProductTypeExtensionSettingsSearchModel = new Core.Models.ProductTypeExtensionSettingsSearchModel();
    }

    public int ActiveStoreScopeConfiguration { get; set; }

    public AppointmentProductDefaultSettingsModel AppointmentProductDefaultSettingsModel { get; set; }

    public AppointmentProductSettingsSearchModel AppointmentProductSettingsSearchModel { get; set; }

    public AppointmentProductConfigurationSearchModel AppointmentProductConfigurationSearchModel { get; set; }

    public GeneralEventProductDefaultSettingsModel GeneralEventProductDefaultSettingsModel { get; set; }

    public GeneralEventProductSettingsSearchModel GeneralEventProductSettingsSearchModel { get; set; }

    public ProductTypeExtensionSettingsSearchModel ProductTypeExtensionSettingsSearchModel { get; set; }

}
