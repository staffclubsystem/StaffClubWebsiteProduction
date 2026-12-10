using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Orders;

using Nop.Plugin.Apollo.Core;
using Nop.Plugin.Apollo.ClubSystem.Settings;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public partial interface IClubSystemService
{

    #region Utility

    /// <summary>
    /// Place log in system log
    /// </summary>
    public Task ApolloLogAsync(LogLevel logLevel, string shortMessage, string fullMessage = "", Customer? customer = null);

    #endregion

}