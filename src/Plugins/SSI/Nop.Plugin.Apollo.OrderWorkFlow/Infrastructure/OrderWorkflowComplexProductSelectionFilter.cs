using System.Reflection;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;

using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;
using Nop.Plugin.Apollo.Core.Domain;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Plugin.Apollo.OrderWorkflow.Services;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Security;

namespace Nop.Plugin.Apollo.OrderWorkflow.Infrastructure;

/// <summary>
/// Carries an OrderWorkflow-owned complex-product handoff through nopCommerce's standard product page and cart action.
/// </summary>
public sealed class OrderWorkflowComplexProductSelectionFilter : IAsyncActionFilter
{
    private const string HANDOFF_COOKIE_NAME = "Apollo.OrderWorkflow.ComplexProductSelectionHandoff";
    private const string POS_SOURCE_SYSTEM_NAME = "Apollo.POS";
    private static readonly TimeSpan _handoffCookieLifetime = TimeSpan.FromMinutes(15);

    private readonly IComplexProductSelectionService _complexProductSelectionService;
    private readonly ICustomerService _customerService;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly IPermissionService _permissionService;
    private readonly IProductService _productService;
    private readonly IStoreContext _storeContext;
    private readonly IWorkContext _workContext;

    public OrderWorkflowComplexProductSelectionFilter(
        IComplexProductSelectionService complexProductSelectionService,
        ICustomerService customerService,
        IGenericAttributeService genericAttributeService,
        IPermissionService permissionService,
        IProductService productService,
        IStoreContext storeContext,
        IWorkContext workContext)
    {
        _complexProductSelectionService = complexProductSelectionService;
        _customerService = customerService;
        _genericAttributeService = genericAttributeService;
        _permissionService = permissionService;
        _productService = productService;
        _storeContext = storeContext;
        _workContext = workContext;
    }

    /// <inheritdoc />
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.ActionDescriptor is not ControllerActionDescriptor actionDescriptor)
        {
            await next();
            return;
        }

        if (IsProductDetailsAction(actionDescriptor))
        {
            await HandleProductDetailsAsync(context, next);
            return;
        }

        if (IsAddToCartAction(actionDescriptor))
        {
            await HandleAddToCartAsync(context, next);
            return;
        }

        await next();
    }

    private async Task HandleProductDetailsAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var token = context.HttpContext.Request.Query["handoff"].ToString();
        if (string.IsNullOrWhiteSpace(token))
        {
            await next();
            return;
        }

        var productId = GetIntActionArgument(context, "productId");
        var handoff = await ResolveHandoffAsync(token, productId);
        if (handoff == null)
        {
            DeleteHandoffCookie(context.HttpContext);
            context.Result = new RedirectResult("/");
            return;
        }

        SetHandoffCookie(context.HttpContext, handoff.Token);

        var currentCustomer = await _workContext.GetCurrentCustomerAsync();
        if (currentCustomer.Id != handoff.MemberCustomerId)
        {
            var actingCustomer = _workContext.OriginalCustomerIfImpersonated ?? currentCustomer;
            await _genericAttributeService.SaveAttributeAsync(
                actingCustomer,
                NopCustomerDefaults.ImpersonatedCustomerIdAttribute,
                handoff.MemberCustomerId);

            var request = context.HttpContext.Request;
            context.Result = new RedirectResult($"{request.PathBase}{request.Path}{request.QueryString}");
            return;
        }

        await next();
    }

    private async Task HandleAddToCartAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.HttpContext.Request.Cookies.TryGetValue(HANDOFF_COOKIE_NAME, out var token) ||
            string.IsNullOrWhiteSpace(token))
        {
            await next();
            return;
        }

        var productId = GetIntActionArgument(context, "productId");
        var shoppingCartTypeId = GetIntActionArgument(context, "shoppingCartTypeId");
        var handoff = shoppingCartTypeId == (int)ShoppingCartType.ShoppingCart
            ? await ResolveHandoffAsync(token, productId, requireMemberContext: true)
            : null;

        if (handoff == null)
        {
            DeleteHandoffCookie(context.HttpContext);
            context.Result = CreateInvalidSelectionResult();
            return;
        }

        var executedContext = await next();
        if (executedContext.Exception != null || !IsSuccessfulCartResult(executedContext.Result))
            return;

        var returnUrl = await _complexProductSelectionService.CompleteAsync(
            handoff.Token,
            OrderWorkflowComplexProductSelectionProvider.PROVIDER_SYSTEMNAME);

        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            DeleteHandoffCookie(context.HttpContext);
            executedContext.Result = CreateInvalidSelectionResult();
            return;
        }

        await EndMemberImpersonationIfRequiredAsync(handoff.MemberCustomerId);
        DeleteHandoffCookie(context.HttpContext);
        executedContext.Result = AddRedirectToJsonResult(executedContext.Result, returnUrl);
    }

    private async Task<ComplexProductSelectionHandoff?> ResolveHandoffAsync(
        string token,
        int productId,
        bool requireMemberContext = false)
    {
        if (productId <= 0)
            return null;

        var handoff = await _complexProductSelectionService.GetActiveHandoffAsync(
            token,
            OrderWorkflowComplexProductSelectionProvider.PROVIDER_SYSTEMNAME);

        if (handoff == null ||
            !string.Equals(handoff.SourceSystemName, POS_SOURCE_SYSTEM_NAME, StringComparison.Ordinal))
        {
            return null;
        }

        var store = await _storeContext.GetCurrentStoreAsync();
        if (handoff.StoreId != store.Id)
            return null;

        var currentCustomer = await _workContext.GetCurrentCustomerAsync();
        var actingCustomer = _workContext.OriginalCustomerIfImpersonated ?? currentCustomer;
        if (actingCustomer.Id != handoff.InitiatingCustomerId ||
            (requireMemberContext && currentCustomer.Id != handoff.MemberCustomerId) ||
            !await _permissionService.AuthorizeAsync(StandardPermission.Customers.CUSTOMERS_IMPERSONATION, actingCustomer))
        {
            return null;
        }

        var member = await _customerService.GetCustomerByIdAsync(handoff.MemberCustomerId);
        if (member == null || member.Deleted || !member.Active || member.RequireReLogin)
            return null;

        if (!await _customerService.IsAdminAsync(actingCustomer) && await _customerService.IsAdminAsync(member))
            return null;

        return await IsWithinHandoffProductScopeAsync(handoff, productId) ? handoff : null;
    }

    private async Task<bool> IsWithinHandoffProductScopeAsync(ComplexProductSelectionHandoff handoff, int productId)
    {
        if (handoff.ProductId == productId || handoff.ProductVariantId == productId)
            return true;

        var product = await _productService.GetProductByIdAsync(productId);
        return product?.ParentGroupedProductId == handoff.ProductId ||
               product?.ParentGroupedProductId == handoff.ProductVariantId;
    }

    private async Task EndMemberImpersonationIfRequiredAsync(int memberCustomerId)
    {
        var originalCustomer = _workContext.OriginalCustomerIfImpersonated;
        if (originalCustomer == null)
            return;

        var impersonatedCustomerId = await _genericAttributeService
            .GetAttributeAsync<int?>(originalCustomer, NopCustomerDefaults.ImpersonatedCustomerIdAttribute);

        if (impersonatedCustomerId == memberCustomerId)
        {
            await _genericAttributeService.SaveAttributeAsync<int?>(
                originalCustomer,
                NopCustomerDefaults.ImpersonatedCustomerIdAttribute,
                null);
        }
    }

    private static bool IsProductDetailsAction(ControllerActionDescriptor actionDescriptor)
    {
        return string.Equals(actionDescriptor.ControllerName, "Product", StringComparison.OrdinalIgnoreCase) &&
               string.Equals(actionDescriptor.ActionName, "ProductDetails", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsAddToCartAction(ControllerActionDescriptor actionDescriptor)
    {
        return string.Equals(actionDescriptor.ControllerName, "ShoppingCart", StringComparison.OrdinalIgnoreCase) &&
               string.Equals(actionDescriptor.ActionName, "AddProductToCart_Details", StringComparison.OrdinalIgnoreCase);
    }

    private static int GetIntActionArgument(ActionExecutingContext context, string argumentName)
    {
        var argument = context.ActionArguments
            .FirstOrDefault(pair => string.Equals(pair.Key, argumentName, StringComparison.OrdinalIgnoreCase))
            .Value;

        return argument is int value ? value : 0;
    }

    private static bool IsSuccessfulCartResult(IActionResult? result)
    {
        if (result is not JsonResult { Value: not null } jsonResult)
            return false;

        if (TryGetPropertyValue(jsonResult.Value, "success", out var successValue) &&
            successValue is bool success)
        {
            return success;
        }

        return TryGetPropertyValue(jsonResult.Value, "redirect", out var redirectValue) &&
               redirectValue is string redirect &&
               !string.IsNullOrWhiteSpace(redirect);
    }

    private static JsonResult AddRedirectToJsonResult(IActionResult? result, string returnUrl)
    {
        var values = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        if (result is JsonResult { Value: not null } jsonResult)
        {
            foreach (var property in jsonResult.Value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public))
                values[property.Name] = property.GetValue(jsonResult.Value);
        }

        values["success"] = true;
        values["redirect"] = returnUrl;
        return new JsonResult(values);
    }

    private static bool TryGetPropertyValue(object value, string propertyName, out object? propertyValue)
    {
        var property = value.GetType().GetProperties(BindingFlags.Instance | BindingFlags.Public)
            .FirstOrDefault(candidate => string.Equals(candidate.Name, propertyName, StringComparison.OrdinalIgnoreCase));

        propertyValue = property?.GetValue(value);
        return property != null;
    }

    private static JsonResult CreateInvalidSelectionResult()
    {
        return new JsonResult(new
        {
            success = false,
            message = "The complex product selection is no longer active. Please return to the POS screen and try again."
        });
    }

    private static void SetHandoffCookie(HttpContext httpContext, string token)
    {
        httpContext.Response.Cookies.Append(HANDOFF_COOKIE_NAME, token, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Strict,
            Secure = httpContext.Request.IsHttps,
            MaxAge = _handoffCookieLifetime,
            Path = "/"
        });
    }

    private static void DeleteHandoffCookie(HttpContext httpContext)
    {
        httpContext.Response.Cookies.Delete(HANDOFF_COOKIE_NAME, new CookieOptions { Path = "/" });
    }
}
