namespace Nop.Plugin.Apollo.Core.Infrastructure;

/// <summary>
/// Work Location depot entries stored as Nop <see cref="Nop.Core.Domain.Directory.Country"/> rows
/// with <c>AllowsShipping</c> enabled (legacy parity: GetAllCountriesForShipping).
/// </summary>
public static class WorkLocationDepotDefaults
{
    /// <summary>Reserved numeric ISO range for seeded work-location depot rows (not real countries).</summary>
    public const int NumericIsoCodeMin = 9901;

    /// <summary>Reserved numeric ISO range for seeded work-location depot rows (not real countries).</summary>
    public const int NumericIsoCodeMax = 9999;

    public static IReadOnlyList<WorkLocationDepotDefinition> Depots { get; } =
    [
        new("Homebush depot", "H1", "HBD", 9901, 1),
        new("Newcastle depot", "N1", "NCD", 9902, 2),
        new("Silverwater depot", "S1", "SWD", 9903, 3),
        new("Parramatta depot", "P1", "PRD", 9904, 4),
        new("Port Macquarie depot", "M1", "PMD", 9905, 5),
        new("Wollongong depot", "W1", "WLD", 9906, 6),
    ];

    public static bool IsReservedDepotNumericIsoCode(int numericIsoCode) =>
        numericIsoCode is >= NumericIsoCodeMin and <= NumericIsoCodeMax;

    public static bool IsDepotName(string? name) =>
        !string.IsNullOrWhiteSpace(name) &&
        Depots.Any(d => d.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}

public sealed record WorkLocationDepotDefinition(
    string Name,
    string TwoLetterIsoCode,
    string ThreeLetterIsoCode,
    int NumericIsoCode,
    int DisplayOrder);
