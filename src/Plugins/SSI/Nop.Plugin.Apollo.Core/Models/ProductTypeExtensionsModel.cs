using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Apollo.Core.Models;

#region Product Type Extension Model

public record ProductTypeExtensionBaseModel : BaseNopEntityModel
{
    public ProductTypeExtensionBaseModel()
    {
        ProductName = string.Empty;
        ProductType = string.Empty;
        AvailabilityStartDate = string.Empty;
        AvailabilityEndDate = string.Empty;
        RecordType = string.Empty;
    }

    public int ActiveStoreScopeConfiguration { get; set; }

    public int ProductId { get; set; }

    public string ProductName;

    public CoreSystemHelper.SystemMode ProductTypeId { get; set; }

    public string ProductType;

    public CoreSystemHelper.RecordType RecordTypeId { get; set; }

    public string RecordType;

    public string AvailabilityStartDate { get; set; }

    public string AvailabilityEndDate { get; set; }

    public int AvailabilityDuration { get; set; }

    public int Quantity { get; set; }

    public int DailyPurchaseLimit { get; set; }

    public int WeeklyPurchaseLimit { get; set; }

    public int MonthlyPurchaseLimit { get; set; }

    public int YearlyPurchaseLimit { get; set; }

}

public record ProductTypeExtensionModel : ProductTypeExtensionBaseModel
{
    public ProductTypeExtensionModel()
    {
        ProductName = string.Empty;
        ProductType = string.Empty;
        RecordType = string.Empty;
        AvailabilityStartDate = string.Empty;
        AvailabilityEndDate = string.Empty;
        VenueAddress = string.Empty;
        ProductTime = string.Empty;
        EventTicketDateTime = DateTime.UtcNow;
        EventTicketReportDateTime = DateTime.UtcNow;
        AvailableRecordStatus = new List<SelectListItem>();
    }

    public new int ActiveStoreScopeConfiguration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.Product")]
    public new int ProductId { get; set; }

    public new string ProductName;

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.ProductType")]
    public new CoreSystemHelper.SystemMode ProductTypeId { get; set; }

    public new string ProductType;

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.RecordType")]
    public new CoreSystemHelper.RecordType RecordTypeId { get; set; }

    public new string RecordType;

    [NopResourceDisplayName("Plugin.Apollo.EventTickets.Fields.RecordStatusId")]
    public CoreSystemHelper.RecordStatus RecordStatusId { get; set; }

    public List<SelectListItem> AvailableRecordStatus { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.AvailabilityStartDate")]
    public new string AvailabilityStartDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.AvailabilityEndDate")]
    public new string AvailabilityEndDate { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.EventTickets.Fields.EventTicketDateTime")]
    public DateTime EventTicketDateTime { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.EventTickets.Fields.EventTicketReportDateTime")]
    public DateTime EventTicketReportDateTime { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.AvailabilityDuration")]
    public new int AvailabilityDuration { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.EventTickets.Fields.ProductTime")]
    public string ProductTime { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.Quantity")]
    public new int Quantity { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.EventTickets.Settings.ProductEditor.Affiliates")]
    public bool Affiliates { get; set; }

    public string VenueAddress { get; set; }

}

#endregion

#region Product Type Extension Settings

public record ProductTypeExtensionSettingsBaseModel : BaseNopEntityModel
{
    public ProductTypeExtensionSettingsBaseModel()
    {
        ProductTypeExtension = new ProductTypeExtensionModel();
        AvailableProducts = new List<SelectListItem>();
        AvailableProductTypes = new List<SelectListItem>();
        AvailableRecordTypes = new List<SelectListItem>();
        ProductName = string.Empty;
        ProductType = string.Empty;
        RecordType = string.Empty;
    }

    public IList<SelectListItem> AvailableProducts { get; set; }
    public string ProductName { get; set; }

    public IList<SelectListItem> AvailableProductTypes { get; set; }
    public string ProductType { get; set; }

    public IList<SelectListItem> AvailableRecordTypes { get; set; }
    public string RecordType { get; set; }

    public ProductTypeExtensionModel ProductTypeExtension { get; set; }

}

public record ProductTypeExtensionSettingsModel : ProductTypeExtensionSettingsBaseModel
{
    public ProductTypeExtensionSettingsModel()
    {
        ProductTypeExtension = new ProductTypeExtensionModel();
        AvailableProducts = new List<SelectListItem>();
        AvailableProductTypes = new List<SelectListItem>();
        AvailableRecordTypes = new List<SelectListItem>();
        ProductName = string.Empty;
        ProductType = string.Empty;
        RecordType = string.Empty;
    }


    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.Fields.Product")]
    public new IList<SelectListItem> AvailableProducts { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.Fields.ProductType")]
    public new IList<SelectListItem> AvailableProductTypes { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.ProductTypeExtensionSettings.Fields.RecordType")]
    public new IList<SelectListItem> AvailableRecordTypes { get; set; }

}

#endregion

#region Product Type Extension Search Settings

public record ProductTypeExtensionSettingsSearchBaseModel : BaseSearchModel
{
    public ProductTypeExtensionSettingsSearchBaseModel()
    {
        SearchProductName = string.Empty;
    }

    public string SearchProductName { get; set; }

    public int ProductId { get; set; }

    public int ProductTypeId { get; set; }

}

public record ProductTypeExtensionSettingsSearchModel : ProductTypeExtensionSettingsSearchBaseModel
{
    public ProductTypeExtensionSettingsSearchModel()
    {
        SearchProductName = string.Empty;
    }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.SearchProductName")]
    public new string SearchProductName { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.Fields.Product")]
    public new int ProductId { get; set; }

    [NopResourceDisplayName("Plugin.Apollo.Core.ProductTypeExtensionSettings.Fields.ProductType")]
    public new int ProductTypeId { get; set; }

}

public partial record ProductTypeExtensionSettingsListModel : BasePagedListModel<ProductTypeExtensionModel>
{
}

#endregion