using FluentMigrator;
using Nop.Core.Domain.Configuration;
using Nop.Data;
using Nop.Data.Migrations;

namespace Nop.Plugin.Apollo.Core.Data.Migrations;

/// <summary>
/// Disables the billing-address checkout step and enables same-address behaviour so
/// shipping address is used as billing (method-first OPC).
/// </summary>
[NopMigration("2026/09/09 14:30:00", "Apollo Core - disable billing address checkout step", MigrationProcessType.Update)]
public class DisableBillingAddressCheckoutStepMigration : MigrationBase
{
    private readonly IRepository<Setting> _settingRepository;

    public DisableBillingAddressCheckoutStepMigration(IRepository<Setting> settingRepository)
    {
        _settingRepository = settingRepository;
    }

    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        // Hide billing address step — shipping address is used for billing.
        UpsertSetting("ordersettings.disablebillingaddresscheckoutstep", "True");

        // Allow / pre-select same-address (method-first: billing same as shipping).
        UpsertSetting("shippingsettings.shiptosameaddress", "True");
        UpsertSetting("opcsettings.preselectshiptosameaddress", "True");
    }

    public override void Down()
    {
        // Intentionally empty — do not revert checkout address behaviour.
    }

    private void UpsertSetting(string name, string value)
    {
        var existing = _settingRepository.Table
            .FirstOrDefault(s => s.Name == name && s.StoreId == 0);

        if (existing == null)
        {
            _settingRepository.Insert(new Setting(name, value, storeId: 0), publishEvent: false);
            return;
        }

        if (string.Equals(existing.Value, value, StringComparison.Ordinal))
            return;

        existing.Value = value;
        _settingRepository.Update(existing, publishEvent: false);
    }
}
