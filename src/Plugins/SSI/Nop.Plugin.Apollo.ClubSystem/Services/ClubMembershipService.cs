using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Data;
using Nop.Plugin.Apollo.ClubSystem.Domain;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Services.Messages;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

public class ClubMembershipService : IClubMembershipService
{
    private readonly IRepository<Customer> _customerRepository;
    private readonly IRepository<CustomerMemberServiceNumber> _msnRepository;
    private readonly ICustomerService _customerService;
    private readonly ICustomerRegistrationService _customerRegistrationService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IWorkflowMessageService _workflowMessageService;
    private readonly ILocalizationService _localizationService;
    private readonly ICustomerActivityService _customerActivityService;
    private readonly ISettingService _settingService;
    private readonly IWorkContext _workContext;

    public ClubMembershipService(
        IRepository<Customer> customerRepository,
        IRepository<CustomerMemberServiceNumber> msnRepository,
        ICustomerService customerService,
        ICustomerRegistrationService customerRegistrationService,
        IGenericAttributeService genericAttributeService,
        IWorkflowMessageService workflowMessageService,
        ILocalizationService localizationService,
        ICustomerActivityService customerActivityService,
        ISettingService settingService,
        IWorkContext workContext)
    {
        _customerRepository = customerRepository;
        _msnRepository = msnRepository;
        _customerService = customerService;
        _customerRegistrationService = customerRegistrationService;
        _genericAttributeService = genericAttributeService;
        _workflowMessageService = workflowMessageService;
        _localizationService = localizationService;
        _customerActivityService = customerActivityService;
        _settingService = settingService;
        _workContext = workContext;
    }

    public virtual async Task<Customer> GetCustomerByMemberServiceNumberAsync(string msn)
    {
        if (string.IsNullOrWhiteSpace(msn))
            return null;

        var row = await _msnRepository.Table
            .Where(x => x.MemberServiceNumber == msn.Trim())
            .FirstOrDefaultAsync();

        return row == null ? null : await _customerService.GetCustomerByIdAsync(row.Id);
    }

    public virtual async Task SetMemberServiceNumberAsync(int customerId, string msn)
    {
        var row = await _msnRepository.GetByIdAsync(customerId);
        if (row == null)
            return;

        row.MemberServiceNumber = msn?.Trim();
        await _msnRepository.UpdateAsync(row);
    }

    public virtual async Task<string> GetMemberServiceNumberAsync(int customerId)
    {
        var row = await _msnRepository.GetByIdAsync(customerId);
        return row?.MemberServiceNumber;
    }

    public virtual async Task<IList<Customer>> SearchMembershipRequestsAsync(string firstName, string lastName, string msn, string email)
    {
        return await QueryCustomersAsync(firstName, lastName, msn, email, active: false, hasDateOfBirth: false);
    }

    public virtual async Task<IList<Customer>> SearchInactiveMembersAsync(string firstName, string lastName, string msn, string email)
    {
        return await QueryCustomersAsync(firstName, lastName, msn, email, active: false, hasDateOfBirth: true);
    }

    public virtual async Task<IList<Customer>> SearchActiveMembersAsync(string firstName, string lastName, string msn, string email)
    {
        return await QueryCustomersAsync(firstName, lastName, msn, email, active: true, hasDateOfBirth: null);
    }

    public virtual async Task ActivateAsync(Customer customer, bool sendWelcome, int languageId)
    {
        ArgumentNullException.ThrowIfNull(customer);

        var password = customer.DateOfBirth.HasValue
            ? $"{customer.DateOfBirth.Value.Day}{customer.DateOfBirth.Value.Month}{customer.DateOfBirth.Value.Year}"
            : "654321";

        await _customerRegistrationService.ChangePasswordAsync(new ChangePasswordRequest(
            customer.Email, false, PasswordFormat.Hashed, password));

        await _genericAttributeService.SaveAttributeAsync(customer,
            ClubMembershipDefaults.ClearTextPasswordAttribute, password);

        customer.Active = true;
        await _customerService.UpdateCustomerAsync(customer);

        await EnsureMembershipRoleAsync(customer, ClubMembershipDefaults.MemberRoleSystemName);

        if (sendWelcome)
            await _workflowMessageService.SendCustomerWelcomeMessageAsync(customer, languageId);

        await AppendApprovalNoteAsync(customer, "Member made Active");
    }

    public virtual async Task MakeAssociateAsync(Customer customer, bool sendWelcome, int languageId)
    {
        ArgumentNullException.ThrowIfNull(customer);

        var settings = await _settingService.LoadSettingAsync<ClubMembershipSettings>();
        var newMsn = settings.NextAssociateMsn++;
        await _settingService.SaveSettingAsync(settings);

        customer.Active = true;
        await _customerService.UpdateCustomerAsync(customer);
        await SetMemberServiceNumberAsync(customer.Id, newMsn.ToString());

        await EnsureMembershipRoleAsync(customer, ClubMembershipDefaults.AssociateMemberRoleSystemName);

        if (sendWelcome)
            await _workflowMessageService.SendCustomerWelcomeMessageAsync(customer, languageId);

        await AppendApprovalNoteAsync(customer, "Member made Associate");
    }

    public virtual async Task ResolveAndActivateAsync(int? requestCustomerId, int targetCustomerId, string emailOverride, int languageId)
    {
        var target = await _customerService.GetCustomerByIdAsync(targetCustomerId)
                     ?? throw new NopException("Target customer not found.");

        await MergeRequestEmailAsync(requestCustomerId, target, emailOverride);
        await ActivateAsync(target, sendWelcome: true, languageId);
    }

    public virtual async Task ResolveAndMakeAssociateAsync(int? requestCustomerId, int targetCustomerId, string emailOverride, int languageId)
    {
        var target = await _customerService.GetCustomerByIdAsync(targetCustomerId)
                     ?? throw new NopException("Target customer not found.");

        await MergeRequestEmailAsync(requestCustomerId, target, emailOverride);
        await MakeAssociateAsync(target, sendWelcome: true, languageId);
    }

    public virtual async Task<bool> IsAssociateMemberAsync(Customer customer)
    {
        var roles = await _customerService.GetCustomerRolesAsync(customer);
        var associateRole = await GetCustomerRoleByNameAsync(ClubMembershipDefaults.AssociateMemberRoleSystemName);
        return associateRole != null && roles.Any(r => r.Id == associateRole.Id);
    }

    public virtual async Task EnsureMembershipRoleAsync(Customer customer, string roleSystemName)
    {
        var customerRoles = await _customerService.GetCustomerRolesAsync(customer);

        var guestRole = await _customerService.GetCustomerRoleBySystemNameAsync(NopCustomerDefaults.GuestsRoleName);
        if (guestRole != null && customerRoles.Any(r => r.Id == guestRole.Id))
            await _customerService.RemoveCustomerRoleMappingAsync(customer, guestRole);

        foreach (var membershipRoleName in new[]
                 {
                     ClubMembershipDefaults.MemberRoleSystemName,
                     ClubMembershipDefaults.AssociateMemberRoleSystemName
                 })
        {
            if (membershipRoleName == roleSystemName)
                continue;

            var role = await GetCustomerRoleByNameAsync(membershipRoleName);
            if (role != null && customerRoles.Any(r => r.Id == role.Id))
                await _customerService.RemoveCustomerRoleMappingAsync(customer, role);
        }

        var targetRole = await GetCustomerRoleByNameAsync(roleSystemName);
        if (targetRole != null && customerRoles.All(r => r.Id != targetRole.Id))
        {
            await _customerService.AddCustomerRoleMappingAsync(new CustomerCustomerRoleMapping
            {
                CustomerId = customer.Id,
                CustomerRoleId = targetRole.Id
            });
        }
    }

    protected virtual async Task<IList<Customer>> QueryCustomersAsync(
        string firstName, string lastName, string msn, string email,
        bool? active, bool? hasDateOfBirth)
    {
        var query = _customerRepository.Table.Where(c => !c.Deleted && !string.IsNullOrEmpty(c.Email));

        if (active.HasValue)
            query = query.Where(c => c.Active == active.Value);

        if (hasDateOfBirth == false)
            query = query.Where(c => c.DateOfBirth == null);
        else if (hasDateOfBirth == true)
            query = query.Where(c => c.DateOfBirth != null);

        if (!string.IsNullOrWhiteSpace(firstName))
            query = query.Where(c => c.FirstName.Contains(firstName));

        if (!string.IsNullOrWhiteSpace(lastName))
            query = query.Where(c => c.LastName.Contains(lastName));

        if (!string.IsNullOrWhiteSpace(email))
            query = query.Where(c => c.Email.Contains(email));

        var customers = await query.OrderByDescending(c => c.Id).ToListAsync();

        if (!string.IsNullOrWhiteSpace(msn))
        {
            var msnRows = await _msnRepository.Table
                .Where(x => x.MemberServiceNumber == msn.Trim())
                .Select(x => x.Id)
                .ToListAsync();

            customers = customers.Where(c => msnRows.Contains(c.Id)).ToList();
        }

        return customers;
    }

    protected virtual async Task MergeRequestEmailAsync(int? requestCustomerId, Customer target, string emailOverride)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (requestCustomerId.HasValue && requestCustomerId.Value > 0)
        {
            var request = await _customerService.GetCustomerByIdAsync(requestCustomerId.Value);
            if (request == null || request.Deleted)
                throw new NopException("Membership request customer not found.");

            var email = request.Email;
            await _customerService.DeleteCustomerAsync(request);
            await _customerActivityService.InsertActivityAsync("DeleteCustomer",
                await _localizationService.GetResourceAsync("ActivityLog.DeleteCustomer"), request);

            target.Email = email;
        }
        else if (!string.IsNullOrWhiteSpace(emailOverride))
        {
            target.Email = emailOverride.Trim();
        }

        await _customerService.UpdateCustomerAsync(target);
    }

    protected virtual async Task AppendApprovalNoteAsync(Customer customer, string action)
    {
        var operatorCustomer = await _workContext.GetCurrentCustomerAsync();
        var operatorName = await _customerService.GetCustomerFullNameAsync(operatorCustomer);
        var message = $"{action} by {operatorName} - {DateTime.UtcNow:yyyy-MM-dd HH:mm}";

        customer.AdminComment = string.IsNullOrEmpty(customer.AdminComment)
            ? message
            : customer.AdminComment + Environment.NewLine + message;
        await _customerService.UpdateCustomerAsync(customer);

        await _customerActivityService.InsertActivityAsync("EditCustomer", message, customer);
    }

    protected virtual async Task<CustomerRole> GetCustomerRoleByNameAsync(string name)
    {
        var role = await _customerService.GetCustomerRoleBySystemNameAsync(name);
        if (role != null)
            return role;

        var roles = await _customerService.GetAllCustomerRolesAsync(true);
        return roles.FirstOrDefault(r => r.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase));
    }
}
