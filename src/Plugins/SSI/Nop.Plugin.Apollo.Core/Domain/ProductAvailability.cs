using Nop.Core;
using Nop.Core.Configuration;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Orders;
using Nop.Web.Models.ShoppingCart;

namespace Nop.Plugin.Apollo.Core.Domain;

public partial class ProductAvailability : BaseEntity
{
    public ProductAvailability()
    {
        Description = "";
        Note = "";
        WaitingList = "";
    }

    #region Properties

    /// <summary>
    /// Gets or sets the product identifier
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// Gets or sets the order item if booked 
    /// </summary>
    public int? OrderItemId { get; set; }

    /// <summary>
    /// Gets or sets the related date & time
    /// </summary>
    public DateTime RelatedDate { get; set; }

    /// <summary>
    /// Gets or sets the related date & time
    /// </summary>
    public DateTime EndDate { get; set; }

    /// <summary>
    /// Gets or sets the product cost
    /// </summary>
    public decimal ProductCost { get; set; }

    /// <summary>
    /// Gets or sets the status
    /// </summary>
    public int Status { get; set; }

    /// <summary>
    /// Gets or sets the description
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the booking note
    /// </summary>
    public string Note { get; set; }

    /// <summary>
    /// Gets or sets the number of availabilities
    /// </summary>
    public int Available { get; set; }

    /// <summary>
    /// Gets or sets the number of availabilities remaining
    /// </summary>
    public int Remaining { get; set; }

    /// <summary>
    /// Gets or sets the waiting list
    /// </summary>
    public string WaitingList { get; set; }

    /// <summary>
    /// Gets or sets the color
    /// </summary>
    public int Color { get; set; }

    /// <summary>
    /// Gets or sets the deleted flag
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// Gets or sets the booking type
    /// </summary>
    public int ProductTypeId { get; set; }

    #endregion

}

public partial class ProductAvailabilityOrderMapping : BaseEntity
{
    public ProductAvailabilityOrderMapping()
    {
        Aa = new ProductAvailability();
        Aom = new ProductOrderMapping();
        OrderItem = new OrderItem();
        Product = new Product();
        Scim = new ShoppingCartModel.ShoppingCartItemModel();
        Attributes = string.Empty;
    }

    /// <summary>
    /// Gets or sets the accommodation availability
    /// </summary>
    public ProductAvailability Aa { get; set; }

    /// <summary>
    /// Gets or sets the accommodation order mapping
    /// </summary>
    public ProductOrderMapping Aom { get; set; }

    /// <summary>
    /// Gets or sets the shopping cart item model
    /// </summary>
    public ShoppingCartModel.ShoppingCartItemModel Scim { get; set; }

    /// <summary>
    /// Gets or sets the order item
    /// </summary>
    public OrderItem OrderItem { get; set; }

    /// <summary>
    /// Gets or sets the shopping cart item model
    /// </summary>
    public Product Product { get; set; }

    /// <summary>
    /// Gets or sets the attributes
    /// </summary>
    public string Attributes { get; set; }

}

public partial class ProductAvailabilityOrderList : BaseEntity
{
    /// <summary>
    /// Gets or sets the order item if booked 
    /// </summary>
    public int OrderId { get; set; }

    /// <summary>
    /// Gets or sets the related date & time
    /// </summary>
    public DateTime RelatedDate { get; set; }
}

public class ApolloStatusColorSettings : ISettings
{
    public ApolloStatusColorSettings()
    {
        ApolloAvailabilityStatusClosed = "#0000FF";             // Blue
        ApolloAvailabilityStatusBooked = "#FF0000";             // Red
        ApolloAvailabilityStatusAvailable = "#008000";          // Green
        ApolloAvailabilityStatusNotAvailable = "#008B8B";       // DarkCyan
        ApolloAvailabilityStatusLowAvailability = "#FFA500";    // Orange,
        ApolloAvailabilityStatusDepositPaid = "#FF00FF";        // Fuchsia
        ApolloAvailabilityStatusNotPaid = "#FF0000";            // Red;
        ApolloAvailabilityStatusPaid = "#008000";               // Green
        ApolloAvailabilityStatusProcessing = "#FF7F50";         // Coral
        ApolloAvailabilityStatusPickedUp = "#808000";           // Olive
        ApolloAvailabilityStatusReturned = "#800080";           // Purple
        ApolloAvailabilityStatusConfiguration = "#B0BEC5";      // BlueGrey
    }

    public string ApolloAvailabilityStatusClosed { get; set; }

    public string ApolloAvailabilityStatusBooked { get; set; }

    public string ApolloAvailabilityStatusAvailable { get; set; }

    public string ApolloAvailabilityStatusNotAvailable { get; set; }

    public string ApolloAvailabilityStatusLowAvailability { get; set; }

    public string ApolloAvailabilityStatusDepositPaid { get; set; }

    public string ApolloAvailabilityStatusNotPaid { get; set; }

    public string ApolloAvailabilityStatusPaid { get; set; }

    public string ApolloAvailabilityStatusProcessing { get; set; }

    public string ApolloAvailabilityStatusPickedUp { get; set; }

    public string ApolloAvailabilityStatusReturned { get; set; }

    public string ApolloAvailabilityStatusConfiguration { get; set; }

}