using Nop.Core.Configuration;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram
{
    /// <summary>
    /// Represents my rewards points settings
    /// </summary>

    public class MyRewardsPointsProgramSettings : ISettings
    {
        public MyRewardsPointsProgramSettings()
        {
            Enabled = false;
            ErrorLogging = false;
            PublicKey = string.Empty;
            PrivateKey = string.Empty;
        }

        public bool Enabled { get; set; }

        public bool ErrorLogging { get; set; }

        /// <summary>
        /// Gets or sets the License Public Key
        /// </summary>
        public string PublicKey { get; set; }

        /// <summary>
        /// Gets or sets the License Private Key
        /// </summary>
        public string PrivateKey { get; set; }
    }

    public class RewardPointsSettings : ISettings
    {
        /// <summary>
        /// Gets or sets a value indicating whether reward points program is enabled
        /// </summary>
        public bool IsEnabled { get; set; }

        /// <summary>
        /// Gets or sets a number of awarded points
        /// </summary>
        public int Points { get; set; }

        /// <summary>
        /// Gets or sets a delay before activation points
        /// </summary>
        public int ActivationDelay { get; set; }

        /// <summary>
        /// Gets or sets the period (int value of RewardPointsActivatingDelayPeriod enum) of activation delay
        /// </summary>
        public int ActivationDelayPeriodId { get; set; }

        /// <summary>
        /// Gets or sets a message for reward points history
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Gets or sets the time span in minutes during which the user must complete a purchase
        /// </summary>
        public int? Minutes { get; set; }

        /// <summary>
        /// Allows the standard function to be change to the for all events (where utilised)
        /// </summary>
        public bool AllEvents { get; set; }

        /// <summary>
        /// Gets or sets the per dollar amount 
        /// </summary>
        public decimal? Amount { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether all reward points are accumulated in one balance for all stores and they can be used in any store. Otherwise, each store has its own rewards points and they can only be used in that store.
        /// </summary>
        public bool PointsAccumulatedForAllStores { get; set; }

        /// <summary>
        /// Gets or sets a value that specifies number of days when the points awarded for purchases will be valid
        /// </summary>
        public int? PointsValidity { get; set; }
    }

    /// <summary>
    /// Represents reward point settings for blog comments
    /// </summary>
    public class RewardPointsForBlogCommentsSettings : RewardPointsSettings { }

    /// <summary>
    /// Represents reward point settings for the first purchase
    /// </summary>
    public class RewardPointsForFirstPurchaseSettings : RewardPointsSettings { }

    /// <summary>
    /// Represents reward point settings for news comments
    /// </summary>
    public class RewardPointsForNewsCommentsSettings : RewardPointsSettings { }

    /// <summary>
    /// Represents reward point settings for newsletter subscriptions
    /// </summary>
    public class RewardPointsForNewsletterSubscriptionsSettings : RewardPointsSettings { }

    /// <summary>
    /// Represents reward point settings for product reviews
    /// </summary>
    public class RewardPointsForProductReviewsSettings : RewardPointsSettings { }

    /// <summary>
    /// Represents reward point settings for the registration
    /// </summary>
    public class RewardPointsForRegistrationSettings : RewardPointsSettings { }

    /// <summary>
    /// Represents reward point settings for the fast purchase
    /// </summary>
    public class RewardPointsForFastPurchaseSettings : RewardPointsSettings { }

    /// <summary>
    /// Represents reward point settings for shipment
    /// </summary>
    public class RewardPointsForShipmentSettings : RewardPointsSettings { }

    /// <summary>
    /// Represents reward point settings for birthday
    /// </summary>
    public class RewardPointsForBirthdaySettings : RewardPointsSettings { }
}
