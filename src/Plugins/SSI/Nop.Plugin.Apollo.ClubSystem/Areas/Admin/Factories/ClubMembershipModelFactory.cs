using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Web.Framework.Models.Extensions;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Factories;

public class ClubMembershipModelFactory : IClubMembershipModelFactory
{
    private readonly IClubMembershipService _clubMembershipService;
    private readonly ICustomerService _customerService;
    private readonly IDateTimeHelper _dateTimeHelper;

    public ClubMembershipModelFactory(
        IClubMembershipService clubMembershipService,
        ICustomerService customerService,
        IDateTimeHelper dateTimeHelper)
    {
        _clubMembershipService = clubMembershipService;
        _customerService = customerService;
        _dateTimeHelper = dateTimeHelper;
    }

    public Task<ClubMembershipListModel> PrepareListModelAsync(ClubMembershipSearchModel searchModel)
    {
        var model = new ClubMembershipListModel { SearchModel = searchModel };
        return Task.FromResult(model);
    }

    public async Task<ClubMembershipRowListModel> PrepareRequestListModelAsync(ClubMembershipSearchModel searchModel)
    {
        var customers = await _clubMembershipService.SearchMembershipRequestsAsync(
            searchModel.SearchFirstName, searchModel.SearchLastName,
            searchModel.SearchMemberServiceNumber, searchModel.SearchEmail);

        return await PrepareGridAsync(searchModel, customers);
    }

    public async Task<ClubMembershipRowListModel> PrepareInactiveListModelAsync(ClubMembershipSearchModel searchModel)
    {
        var customers = await _clubMembershipService.SearchInactiveMembersAsync(
            searchModel.SearchFirstName, searchModel.SearchLastName,
            searchModel.SearchMemberServiceNumber, searchModel.SearchEmail);

        return await PrepareGridAsync(searchModel, customers);
    }

    public async Task<ClubMembershipRowListModel> PrepareActiveListModelAsync(ClubMembershipSearchModel searchModel)
    {
        var customers = await _clubMembershipService.SearchActiveMembersAsync(
            searchModel.SearchFirstName, searchModel.SearchLastName,
            searchModel.SearchMemberServiceNumber, searchModel.SearchEmail);

        return await PrepareGridAsync(searchModel, customers);
    }

    protected virtual async Task<ClubMembershipRowListModel> PrepareGridAsync(
        ClubMembershipSearchModel searchModel,
        IList<Nop.Core.Domain.Customers.Customer> customers)
    {
        var pagedCustomers = customers.ToPagedList(searchModel);
        return await new ClubMembershipRowListModel().PrepareToGridAsync(searchModel, pagedCustomers, () =>
            pagedCustomers.SelectAwait(async customer => new ClubMembershipRowModel
            {
                Id = customer.Id,
                Email = customer.Email,
                FullName = await _customerService.GetCustomerFullNameAsync(customer),
                MemberServiceNumber = await _clubMembershipService.GetMemberServiceNumberAsync(customer.Id),
                Active = customer.Active,
                CreatedOn = await _dateTimeHelper.ConvertToUserTimeAsync(customer.CreatedOnUtc, DateTimeKind.Utc)
            }));
    }
}
