using Nop.Web.Framework.Mvc.ModelBinding;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.Core.Models;

namespace Nop.Plugin.Apollo.Reservation.Models;

public record GeneralEventProductTypeExtensionModel : ProductTypeExtensionBaseModel
{
    public GeneralEventProductTypeExtensionModel()
    {
        ProductName = string.Empty;
        ProductType = string.Empty;
        AvailabilityStartDate = string.Empty;
        AvailabilityEndDate = string.Empty;
        RecordType = string.Empty;
    }

    public new int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.ProductTypeExtensionSettings.Product")]
    public new int ProductId { get; set; }

    public new string ProductName;

    [NopResourceDisplayName("Plugin.Apollo.Reservation.ProductTypeExtensionSettings.ProductType")]
    public new CoreSystemHelper.SystemMode ProductTypeId { get; set; }

    public new string ProductType;

    [NopResourceDisplayName("Plugin.Apollo.Reservation.ProductTypeExtensionSettings.RecordType")]
    public new CoreSystemHelper.RecordType RecordTypeId { get; set; }

    public new string RecordType;

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AvailabilityStartDate")]
    public new string AvailabilityStartDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AvailabilityEndDate")]
    public new string AvailabilityEndDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.AvailabilityDuration")]
    public new int AvailabilityDuration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Reservation.Fields.Quantity")]
    public new int Quantity { get; set; }

}