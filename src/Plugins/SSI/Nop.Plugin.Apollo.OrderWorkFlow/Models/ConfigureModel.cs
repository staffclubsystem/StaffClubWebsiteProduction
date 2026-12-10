using System;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;
using System.Collections.Generic;

namespace Nop.Plugin.Apollo.OrderWorkflow.Models
{
    public record ConfigureModel : BaseNopModel
    {
        public ConfigureModel()
        {
            PublicKey = string.Empty;
            PrivateKey = string.Empty;
            AttachFileLocation = string.Empty;
            ProductAttributeIds = new List<int>();
            AvailableProductAttributes = new List<SelectListItem>();
            OrderWorkflowURLPattern = string.Empty;
            OrderWorkflowAccessEnabled = "none";
            CheckoutAttributeIds = new List<int>();
            ZeroValueCheckoutAttributeIds = new List<int>();
            AvailableCheckoutAttributes = new List<SelectListItem>();
            SalesProductExtensionTypeIds = new List<int>();
            ProcessingProductExtensionTypeIds = new List<int>();
            DeliveryProductExtensionTypeIds = new List<int>();
            FamilyEventsSalesProductExtensionTypeIds = new List<int>();
            ReservationSalesProductExtensionTypeIds = new List<int>();
            AvailableProductExtensionTypes = new List<SelectListItem>();
        }
        public int ActiveStoreScopeConfiguration { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.PublicKey")]
        public string PublicKey { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.PrivateKey")]
        public string PrivateKey { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.IsEnabled")]
        public bool Enabled { get; set; }
        public bool Enabled_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.OrderWorkflowIsEnabled")]
        public bool OrderWorkflowEnabled { get; set; }
        public bool OrderWorkflowEnabled_OverrideForStore { get; set; }
        public string OrderWorkflowAccessEnabled { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.OrderWorkflowURLPattern")]
        public string OrderWorkflowURLPattern { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.ProductAttribute")]
        public IList<int> ProductAttributeIds { get; set; }
        public bool ProductAttributeId_OverrideForStore { get; set; }
        public IList<SelectListItem> AvailableProductAttributes { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.CheckoutAttribute")]
        public IList<int> CheckoutAttributeIds { get; set; }
        public bool CheckoutAttributeId_OverrideForStore { get; set; }
        public IList<SelectListItem> AvailableCheckoutAttributes { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.ZeroValueCheckoutAttribute")]
        public IList<int> ZeroValueCheckoutAttributeIds { get; set; }
        public bool ZeroValueCheckoutAttributeId_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.MaximumNumofNights")]
        public int MaximumNumofNights { get; set; }
        public bool MaximumNumofNights_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.DeleteTablesOnUninstall")]
        public bool DeleteTablesOnUninstall { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.DeleteConfigurationDataOnUninstall")]
        public bool DeleteConfigurationDataOnUninstall { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.AttachFileLocation")]
        public string AttachFileLocation { get; set; }
        public bool AttachFileLocation_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.SalesProductExtensionTypes")]
        public IList<int> SalesProductExtensionTypeIds { get; set; }
        public bool SalesProductExtensionTypeIds_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.ProcessingProductExtensionTypes")]
        public IList<int> ProcessingProductExtensionTypeIds { get; set; }
        public bool ProcessingProductExtensionTypeIds_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.DeliveryProductExtensionTypes")]
        public IList<int> DeliveryProductExtensionTypeIds { get; set; }
        public bool DeliveryProductExtensionTypeIds_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.FamilyEventsSalesProductExtensionTypes")]
        public IList<int> FamilyEventsSalesProductExtensionTypeIds { get; set; }
        public bool FamilyEventsSalesProductExtensionTypeIds_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.ReservationSalesProductExtensionTypes")]
        public IList<int> ReservationSalesProductExtensionTypeIds { get; set; }
        public bool ReservationSalesProductExtensionTypeIds_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.DaysUntilFirstPaymentReminder")]
        public int DaysUntilFirstPaymentReminder { get; set; }
        public bool DaysUntilFirstPaymentReminder_OverrideForStore { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.DaysBetweenPaymentReminders")]
        public int DaysBetweenPaymentReminders { get; set; }
        public bool DaysBetweenPaymentReminders_OverrideForStore { get; set; }

        public IList<SelectListItem> AvailableProductExtensionTypes { get; set; }
    }
}
