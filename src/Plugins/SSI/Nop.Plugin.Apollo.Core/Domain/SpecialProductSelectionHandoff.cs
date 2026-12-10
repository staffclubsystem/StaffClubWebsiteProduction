using Nop.Core;

namespace Nop.Plugin.Apollo.Core.Domain;

/// <summary>
/// Persists a single-use, provider-owned special-product selection handoff.
/// </summary>
public class ComplexProductSelectionHandoff : BaseEntity
{
    /// <summary>
    /// Gets or sets the cryptographically random browser token.
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the system name of the plugin that owns the selection journey.
    /// </summary>
    public string ProviderSystemName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the selected parent product identifier.
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// Gets or sets the selected product variant identifier, when the POS selected a variant.
    /// </summary>
    public int ProductVariantId { get; set; }

    /// <summary>
    /// Gets or sets the customer whose cart will receive the specialised product.
    /// </summary>
    public int MemberCustomerId { get; set; }

    /// <summary>
    /// Gets or sets the staff or operator customer that initiated the selection.
    /// </summary>
    public int InitiatingCustomerId { get; set; }

    /// <summary>
    /// Gets or sets the store context in which the handoff was initiated.
    /// </summary>
    public int StoreId { get; set; }

    /// <summary>
    /// Gets or sets the trusted local return URL supplied by POS.
    /// </summary>
    public string ReturnUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the source system that requested the handoff.
    /// </summary>
    public string SourceSystemName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC timestamp at which this handoff expires.
    /// </summary>
    public DateTime ExpiresUtc { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp at which this handoff completed.
    /// </summary>
    public DateTime? CompletedUtc { get; set; }

    /// <summary>
    /// Gets or sets the UTC timestamp at which this handoff was cancelled.
    /// </summary>
    public DateTime? CancelledUtc { get; set; }
}
