using Nop.Core;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Plugin.Apollo.ClubSystem.Settings;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Localization;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

/// <summary>
/// Family registration age calculation and Adult/Child line formatting.
/// </summary>
public class FamilyRegistrationService : IFamilyRegistrationService
{
    protected readonly ICustomerService _customerService;
    protected readonly ILocalizationService _localizationService;
    protected readonly ISettingService _settingService;
    protected readonly IWorkContext _workContext;

    public FamilyRegistrationService(
        ICustomerService customerService,
        ILocalizationService localizationService,
        ISettingService settingService,
        IWorkContext workContext)
    {
        _customerService = customerService;
        _localizationService = localizationService;
        _settingService = settingService;
        _workContext = workContext;
    }

    /// <inheritdoc />
    public virtual int CalculateAge(DateTime birthDate, DateTime partyCutOffDate)
    {
        var age = partyCutOffDate.Year - birthDate.Year;
        if (partyCutOffDate.DayOfYear < birthDate.DayOfYear)
            age -= 1;
        if (age < 0)
            age = 0;
        return age;
    }

    /// <inheritdoc />
    public virtual async Task<string> BuildAdultLineAsync(string name)
    {
        var format = await _localizationService.GetResourceAsync(FamilyRegistrationDefaults.AdultFormatResourceKey);
        if (string.IsNullOrWhiteSpace(format))
            format = "Adult: {0}";

        return string.Format(format, (name ?? string.Empty).Trim());
    }

    /// <inheritdoc />
    public virtual async Task<string> BuildChildLineAsync(string name, string sexCode, DateTime birthDate)
    {
        var settings = await _settingService.LoadSettingAsync<FamilyRegistrationSettings>();
        var age = CalculateAge(birthDate, settings.PartyCutOffDateUtc);

        if (age > settings.ChildCutoffYears)
            return await BuildAdultLineAsync(name);

        var gender = string.Equals(sexCode, "M", StringComparison.OrdinalIgnoreCase) ? "M" : "F";
        var format = await _localizationService.GetResourceAsync(FamilyRegistrationDefaults.ChildFormatResourceKey);
        if (string.IsNullOrWhiteSpace(format))
            format = "Child: {0} ({1}) Age: {2}";

        return string.Format(format, (name ?? string.Empty).Trim(), gender, age);
    }

    /// <inheritdoc />
    public virtual async Task<string> GetCurrentCustomerDisplayNameAsync()
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (customer == null || await _customerService.IsGuestAsync(customer))
            return string.Empty;

        return await _customerService.GetCustomerFullNameAsync(customer);
    }
}
