using Nop.Core;
using Nop.Data.Extensions;
using Nop.Data.Migrations;
using Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Domains;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Stores;

using FluentMigrator;

namespace Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator.Migrations;

[NopMigration("2025/07/09 12:00:00", "Nop.Plugin.MultiFactorAuth.MicrosoftAuthenticator schema", MigrationProcessType.Installation)]
public class MicrosoftAuthenticatorSchemaMigration : AutoReversingMigration
{
    protected IMigrationManager _migrationManager;
    protected ISettingService _settingService;
    protected IStoreService _storeService;
    protected IStoreContext _storeContext;
    protected ILocalizationService _localizationService;

    public MicrosoftAuthenticatorSchemaMigration(IMigrationManager migrationManager,
        ISettingService settingService,
        IStoreService storeService,
        IStoreContext storeContext,
        ILocalizationService localizationService)
    {
        _migrationManager = migrationManager;
        _settingService = settingService;
        _storeService = storeService;
        _storeContext = storeContext;
        _localizationService = localizationService;
    }

    /// <summary>
    /// Collect the UP migration expressions
    /// </summary>
    public override void Up()
    {
        Create.TableFor<MicrosoftAuthenticatorRecord>();

        var localeResources = new Dictionary<string, string>
        {
            ["Account.Multifactorauthentication.Description"] = "<p><b>To activate multi-factor authentication for your account, you need to: </b></p>" +
            "</br><ol>" +
            "<li>1. Activate the 'Is enabled' setting.</li>" +
            "<li>2. Choose one of the multi-factor authentication providers.</li>" +
            "<li>3. Save.</li>" +
            "<li>4. Configure the selected multi-factor authentication provider by following the instructions on the individual settings page of the selected provider.</li>" +
            "</ol></br>" +
            "<p><span style=\"color:hsl(125,96%,33%);\"><strong>Changing Providers</strong></span>: To change the provider, first uncheck '<strong>Is enabled</strong>' then click <strong>Save </strong>then follow the instructions above.</p>" +
            "</br>" +
            "<p><span style=\"color:#b71c1c;\"><strong>WARNING</strong></span>. After saving the selected provider, be sure to configure it, otherwise you will be denied access the next time you try to enter your account.</p>",
        };

        _localizationService.AddOrUpdateLocaleResource(localeResources);
    }
}