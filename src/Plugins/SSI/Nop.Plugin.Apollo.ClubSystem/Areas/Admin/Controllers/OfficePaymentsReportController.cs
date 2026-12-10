using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models.Reports;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Services.Localization;
using Nop.Services.Security;
using Nop.Services.Stores;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Models.Extensions;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class OfficePaymentsReportController : BasePluginController
{
    private readonly ILocalizationService _localizationService;
    private readonly IPermissionService _permissionService;
    private readonly IReportParityService _reportParityService;
    private readonly IStoreService _storeService;

    public OfficePaymentsReportController(
        ILocalizationService localizationService,
        IPermissionService permissionService,
        IReportParityService reportParityService,
        IStoreService storeService)
    {
        _localizationService = localizationService;
        _permissionService = permissionService;
        _reportParityService = reportParityService;
        _storeService = storeService;
    }

    public async Task<IActionResult> List()
    {
        if (!await _permissionService.AuthorizeAsync(ClubReportDefaults.ManageOfficePaymentsPermission))
            return AccessDeniedView();

        var searchModel = new OfficePaymentsReportSearchModel();
        await PrepareSearchModelAsync(searchModel);
        var model = new OfficePaymentsReportPageModel { SearchModel = searchModel };
        return View("~/Plugins/SSI.Apollo.ClubSystem/Areas/Admin/Views/Reports/OfficePaymentsReport.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> List(OfficePaymentsReportSearchModel searchModel)
    {
        if (!await _permissionService.AuthorizeAsync(ClubReportDefaults.ManageOfficePaymentsPermission))
            return await AccessDeniedJsonAsync();

        await PrepareSearchModelAsync(searchModel);
        var rows = await _reportParityService.SearchOfficePaymentsAsync(
            searchModel.SearchFromDate,
            searchModel.SearchToDate,
            searchModel.SearchStoreId,
            searchModel.SearchPaymentFilter);

        var pagedRows = rows.ToPagedList(searchModel);
        var model = await new OfficePaymentsReportListModel().PrepareToGridAsync(searchModel, pagedRows, () =>
            pagedRows.SelectAwait(async row => await Task.FromResult(new OfficePaymentsReportModel
            {
                Id = row.OrderId,
                OrderId = row.OrderId,
                OrderNumber = row.OrderCustomNumber,
                CustomerFullName = row.CustomerFullName,
                CustomerEmail = row.CustomerEmail,
                PaymentMethod = row.PaymentMethod,
                PaidDate = row.PaidDateLocal,
                OrderTotal = row.OrderTotal
            })));

        return Json(model);
    }

    [HttpPost]
    public async Task<IActionResult> Recalculate([FromBody] OfficePaymentsRecalculateRequest request)
    {
        if (!await _permissionService.AuthorizeAsync(ClubReportDefaults.ManageOfficePaymentsPermission))
            return await AccessDeniedJsonAsync();

        var rows = await _reportParityService.SearchOfficePaymentsAsync(
            request.SearchFromDate,
            request.SearchToDate,
            request.SearchStoreId,
            request.SearchPaymentFilter);

        var total = _reportParityService.CalculateOfficePaymentsTotal(rows, request.SelectedOrderIds);
        return Json(new { total });
    }

    [HttpPost]
    public async Task<IActionResult> ExportExcel(OfficePaymentsReportSearchModel searchModel)
    {
        if (!await _permissionService.AuthorizeAsync(ClubReportDefaults.ManageOfficePaymentsPermission))
            return AccessDeniedView();

        var rows = await _reportParityService.SearchOfficePaymentsAsync(
            searchModel.SearchFromDate,
            searchModel.SearchToDate,
            searchModel.SearchStoreId,
            searchModel.SearchPaymentFilter);

        var bytes = _reportParityService.ExportOfficePaymentsToXlsx(rows);
        return File(bytes, MimeTypes.TextXlsx, $"OfficePayments_{DateTime.UtcNow:yyyy-MM-dd-HH-mm-ss}.xlsx");
    }

    private async Task PrepareSearchModelAsync(OfficePaymentsReportSearchModel searchModel)
    {
        searchModel.SetGridPageSize();
        searchModel.AvailableStores.Clear();
        searchModel.AvailableStores.Add(new SelectListItem
        {
            Value = "0",
            Text = await _localizationService.GetResourceAsync("Admin.Common.All")
        });

        var stores = await _storeService.GetAllStoresAsync();
        foreach (var store in stores)
        {
            searchModel.AvailableStores.Add(new SelectListItem
            {
                Value = store.Id.ToString(),
                Text = store.Name
            });
        }

        searchModel.AvailablePaymentFilters.Clear();
        searchModel.AvailablePaymentFilters.Add(new SelectListItem
        {
            Value = "all",
            Text = await _localizationService.GetResourceAsync("Admin.Common.All")
        });
        searchModel.AvailablePaymentFilters.Add(new SelectListItem
        {
            Value = "office",
            Text = await _localizationService.GetResourceAsync("Admin.ClubSystem.Reports.OfficePayments.Search.PaymentFilter.Office")
        });
    }
}

public class OfficePaymentsRecalculateRequest
{
    public DateTime? SearchFromDate { get; set; }
    public DateTime? SearchToDate { get; set; }
    public int SearchStoreId { get; set; }
    public string SearchPaymentFilter { get; set; } = "all";
    public IList<int> SelectedOrderIds { get; set; } = new List<int>();
}
