using ClosedXML.Excel;
using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Logging;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class ClubMembershipHrImportService : IClubMembershipHrImportService
{
    private readonly IClubMembershipService _clubMembershipService;
    private readonly ICustomerService _customerService;
    private readonly ICustomerRegistrationService _customerRegistrationService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly ICountryService _countryService;
    private readonly IStateProvinceService _stateProvinceService;
    private readonly IStoreContext _storeContext;
    private readonly ISettingService _settingService;
    private readonly ICustomerActivityService _customerActivityService;

    public ClubMembershipHrImportService(
        IClubMembershipService clubMembershipService,
        ICustomerService customerService,
        ICustomerRegistrationService customerRegistrationService,
        IGenericAttributeService genericAttributeService,
        ICountryService countryService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        ISettingService settingService,
        ICustomerActivityService customerActivityService)
    {
        _clubMembershipService = clubMembershipService;
        _customerService = customerService;
        _customerRegistrationService = customerRegistrationService;
        _genericAttributeService = genericAttributeService;
        _countryService = countryService;
        _stateProvinceService = stateProvinceService;
        _storeContext = storeContext;
        _settingService = settingService;
        _customerActivityService = customerActivityService;
    }

    public virtual async Task ImportFromXlsxAsync(Stream stream, bool importCustomerDetails)
    {
        using var workbook = new XLWorkbook(stream);

        if (importCustomerDetails)
            await ImportCustomerDetailsAsync(workbook);
        else
            await ImportCustomerActivityAsync(workbook);
    }

    protected virtual async Task ImportCustomerDetailsAsync(XLWorkbook workbook)
    {
        var worksheet = GetWorksheet(workbook, ClubMembershipDefaults.HrDetailsWorksheetName);
        var columnMap = BuildColumnMap(worksheet.FirstRowUsed());

        foreach (var row in worksheet.RowsUsed().Skip(1))
        {
            var msn = GetCellString(row, columnMap, "Emp");
            if (string.IsNullOrWhiteSpace(msn))
                continue;

            var customer = await _clubMembershipService.GetCustomerByMemberServiceNumberAsync(msn.Trim());
            if (customer == null || await _customerService.IsAdminAsync(customer))
                continue;

            customer.StreetAddress = GetCellString(row, columnMap, "Address");
            customer.StreetAddress2 = string.Empty;
            customer.ZipPostalCode = GetCellString(row, columnMap, "Post");
            customer.City = GetCellString(row, columnMap, "Suburb");

            var country = await _countryService.GetCountryByTwoLetterIsoCodeAsync("AU");
            if (country != null)
            {
                customer.CountryId = country.Id;
                var state = (await _stateProvinceService.GetStateProvincesByCountryIdAsync(country.Id))
                    .FirstOrDefault(s => s.Abbreviation.Equals("NSW", StringComparison.InvariantCultureIgnoreCase));
                if (state != null)
                    customer.StateProvinceId = state.Id;
            }

            await _customerService.UpdateCustomerAsync(customer);
        }
    }

    protected virtual async Task ImportCustomerActivityAsync(XLWorkbook workbook)
    {
        var settings = await _settingService.LoadSettingAsync<ClubMembershipSettings>();
        var worksheet = GetWorksheet(workbook, ClubMembershipDefaults.HrActivityWorksheetName);
        var columnMap = BuildColumnMap(worksheet.FirstRowUsed());
        var memberRole = await GetMemberRoleAsync();

        var membersInFile = settings.HrImportCheckRoles
            ? new bool[settings.HrImportMaxMembers + 1]
            : null;

        foreach (var row in worksheet.RowsUsed().Skip(1))
        {
            var msn = GetCellString(row, columnMap, "Staff Member");
            if (string.IsNullOrWhiteSpace(msn) || !int.TryParse(msn.Trim(), out var msNumber) || msNumber == 0)
                continue;

            var firstName = GetCellString(row, columnMap, "First Name");
            var surname = GetCellString(row, columnMap, "Surname");
            var birthDateText = GetCellString(row, columnMap, "Birth Date");
            var startDateText = GetCellString(row, columnMap, "Start Date");
            var lastDateText = GetCellString(row, columnMap, "Last Day of Duty");

            var deactivate = await ShouldDeactivateAsync(lastDateText);
            var registrationDate = ParseDateOrDefault(startDateText, DateTime.UtcNow);

            var customer = await _clubMembershipService.GetCustomerByMemberServiceNumberAsync(msn.Trim());
            if (customer != null)
            {
                if (await _customerService.IsAdminAsync(customer))
                {
                    if (membersInFile != null && msNumber < membersInFile.Length)
                        membersInFile[msNumber] = true;
                    continue;
                }

                await ProcessExistingCustomerAsync(customer, memberRole, deactivate, membersInFile, msNumber);
            }
            else if (!deactivate)
            {
                await CreateCustomerFromImportAsync(msn.Trim(), firstName, surname, birthDateText, registrationDate, memberRole);
                if (membersInFile != null && msNumber < membersInFile.Length)
                    membersInFile[msNumber] = true;
            }
        }

        if (settings.HrImportCheckRoles && membersInFile != null)
            await DeactivateMissingMembersAsync(membersInFile, memberRole);
    }

    protected virtual async Task ProcessExistingCustomerAsync(
        Customer customer,
        CustomerRole memberRole,
        bool deactivate,
        bool[] membersInFile,
        int msNumber)
    {
        if (customer.Active && deactivate)
        {
            customer.Active = false;
            await _customerService.UpdateCustomerAsync(customer);

            if (memberRole != null)
                await _customerService.RemoveCustomerRoleMappingAsync(customer, memberRole);

            await LogImportActivityAsync(customer,
                $"Member made Inactive from Import Last Date: {DateTime.Now:d}");
        }
        else if (customer.Active)
        {
            if (membersInFile != null && msNumber < membersInFile.Length)
                membersInFile[msNumber] = true;
        }
        else if (!customer.Active && !deactivate)
        {
            customer.Active = true;
            await _customerService.UpdateCustomerAsync(customer);

            if (memberRole != null)
                await EnsureCustomerRoleAsync(customer, memberRole);

            await LogImportActivityAsync(customer,
                $"Member made Active from Import - Date: {DateTime.Now}");
        }
        else if (memberRole != null)
        {
            await _customerService.RemoveCustomerRoleMappingAsync(customer, memberRole);
        }
    }

    protected virtual async Task CreateCustomerFromImportAsync(
        string msn,
        string firstName,
        string surname,
        string birthDateText,
        DateTime registrationDate,
        CustomerRole memberRole)
    {
        var (password, birthDate) = BuildPasswordAndBirthDate(birthDateText);
        var email = $"T{msn}@ausgrid.com.au";
        var store = await _storeContext.GetCurrentStoreAsync();

        var customer = await _customerService.InsertGuestCustomerAsync();
        customer.FirstName = firstName;
        customer.LastName = surname;
        customer.DateOfBirth = birthDate;
        customer.Active = true;
        customer.CreatedOnUtc = registrationDate.ToUniversalTime();
        await _customerService.UpdateCustomerAsync(customer);

        var registrationRequest = new CustomerRegistrationRequest(
            customer, email, $"T{msn}", password, PasswordFormat.Hashed, store.Id, isApproved: true);

        var result = await _customerRegistrationService.RegisterCustomerAsync(registrationRequest);
        if (!result.Success)
            throw new NopException(string.Join(", ", result.Errors));

        customer = await _customerService.GetCustomerByEmailAsync(email);
        await _clubMembershipService.SetMemberServiceNumberAsync(customer.Id, msn);
        await _genericAttributeService.SaveAttributeAsync(customer,
            ClubMembershipDefaults.ClearTextPasswordAttribute, password);

        var country = await _countryService.GetCountryByTwoLetterIsoCodeAsync("AU");
        if (country != null)
        {
            customer.CountryId = country.Id;
            var state = (await _stateProvinceService.GetStateProvincesByCountryIdAsync(country.Id))
                .FirstOrDefault(s => s.Abbreviation.Equals("NSW", StringComparison.InvariantCultureIgnoreCase));
            if (state != null)
                customer.StateProvinceId = state.Id;
        }

        customer.RegisteredInStoreId = store.Id;
        await _customerService.UpdateCustomerAsync(customer);

        if (memberRole != null)
            await EnsureCustomerRoleAsync(customer, memberRole);

        await LogImportActivityAsync(customer, $"New member added from Update: {msn}");
    }

    protected virtual async Task DeactivateMissingMembersAsync(bool[] membersInFile, CustomerRole memberRole)
    {
        for (var number = 10000; number <= membersInFile.Length - 1; number++)
        {
            if (membersInFile[number])
                continue;

            var customer = await _clubMembershipService.GetCustomerByMemberServiceNumberAsync(number.ToString());
            if (customer == null || await _customerService.IsAdminAsync(customer))
                continue;

            customer.Active = false;
            await _customerService.UpdateCustomerAsync(customer);

            if (memberRole != null)
                await _customerService.RemoveCustomerRoleMappingAsync(customer, memberRole);

            await LogImportActivityAsync(customer,
                $"Member made Inactive from Last Check Date: {DateTime.UtcNow:d}");
        }
    }

    protected virtual async Task<bool> ShouldDeactivateAsync(string lastDateText)
    {
        if (string.IsNullOrWhiteSpace(lastDateText))
            return false;

        try
        {
            var lastDate = ParseDateOrDefault(lastDateText, DateTime.Now);
            return lastDate < DateTime.Now.AddDays(14);
        }
        catch
        {
            return true;
        }
    }

    protected static (string password, DateTime? birthDate) BuildPasswordAndBirthDate(string birthDateText)
    {
        if (string.IsNullOrWhiteSpace(birthDateText))
            return ("112000", null);

        try
        {
            var birthDate = DateTime.Parse(birthDateText);
            var password = $"{birthDate.Day}{birthDate.Month}{birthDate.Year}";
            return (password, birthDate);
        }
        catch
        {
            return ("112000", DateTime.Now);
        }
    }

    protected static DateTime ParseDateOrDefault(string value, DateTime defaultValue)
    {
        return string.IsNullOrWhiteSpace(value) ? defaultValue : DateTime.Parse(value);
    }

    protected virtual async Task EnsureCustomerRoleAsync(Customer customer, CustomerRole role)
    {
        var customerRoles = await _customerService.GetCustomerRolesAsync(customer);
        if (customerRoles.All(r => r.Id != role.Id))
        {
            await _customerService.AddCustomerRoleMappingAsync(new CustomerCustomerRoleMapping
            {
                CustomerId = customer.Id,
                CustomerRoleId = role.Id
            });
        }
    }

    protected virtual async Task LogImportActivityAsync(Customer customer, string message)
    {
        await _customerActivityService.InsertActivityAsync(
            ClubMembershipDefaults.HrImportActivityLogKeyword,
            message,
            customer);
    }

    protected static IXLWorksheet GetWorksheet(XLWorkbook workbook, string worksheetName)
    {
        return workbook.Worksheets.FirstOrDefault(w =>
            w.Name.Equals(worksheetName, StringComparison.InvariantCultureIgnoreCase))
            ?? workbook.Worksheets.First();
    }

    protected virtual async Task<CustomerRole> GetMemberRoleAsync()
    {
        var role = await _customerService.GetCustomerRoleBySystemNameAsync(ClubMembershipDefaults.MemberRoleSystemName);
        if (role != null)
            return role;

        var roles = await _customerService.GetAllCustomerRolesAsync(true);
        return roles.FirstOrDefault(r =>
            r.Name.Equals(ClubMembershipDefaults.MemberRoleSystemName, StringComparison.InvariantCultureIgnoreCase));
    }

    protected static Dictionary<string, int> BuildColumnMap(IXLRow headerRow)
    {
        var map = new Dictionary<string, int>(StringComparer.InvariantCultureIgnoreCase);
        foreach (var cell in headerRow.CellsUsed())
        {
            var name = cell.GetString()?.Trim();
            if (!string.IsNullOrEmpty(name))
                map[name] = cell.Address.ColumnNumber;
        }

        return map;
    }

    protected static string GetCellString(IXLRow row, IReadOnlyDictionary<string, int> columnMap, string columnName)
    {
        if (!columnMap.TryGetValue(columnName, out var columnNumber))
            return string.Empty;

        return row.Cell(columnNumber).GetString()?.Trim() ?? string.Empty;
    }
}
