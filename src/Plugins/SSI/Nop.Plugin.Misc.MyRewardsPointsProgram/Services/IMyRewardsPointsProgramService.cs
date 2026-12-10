using System;
using System.Linq;
using System.Threading.Tasks;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Logging;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Services
{
    public partial interface IMyRewardsPointsProgramService
    {

        #region Utilities

        Task<bool> AuthorizeAsync(SystemHelper.AccessMode requestedAccess, string publicKey = "", string privateKey = "");

        Task MyRewardsPointsProgramServiceLog(LogLevel logLevel, string shortMessage, string fullMessage = "", Customer customer = null);

        Task<string> GetLocalisedShortDateFormat();

        Task<string> GetLocalisedLongDateFormat();

        Task<string> GetLocalisedDisplayLongDateFormat();

        Task<string> GetLocalisedDisplayShortDateFormat();

        public IQueryable<RewardPointsHistory> GetRewardPointsForBirthdayQueryAsync(int customerId, int? storeId, string message);

        /// <summary>
        /// Get reward points activation date
        /// </summary>
        /// <param name="settings">Reward points settings</param>
        /// <returns>Date and time or null for the instant activation</returns>
        public DateTime? GetRewardPointsActivationDate(RewardPointsSettings settings);

        #endregion
    }
}
