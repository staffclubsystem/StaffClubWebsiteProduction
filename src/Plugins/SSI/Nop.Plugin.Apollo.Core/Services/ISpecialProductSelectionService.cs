using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Describes a POS request to start a specialised product-selection journey.
/// </summary>
public sealed record ComplexProductSelectionRequest(
    int ProductId,
    int? ProductVariantId,
    int MemberCustomerId,
    int InitiatingCustomerId,
    int StoreId,
    string ReturnUrl,
    string SourceSystemName);

/// <summary>
/// Represents the launch target returned to POS when an active provider claims a product.
/// </summary>
public sealed record ComplexProductSelectionLaunch(
    string ProviderSystemName,
    string LaunchUrl);

/// <summary>
/// Allows a plugin to claim and host a specialised product-selection journey.
/// </summary>
public interface IComplexProductSelectionProvider
{
    /// <summary>
    /// Gets the unique system name of the provider plugin.
    /// </summary>
    string SystemName { get; }

    /// <summary>
    /// Gets the order in which providers are evaluated. Lower values are evaluated first.
    /// </summary>
    int Priority { get; }

    /// <summary>
    /// Determines whether this provider owns the selection experience for the requested product.
    /// </summary>
    Task<bool> CanHandleAsync(ComplexProductSelectionRequest request);

    /// <summary>
    /// Creates the provider-owned launch URL for a Core-created opaque handoff.
    /// </summary>
    Task<string> CreateLaunchUrlAsync(ComplexProductSelectionHandoff handoff);
}

/// <summary>
/// Coordinates generic special-product selection providers and secure, one-time handoffs.
/// </summary>
public interface IComplexProductSelectionService
{
    /// <summary>
    /// Tries to create a specialised selection launch for a product. Returns null when no provider claims it.
    /// </summary>
    Task<ComplexProductSelectionLaunch?> TryCreateLaunchAsync(ComplexProductSelectionRequest request);

    /// <summary>
    /// Gets an active handoff only when it belongs to the requesting provider and has not expired or completed.
    /// </summary>
    Task<ComplexProductSelectionHandoff?> GetActiveHandoffAsync(string token, string providerSystemName);

    /// <summary>
    /// Marks a provider-owned handoff complete and returns its validated local return URL.
    /// </summary>
    Task<string?> CompleteAsync(string token, string providerSystemName);

    /// <summary>
    /// Marks a provider-owned handoff cancelled, preventing later completion.
    /// </summary>
    Task CancelAsync(string token, string providerSystemName);
}
