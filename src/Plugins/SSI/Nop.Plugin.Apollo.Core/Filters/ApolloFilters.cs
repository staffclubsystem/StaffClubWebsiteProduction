
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Primitives;
using Nop.Data;
using Nop.Services.Security;

namespace Nop.Plugin.Apollo.Core.Filters;

public class ApolloAccessAttribute : TypeFilterAttribute
{
    private class EditAccessFilter : IAuthorizationFilter, IFilterMetadata
    {
        private readonly bool _ignoreFilter;

        private readonly IPermissionService _permissionService;

        public EditAccessFilter(bool ignoreFilter, IPermissionService permissionService)
        {
            _ignoreFilter = ignoreFilter;
            _permissionService = permissionService;
        }

        public void OnAuthorization(AuthorizationFilterContext filterContext)
        {
            ArgumentNullException.ThrowIfNull(filterContext, nameof(filterContext));
            if (!((from filterDescriptor in filterContext.ActionDescriptor.FilterDescriptors
                   where filterDescriptor.Scope == FilterScope.Action
                   select filterDescriptor.Filter).OfType<ApolloAccessAttribute>().FirstOrDefault()?.IgnoreFilter ?? _ignoreFilter) && DataSettingsManager.IsDatabaseInstalled() && !_permissionService.AuthorizeAsync("ManageApolloFeatures").Result)
            {
                string returnUrl = "/";
                var httpContext = filterContext.HttpContext;
                if (httpContext != null && httpContext.Request != null)
                {
                    // Use the Referrer property if available, otherwise fallback to header
                    var referrer = httpContext.Request.Headers.Referer;
                    if (!StringValues.IsNullOrEmpty(referrer))
                        returnUrl = referrer.ToString();
                }

                filterContext.Result = new RedirectToActionResult("EditAccessRedirect", "ApolloCore", new { returnUrl });
            }
        }
    }

    private readonly bool _ignoreFilter;

    public bool IgnoreFilter => _ignoreFilter;

    public ApolloAccessAttribute(bool ignore = false)
        : base(typeof(EditAccessFilter))
    {
        _ignoreFilter = ignore;
        base.Arguments = new object[1] { ignore };
    }
}