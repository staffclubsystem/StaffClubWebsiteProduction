using Microsoft.AspNetCore.Mvc;
using Nop.Core.Domain.Shipping;
using Nop.Services.Orders;
using Nop.Services.Security;
using Nop.Web.Areas.Admin.Models.Orders;
using Nop.Web.Framework;
using Nop.Web.Framework.Components;

namespace Nop.Plugin.Apollo.Core.Components;

public class OrderMailingLabelButtonViewComponent : NopViewComponent
{
    private readonly IOrderService _orderService;
    private readonly IPermissionService _permissionService;

    public OrderMailingLabelButtonViewComponent(
        IOrderService orderService,
        IPermissionService permissionService)
    {
        _orderService = orderService;
        _permissionService = permissionService;
    }

    public async Task<IViewComponentResult> InvokeAsync(OrderModel additionalData)
    {
        if (additionalData == null || additionalData.Id == 0)
            return Content(string.Empty);

        if (!await _permissionService.AuthorizeAsync(StandardPermission.Orders.ORDERS_VIEW))
            return Content(string.Empty);

        var order = await _orderService.GetOrderByIdAsync(additionalData.Id);
        if (order == null || order.Deleted || order.ShippingStatus == ShippingStatus.ShippingNotRequired)
            return Content(string.Empty);

        return View("~/Plugins/SSI.Apollo.Core/Views/Shared/Components/OrderMailingLabelButton/Default.cshtml", additionalData.Id);
    }
}
