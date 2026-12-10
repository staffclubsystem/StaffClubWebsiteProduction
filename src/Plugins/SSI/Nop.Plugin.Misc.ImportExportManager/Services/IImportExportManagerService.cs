namespace Nop.Plugin.Misc.ImportExportManager.Services;

/// <summary>
/// Represents service shipping by weight service
/// </summary>
public partial interface IImportExportManagerService
{

    #region Utility

    #endregion

    #region Methods

    /// <summary>
    /// Gets th active store scope
    /// </summary>
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result contains the current store scope
    /// </returns>
    public Task<int> GetActiveStoreScopeConfiguration();

    /// <summary>
    /// Deturmines if access is availbale using Config Keys and ACL
    /// </summary>
    /// <param name="requestedAccess">The requested permission access</param>
    /// <param name="publicKey">The license public key</param>
    /// <param name="privateKey">The license private key</param> 
    /// <returns>
    /// A task that represents the asynchronous operation
    /// The task result true if access is available of faluse otherwise
    /// </returns>
    public Task<bool> AuthorizeAsync(SystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "");

    #endregion

}
