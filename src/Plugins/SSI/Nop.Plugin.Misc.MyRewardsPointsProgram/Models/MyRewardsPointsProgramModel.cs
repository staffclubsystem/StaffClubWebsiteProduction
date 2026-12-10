using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Mvc.ModelBinding;
using Nop.Web.Framework.Models;

namespace Nop.Plugin.Misc.MyRewardsPointsProgram.Models
{
    public record MyRewardsPointsProgramModel : BaseNopModel
    {
        public MyRewardsPointsProgramModel()
        {
            ForBlogComments = new RewardPointsModel();
            ForFirstPurchase = new RewardPointsModel();
            ForNewsComments = new RewardPointsModel();
            ForNewsletterSubscriptions = new RewardPointsModel();
            ForProductReviews = new RewardPointsModel();
            ForRegistration = new RewardPointsModel();
            ForFastPurchase = new RewardPointsModel();
            ForShipment = new RewardPointsModel();
            ForBirthday = new RewardPointsModel();
            SearchModel = new RewardPointsOnDateSearchModel();
        }

        public bool IsMultistore { get; set; }

        public RewardPointsModel ForBlogComments { get; set; }

        public RewardPointsModel ForFirstPurchase { get; set; }

        public RewardPointsModel ForNewsComments { get; set; }

        public RewardPointsModel ForNewsletterSubscriptions { get; set; }

        public RewardPointsModel ForProductReviews { get; set; }

        public RewardPointsModel ForRegistration { get; set; }

        public RewardPointsModel ForFastPurchase { get; set; }

        public RewardPointsModel ForShipment { get; set; }

        public RewardPointsModel ForBirthday { get; set; }

        public RewardPointsOnDateSearchModel SearchModel { get; set; }
    }

    public record RewardPointsModel : BaseNopModel, ILocalizedModel<LocalizedModel>, ISettingsModel
    {
        public RewardPointsModel()
        {
            Locales = new List<LocalizedModel>();
            Title = string.Empty;
            Description = string.Empty;
            Message = string.Empty;
            Minutes = null;
            Amount = null;
        }

        public int ActiveStoreScopeConfiguration { get; set; }

        public string Title { get; set; }
        public string Description { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.IsEnabled")]
        public bool IsEnabled { get; set; }
        public bool IsEnabled_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.Points")]
        public int Points { get; set; }
        public bool Points_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.ActivatePointsImmediately")]
        public bool ActivatePointsImmediately { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.ActivationDelay")]
        public int ActivationDelay { get; set; }
        public bool ActivationDelay_OverrideForStore { get; set; }
        public int ActivationDelayPeriodId { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.Message")]
        public string Message { get; set; }
        public bool Message_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.ForFastPurchase.Fields.Minutes")]
        public int? Minutes { get; set; }
        public bool Minutes_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.AllEvents")]
        public bool AllEvents { get; set; }
        public bool AllEvents_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.ForShipment.Fields.Amount")]
        public decimal? Amount { get; set; }
        public bool Amount_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.PointsValidity")]
        public int? PointsValidity { get; set; }
        public bool PointsValidity_OverrideForStore { get; set; }

        public IList<LocalizedModel> Locales { get; set; }
    }

    public record LocalizedModel : ILocalizedLocaleModel
    {
        public int LanguageId { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.Message")]
        public string Message { get; set; }
    }

    public record RewardPointsOnDateModel : BaseNopEntityModel, ILocalizedModel<LocalizedModel>, ISettingsModel
    {
        public int ActiveStoreScopeConfiguration { get; set; }

        public RewardPointsOnDateModel()
        {
            AvailableStores = new List<SelectListItem>();
            AvailableCustomerRoles = new List<SelectListItem>();
            Locales = new List<LocalizedModel>();
        }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.Points")]
        public int Points { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.AwardingDate")]
        public DateTime AwardingDateUtc { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.Message")]
        public string Message { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.CustomerRole")]
        public int CustomerRoleId { get; set; }
        public IList<SelectListItem> AvailableCustomerRoles { get; set; }
        public string CustomerRole { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.Store")]
        public int StoreId { get; set; }
        public IList<SelectListItem> AvailableStores { get; set; }
        public string Store { get; set; }

        public IList<LocalizedModel> Locales { get; set; }
    }

    public record RewardPointsOnDateSearchModel : BaseSearchModel
    {
        public int ActiveStoreScopeConfiguration { get; set; }

        public RewardPointsOnDateSearchModel()
        {
            AvailableStores = new List<SelectListItem>();
            AvailableCustomerRoles = new List<SelectListItem>();
            Locales = new List<LocalizedModel>();
        }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.Points")]
        public int Points { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.AwardingDate")]
        public DateTime AwardingDateUtc { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.Fields.Message")]
        public string Message { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.CustomerRole")]
        public int CustomerRoleId { get; set; }
        public IList<SelectListItem> AvailableCustomerRoles { get; set; }
        public string CustomerRole { get; set; }

        [NopResourceDisplayName("Plugins.Misc.MyRewardsPointsProgram.RewardPointsOnDate.Fields.Store")]
        public int StoreId { get; set; }
        public IList<SelectListItem> AvailableStores { get; set; }
        public string Store { get; set; }

        public IList<LocalizedModel> Locales { get; set; }
    }

    public partial record RewardPointsOnDateListModel : BasePagedListModel<RewardPointsOnDateModel>
    {
    }
}