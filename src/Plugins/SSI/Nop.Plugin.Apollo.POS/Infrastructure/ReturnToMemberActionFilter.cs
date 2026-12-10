using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Nop.Plugin.Apollo.POS.Infrastructure;

/// <summary>
/// Returns administrators to the POS member page after viewing an order from that page.
/// </summary>
public sealed class ReturnToMemberActionFilter : IAsyncActionFilter
{
    private const string RETURN_TO_MEMBER_COOKIE = "ApolloPOS.ReturnToMemberId";
    private const string ADMIN_PATH = "/Admin";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor actionDescriptor ||
            !string.Equals(actionDescriptor.RouteValues["area"], "Admin", StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(actionDescriptor.ControllerName, "Order", StringComparison.OrdinalIgnoreCase))
        {
            await next();
            return;
        }

        if (string.Equals(actionDescriptor.ActionName, "Edit", StringComparison.OrdinalIgnoreCase) &&
            context.HttpContext.Request.Query.TryGetValue("returnToMemberId", out var memberIdValue) &&
            int.TryParse(memberIdValue.ToString(), out var memberId) &&
            memberId > 0)
        {
            context.HttpContext.Response.Cookies.Append(RETURN_TO_MEMBER_COOKIE, memberId.ToString(), new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Strict,
                Secure = context.HttpContext.Request.IsHttps,
                Path = ADMIN_PATH
            });

            await next();
            return;
        }

        if (string.Equals(actionDescriptor.ActionName, "List", StringComparison.OrdinalIgnoreCase) &&
            context.HttpContext.Request.Cookies.TryGetValue(RETURN_TO_MEMBER_COOKIE, out var returnMemberIdValue) &&
            int.TryParse(returnMemberIdValue, out var returnMemberId) &&
            returnMemberId > 0)
        {
            context.HttpContext.Response.Cookies.Delete(RETURN_TO_MEMBER_COOKIE, new CookieOptions { Path = ADMIN_PATH });
            context.Result = new RedirectResult($"{ADMIN_PATH}/Member/Edit/{returnMemberId}");
            return;
        }

        await next();
    }
}
