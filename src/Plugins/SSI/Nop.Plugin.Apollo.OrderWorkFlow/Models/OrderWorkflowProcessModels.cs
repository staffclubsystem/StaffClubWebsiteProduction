using System;
using System.Collections.Generic;
using Nop.Web.Framework.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Mvc.ModelBinding;
using System.ComponentModel.DataAnnotations;

namespace Nop.Plugin.Apollo.OrderWorkflow.Models
{

    public record OrderWorkflowProcessModel : BaseNopEntityModel
    {
        public OrderWorkflowProcessModel()
        {
            AvailableGroupProducts = new List<SelectListItem>();
            AvailableAssociatedProducts = new List<SelectListItem>();
            AvailablePaymentMethods = new List<SelectListItem>();
            PaymentDate = string.Empty;
            PaymentMethod = string.Empty;
            Name = string.Empty;
            ParentProduct = string.Empty;
            AttributeDescription = string.Empty;
            RentalDescription = string.Empty;
            Customer = string.Empty;
            PaymentStatus = string.Empty;
            Price = string.Empty;
            TotalPrice = string.Empty;
            PaymentMethodSystemName = string.Empty;
            CustomerEmail = string.Empty;
            CustomerFullName = string.Empty;
        }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.FromDate")]
        public DateTime? FromDate { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.ToDate")]
        public DateTime? ToDate { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.PaymentDate")]
        public string PaymentDate { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.IsPaid")]
        public bool IsPaid { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.OrderbyName")]
        public bool OrderbyName { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.PaymentMethod")]
        public string PaymentMethod { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Fields.GroupProductId")]
        public int GroupProductId { get; set; }
        public IList<SelectListItem> AvailableGroupProducts { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Fields.AssociatedProductId")]
        public int AssociatedProductId { get; set; }

        public IList<SelectListItem> AvailableAssociatedProducts { get; set; }

        public List<SelectListItem> AvailablePaymentMethods { get; set; }

        public int OrderItemId { get; set; }

        public int ProductId { get; set; }

        public string Name { get; set; }

        public string ParentProduct { get; set; }

        public string AttributeDescription { get; set; }

        public string RentalDescription { get; set; }

        public string Customer { get; set; }

        public int Quantity { get; set; }

        public int OrderId { get; set; }

        public string PaymentStatus { get; set; }

        public string Price { get; set; }

        public string TotalPrice { get; set; }

        public string PaymentMethodSystemName { get; set; }

        public string DisplayUrl { get; set; }

        public string CustomerEmail { get; set; }

        public string CustomerFullName { get; set; }

    }

    public partial record OrderWorkflowProcessListModel : BasePagedListModel<OrderWorkflowProcessModel>
    {
    }

    public partial record OrderWorkflowProcessSearchModel : BaseSearchModel
    {
        public OrderWorkflowProcessSearchModel()
        {
            AvailableGroupProducts = new List<SelectListItem>();
            AvailableAssociatedProducts = new List<SelectListItem>();
            AvailablePaymentMethods = new List<SelectListItem>();
            PaymentMethod = string.Empty;
        }

        [DataType(DataType.Date)]
        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.FromDate")]
        public DateTime? FromDate { get; set; }

        public DateTime? FDate { get; set; }

        [DataType(DataType.Date)]
        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.ToDate")]
        public DateTime? ToDate { get; set; }

        public DateTime? TDate { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.IsPaid")]
        public bool IsPaid { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.OrderbyName")]
        public bool OrderbyName { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Fields.GroupProductId")]
        public int GroupProductId { get; set; }

        public IList<SelectListItem> AvailableGroupProducts { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Fields.AssociatedProductId")]
        public int AssociatedProductId { get; set; }

        public IList<SelectListItem> AvailableAssociatedProducts { get; set; }

        [NopResourceDisplayName("Plugin.Apollo.OrderWorkflow.Sales.Fields.PaymentMethod")]
        public string PaymentMethod { get; set; }

        public List<SelectListItem> AvailablePaymentMethods { get; set; }
    }

    //public partial class OrderWorkflowSProcessModel : BaseSearchModel
    //{
    //    #region Ctor

    //    public OrderWorkflowProcessModel()
    //    {
    //        SearchProductName = string.Empty;
    //        AvailableCategories = new List<SelectListItem>();
    //        AvailableManufacturers = new List<SelectListItem>();
    //        AvailableStores = new List<SelectListItem>();
    //        AvailableVendors = new List<SelectListItem>();
    //        AvailableProductTypes = new List<SelectListItem>();
    //        AvailablePublishedOptions = new List<SelectListItem>();
    //    }

    //    #endregion

    //    #region Properties

    //    [NopResourceDisplayName("Admin.Catalog.Products.List.SearchProductName")]
    //    public string SearchProductName { get; set; }

    //    [NopResourceDisplayName("Admin.Catalog.Products.List.SearchCategory")]
    //    public int SearchCategoryId { get; set; }

    //    [NopResourceDisplayName("Admin.Catalog.Products.List.SearchIncludeSubCategories")]
    //    public bool SearchIncludeSubCategories { get; set; }

    //    [NopResourceDisplayName("Admin.Catalog.Products.List.SearchManufacturer")]
    //    public int SearchManufacturerId { get; set; }

    //    [NopResourceDisplayName("Admin.Catalog.Products.List.SearchStore")]
    //    public int SearchStoreId { get; set; }

    //    [NopResourceDisplayName("Admin.Catalog.Products.List.SearchVendor")]
    //    public int SearchVendorId { get; set; }

    //    [NopResourceDisplayName("Admin.Catalog.Products.List.SearchProductType")]
    //    public int SearchProductTypeId { get; set; }

    //    [NopResourceDisplayName("Admin.Catalog.Products.List.SearchPublished")]
    //    public int SearchPublishedId { get; set; }

    //    public bool IsLoggedInAsVendor { get; set; }

    //    public bool AllowVendorsToImportProducts { get; set; }

    //    public IList<SelectListItem> AvailableCategories { get; set; }

    //    public IList<SelectListItem> AvailableManufacturers { get; set; }

    //    public IList<SelectListItem> AvailableStores { get; set; }

    //    public IList<SelectListItem> AvailableVendors { get; set; }

    //    public IList<SelectListItem> AvailableProductTypes { get; set; }

    //    public IList<SelectListItem> AvailablePublishedOptions { get; set; }

    //    #endregion
    //}

}
