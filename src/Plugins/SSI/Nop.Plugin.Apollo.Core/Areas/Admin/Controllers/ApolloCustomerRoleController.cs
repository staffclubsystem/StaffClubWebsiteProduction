using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Services.Customers;
using Nop.Services.ExportImport;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Areas.Admin.Factories;
using Nop.Web.Areas.Admin.Models.Customers;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.Core.Areas.Admin.Controllers;

[Area(AreaNames.ADMIN)]
[AuthorizeAdmin]
[AutoValidateAntiforgeryToken]
public class ApolloCustomerRoleController : BasePluginController
{
    private readonly ICustomerModelFactory _customerModelFactory;
    private readonly ICustomerService _customerService;
    private readonly IExportManager _exportManager;
    private readonly INotificationService _notificationService;

    public ApolloCustomerRoleController(
        ICustomerModelFactory customerModelFactory,
        ICustomerService customerService,
        IExportManager exportManager,
        INotificationService notificationService)
    {
        _customerModelFactory = customerModelFactory;
        _customerService = customerService;
        _exportManager = exportManager;
        _notificationService = notificationService;
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Customers.CUSTOMERS_VIEW)]
    public virtual async Task<IActionResult> CustomerList(CustomerSearchModel searchModel, int customerRoleId)
    {
        searchModel.SelectedCustomerRoleIds = new List<int> { customerRoleId };

        // A role membership list should include both active and inactive customers.
        searchModel.SearchIsActive = null;

        var model = await _customerModelFactory.PrepareCustomerListModelAsync(searchModel);

        return Json(model);
    }

    [HttpPost]
    [CheckPermission(StandardPermission.Customers.CUSTOMERS_VIEW)]
    [CheckPermission(StandardPermission.Customers.CUSTOMERS_IMPORT_EXPORT)]
    public virtual async Task<IActionResult> ExportCustomers(int customerRoleId)
    {
        var customerRole = await _customerService.GetCustomerRoleByIdAsync(customerRoleId);
        if (customerRole == null)
            return RedirectToAction("List", "CustomerRole");

        var customers = await _customerService.GetAllCustomersAsync(
            customerRoleIds: new[] { customerRoleId });

        var fileName = $"role-customers-{customerRole.Name.Replace(" ", "-").ToLower()}";

        try
        {
            var bytes = await _exportManager.ExportCustomersToXlsxAsync(customers);
            return File(bytes, MimeTypes.TextXlsx, $"{fileName}.xlsx");
        }
        catch (Exception exc)
        {
            await _notificationService.ErrorNotificationAsync(exc);
            return RedirectToAction("Edit", "CustomerRole", new { id = customerRoleId });
        }
    }
}
