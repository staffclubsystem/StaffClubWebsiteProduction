using System;
using Nop.Core.Configuration;
using Nop.Plugin.Apollo.Core;

namespace Nop.Plugin.Apollo.OrderWorkflow.Settings;

public class OrderWorkflowSettings : ISettings
{
    public OrderWorkflowSettings()
    {
        PublicKey = string.Empty;
        PrivateKey = string.Empty;
        Enabled = false;
        TestMode = false;
        OrderWorkflowEnabled = false;
        ProductAttributeIds = string.Empty;
        MaximumNumofNights = 0;
        DeleteTablesOnUninstall = false;
        AttachFileLocation = string.Empty;
        OrderWorkflowURLPattern = string.Empty;
        CheckoutAttributeIds = string.Empty;
        ZeroValueCheckoutAttributeIds = string.Empty;
        FontFileName = string.Empty;
        SalesProductExtensionTypeIds = ((int)CoreSystemHelper.SystemMode.OrderWorkflow).ToString();
        ProcessingProductExtensionTypeIds = ((int)CoreSystemHelper.SystemMode.OrderWorkflow).ToString();
        DeliveryProductExtensionTypeIds = ((int)CoreSystemHelper.SystemMode.OrderWorkflow).ToString();
        FamilyEventsSalesProductExtensionTypeIds = ((int)CoreSystemHelper.SystemMode.FamilyEvents).ToString();
        ReservationSalesProductExtensionTypeIds = ((int)CoreSystemHelper.SystemMode.Calendar).ToString();
        DaysUntilFirstPaymentReminder = 4;
        DaysBetweenPaymentReminders = 3;
    }

    public string PublicKey { get; set; }

    public string PrivateKey { get; set; }

    public bool Enabled { get; set; }

    public bool TestMode { get; set; }

    public bool OrderWorkflowEnabled { get; set; }

    public string OrderWorkflowURLPattern { get; set; }

    public string ProductAttributeIds { get; set; }

    public int MaximumNumofNights { get; set; }

    public bool DeleteTablesOnUninstall { get; set; }

    public bool DeleteConfigurationDataOnUninstall { get; set; }

    public string AttachFileLocation { get; set; }

    public bool UseGroupProducts { get; set; }

    public bool UseAssociatedProducts { get; set; }

    public string CheckoutAttributeIds { get; set; }
    
    public string ZeroValueCheckoutAttributeIds { get; set; }

    public bool UseCheckoutAttributes { get; set; }

    public string FontFileName { get; set; }

    /// <summary>
    /// Comma-separated Apollo Product Extension Type identifiers displayed by the Sales workflow stage.
    /// </summary>
    public string SalesProductExtensionTypeIds { get; set; }

    /// <summary>
    /// Comma-separated Apollo Product Extension Type identifiers displayed by the Processing workflow stage.
    /// </summary>
    public string ProcessingProductExtensionTypeIds { get; set; }

    /// <summary>
    /// Comma-separated Apollo Product Extension Type identifiers displayed by the Delivery workflow stage.
    /// </summary>
    public string DeliveryProductExtensionTypeIds { get; set; }

    /// <summary>
    /// Comma-separated Apollo Product Extension Type identifiers displayed by the Family Events Sales workflow stage.
    /// </summary>
    public string FamilyEventsSalesProductExtensionTypeIds { get; set; }

    /// <summary>
    /// Comma-separated Apollo Product Extension Type identifiers displayed by the Reservation Sales workflow stage.
    /// </summary>
    public string ReservationSalesProductExtensionTypeIds { get; set; }

    /// <summary>
    /// Days after order created before the first unpaid payment reminder email (legacy Period1).
    /// </summary>
    public int DaysUntilFirstPaymentReminder { get; set; }

    /// <summary>
    /// Days after the last payment reminder before sending another (legacy Period2).
    /// </summary>
    public int DaysBetweenPaymentReminders { get; set; }

}

public class OrderWorkflowAccessSettings : ISettings
{
    public bool AccessSystem { get; set; }

    public bool AccessOrderWorkflow { get; set; }

}
