using FluentMigrator;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Configuration;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Stores;
using Nop.Data;
using Nop.Data.Mapping;
using Nop.Data.Migrations;

namespace Nop.Plugin.Apollo.Core.Data.Migrations;

/// <summary>
/// Repairs Staff Club checkout configuration after client Dev DB restore:
/// OPC autosave field lists, active shipping providers, pickup-in-store, multi-store hosts,
/// per-method address field matrix, MFA stale attribute, shipping origin.
/// </summary>
[NopMigration("2026/09/09 12:00:00", "Apollo Core - repair Staff Club checkout configuration", MigrationProcessType.Update)]
public class RepairStaffClubCheckoutConfigurationMigration : MigrationBase
{
    private const string OpcAddressFieldList =
        "FirstName,LastName,Email,Company,CountryId,StateProvinceId,County,City,Address1,Address2,ZipPostalCode,PhoneNumber,FaxNumber";

    private const string SettingPrefix = "apollo.core.shippingaddressfields";

    private readonly IRepository<Setting> _settingRepository;
    private readonly IRepository<Store> _storeRepository;
    private readonly IRepository<GenericAttribute> _genericAttributeRepository;
    private readonly IRepository<Address> _addressRepository;
    private readonly IRepository<Country> _countryRepository;

    public RepairStaffClubCheckoutConfigurationMigration(
        IRepository<Setting> settingRepository,
        IRepository<Store> storeRepository,
        IRepository<GenericAttribute> genericAttributeRepository,
        IRepository<Address> addressRepository,
        IRepository<Country> countryRepository)
    {
        _settingRepository = settingRepository;
        _storeRepository = storeRepository;
        _genericAttributeRepository = genericAttributeRepository;
        _addressRepository = addressRepository;
        _countryRepository = countryRepository;
    }

    public override void Up()
    {
        if (!DataSettingsManager.IsDatabaseInstalled())
            return;

        RepairOpcSettings();
        RepairShippingSettings();
        RepairStoreHosts();
        RepairAddressFieldMatrix();
        ClearStaleMfaProviderSelection();
        EnsureShippingOriginAddress();
    }

    public override void Down()
    {
        // Intentionally empty — do not revert production checkout configuration.
    }

    private void RepairOpcSettings()
    {
        UpsertSetting("opcsettings.savebillingaddressonchangefields", OpcAddressFieldList);
        UpsertSetting("opcsettings.saveshippingaddressonchangefields", OpcAddressFieldList);
        UpsertSetting("opcsettings.updatepaymentmethodsonchangebillingaddressfields", OpcAddressFieldList);
        UpsertSetting("opcsettings.updatepaymentmethodsonchangeshippingaddressfields", OpcAddressFieldList);
        UpsertSetting("opcsettings.updateshippingmethodsonchangeshippingaddressfields", string.Empty);
        UpsertSetting("opcsettings.enablemethodfirstcheckout", "True");
        UpsertSetting("opcsettings.preselectshiptosameaddress", "False");
        UpsertSetting("opcsettings.enableonepagecheckout", "True");
    }

    private void RepairShippingSettings()
    {
        UpsertSetting("shippingsettings.activeshippingratecomputationmethodsystemnames", "Shipping.FixedByWeightByTotal");
        UpsertSetting("shippingsettings.allowpickupinstore", "False");
        UpsertSetting("shippingsettings.activepickuppointprovidersystemnames", string.Empty);
    }

    private void RepairStoreHosts()
    {
        var storeTable = NameCompatibilityManager.GetTableName(typeof(Store));
        if (!Schema.Table(storeTable).Exists())
            return;

        var stores = _storeRepository.Table.Where(s => !s.Deleted).OrderBy(s => s.DisplayOrder).ThenBy(s => s.Id).ToList();
        if (stores.Count <= 1)
            return;

        var primary = stores.FirstOrDefault(s => s.Id == 1) ?? stores.First();
        if (string.IsNullOrWhiteSpace(primary.Hosts))
        {
            primary.Hosts = "localhost:58301";
            _storeRepository.Update(primary, publishEvent: false);
        }

        foreach (var store in stores.Where(s => s.Id != primary.Id))
        {
            if (string.IsNullOrEmpty(store.Hosts))
                continue;

            store.Hosts = string.Empty;
            _storeRepository.Update(store, publishEvent: false);
        }
    }

    private void RepairAddressFieldMatrix()
    {
        // Pickup at Staff Club Office — Name, Work Location, Phone
        UpsertMethodFields("pickup",
            company: false, email: false, country: true,
            street: false, street2: false, city: false, state: false, zip: false,
            phone: true, phoneRequired: true, fax: false, county: false,
            streetRequired: false, cityRequired: false, zipRequired: false);

        // Delivery via Internal Mail — Name, Email, Work Location, Phone
        UpsertMethodFields("delivery-via-internal-mail",
            company: false, email: true, country: true,
            street: false, street2: false, city: false, state: false, zip: false,
            phone: true, phoneRequired: true, fax: false, county: false,
            streetRequired: false, cityRequired: false, zipRequired: false);

        // Delivery via Australia Post — full postal address
        UpsertMethodFields("delivery-via-australia-post",
            company: false, email: true, country: false,
            street: true, street2: true, city: true, state: true, zip: true,
            phone: true, phoneRequired: true, fax: false, county: false,
            streetRequired: true, cityRequired: true, zipRequired: true);
    }

    private void UpsertMethodFields(
        string methodKey,
        bool company, bool email, bool country,
        bool street, bool street2, bool city, bool state, bool zip,
        bool phone, bool phoneRequired, bool fax, bool county,
        bool streetRequired, bool cityRequired, bool zipRequired)
    {
        UpsertSetting($"{SettingPrefix}.{methodKey}.companyenabled", Bool(company));
        UpsertSetting($"{SettingPrefix}.{methodKey}.emailenabled", Bool(email));
        UpsertSetting($"{SettingPrefix}.{methodKey}.countryenabled", Bool(country));
        UpsertSetting($"{SettingPrefix}.{methodKey}.streetaddressenabled", Bool(street));
        UpsertSetting($"{SettingPrefix}.{methodKey}.streetaddressrequired", Bool(streetRequired));
        UpsertSetting($"{SettingPrefix}.{methodKey}.streetaddress2enabled", Bool(street2));
        UpsertSetting($"{SettingPrefix}.{methodKey}.cityenabled", Bool(city));
        UpsertSetting($"{SettingPrefix}.{methodKey}.cityrequired", Bool(cityRequired));
        UpsertSetting($"{SettingPrefix}.{methodKey}.stateprovinceenabled", Bool(state));
        UpsertSetting($"{SettingPrefix}.{methodKey}.zippostalcodeenabled", Bool(zip));
        UpsertSetting($"{SettingPrefix}.{methodKey}.zippostalcoderequired", Bool(zipRequired));
        UpsertSetting($"{SettingPrefix}.{methodKey}.phoneenabled", Bool(phone));
        UpsertSetting($"{SettingPrefix}.{methodKey}.phonerequired", Bool(phoneRequired));
        UpsertSetting($"{SettingPrefix}.{methodKey}.faxenabled", Bool(fax));
        UpsertSetting($"{SettingPrefix}.{methodKey}.countyenabled", Bool(county));
    }

    private void ClearStaleMfaProviderSelection()
    {
        var activeMfa = GetSettingValue("multifactorauthenticationsettings.activeauthenticationmethodsystemnames");
        if (!string.IsNullOrWhiteSpace(activeMfa))
            return;

        var attributeTable = NameCompatibilityManager.GetTableName(typeof(GenericAttribute));
        if (!Schema.Table(attributeTable).Exists())
            return;

        var key = NopCustomerDefaults.SelectedMultiFactorAuthenticationProviderAttribute;
        var stale = _genericAttributeRepository.Table
            .Where(ga => ga.Key == key)
            .ToList();

        if (stale.Count == 0)
            return;

        _genericAttributeRepository.Delete(stale, publishEvent: false);
    }

    private void EnsureShippingOriginAddress()
    {
        var originIdRaw = GetSettingValue("shippingsettings.shippingoriginaddressid");
        if (int.TryParse(originIdRaw, out var originId) && originId > 0)
        {
            var existing = _addressRepository.GetById(originId);
            if (existing != null)
                return;
        }

        var addressTable = NameCompatibilityManager.GetTableName(typeof(Address));
        if (!Schema.Table(addressTable).Exists())
            return;

        var australia = _countryRepository.Table
            .ToList()
            .FirstOrDefault(c =>
                string.Equals(c.TwoLetterIsoCode, "AU", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.Name, "Australia", StringComparison.OrdinalIgnoreCase));

        var address = new Address
        {
            FirstName = "Staff Club",
            LastName = "Office",
            Email = "noreply@staffclub.local",
            Company = "Ausgrid Staff Club",
            CountryId = australia?.Id,
            City = "Sydney",
            Address1 = "Staff Club Office",
            ZipPostalCode = "2000",
            PhoneNumber = "0000000000",
            CreatedOnUtc = DateTime.UtcNow
        };

        _addressRepository.Insert(address, publishEvent: false);
        UpsertSetting("shippingsettings.shippingoriginaddressid", address.Id.ToString());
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

    private string GetSettingValue(string name)
    {
        return _settingRepository.Table
            .FirstOrDefault(s => s.Name == name && s.StoreId == 0)
            ?.Value ?? string.Empty;
    }

    private static string Bool(bool value) => value ? "True" : "False";
}
