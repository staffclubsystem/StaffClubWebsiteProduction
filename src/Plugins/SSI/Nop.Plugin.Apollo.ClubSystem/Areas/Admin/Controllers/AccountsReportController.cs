using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Plugin.Apollo.ClubSystem.Areas.Admin.Models.Reports;
using Nop.Plugin.Apollo.ClubSystem.Infrastructure;
using Nop.Plugin.Apollo.ClubSystem.Services;
using Nop.Services.Catalog;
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
public class AccountsReportController : BasePluginController
{
    private readonly ILocalizationService _localizationService;
    private readonly IPermissionService _permissionService;
    private readonly IProductService _productService;
    private readonly IReportParityService _reportParityService;
    private readonly IStoreService _storeService;

    public AccountsReportController(
        ILocalizationService localizationService,
        IPermissionService permissionService,
        IProductService productService,
        IReportParityService reportParityService,
        IStoreService storeService)
    {
        _localizationService = localizationService;
        _permissionService = permissionService;
        _productService = productService;
        _reportParityService = reportParityService;
        _storeService = storeService;
    }

    public async Task<IActionResult> List()
    {
        if (!await _permissionService.AuthorizeAsync(ClubReportDefaults.ManageAccountsReportPermission))
            return AccessDeniedView();

        var searchModel = new AccountsReportSearchModel();
        await PrepareSearchModelAsync(searchModel);
        var model = new AccountsReportPageModel { SearchModel = searchModel };
        return View("~/Plugins/SSI.Apollo.ClubSystem/Areas/Admin/Views/Reports/AccountsReport.cshtml", model);
    }

    [HttpPost]
    public async Task<IActionResult> List(AccountsReportSearchModel searchModel)
    {
        if (!await _permissionService.AuthorizeAsync(ClubReportDefaults.ManageAccountsReportPermission))
            return await AccessDeniedJsonAsync();

        await PrepareSearchModelAsync(searchModel);
        var rows = await _reportParityService.SearchAccountsReportAsync(
            searchModel.SearchFromDate,
            searchModel.SearchToDate,
            searchModel.SearchStoreId,
            searchModel.SearchProductIds);

        var pagedRows = rows.ToPagedList(searchModel);
        var model = await new AccountsReportListModel().PrepareToGridAsync(searchModel, pagedRows, () =>
            pagedRows.SelectAwait(async row => await Task.FromResult(new AccountsReportModel
            {
                Id = row.ProductId,
                ProductId = row.ProductId,
                ProductName = row.ProductName,
                OrdersCount = row.OrdersCount,
                Quantity = row.Quantity,
                TotalAmount = row.TotalAmount,
                AvgUnitAmount = row.AvgUnitAmount
            })));

        return Json(model);
    }

    [HttpPost]
    public async Task<IActionResult> ExportExcel(AccountsReportSearchModel searchModel)
    {
        if (!await _permissionService.AuthorizeAsync(ClubReportDefaults.ManageAccountsReportPermission))
            return AccessDeniedView();

        var rows = await _reportParityService.SearchAccountsReportAsync(
            searchModel.SearchFromDate,
            searchModel.SearchToDate,
            searchModel.SearchStoreId,
            searchModel.SearchProductIds);

        var bytes = _reportParityService.ExportAccountsReportToXlsx(rows);
        return File(bytes, MimeTypes.TextXlsx, $"AccountsReport_{DateTime.UtcNow:yyyy-MM-dd-HH-mm-ss}.xlsx");
    }

    private async Task PrepareSearchModelAsync(AccountsReportSearchModel searchModel)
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

        searchModel.AvailableProducts.Clear();
        var products = await _productService.SearchProductsAsync(showHidden: true);
        foreach (var product in products.Where(p => !p.Deleted).OrderBy(p => p.Name))
        {
            searchModel.AvailableProducts.Add(new SelectListItem
            {
                Value = product.Id.ToString(),
                Text = product.Name
            });
        }
    }
}
