using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Services.Catalog;
using Nop.Services.Common;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Shipping;
using Nop.Services.Shipping.Pickup;
using Nop.Web.Areas.Admin.Models.Customers;
using Nop.Web.Factories;
using Nop.Web.Framework.Components;

using Nop.Plugin.Apollo.POS.Models;
using Nop.Plugin.Apollo.POS.Services;

namespace Nop.Plugin.Apollo.POS.Components;

public partial class AdminPOSCheckoutComponent : NopViewComponent
{

    protected readonly IShoppingCartModelFactory _shoppingCartModelFactory;
    protected readonly IShoppingCartService _shoppingCartService;
    protected readonly IStoreContext _storeContext;
    protected readonly IWorkContext _workContext;
    protected readonly ICustomerService _customerService;
    protected readonly ICategoryService _categoryService;
    protected readonly ILocalizationService _localizationService;
    protected readonly IShippingService _shippingService;
    protected readonly IGenericAttributeService _genericAttributeService;
    protected readonly IApolloPOSService _apolloPOSService;
    protected readonly IPickupPluginManager _pickupPluginManager;

    public AdminPOSCheckoutComponent(IShoppingCartModelFactory shoppingCartModelFactory,
        IShoppingCartService shoppingCartService,
        IStoreContext storeContext,
        IWorkContext workContext,
        ICustomerService customerService,
        ICategoryService categoryService,
        ILocalizationService localizationService,
        IShippingService shippingService,
        IGenericAttributeService genericAttributeService,
        IApolloPOSService apolloPOSService,
        IPickupPluginManager pickupPluginManager)
    {
        _shoppingCartModelFactory = shoppingCartModelFactory;
        _shoppingCartService = shoppingCartService;
        _storeContext = storeContext;
        _workContext = workContext;
        _customerService = customerService;
        _categoryService = categoryService;
        _localizationService = localizationService;
        _shippingService = shippingService;
        _genericAttributeService = genericAttributeService;
        _apolloPOSService = apolloPOSService;
        _pickupPluginManager = pickupPluginManager;
    }

    public async Task<IViewComponentResult> InvokeAsync(bool? prepareAndDisplayOrderReviewData, CustomerModel overriddenModel)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        var customer = await _customerService.GetCustomerByIdAsync(overriddenModel.Id);

        var model = new POSShoppingCartModel();
        model.Customer = customer;

        model.AvailableSystemMode = await _apolloPOSService.GetAllSystemModesAsync(customer, model.AvailableSystemMode);
        var selected = model.AvailableSystemMode.Where(x => x.Selected).FirstOrDefault();
        if (selected != null)
            model.SystemModeId = int.Parse(selected.Value);

        model.AvailablePaymentMethods = await _apolloPOSService.GetAllPaymentMethodsAsync(customer, model.AvailablePaymentMethods, selectSaved: true);
        selected = model.AvailablePaymentMethods.Where(x => x.Selected).FirstOrDefault();
        if (selected != null)
            model.PaymentMethodId = selected.Value;

        model.AvailableShippingMethods = await _apolloPOSService.GetAllShippingMethodsAsync(customer, model.AvailableShippingMethods);

        selected = model.AvailableShippingMethods.Where(x => x.Selected).FirstOrDefault() ?? model.AvailableShippingMethods.FirstOrDefault();
        if (selected != null)
        {
            model.ShippingMethod = selected.Value;

            var shippingAddress = await _customerService.GetCustomerShippingAddressAsync(customer);

            var selectedShippingOption = await _genericAttributeService.GetAttributeAsync<ShippingOption>(customer, ApolloPOSDefaults.SelectedShippingMethodOption, store.Id);

            if (selectedShippingOption != null)
            {
                if (!selectedShippingOption.IsPickupInStore)
                {
                    var cart = await _shoppingCartService.GetShoppingCartAsync(customer,
                        ShoppingCartType.ShoppingCart, store.Id);

                    var getShippingOptionResponse = await _apolloPOSService.GetShippingOptionResponse(cart, shippingAddress, customer);

                    var shippingMethodsOptionsList = getShippingOptionResponse.ShippingOptions
                        .Where(so => so.ShippingRateComputationMethodSystemName.Equals(selectedShippingOption.ShippingRateComputationMethodSystemName)).ToList();

                    // Check to use default Delivery Methods
                    if (shippingMethodsOptionsList.Count() == 0)
                    {
                        int displayOrder = 1;
                        var shippingOptionList = await _apolloPOSService.GetShippingMethodsOptionNamesAsync(customer.Id, "Delivery Methods");

                        foreach (var shippingMethodOption in shippingOptionList)
                        {
                            var shippingOption = new ShippingOption();
                            shippingOption.Name = shippingMethodOption;
                            shippingOption.DisplayOrder = displayOrder++;
                            shippingOption.TransitDays = 1;
                            shippingOption.Description = shippingMethodOption;
                            shippingOption.IsPickupInStore = false;
                            shippingOption.ShippingRateComputationMethodSystemName = selectedShippingOption.ShippingRateComputationMethodSystemName;

                            shippingMethodsOptionsList.Add(shippingOption);
                        }
                    }

                    foreach (var shippingMethodsOption in shippingMethodsOptionsList)
                    {
                        model.AvailableShippingMethodOptions.Add(new SelectListItem
                        {
                            //Value = count++.ToString(),
                            Value = $"Delivery___{shippingMethodsOption.Name}___{shippingMethodsOption.ShippingRateComputationMethodSystemName}",
                            Text = shippingMethodsOption.Name,
                            Selected = shippingMethodsOption.ShippingRateComputationMethodSystemName.Equals(selectedShippingOption?.ShippingRateComputationMethodSystemName) &&
                                shippingMethodsOption.Name.Equals(selectedShippingOption?.Name)
                        });
                        //count++;
                    }
                }
                else
                {
                    var pickupPointsProviders = await _pickupPluginManager.LoadActivePluginsAsync(customer, store.Id);

                    var selectedPickupPoint = await _genericAttributeService.GetAttributeAsync<string>(customer, NopCustomerDefaults.SelectedPickupPointAttribute, store.Id);

                    foreach (var pickupPointsProvider in pickupPointsProviders)
                    {
                        var storePickupPoints = _apolloPOSService.GetAllStorePickupPoints();
                        foreach (var pickupPoint in storePickupPoints)
                            model.AvailableShippingMethodOptions.Add(new SelectListItem
                            {
                                Value = $"Pickup___{pickupPoint.Name}___{pickupPointsProvider.PluginDescriptor.SystemName}",
                                Text = pickupPoint.Name,
                                Selected = pickupPoint.Name.Equals(selectedPickupPoint)
                            });
                    }
                }
            }

        }

        model.AvailableShippingMethodOptions.Insert(0, new SelectListItem { Text = await _localizationService.GetResourceAsync("Plugin.Apollo.POS.Select.ShippingMethodOption"), Value = "" });

        return View("~/Plugins/SSI.Apollo.POS/Views/Checkout/POSCheckoutDetails.cshtml", model);
    }

}