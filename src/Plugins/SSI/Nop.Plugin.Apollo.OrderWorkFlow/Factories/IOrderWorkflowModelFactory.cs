using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;

using Nop.Plugin.Apollo.OrderWorkflow.Models;

namespace Nop.Plugin.Apollo.OrderWorkflow.Factories;

public partial interface IOrderWorkflowModelFactory
{

    /// <summary>
    /// Prepare Configuration model
    /// </summary>
    /// <param name="model">ConfigureModel</param>
    /// <returns>Configuration model</returns>
    Task<ConfigureModel> PrepareConfigurationModelAsync(ConfigureModel model);

    /// <summary>
    /// Prepare Management model
    /// </summary>
    /// <param name="Management">Management model</param>
    /// <returns>Management model</returns>
    Task<ManagementModel> PrepareManagementModelAsync(ManagementModel model);

    /// <summary>
    /// Prepare shipment model
    /// </summary>
    /// <param name="model">Shipment model</param>
    /// <param name="shipment">Shipment</param>
    /// <param name="order">Order</param>
    /// <param name="excludeProperties">Whether to exclude populating of some properties of model</param>
    /// <returns>Shipment model</returns>
    Task<OrderShipmentModel> PrepareOrderShipmentModelAsync(OrderShipmentModel model, Shipment shipment, Order order, bool excludeProperties = false);

}
