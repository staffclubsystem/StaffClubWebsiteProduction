using Nop.Core;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Domains;

/// <summary>
/// Represents a  Microsoft Authenticator configuration
/// </summary>
public class MicrosoftAuthenticatorRecord : BaseEntity
{
    /// <summary>
    /// Gets or sets a customer identifier
    /// </summary>
    public string Customer { get; set; }

    /// <summary>
    /// Gets or sets a SecretKey identifier
    /// </summary>
    public string SecretKey { get; set; }

    /// <summary>
    /// Gets or sets a backup code  
    /// </summary>
    public string BackupCode { get; set; }

    /// <summary>
    /// Gets or sets a backup code is used or not 
    /// </summary>
    public bool BackupCodeUsed {  get; set; }
}