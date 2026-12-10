using Nop.Core;

namespace Nop.Plugin.Apollo.Core.Domain;

public partial class ProductOrderMapping : BaseEntity
{

    #region Properties

    /// <summary>
    /// Gets or sets the accommodation availability identifier
    /// </summary>
    public int ProductAvailabilityId { get; set; }

    /// <summary>
    /// Gets or sets the order item identifier
    /// </summary>
    public int OrderItemId { get; set; }

    /// <summary>
    /// Gets or sets the shopping cart item identifier
    /// </summary>
    public int ShoppingCartItemId { get; set; }

    /// <summary>
    /// Gets or sets the mapping status
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// Gets or sets the deleted flag
    /// </summary>
    public bool IsDeleted { get; set; }

    #endregion

}
