namespace Nop.Plugin.Apollo.Reservation.Models;

public partial class ExportApolloOrderSummaryModel
{
    public ExportApolloOrderSummaryModel()
    {
        ProductName = string.Empty;
        AttributeDescription = string.Empty;
        CustomOrderNumber = string.Empty;
        BillingEmail = string.Empty;
        CustomerName = string.Empty;
        Sku = string.Empty;
        PaymentStatus = string.Empty;
        PaymentDate = string.Empty;
        PaymentMethodSystemName = string.Empty;
        CreatedDate = string.Empty;
    }

    #region Properties

    public string ProductName { get; set; }

    public string AttributeDescription { get; set; }

    public string CustomOrderNumber { get; set; }

    public string BillingEmail { get; set; }

    public string CustomerName { get; set; }

    public string Sku { get; set; }

    public decimal Price { get; set; }

    public int Quantity { get; set; }

    public decimal OrderItemTotal { get; set; }

    public decimal OrderTotal { get; set; }

    public string PaymentStatus { get; set; }

    public string PaymentDate { get; set; }

    public string PaymentMethodSystemName { get; set; }

    public string CreatedDate { get; set; }

    #endregion

}
