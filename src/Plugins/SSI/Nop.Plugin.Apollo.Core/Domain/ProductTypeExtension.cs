using Nop.Core;

namespace Nop.Plugin.Apollo.Core.Domain;

public class ProductTypeExtension : BaseEntity
{
    public ProductTypeExtension()
    {
        ProductTime = string.Empty;
    }

    #region Properties

    /// <summary>
    /// Gets or sets the ProductId for the product these settings extend
    /// </summary>

    public int ProductId { get; set; }

    /// <summary>
    /// Gets or sets the Product Type for the product these settings extend
    /// </summary>

    public CoreSystemHelper.SystemMode ProductTypeId { get; set; }

    /// <summary>
    /// Gets or sets the Record Type for the product these settings extend
    /// </summary>

    public CoreSystemHelper.RecordType RecordTypeId { get; set; }

    /// <summary>
    /// Gets or sets the Record Status for the product these settings extend
    /// </summary>

    public CoreSystemHelper.RecordStatus RecordStatusId { get; set; }

    /// <summary>
    /// Gets or sets the start time for this availability
    /// </summary>
    /// 
    public DateTime AvailabilityStartDate { get; set; }

    /// <summary>
    /// Gets or sets the end time for this availability
    /// </summary>
    public DateTime AvailabilityEndDate { get; set; }

    /// <summary>
    /// Gets or sets duration for slots
    /// </summary>
    public int AvailabilityDuration { get; set; }

    /// <summary>
    /// Gets or sets the Product Time (Doors field for Event Tickets Plugin)
    /// </summary>
    public string ProductTime { get; set; }

    /// <summary>
    /// Gets or sets duration for slots
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    ///     Gets or sets the purchase limit for a day
    /// </summary>
    public int DailyPurchaseLimit { get; set; }

    /// <summary>
    ///     Gets or sets the purchase limit for a week
    /// </summary>
    public int WeeklyPurchaseLimit { get; set; }

    /// <summary>
    ///     Gets or sets the purchase limit for a month
    /// </summary>
    public int MonthlyPurchaseLimit { get; set; }

    /// <summary>
    ///     Gets or sets the purchase limit for a year
    /// </summary>
    public int YearlyPurchaseLimit { get; set; }

    #endregion

}