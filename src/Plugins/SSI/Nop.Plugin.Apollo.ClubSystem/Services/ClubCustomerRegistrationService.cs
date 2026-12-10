using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Directory;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class ClubCustomerRegistrationService
{
    private readonly ICustomerService _customerService;
    private readonly ICustomerRegistrationService _customerRegistrationService;
    private readonly IClubMembershipService _clubMembershipService;
    private readonly ICountryService _countryService;
    private readonly IStateProvinceService _stateProvinceService;
    private readonly IStoreContext _storeContext;
    private readonly IWorkContext _workContext;
    private readonly ClubWorkflowMessageService _clubWorkflowMessageService;

    public ClubCustomerRegistrationService(
        ICustomerService customerService,
        ICustomerRegistrationService customerRegistrationService,
        IClubMembershipService clubMembershipService,
        ICountryService countryService,
        IStateProvinceService stateProvinceService,
        IStoreContext storeContext,
        IWorkContext workContext,
        ClubWorkflowMessageService clubWorkflowMessageService)
    {
        _customerService = customerService;
        _customerRegistrationService = customerRegistrationService;
        _clubMembershipService = clubMembershipService;
        _countryService = countryService;
        _stateProvinceService = stateProvinceService;
        _storeContext = storeContext;
        _workContext = workContext;
        _clubWorkflowMessageService = clubWorkflowMessageService;
    }

    public virtual async Task CreateMembershipRequestAsync(string fullName, string msn, string email)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var password = CommonHelper.GenerateRandomDigitCode(8);
        var customer = await _customerService.InsertGuestCustomerAsync();

        var (firstName, lastName) = SplitFullName(fullName);

        customer.FirstName = firstName;
        customer.LastName = lastName;
        await _customerService.UpdateCustomerAsync(customer);

        var registrationRequest = new CustomerRegistrationRequest(customer, email, email, password,
            PasswordFormat.Hashed, store.Id, isApproved: false);

        var result = await _customerRegistrationService.RegisterCustomerAsync(registrationRequest);
        if (!result.Success)
            throw new NopException(string.Join(", ", result.Errors));

        customer = await _customerService.GetCustomerByEmailAsync(email);
        await _clubMembershipService.SetMemberServiceNumberAsync(customer.Id, msn);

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

        var language = await _workContext.GetWorkingLanguageAsync();
        await _clubWorkflowMessageService.SendCustomerAccountRequestMessageAsync(customer, language.Id);
    }

    protected static (string firstName, string lastName) SplitFullName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return (string.Empty, string.Empty);

        var parts = fullName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2 ? (parts[0], parts[1]) : (parts[0], string.Empty);
    }
}
