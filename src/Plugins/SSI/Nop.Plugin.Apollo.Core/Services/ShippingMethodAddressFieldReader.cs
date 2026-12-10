using Nop.Core.Domain.Common;
using Nop.Services.Configuration;
using Nop.Web.Models.Common;

namespace Nop.Plugin.Apollo.Core.Services;

public class ShippingMethodAddressFieldReader : IShippingMethodAddressFieldReader
{
    private const string SettingPrefix = "apollo.core.shippingaddressfields";
    private const string AustraliaPostKey = "delivery-via-australia-post";
    private const string InternalMailKey = "delivery-via-internal-mail";
    private const string PickupKey = "pickup";

    private readonly AddressSettings _addressSettings;
    private readonly ISettingService _settingService;

    public ShippingMethodAddressFieldReader(AddressSettings addressSettings, ISettingService settingService)
    {
        _addressSettings = addressSettings;
        _settingService = settingService;
    }

    public string GetMethodKey(string shippingMethodName, bool pickupInStore)
    {
        if (pickupInStore)
            return PickupKey;

        var name = shippingMethodName ?? string.Empty;

        if (name.Contains("Australia Post", StringComparison.OrdinalIgnoreCase))
            return AustraliaPostKey;

        if (name.Contains("Internal Mail", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Depot Delivery", StringComparison.OrdinalIgnoreCase))
            return InternalMailKey;

        if (name.Contains("Pickup", StringComparison.OrdinalIgnoreCase) ||
            name.Contains("Staff Club Office", StringComparison.OrdinalIgnoreCase))
            return PickupKey;

        return SlugifyMethodName(name);
    }

    public async Task<AddressSettings> GetAddressSettingsForMethodAsync(string methodKey)
    {
        var settings = CloneAddressSettings(_addressSettings);

        settings.CompanyEnabled = await GetBoolAsync(methodKey, "companyenabled", settings.CompanyEnabled);
        settings.StreetAddressEnabled = await GetBoolAsync(methodKey, "streetaddressenabled", settings.StreetAddressEnabled);
        settings.StreetAddress2Enabled = await GetBoolAsync(methodKey, "streetaddress2enabled", settings.StreetAddress2Enabled);
        settings.ZipPostalCodeEnabled = await GetBoolAsync(methodKey, "zippostalcodeenabled", settings.ZipPostalCodeEnabled);
        settings.CityEnabled = await GetBoolAsync(methodKey, "cityenabled", settings.CityEnabled);
        settings.CountyEnabled = await GetBoolAsync(methodKey, "countyenabled", settings.CountyEnabled);
        settings.CountryEnabled = await GetBoolAsync(methodKey, "countryenabled", settings.CountryEnabled);
        settings.StateProvinceEnabled = await GetBoolAsync(methodKey, "stateprovinceenabled", settings.StateProvinceEnabled);
        settings.PhoneEnabled = await GetBoolAsync(methodKey, "phoneenabled", settings.PhoneEnabled);
        settings.FaxEnabled = await GetBoolAsync(methodKey, "faxenabled", settings.FaxEnabled);

        return settings;
    }

    public async Task<AddressSettings> GetAddressSettingsForOrderAsync(string shippingMethodName, bool pickupInStore)
    {
        var methodKey = GetMethodKey(shippingMethodName, pickupInStore);
        return await GetAddressSettingsForMethodAsync(methodKey);
    }

    public async Task<bool> GetEmailEnabledForMethodAsync(string methodKey)
    {
        return await GetBoolAsync(methodKey, "emailenabled", true);
    }

    public async Task ApplyDeliveryAddressDisplayAsync(AddressModel addressModel, string shippingMethodName, bool pickupInStore)
    {
        ArgumentNullException.ThrowIfNull(addressModel);

        var methodKey = GetMethodKey(shippingMethodName, pickupInStore);
        var settings = await GetAddressSettingsForMethodAsync(methodKey);

        addressModel.CompanyEnabled = settings.CompanyEnabled;
        addressModel.StreetAddressEnabled = settings.StreetAddressEnabled;
        addressModel.StreetAddress2Enabled = settings.StreetAddress2Enabled;
        addressModel.ZipPostalCodeEnabled = settings.ZipPostalCodeEnabled;
        addressModel.CityEnabled = settings.CityEnabled;
        addressModel.CountyEnabled = settings.CountyEnabled;
        addressModel.CountryEnabled = settings.CountryEnabled;
        addressModel.StateProvinceEnabled = settings.StateProvinceEnabled;
        addressModel.PhoneEnabled = settings.PhoneEnabled;
        addressModel.FaxEnabled = settings.FaxEnabled;

        if (!await GetEmailEnabledForMethodAsync(methodKey))
            addressModel.Email = string.Empty;

        if (settings.CountryEnabled && !settings.StreetAddressEnabled && !string.IsNullOrEmpty(addressModel.CountryName))
            addressModel.Address1 = addressModel.CountryName;
    }

    private async Task<bool> GetBoolAsync(string methodKey, string fieldName, bool defaultValue)
    {
        var key = $"{SettingPrefix}.{methodKey}.{fieldName}";
        return await _settingService.GetSettingByKeyAsync(key, defaultValue);
    }

    private static string SlugifyMethodName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "unknown";

        return name.Trim().ToLowerInvariant().Replace(" ", "-");
    }

    private static AddressSettings CloneAddressSettings(AddressSettings source)
    {
        return new AddressSettings
        {
            CompanyEnabled = source.CompanyEnabled,
            CompanyRequired = source.CompanyRequired,
            StreetAddressEnabled = source.StreetAddressEnabled,
            StreetAddressRequired = source.StreetAddressRequired,
            StreetAddress2Enabled = source.StreetAddress2Enabled,
            StreetAddress2Required = source.StreetAddress2Required,
            ZipPostalCodeEnabled = source.ZipPostalCodeEnabled,
            ZipPostalCodeRequired = source.ZipPostalCodeRequired,
            CityEnabled = source.CityEnabled,
            CityRequired = source.CityRequired,
            CountyEnabled = source.CountyEnabled,
            CountyRequired = source.CountyRequired,
            CountryEnabled = source.CountryEnabled,
            DefaultCountryId = source.DefaultCountryId,
            StateProvinceEnabled = source.StateProvinceEnabled,
            PhoneEnabled = source.PhoneEnabled,
            PhoneRequired = source.PhoneRequired,
            FaxEnabled = source.FaxEnabled,
            FaxRequired = source.FaxRequired
        };
    }
}
