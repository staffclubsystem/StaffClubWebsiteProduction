using Microsoft.AspNetCore.Mvc;
using Nop.Core;
using Nop.Plugin.Apollo.ClubSystem;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Payments;
using Nop.Plugin.Apollo.ClubSystem.Models;
using Nop.Plugin.Apollo.Core.Services;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Catalog;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Apollo.ClubSystem.Controllers;

[AutoValidateAntiforgeryToken]
public class MakePaymentController : Controller
{
    private readonly IApolloCoreService _apolloCoreService;
    private readonly ICustomerService _customerService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly IGenericAttributeService _genericAttributeService;
    private readonly ILocalizationService _localizationService;
    private readonly IOrderService _orderService;
    private readonly IPaymentPluginManager _paymentPluginManager;
    private readonly IPaymentService _paymentService;
    private readonly IPriceFormatter _priceFormatter;
    private readonly IStoreContext _storeContext;
    private readonly IWorkContext _workContext;

    public MakePaymentController(
        IApolloCoreService apolloCoreService,
        ICustomerService customerService,
        IDateTimeHelper dateTimeHelper,
        IGenericAttributeService genericAttributeService,
        ILocalizationService localizationService,
        IOrderService orderService,
        IPaymentPluginManager paymentPluginManager,
        IPaymentService paymentService,
        IPriceFormatter priceFormatter,
        IStoreContext storeContext,
        IWorkContext workContext)
    {
        _apolloCoreService = apolloCoreService;
        _customerService = customerService;
        _dateTimeHelper = dateTimeHelper;
        _genericAttributeService = genericAttributeService;
        _localizationService = localizationService;
        _orderService = orderService;
        _paymentPluginManager = paymentPluginManager;
        _paymentService = paymentService;
        _priceFormatter = priceFormatter;
        _storeContext = storeContext;
        _workContext = workContext;
    }

    private const string ViewPath = "~/Plugins/SSI.Apollo.ClubSystem/Views/FrontView/Shared/Themes/Kingdom/MakePayment/Index.cshtml";
    private const string PaymentInfoViewPath = "~/Plugins/SSI.Apollo.ClubSystem/Views/FrontView/Shared/Themes/Kingdom/MakePayment/PaymentInfo.cshtml";
    private const string SelectedMethodAttribute = "Apollo.MakePayment.SelectedMethod";

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private async Task<(Order? order, bool allowed)> GetOrderAndCheckAccessAsync(int orderId)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        if (await _customerService.IsGuestAsync(customer))
            return (null, false);

        var order = await _orderService.GetOrderByIdAsync(orderId);
        if (order == null || order.Deleted || order.CustomerId != customer.Id)
            return (null, false);

        if (!await _apolloCoreService.CanCustomerMakePaymentAsync(order))
            return (order, false);

        return (order, true);
    }

    private async Task<MakePaymentModel> BuildModelAsync(Order order, bool paymentInfoStep = false, string? selectedMethod = null, IList<string>? errors = null)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var languageId = (await _workContext.GetWorkingLanguageAsync()).Id;

        var model = new MakePaymentModel
        {
            OrderId = order.Id,
            CustomOrderNumber = order.CustomOrderNumber,
            OrderTotal = await _priceFormatter.FormatPriceAsync(order.OrderTotal, true, false),
            OrderStatus = await _localizationService.GetLocalizedEnumAsync(order.OrderStatus),
            PaymentStatus = await _localizationService.GetLocalizedEnumAsync(order.PaymentStatus),
            CreatedOn = await _dateTimeHelper.ConvertToUserTimeAsync(order.CreatedOnUtc, DateTimeKind.Utc),
            PaymentInfoStep = paymentInfoStep,
            SelectedPaymentMethodSystemName = selectedMethod ?? string.Empty,
            Errors = errors ?? new List<string>(),
        };

        if (!paymentInfoStep)
        {
            // Build method list (exclude deferred/pay-at-event/cash-to-caretaker)
            var excluded = IApolloCoreService.MakePaymentExcludedSystemNames;
            var activeMethods = await _paymentPluginManager.LoadActivePluginsAsync(customer, store.Id);
            foreach (var pm in activeMethods)
            {
                if (excluded.Contains(pm.PluginDescriptor.SystemName, StringComparer.OrdinalIgnoreCase))
                    continue;
                if (pm.PaymentMethodType == PaymentMethodType.Button)
                    continue;

                model.PaymentMethods.Add(new MakePaymentModel.PaymentMethodModel
                {
                    SystemName = pm.PluginDescriptor.SystemName,
                    FriendlyName = await _localizationService.GetLocalizedFriendlyNameAsync(pm, languageId),
                });
            }
        }
        else if (selectedMethod != null)
        {
            var pm = await _paymentPluginManager.LoadPluginBySystemNameAsync(selectedMethod, customer, store.Id);
            if (pm != null)
                model.PaymentViewComponent = pm.GetPublicViewComponent();
        }

        return model;
    }

    // ─── GET: method selection ────────────────────────────────────────────────

    [HttpGet]
    [CheckAccessPublicStore(true)]
    public async Task<IActionResult> Index(int orderId)
    {
        var (order, allowed) = await GetOrderAndCheckAccessAsync(orderId);
        if (!allowed)
            return order == null ? Challenge() : RedirectToRoute("Homepage");

        var model = await BuildModelAsync(order!);
        return View(ViewPath, model);
    }

    // ─── POST: select method → show payment info ──────────────────────────────

    [HttpPost]
    [CheckAccessPublicStore(true)]
    public async Task<IActionResult> SelectMethod(int orderId, string selectedPaymentMethodSystemName)
    {
        var (order, allowed) = await GetOrderAndCheckAccessAsync(orderId);
        if (!allowed)
            return order == null ? Challenge() : RedirectToRoute("Homepage");

        if (string.IsNullOrWhiteSpace(selectedPaymentMethodSystemName))
        {
            var methodListModel = await BuildModelAsync(order!, errors: new List<string> { "Please select a payment method." });
            return View(ViewPath, methodListModel);
        }

        // Store selection for confirm step
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        await _genericAttributeService.SaveAttributeAsync(customer, SelectedMethodAttribute, selectedPaymentMethodSystemName, store.Id);

        var model = await BuildModelAsync(order!, paymentInfoStep: true, selectedMethod: selectedPaymentMethodSystemName);
        return View(PaymentInfoViewPath, model);
    }

    // ─── POST: confirm payment ────────────────────────────────────────────────

    [HttpPost]
    [CheckAccessPublicStore(true)]
    public async Task<IActionResult> Confirm(int orderId)
    {
        var (order, allowed) = await GetOrderAndCheckAccessAsync(orderId);
        if (!allowed)
            return order == null ? Challenge() : RedirectToRoute("Homepage");

        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        var selectedMethod = await _genericAttributeService.GetAttributeAsync<string>(customer, SelectedMethodAttribute, store.Id);

        if (string.IsNullOrWhiteSpace(selectedMethod))
            return RedirectToRoute(ApolloClubSystemDefaults.MakePaymentRouteName, new { orderId });

        var pm = await _paymentPluginManager.LoadPluginBySystemNameAsync(selectedMethod, customer, store.Id);
        if (pm == null)
        {
            var errors = new List<string> { "The selected payment method is no longer available." };
            return View(PaymentInfoViewPath, await BuildModelAsync(order!, paymentInfoStep: true, selectedMethod: selectedMethod, errors: errors));
        }

        // Validate payment form
        var validationErrors = await pm.ValidatePaymentFormAsync(Request.Form);
        if (validationErrors.Any())
        {
            var model = await BuildModelAsync(order!, paymentInfoStep: true, selectedMethod: selectedMethod, errors: validationErrors.ToList());
            return View(PaymentInfoViewPath, model);
        }

        // Build process request
        var processPaymentRequest = await pm.GetPaymentInfoAsync(Request.Form);
        processPaymentRequest.PaymentMethodSystemName = selectedMethod;

        var error = await _apolloCoreService.MakeDeferredPaymentAsync(order!, processPaymentRequest);

        if (!string.IsNullOrEmpty(error))
        {
            var errorModel = await BuildModelAsync(order!, paymentInfoStep: true, selectedMethod: selectedMethod, errors: new List<string> { error });
            return View(PaymentInfoViewPath, errorModel);
        }

        // Clear stored selection
        await _genericAttributeService.SaveAttributeAsync<string>(customer, SelectedMethodAttribute, null, store.Id);

        // PostProcessPayment for redirection methods (e.g. credit card gateway)
        var reloadedOrder = await _orderService.GetOrderByIdAsync(order!.Id);
        if (reloadedOrder != null)
        {
            var postRequest = new PostProcessPaymentRequest { Order = reloadedOrder };
            await _paymentService.PostProcessPaymentAsync(postRequest);

            if (HttpContext.Response.HasStarted)
                return new EmptyResult();
        }

        return RedirectToRoute("CheckoutCompleted", new { orderId = order!.Id });
    }
}
