using Nop.Web.Models.Customer;

namespace Nop.Plugin.Apollo.OrderWorkflow.Factories;

/// <summary>
/// Represents the custom interface of the customer model factory
/// </summary>
public partial interface IOrderWorkflowCustomerModelFactory
{

    /// <summary>
    /// Prepare the customer navigation model
    /// </summary>
    /// <param name="selectedTabId">Identifier of the selected tab</param>
    /// <returns>Customer navigation model</returns>
    CustomerNavigationModel PrepareCustomerNavigationModel(int selectedTabId = 0);

}
