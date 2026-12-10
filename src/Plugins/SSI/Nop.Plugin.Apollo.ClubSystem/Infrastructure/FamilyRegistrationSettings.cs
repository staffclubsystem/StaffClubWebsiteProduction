using Nop.Core.Configuration;

namespace Nop.Plugin.Apollo.ClubSystem.Settings;

/// <summary>
/// Family registration cutoff settings (Kids Christmas Party).
/// </summary>
public class FamilyRegistrationSettings : ISettings
{
    public FamilyRegistrationSettings()
    {
        ChildCutoffYears = 11;
        PartyCutOffDateUtc = new DateTime(2026, 11, 13, 9, 0, 0, DateTimeKind.Utc);
    }

    /// <summary>
    /// Max age (years) stored as Child. Age greater than this uses Adult format.
    /// </summary>
    public int ChildCutoffYears { get; set; }

    /// <summary>
    /// Party as-of date used when calculating child age (UTC).
    /// </summary>
    public DateTime PartyCutOffDateUtc { get; set; }
}
