using FluentMigrator;
using Nop.Data;
using Nop.Data.Migrations;
using Nop.Plugin.Apollo.Core.Settings;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Web.Framework.Extensions;

namespace Nop.Plugin.Apollo.Core.Data.Migrations;

/// <summary>
/// Seeds Associate Membership invoice settings and Configure UI locale resources.
/// </summary>
[NopMigration("2026-09-08 12:00:00", "Apollo.Core Associate Membership invoice settings", MigrationProcessType.Update)]
public class AddAssociateMembershipInvoiceSettingsMigration : MigrationBase
{
    #region Fields

    protected readonly ApolloCoreSettings _apolloCoreSettings;
    protected readonly ILocalizationService _localizationService;
    protected readonly ISettingService _settingService;

    #endregion

    #region Ctor

    public AddAssociateMembershipInvoiceSettingsMigration(
        ApolloCoreSettings apolloCoreSettings,
        ILocalizationService localizationService,
        ISettingService settingService)
    {
        _apolloCoreSettings = apolloCoreSettings;
        _localizationService = localizationService;
        _settingService = settingService;
    }

    #endregion

    #region Methods

    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        var (languageId, _) = this.GetLanguageData();

        _localizationService.AddOrUpdateLocaleResource(new Dictionary<string, string>
        {
            ["Plugin.Apollo.Core.AssociateMembershipProductId"] = "Associate Membership product Id",
            ["Plugin.Apollo.Core.AssociateMembershipProductId.Hint"] = "Catalog product Id used for Associate Membership renewals and invoice emails",
            ["Plugin.Apollo.Core.AssociateInvoiceLeadPeriodDays"] = "Associate invoice lead days",
            ["Plugin.Apollo.Core.AssociateInvoiceLeadPeriodDays.Hint"] = "Create Associate Membership renewal invoices this many days before the next payment date (default 14)"
        }, languageId);

        if (!_settingService.SettingExists(_apolloCoreSettings, settings => settings.AssociateMembershipProductId))
            _apolloCoreSettings.AssociateMembershipProductId = 0;

        if (!_settingService.SettingExists(_apolloCoreSettings, settings => settings.AssociateInvoiceLeadPeriodDays)
            || _apolloCoreSettings.AssociateInvoiceLeadPeriodDays <= 0)
            _apolloCoreSettings.AssociateInvoiceLeadPeriodDays = 14;

        _settingService.SaveSetting(_apolloCoreSettings, settings => settings.AssociateMembershipProductId);
        _settingService.SaveSetting(_apolloCoreSettings, settings => settings.AssociateInvoiceLeadPeriodDays);
    }

    public override void Down()
    {
        // nothing
    }

    #endregion
}
