using Nop.Core.Configuration;

namespace Nop.Plugin.MultiFactorAuth.GoogleAuthenticator.Settings;

/// <summary>
/// Represents settings of the GoogleAuthenticatorMethod
/// </summary>
public class GoogleAuthenticatorSettings : ISettings
{
    /// <summary>
    /// Gets or sets the number of pixels per module
    /// </summary>
    public int QRPixelsPerModule { get; set; }

    /// <summary>
    /// Gets or sets business prefix
    /// </summary>
    public string BusinessPrefix { get; set; }

    /// <summary>
    /// Gets or sets trusted device for days 
    /// </summary>
    public int TrustedDeviceDays { get; set; } = 2;
}