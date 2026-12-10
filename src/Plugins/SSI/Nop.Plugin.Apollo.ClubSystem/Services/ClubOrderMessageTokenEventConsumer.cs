using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Nop.Core;
using Nop.Core.Domain.Orders;
using Nop.Services.Events;
using Nop.Services.Messages;
using Nop.Services.Stores;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Apollo.ClubSystem.Services;

/// <summary>
/// Adds legacy order email tokens so invoice templates can link to the public order page and Make Payment.
/// </summary>
public class ClubOrderMessageTokenEventConsumer : IConsumer<EntityTokensAddedEvent<Order>>
{
    private readonly IActionContextAccessor _actionContextAccessor;
    private readonly IStoreContext _storeContext;
    private readonly IStoreService _storeService;
    private readonly IUrlHelperFactory _urlHelperFactory;

    public ClubOrderMessageTokenEventConsumer(
        IActionContextAccessor actionContextAccessor,
        IStoreContext storeContext,
        IStoreService storeService,
        IUrlHelperFactory urlHelperFactory)
    {
        _actionContextAccessor = actionContextAccessor;
        _storeContext = storeContext;
        _storeService = storeService;
        _urlHelperFactory = urlHelperFactory;
    }

    public async Task HandleEventAsync(EntityTokensAddedEvent<Order> eventMessage)
    {
        var order = eventMessage?.Entity;
        if (order == null)
            return;

        if (eventMessage.Tokens.Any(token => token.Key == "Order.MakePaymentURL"))
            return;

        var url = await GetMakePaymentUrlAsync(order);
        if (string.IsNullOrEmpty(url))
            return;

        eventMessage.Tokens.Add(new Token("Order.MakePaymentURL", url, neverHtmlEncoded: true));
    }

    /// <summary>
    /// Absolute Make Payment URL (legacy deferredpayment.aspx).
    /// Scheduled tasks may have no HTTP action context, so fall back to the store URL plus the public route.
    /// </summary>
    protected virtual async Task<string> GetMakePaymentUrlAsync(Order order)
    {
        var store = await _storeService.GetStoreByIdAsync(order.StoreId) ?? await _storeContext.GetCurrentStoreAsync();
        if (store == null || string.IsNullOrWhiteSpace(store.Url))
            return string.Empty;

        var relative = string.Empty;
        var actionContext = _actionContextAccessor.ActionContext;
        if (actionContext != null)
        {
            var urlHelper = _urlHelperFactory.GetUrlHelper(actionContext);
            relative = urlHelper.RouteUrl(ApolloClubSystemDefaults.MakePaymentRouteName, new { orderId = order.Id });
        }

        if (string.IsNullOrEmpty(relative))
            relative = $"/makepayment/{order.Id}";

        return new Uri(new Uri(store.Url), relative).AbsoluteUri;
    }
}
