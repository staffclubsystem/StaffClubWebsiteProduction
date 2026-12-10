using System.Security.Cryptography;
using Nop.Data;
using Nop.Plugin.Apollo.Core.Domain;

namespace Nop.Plugin.Apollo.Core.Services;

/// <summary>
/// Resolves specialised product-selection providers and manages their single-use handoffs.
/// </summary>
public class ComplexProductSelectionService : IComplexProductSelectionService
{
    private static readonly TimeSpan _handoffLifetime = TimeSpan.FromMinutes(15);

    private readonly IRepository<ComplexProductSelectionHandoff> _handoffRepository;
    private readonly IEnumerable<IComplexProductSelectionProvider> _providers;

    public ComplexProductSelectionService(
        IRepository<ComplexProductSelectionHandoff> handoffRepository,
        IEnumerable<IComplexProductSelectionProvider> providers)
    {
        _handoffRepository = handoffRepository;
        _providers = providers;
    }

    /// <inheritdoc />
    public async Task<ComplexProductSelectionLaunch?> TryCreateLaunchAsync(ComplexProductSelectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.ProductId <= 0 || request.MemberCustomerId <= 0 || request.InitiatingCustomerId <= 0 ||
            request.StoreId <= 0 || string.IsNullOrWhiteSpace(request.SourceSystemName) ||
            !IsSafeLocalReturnUrl(request.ReturnUrl))
        {
            return null;
        }

        foreach (var provider in _providers
                     .Where(provider => !string.IsNullOrWhiteSpace(provider.SystemName))
                     .OrderBy(provider => provider.Priority)
                     .ThenBy(provider => provider.SystemName, StringComparer.Ordinal))
        {
            if (!await provider.CanHandleAsync(request))
                continue;

            var handoff = new ComplexProductSelectionHandoff
            {
                Token = CreateToken(),
                ProviderSystemName = provider.SystemName,
                ProductId = request.ProductId,
                ProductVariantId = request.ProductVariantId.GetValueOrDefault(),
                MemberCustomerId = request.MemberCustomerId,
                InitiatingCustomerId = request.InitiatingCustomerId,
                StoreId = request.StoreId,
                ReturnUrl = request.ReturnUrl,
                SourceSystemName = request.SourceSystemName,
                ExpiresUtc = DateTime.UtcNow.Add(_handoffLifetime)
            };

            await _handoffRepository.InsertAsync(handoff);

            var launchUrl = await provider.CreateLaunchUrlAsync(handoff);
            if (!string.IsNullOrWhiteSpace(launchUrl))
                return new ComplexProductSelectionLaunch(provider.SystemName, launchUrl);

            handoff.CancelledUtc = DateTime.UtcNow;
            await _handoffRepository.UpdateAsync(handoff);
            return null;
        }

        return null;
    }

    /// <inheritdoc />
    public async Task<ComplexProductSelectionHandoff?> GetActiveHandoffAsync(string token, string providerSystemName)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(providerSystemName))
            return null;

        var handoff = (await _handoffRepository.Table
            .Where(record => record.Token == token && record.ProviderSystemName == providerSystemName)
            .OrderByDescending(record => record.Id)
            .Take(1)
            .ToListAsync())
            .FirstOrDefault();

        if (handoff == null || handoff.ExpiresUtc <= DateTime.UtcNow || handoff.CompletedUtc.HasValue || handoff.CancelledUtc.HasValue)
            return null;

        return handoff;
    }

    /// <inheritdoc />
    public async Task<string?> CompleteAsync(string token, string providerSystemName)
    {
        var handoff = await GetActiveHandoffAsync(token, providerSystemName);
        if (handoff == null)
            return null;

        handoff.CompletedUtc = DateTime.UtcNow;
        await _handoffRepository.UpdateAsync(handoff);
        return handoff.ReturnUrl;
    }

    /// <inheritdoc />
    public async Task CancelAsync(string token, string providerSystemName)
    {
        var handoff = await GetActiveHandoffAsync(token, providerSystemName);
        if (handoff == null)
            return;

        handoff.CancelledUtc = DateTime.UtcNow;
        await _handoffRepository.UpdateAsync(handoff);
    }

    private static string CreateToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
    }

    private static bool IsSafeLocalReturnUrl(string returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl) || !returnUrl.StartsWith('/') ||
            returnUrl.StartsWith("//", StringComparison.Ordinal) || returnUrl.StartsWith("/\\", StringComparison.Ordinal) ||
            returnUrl.IndexOf('\\') >= 0)
        {
            return false;
        }

        return Uri.TryCreate(returnUrl, UriKind.Relative, out _);
    }
}
