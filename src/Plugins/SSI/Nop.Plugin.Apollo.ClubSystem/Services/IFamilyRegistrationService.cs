namespace Nop.Plugin.Apollo.ClubSystem.Services;

/// <summary>
/// Family registration age calculation and Adult/Child line formatting.
/// </summary>
public interface IFamilyRegistrationService
{
    /// <summary>
    /// Calculates age as of the party cutoff date.
    /// </summary>
    int CalculateAge(DateTime birthDate, DateTime partyCutOffDate);

    /// <summary>
    /// Builds an Adult: line for the given display name.
    /// </summary>
    Task<string> BuildAdultLineAsync(string name);

    /// <summary>
    /// Builds a Child: or Adult: line from name, sex (M/F), and date of birth.
    /// Over-cutoff children become Adult lines.
    /// </summary>
    Task<string> BuildChildLineAsync(string name, string sexCode, DateTime birthDate);

    /// <summary>
    /// Returns the current customer's display name for Add Me.
    /// </summary>
    Task<string> GetCurrentCustomerDisplayNameAsync();
}
